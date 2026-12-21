
using Height8.RegistrationManagement.Data;
using Height8.RegistrationManagement.Identity;
using Height8.RegistrationManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Height8.RegistrationManagement.Controllers
{
    [Authorize(Roles = "Admin,User")]
    public class RegistrationController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public RegistrationController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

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

            // Allow only supported page sizes  
            int[] allowedPageSizes = { 5, 10, 20 };

            if (!allowedPageSizes.Contains(pageSize))
            {
                pageSize = 5;
            }

            // Count total records
            var totalRecords = await query.CountAsync();

            // Calculate total number of pages
            var totalPages = (int)Math.Ceiling(
                (double)totalRecords / pageSize);

            // Validate page number
            pageNumber = Math.Max(1, pageNumber);

            if (totalPages > 0)
            {
                pageNumber = Math.Min(pageNumber, totalPages);
            }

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
    }
}
