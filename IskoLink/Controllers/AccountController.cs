
using IskoLink.Data;
using IskoLink.Models;
using IskoLink.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoLink.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ApplicationDbContext _context;

        public AccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ApplicationDbContext context)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.IsAdmin())
                return RedirectToAction("Index", "Admin");

            if (Url.IsLocalUrl(returnUrl) && returnUrl!.StartsWith("/Student/", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("Login", "Student", new { returnUrl });

            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Email) ||
                string.IsNullOrWhiteSpace(model.Password))
            {
                ModelState.AddModelError(string.Empty, "Email and password are required.");
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email.Trim());

            if (user == null || !await _userManager.IsAdminAsync(user))
            {
                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                user,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: true);

            if (result.Succeeded)
            {
                return RedirectToAction("Index", "Admin");
            }

            ModelState.AddModelError(string.Empty, "Invalid login attempt.");
            return View(model);
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult RegisterAdmin()
        {
            if (!User.IsAdmin() && !HttpContext.CanRegisterLocalAdmin()) return Forbid();
            return View(new AdminRegistrationViewModel());
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterAdmin(AdminRegistrationViewModel model, [FromServices] IConfiguration configuration)
        {
            if (!User.IsAdmin() && !HttpContext.CanRegisterLocalAdmin()) return Forbid();
            var key = configuration["Admin:SetupKey"];
            if (string.IsNullOrWhiteSpace(key))
                ModelState.AddModelError(nameof(model.SetupKey), "Ask the site owner to configure the admin setup key.");
            else if (!string.IsNullOrWhiteSpace(model.SetupKey) &&
                !System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
                    System.Text.Encoding.UTF8.GetBytes(model.SetupKey),
                    System.Text.Encoding.UTF8.GetBytes(key)))
                ModelState.AddModelError(nameof(model.SetupKey), "The admin setup key is incorrect.");

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (!await _roleManager.RoleExistsAsync(Roles.Admin))
            {
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "The Admin role is not configured in the database.");
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            if (await AdminNames.TakenAsync(_context, model.FirstName, model.LastName))
            {
                ModelState.AddModelError(string.Empty, AdminNames.Duplicate);
                return View(model);
            }

            var email = model.Email.Trim();

            var admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = AdminNames.Clean(model.FirstName),
                LastName = AdminNames.Clean(model.LastName)
            };

            var createResult = await _userManager.CreateAsync(
                admin,
                model.Password);

            if (!createResult.Succeeded)
            {
                await transaction.RollbackAsync();
                AddIdentityErrors(createResult);
                return View(model);
            }

            var roleResult = await _userManager.AddToRoleAsync(
                admin,
                Roles.Admin);

            if (!roleResult.Succeeded)
            {
                await transaction.RollbackAsync();
                AddIdentityErrors(roleResult);
                return View(model);
            }

            await transaction.CommitAsync();

            if (!User.IsAdmin())
            {
                TempData["AdminRegistrationSuccess"] = "Admin account created. Sign in with your new email and password.";
                return RedirectToAction(nameof(Login));
            }
            TempData["Success"] = "Admin account created.";
            return RedirectToAction("Workspace", "Admin", new { section = "Settings" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return Redirect("/");
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        private void AddIdentityErrors(IdentityResult result)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
        }
    }
}
