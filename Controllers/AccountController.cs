
using Height8.RegistrationManagement.Data;
using Height8.RegistrationManagement.Identity;
using Height8.RegistrationManagement.Models;
using Height8.RegistrationManagement.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
namespace Height8.RegistrationManagement.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        // Constructor
        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ApplicationDbContext context,
            IWebHostEnvironment environment)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
            _environment = environment;
        }

        [HttpGet]
        public async Task<IActionResult> Register()
        {
            await LoadStatesAsync();
            return View();
        }


        private async Task LoadStatesAsync()
        {
            var states = await _context.States
                .OrderBy(s => s.Name)
                .ToListAsync();

            ViewBag.States = new SelectList(states, "Id", "Name");
        }


        [HttpGet]
        public async Task<IActionResult> GetCities(int stateId)
        {
            var cities = await _context.Cities
                .Where(c => c.StateId == stateId)
                .OrderBy(c => c.Name)
                .Select(c => new
                {
                    c.Id,
                    c.Name
                })
                .ToListAsync();

            return Json(cities);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await LoadStatesAsync();
                return View(model);
            }

            // Allowed file extensions
            var allowedExtensions = new[]
            {
                ".pdf",
                ".jpg",
                ".jpeg",
                ".png"
            };

            // Maximum file size: 5 MB
            const long maxFileSize = 5 * 1024 * 1024;

            if (model.Documents == null || model.Documents.Count == 0)
            {
                ModelState.AddModelError(
                    nameof(model.Documents),
                    "Please upload at least one document.");
            }

            foreach (var file in model.Documents ?? new List<IFormFile>())
            {
                if (file.Length == 0)
                {
                    ModelState.AddModelError(
                        nameof(model.Documents),
                        "Empty files are not allowed.");

                    break;
                }

                var extension = Path.GetExtension(file.FileName)
                    .ToLowerInvariant();

                if (!allowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError(
                        nameof(model.Documents),
                        "Only PDF, JPG, JPEG and PNG files are allowed.");

                    break;
                }

                if (file.Length > maxFileSize)
                {
                    ModelState.AddModelError(
                        nameof(model.Documents),
                        "Each file must be 5 MB or smaller.");

                    break;
                }
            }

            
            if (!ModelState.IsValid)
            {
                await LoadStatesAsync();
                return View(model);
            }


            var existingUser = await _userManager.FindByNameAsync(model.Username);

            if (existingUser != null)
            {
                ModelState.AddModelError(
                    nameof(model.Username),
                    "Username is already taken.");

                await LoadStatesAsync();
                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName = model.Username
            };

            // Create Identity user
            var result = await _userManager.CreateAsync(user, model.Password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                await LoadStatesAsync();
                return View(model);
            }

            // Assign User role
            var roleResult = await _userManager.AddToRoleAsync(user, "User");

            if (!roleResult.Succeeded)
            {
                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                // Remove the created user if role assignment fails
                await _userManager.DeleteAsync(user);

                await LoadStatesAsync();
                return View(model);
            }

            var registration = new Registration
            {
                ApplicationUserId = user.Id,
                Name = model.Name,
                Gender = model.Gender,
                DateOfBirth = model.DateOfBirth!.Value,
                Address = model.Address,
                StateId = model.StateId!.Value,
                CityId = model.CityId!.Value,
                Pincode = model.Pincode,
                Hobbies = string.Join(",", model.Hobbies)
            };

            // Save registration first to generate its Id
            _context.Registrations.Add(registration);
            await _context.SaveChangesAsync();

            // Create upload folder
            var uploadFolder = Path.Combine(
                _environment.ContentRootPath,
                "UploadedDocuments");

            Directory.CreateDirectory(uploadFolder);

            // Save each uploaded document
            foreach (var file in model.Documents!)
            {
                var extension = Path.GetExtension(file.FileName);

                // Generate a unique filename
                var storedFileName = Guid.NewGuid().ToString() + extension;

                var filePath = Path.Combine(uploadFolder, storedFileName);

                // Save physical file
                using (var stream = new FileStream(filePath, FileMode.CreateNew))
                {
                    await file.CopyToAsync(stream);
                }

                // Prepare document database record
                var document = new RegistrationDocument
                {
                    OriginalFileName = Path.GetFileName(file.FileName),
                    StoredFileName = storedFileName,
                    ContentType = file.ContentType,
                    FileSize = file.Length,
                    RegistrationId = registration.Id
                };

                _context.RegistrationDocuments.Add(document);
            }

            // Save document metadata
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Registration successful. Please log in.";
            return RedirectToAction(nameof(Login));
        }

        // Login
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                model.Username,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: true);

            if (result.Succeeded)
            {
                return RedirectToAction("Index", "Registration");
            }

            ModelState.AddModelError(
                string.Empty,
                "Invalid username or password.");

            return View(model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction("Login", "Account");
        }
    }
}
