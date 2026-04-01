using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly EliteLeadsDbContext _db;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<ApplicationRole> roleManager,
            EliteLeadsDbContext db)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _db = db;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string Email, string Password, bool remember = false)
        {
            if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
            {
                ModelState.AddModelError(string.Empty, "Email and password are required.");
                return View();
            }

            var user = await _userManager.FindByEmailAsync(Email);

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                return View();
            }

            // First, try normal password sign-in (handles hashed passwords)
            var signInResult = await _signInManager.CheckPasswordSignInAsync(user, Password, lockoutOnFailure: false);
            if (signInResult.Succeeded)
            {
                await _signInManager.SignInAsync(user, isPersistent: remember);
                return RedirectToAction("Dashboard", "Home");
            }

            // Fallback: support legacy plain-text passwords stored in PasswordHash field
            if (!string.IsNullOrEmpty(user.PasswordHash) && user.PasswordHash == Password)
            {
                // Re-hash the legacy plain password and update the user record so future logins use hashed password
                var newHash = _userManager.PasswordHasher.HashPassword(user, Password);
                user.PasswordHash = newHash;
                var updateResult = await _userManager.UpdateAsync(user);
                if (!updateResult.Succeeded)
                {
                    foreach (var err in updateResult.Errors)
                        ModelState.AddModelError(string.Empty, err.Description);

                    ModelState.AddModelError(string.Empty, "Unable to upgrade legacy password.");
                    return View();
                }

                // Sign in the user now that password has been migrated
                await _signInManager.SignInAsync(user, isPersistent: remember);
                return RedirectToAction("Dashboard", "Home");
            }

            ModelState.AddModelError(string.Empty, "Invalid login attempt.");
            return View();
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(string FullName, string Email, string Password, string ConfirmPassword)
        {
            if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password) || string.IsNullOrWhiteSpace(ConfirmPassword))
            {
                ModelState.AddModelError(string.Empty, "All fields are required.");
                return View();
            }

            if (Password != ConfirmPassword)
            {
                ModelState.AddModelError(string.Empty, "Passwords do not match.");
                return View();
            }

            var existing = await _userManager.FindByEmailAsync(Email);
            if (existing != null)
            {
                ModelState.AddModelError(string.Empty, "A user with this email already exists.");
                return View();
            }

            var user = new ApplicationUser
            {
                UserName = Email,
                Email = Email,
                FullName = FullName,
                IsActive = true,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(user, Password);
            if (!result.Succeeded)
            {
                foreach (var err in result.Errors)
                    ModelState.AddModelError(string.Empty, err.Description);

                return View();
            }

            // Assign Viewer role if exists in DB
            var viewerRole = await _roleManager.FindByNameAsync("Viewer");
            if (viewerRole != null)
            {
                await _userManager.AddToRoleAsync(user, viewerRole.Name);
            }

            await _signInManager.SignInAsync(user, isPersistent: false);
            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }
    }
}
