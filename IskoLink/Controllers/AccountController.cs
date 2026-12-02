using System.Text;
using IskoLink.Models;
using IskoLink.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace IskoLink.Controllers;

/// <summary>Register, login, logout, and access-denied actions for students and administrators.</summary>
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IEmailSender _emailSender;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IEmailSender emailSender,
        IWebHostEnvironment env,
        ILogger<AccountController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _emailSender = emailSender;
        _env = env;
        _logger = logger;
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Register() =>
        User.Identity?.IsAuthenticated == true ? RedirectToAction("Index", "Home") : View(new RegisterViewModel());

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var email = model.Email.Trim();
        var studentNumber = model.StudentNumber.Trim();

        if (await _userManager.FindByEmailAsync(email) is not null)
            ModelState.AddModelError(nameof(model.Email), "This email is already registered.");
        if (await _userManager.Users.AnyAsync(u => u.StudentNumber == studentNumber))
            ModelState.AddModelError(nameof(model.StudentNumber), "This student number is already registered.");
        if (!ModelState.IsValid) return View(model);

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            StudentNumber = studentNumber
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, AppRoles.Applicant);
        _logger.LogInformation("New applicant registered: {Email}", email);

        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var link = Url.Page("/Account/ConfirmEmail", pageHandler: null,
            values: new { area = "Identity", userId = user.Id, code }, protocol: Request.Scheme)!;

        await _emailSender.SendEmailAsync(email, "Confirm your IskoLink account",
            $"Hello {model.FirstName.Trim()}, please confirm your account by <a href='{System.Text.Encodings.Web.HtmlEncoder.Default.Encode(link)}'>clicking here</a>.");

        TempData["Success"] = _env.IsDevelopment()
            ? $"Account created. Dev only - verify your email here: {link}"
            : "Account created. Please check your email to verify your account.";

        return RedirectToAction(nameof(Login));
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            user, model.Password, model.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            if (Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);

            return await _userManager.IsInRoleAsync(user, AppRoles.Admin)
                ? RedirectToAction("Index", "Dashboard")
                : RedirectToAction("Index", "Applications");
        }

        ModelState.AddModelError(string.Empty,
            result.IsLockedOut ? "Account locked after too many attempts. Try again in a few minutes."
            : result.IsNotAllowed ? "Please verify your email first, or your account is deactivated."
            : "Invalid email or password.");
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet, AllowAnonymous]
    public IActionResult AccessDenied(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }
}
