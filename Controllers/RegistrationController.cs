
using Height8.RegistrationManagement.Data;
using Height8.RegistrationManagement.Identity;
using Height8.RegistrationManagement.Models;
using Height8.RegistrationManagement.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;

namespace Height8.RegistrationManagement.Controllers
{
    [Authorize(Roles = "Admin,User")]
    public class RegistrationController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;

        public RegistrationController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment)
        {
            _context = context;
            _userManager = userManager;
            _environment = environment;
        }

        // Registration List
        public async Task<IActionResult> Index(
            int pageNumber = 1,
            int pageSize = 5)
        {
            // Start with all registrations
            IQueryable<Registration> query = _context.Registrations;

            // Admin can see all registrations
            if (!User.IsInRole("Admin"))
            {
                var userId = _userManager.GetUserId(User);

                // Normal user can see only their own registrations
                query = query.Where(
                    r => r.ApplicationUserId == userId);
            }

            int[] allowedPageSizes = { 5, 10, 20 };

            if (!allowedPageSizes.Contains(pageSize))
                pageSize = 5;

            // Count total records
            var totalRecords = await query.CountAsync();

            // Calculate total number of pages
            var totalPages = (int)Math.Ceiling(
                (double)totalRecords / pageSize);

            // Validate page number
            pageNumber = Math.Max(1, pageNumber);

            if (totalPages > 0)
                pageNumber = Math.Min(pageNumber, totalPages);

            // Fetch records for the requested page
            var registrations = await query
                .Include(r => r.State)
                .Include(r => r.City)
                .Include(r => r.Documents)
                .OrderBy(r => r.Id)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.CurrentPage = pageNumber;
            ViewBag.TotalPages = totalPages;
            ViewBag.PageSize = pageSize;
            ViewBag.AllowedPageSizes = allowedPageSizes;

            return View(registrations);
        }

        // GET: Edit Registration
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var registration = await _context.Registrations
                .Include(r => r.Documents)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (registration == null)
                return NotFound();

            var viewModel = new EditRegistrationViewModel
            {
                Id = registration.Id,
                Name = registration.Name,
                DateOfBirth = registration.DateOfBirth,
                Gender = registration.Gender,

                Hobbies = registration.Hobbies?
                    .Split(',')
                    .ToList() ?? new List<string>(),

                Address = registration.Address,
                StateId = registration.StateId,
                CityId = registration.CityId,
                Pincode = registration.Pincode,

                ExistingDocuments = registration.Documents
                    .Select(d => new ExistingDocumentViewModel
                    {
                        Id = d.Id,
                        OriginalFileName = d.OriginalFileName,
                        FileSize = d.FileSize
                    })
                    .ToList()
            };

            var states = await _context.States
                .OrderBy(s => s.Name)
                .ToListAsync();

            viewModel.States = states.Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = s.Name
            }).ToList();

            return View(viewModel);
        }

        // POST: Edit Registration
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            EditRegistrationViewModel model)
        {
            // 1. Find existing registration and documents.
            var registration = await _context.Registrations
                .Include(r => r.Documents)
                .FirstOrDefaultAsync(r => r.Id == model.Id);

            if (registration == null)
                return NotFound();

            // 2. Validate City and State relationship.
            if (model.StateId.HasValue && model.CityId.HasValue)
            {
                bool validCity = await _context.Cities.AnyAsync(c =>
                    c.Id == model.CityId &&
                    c.StateId == model.StateId);

                if (!validCity)
                {
                    ModelState.AddModelError(
                        nameof(model.CityId),
                        "Please select a valid city for the selected state.");
                }
            }

            // 3. Reload data if validation fails.
            if (!ModelState.IsValid)
            {
                model.States = await _context.States
                    .OrderBy(s => s.Name)
                    .Select(s => new SelectListItem
                    {
                        Value = s.Id.ToString(),
                        Text = s.Name
                    })
                    .ToListAsync();

                model.ExistingDocuments = registration.Documents
                    .Select(d => new ExistingDocumentViewModel
                    {
                        Id = d.Id,
                        OriginalFileName = d.OriginalFileName,
                        FileSize = d.FileSize
                    })
                    .ToList();

                return View(model);
            }

            // 4. Identify documents selected for deletion.
            var documentsToDelete = registration.Documents
                .Where(d => model.DocumentsToDelete.Contains(d.Id))
                .ToList();

            var deletedFilePaths = new List<string>();

            var uploadFolder = Path.Combine(
                _environment.ContentRootPath,
                "UploadedDocuments");

            foreach (var document in documentsToDelete)
            {
                var safeFileName = Path.GetFileName(
                    document.StoredFileName);

                var filePath = Path.Combine(
                    uploadFolder,
                    safeFileName);

                deletedFilePaths.Add(filePath);

                // Remove document metadata from database.
                _context.RegistrationDocuments.Remove(document);
            }

            // 5. Update registration fields.
            registration.Name = model.Name;
            registration.DateOfBirth = model.DateOfBirth!.Value;
            registration.Gender = model.Gender;
            registration.Hobbies = string.Join(",", model.Hobbies);
            registration.Address = model.Address;
            registration.StateId = model.StateId!.Value;
            registration.CityId = model.CityId!.Value;
            registration.Pincode = model.Pincode;

            // 6. Save database changes.
            await _context.SaveChangesAsync();

            // 7. Delete physical files after database save succeeds.
            foreach (var filePath in deletedFilePaths)
            {
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }
            }

            TempData["SuccessMessage"] =
                "Registration updated successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}
