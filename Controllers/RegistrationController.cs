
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
            int pageSize = 5,
            string? searchTerm = null,
            string? gender = null,
            string sortBy = "id",
            string sortOrder = "asc")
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

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim();
                query = query.Where(r =>
                    r.Name.Contains(term) ||
                    r.Pincode.Contains(term) ||
                    r.State.Name.Contains(term) ||
                    r.City.Name.Contains(term));
            }

            if (!string.IsNullOrWhiteSpace(gender))
            {
                query = query.Where(r => r.Gender == gender);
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

            var normalizedSortBy = sortBy?.ToLowerInvariant() ?? "id";
            var normalizedSortOrder = sortOrder?.ToLowerInvariant() == "desc" ? "desc" : "asc";

            query = (normalizedSortBy, normalizedSortOrder) switch
            {
                ("name", "desc") => query.OrderByDescending(r => r.Name),
                ("name", _) => query.OrderBy(r => r.Name),
                ("dob", "desc") => query.OrderByDescending(r => r.DateOfBirth),
                ("dob", _) => query.OrderBy(r => r.DateOfBirth),
                ("state", "desc") => query.OrderByDescending(r => r.State.Name),
                ("state", _) => query.OrderBy(r => r.State.Name),
                ("city", "desc") => query.OrderByDescending(r => r.City.Name),
                ("city", _) => query.OrderBy(r => r.City.Name),
                (_, "desc") => query.OrderByDescending(r => r.Id),
                _ => query.OrderBy(r => r.Id)
            };

            // Fetch records for the requested page
            var registrations = await query
                .Include(r => r.State)
                .Include(r => r.City)
                .Include(r => r.Documents)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.CurrentPage = pageNumber;
            ViewBag.TotalPages = totalPages;
            ViewBag.PageSize = pageSize;
            ViewBag.AllowedPageSizes = allowedPageSizes;
            ViewBag.SearchTerm = searchTerm;
            ViewBag.Gender = gender;
            ViewBag.SortBy = normalizedSortBy;
            ViewBag.SortOrder = normalizedSortOrder;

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

            // 2b. Validate newly uploaded documents (optional during edit).
            var allowedExtensions = new[] { ".pdf", ".jpg", ".jpeg", ".png" };
            const long maxFileSize = 5 * 1024 * 1024;

            foreach (var file in model.NewDocuments ?? new List<IFormFile>())
            {
                if (file.Length == 0)
                {
                    ModelState.AddModelError(
                        nameof(model.NewDocuments),
                        "Empty files are not allowed.");
                    break;
                }

                var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError(
                        nameof(model.NewDocuments),
                        "Only PDF, JPG, JPEG and PNG files are allowed.");
                    break;
                }

                if (file.Length > maxFileSize)
                {
                    ModelState.AddModelError(
                        nameof(model.NewDocuments),
                        "Each file must be 5 MB or smaller.");
                    break;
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

            // 5. Save newly uploaded documents.
            if (model.NewDocuments != null && model.NewDocuments.Count > 0)
            {
                Directory.CreateDirectory(uploadFolder);

                foreach (var file in model.NewDocuments)
                {
                    var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                    var storedFileName = Guid.NewGuid().ToString() + extension;
                    var filePath = Path.Combine(uploadFolder, storedFileName);

                    using (var stream = new FileStream(filePath, FileMode.CreateNew))
                    {
                        await file.CopyToAsync(stream);
                    }

                    var newDocument = new RegistrationDocument
                    {
                        OriginalFileName = Path.GetFileName(file.FileName),
                        StoredFileName = storedFileName,
                        ContentType = string.IsNullOrWhiteSpace(file.ContentType)
                            ? "application/octet-stream"
                            : file.ContentType,
                        FileSize = file.Length,
                        RegistrationId = registration.Id
                    };

                    _context.RegistrationDocuments.Add(newDocument);
                }
            }

            // 6. Update registration fields.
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

        // GET: Delete Registration
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var registration = await _context.Registrations
                .Include(r => r.State)
                .Include(r => r.City)
                .Include(r => r.Documents)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (registration == null)
                return NotFound();

            return View(registration);
        }

        // POST: Delete Registration
        [Authorize(Roles = "Admin")]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var registration = await _context.Registrations
                .Include(r => r.Documents)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (registration == null)
                return NotFound();

            var uploadFolder = Path.Combine(
                _environment.ContentRootPath,
                "UploadedDocuments");

            var filePaths = registration.Documents
                .Select(d => Path.Combine(uploadFolder, Path.GetFileName(d.StoredFileName)))
                .ToList();

            _context.RegistrationDocuments.RemoveRange(registration.Documents);
            _context.Registrations.Remove(registration);

            await _context.SaveChangesAsync();

            foreach (var filePath in filePaths)
            {
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }
            }

            TempData["SuccessMessage"] = "Registration deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Download Document
        [HttpGet]
        public async Task<IActionResult> DownloadDocument(int id)
        {
            var document = await _context.RegistrationDocuments
                .Include(d => d.Registration)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (document == null)
                return NotFound();

            if (!User.IsInRole("Admin"))
            {
                var userId = _userManager.GetUserId(User);
                if (document.Registration.ApplicationUserId != userId)
                    return Forbid();
            }

            var uploadFolder = Path.Combine(
                _environment.ContentRootPath,
                "UploadedDocuments");

            var safeFileName = Path.GetFileName(document.StoredFileName);
            var filePath = Path.Combine(uploadFolder, safeFileName);

            if (!System.IO.File.Exists(filePath))
                return NotFound("The requested document could not be found.");

            var contentType = string.IsNullOrWhiteSpace(document.ContentType)
                ? "application/octet-stream"
                : document.ContentType;

            return PhysicalFile(filePath, contentType, document.OriginalFileName);
        }
    }
}
