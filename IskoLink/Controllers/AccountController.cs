
using IskoLink.Data;
using IskoLink.Models;
using IskoLink.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace IskoLink.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;

        public AccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ApplicationDbContext context,
            IConfiguration configuration)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
            _configuration = configuration;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToLocal(returnUrl);
            }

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

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                user,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: false);

            if (result.Succeeded)
            {
                if (await _userManager.IsInRoleAsync(user, Roles.Admin))
                {
                    return RedirectToAction("Index", "Admin");
                }

                return RedirectToLocal(model.ReturnUrl);
            }

            ModelState.AddModelError(string.Empty, "Invalid login attempt.");
            return View(model);
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult RegisterAdmin()
        {
            if (string.IsNullOrWhiteSpace(GetAdminRegistrationKey()))
            {
                return StatusCode(
                    StatusCodes.Status503ServiceUnavailable,
                    "Admin registration is not configured. Configure Admin:SetupKey using a secret provider.");
            }

            return View(new AdminRegistrationViewModel());
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterAdmin(AdminRegistrationViewModel model)
        {
            var configuredKey = GetAdminRegistrationKey();

            if (string.IsNullOrWhiteSpace(configuredKey))
            {
                return StatusCode(
                    StatusCodes.Status503ServiceUnavailable,
                    "Admin registration is not configured. Configure Admin:SetupKey using a secret provider.");
            }

            var submittedKeyBytes = Encoding.UTF8.GetBytes(
                model.RegistrationKey ?? string.Empty);

            var configuredKeyBytes = Encoding.UTF8.GetBytes(configuredKey);

            if (submittedKeyBytes.Length != configuredKeyBytes.Length ||
                !CryptographicOperations.FixedTimeEquals(
                    submittedKeyBytes,
                    configuredKeyBytes))
            {
                ModelState.AddModelError(
                    nameof(model.RegistrationKey),
                    "The admin registration key is invalid.");
            }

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

            var email = model.Email.Trim();

            var admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = "Admin",
                LastName = "User"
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

            TempData["AdminRegistrationSuccess"] =
                "Admin account created. You can now sign in.";

            return RedirectToAction(nameof(Login));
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

        private string? GetAdminRegistrationKey()
        {
            var registrationKey = _configuration["Admin:RegistrationKey"];

            return string.IsNullOrWhiteSpace(registrationKey)
                ? _configuration["Admin:SetupKey"]
                : registrationKey;
        }

        private void AddIdentityErrors(IdentityResult result)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
        }

        private IActionResult RedirectToLocal(string? returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) &&
                Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }
    }
}
