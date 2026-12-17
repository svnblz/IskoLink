using IskoLink.Data;
using IskoLink.Models;
using IskoLink.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace IskoLink.Controllers;

[Authorize(Roles = Roles.Applicant), AutoValidateAntiforgeryToken]
public class StudentController(ApplicationDbContext db, UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn) : Controller
{
    private string StudentId => users.GetUserId(User)!;
    private IQueryable<Application> Mine => db.Applications.Where(a => a.ApplicantId == StudentId)
        .Include(a => a.Documents).Include(a => a.Scholarship).ThenInclude(s => s.Requirements).AsSplitQuery();
    private IQueryable<Scholarship> Open => db.Scholarships.Where(s => s.IsActive &&
        (s.Deadline == null || s.Deadline >= DateTime.UtcNow));

    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> Scholarships() =>
        View(await Open.Include(s => s.Requirements).OrderBy(s => s.Deadline).ToListAsync());

    [AllowAnonymous, HttpGet]
    public IActionResult Recover() => View();

    [AllowAnonymous, HttpPost]
    public async Task<IActionResult> Recover(string email, [FromServices] IConfiguration config,
        [FromServices] ILogger<StudentController> logger)
    {
        var mail = config.GetSection("Recovery");
        if (string.IsNullOrWhiteSpace(mail["Host"]) || string.IsNullOrWhiteSpace(mail["From"]) ||
            !Uri.TryCreate(mail["PublicUrl"], UriKind.Absolute, out var origin) || origin.Scheme != Uri.UriSchemeHttps)
        {
            ModelState.AddModelError("", "Email recovery is unavailable. Contact the scholarship office for help.");
            return View();
        }
        if (!ModelState.IsValid) return View();
        var user = await users.FindByEmailAsync(email.Trim());
        if (user?.Email != null && await users.IsInRoleAsync(user, Roles.Applicant) && !await users.IsInRoleAsync(user, Roles.Admin))
        {
            var code = await users.GeneratePasswordResetTokenAsync(user);
            var path = Url.Action(nameof(Reset), "Student", new { id = user.Id, code });
            var link = new Uri(origin, path);
            try
            {
                using var smtp = new System.Net.Mail.SmtpClient(mail["Host"], mail.GetValue("Port",587))
                {
                    EnableSsl = true,
                    Credentials = new System.Net.NetworkCredential(mail["User"], mail["Password"])
                };
                using var message = new System.Net.Mail.MailMessage(mail["From"]!, user.Email,
                    "Reset your IskoLink password", $"Open this link to reset your password: {link.AbsoluteUri}");
                await smtp.SendMailAsync(message);
            }
            catch (Exception ex) when (ex is System.Net.Mail.SmtpException or InvalidOperationException or FormatException)
            {
                logger.LogError("Student recovery email could not be sent.");
            }
        }
        ViewData["Sent"] = true;
        return View();
    }

    [AllowAnonymous, HttpGet, ResponseCache(NoStore = true)]
    public IActionResult Reset(string id, string code)
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        return View("Recover", new PasswordReset { Id = id, Code = code });
    }

    [AllowAnonymous, HttpPost, ResponseCache(NoStore = true)]
    public async Task<IActionResult> Reset(PasswordReset model)
    {
        if (!ModelState.IsValid) return View("Recover", model);
        var user = await users.FindByIdAsync(model.Id);
        if (user == null || !await users.IsInRoleAsync(user, Roles.Applicant) || await users.IsInRoleAsync(user, Roles.Admin))
            return BadRequest();
        var result = await users.ResetPasswordAsync(user, model.Code, model.Password);
        if (result.Succeeded)
        {
            TempData["Notice"] = "Password updated. Sign in with your new password.";
            return RedirectToAction(nameof(Login));
        }
        foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
        return View("Recover", model);
    }

    [AllowAnonymous, HttpGet]
    public IActionResult Login(string? returnUrl) => View("Access", new StudentCredentials { ReturnUrl = returnUrl });

    [AllowAnonymous, HttpPost]
    public async Task<IActionResult> Login(StudentCredentials model)
    {
        ModelState.Remove(nameof(model.ConfirmPassword));
        if (!ModelState.IsValid) return View("Access", model);
        var user = await users.FindByEmailAsync(model.Email);
        if (user == null || !(await signIn.PasswordSignInAsync(user, model.Password, model.RememberMe, true)).Succeeded)
        {
            ModelState.AddModelError("", "Check your email and password and try again.");
            return View("Access", model);
        }
        if (await users.IsInRoleAsync(user, Roles.Admin)) return RedirectToAction("Index", "Admin");
        return Url.IsLocalUrl(model.ReturnUrl) ? LocalRedirect(model.ReturnUrl!) : RedirectToAction(nameof(Home));
    }

    [AllowAnonymous, HttpGet]
    public IActionResult Register() => View("Access", new StudentCredentials());

    [AllowAnonymous, HttpPost]
    public async Task<IActionResult> Register(StudentCredentials model)
    {
        if (!ModelState.IsValid) return View("Access", model);
        var user = new ApplicationUser { Email = model.Email, UserName = model.Email,
            FirstName = "New", LastName = "Student" };
        await using var transaction = await db.Database.BeginTransactionAsync();
        var result = await users.CreateAsync(user, model.Password);
        if (result.Succeeded) result = await users.AddToRoleAsync(user, Roles.Applicant);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
            return View("Access", model);
        }
        await transaction.CommitAsync();
        await signIn.SignInAsync(user, false);
        return RedirectToAction(nameof(Profile));
    }

    public async Task<IActionResult> Home()
    {
        ViewData["FirstName"] = (await users.GetUserAsync(User))?.FirstName;
        return View(await Mine.OrderByDescending(a => a.DateSubmitted).ToListAsync());
    }

    public async Task<IActionResult> History() =>
        View(await Mine.Where(a => a.Status != ApplicationStatus.Draft)
            .OrderByDescending(a => a.DateSubmitted).ToListAsync());

    public async Task<IActionResult> Timeline(int id)
    {
        var app = await Mine.FirstOrDefaultAsync(a => a.ApplicationId == id);
        return app == null ? NotFound() : View(app);
    }

    [HttpPost]
    public async Task<IActionResult> Withdraw(int id)
    {
        var updated = await db.Applications.Where(a => a.ApplicantId == StudentId &&
            a.ApplicationId == id && a.Status == ApplicationStatus.Pending)
            .ExecuteUpdateAsync(q => q.SetProperty(a => a.Status, ApplicationStatus.Cancelled));
        TempData["Notice"] = updated == 1 ? "Your application has been withdrawn." :
            "Only pending applications can be withdrawn.";
        return RedirectToAction(nameof(Timeline), new { id });
    }

    public async Task<IActionResult> Explore(string mode = "calendar", int? id = null)
    {
        if (mode is not ("calendar" or "recommended" or "eligibility" or "details" or "saved"))
            return NotFound();
        var user = (await users.GetUserAsync(User))!;
        var profile = JsonSerializer.Deserialize<Dictionary<string,string?>>(user.StudentProfile ?? "{}")!;
        ViewBag.Course = profile.GetValueOrDefault("Course or program");
        ViewBag.Gwa = profile.GetValueOrDefault("General weighted average");
        ViewBag.Mode = mode;
        ViewBag.Apps = await Mine.ToListAsync();
        var listings = await Open.Include(s => s.Requirements)
            .OrderBy(s => s.Deadline == null).ThenBy(s => s.Deadline).ToListAsync();
        if (mode is "details" or "eligibility")
        {
            listings = listings.Where(s => s.ScholarshipId == id).ToList();
            if (listings.Count == 0) return NotFound();
        }
        return View(listings);
    }

    public async Task<IActionResult> Applications() =>
        View(await Mine.OrderByDescending(a => a.DateSubmitted).ToListAsync());

    [HttpPost]
    public async Task<IActionResult> Start(int id)
    {
        var previous = await Mine.FirstOrDefaultAsync(a => a.ScholarshipId == id);
        if (previous != null) return RedirectToAction(nameof(Upload), new { id = previous.ApplicationId });
        if (!await Open.AnyAsync(s => s.ScholarshipId == id)) return NotFound();
        var draft = new Application { ApplicantId = StudentId, ScholarshipId = id, Status = ApplicationStatus.Draft };
        db.Applications.Add(draft);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Upload), new { id = draft.ApplicationId });
    }

    [HttpGet]
    public async Task<IActionResult> Upload(int id)
    {
        var app = await Mine.FirstOrDefaultAsync(a => a.ApplicationId == id);
        return app == null ? NotFound() : View(app);
    }

    [HttpPost]
    public async Task<IActionResult> Submit(int id)
    {
        var app = await Mine.Include(a => a.Applicant).FirstOrDefaultAsync(a => a.ApplicationId == id);
        if (app == null || app.Status != ApplicationStatus.Draft) return NotFound();
        if (app.Applicant.StudentProfile == null)
        {
            TempData["Notice"] = "Save your name in your profile, then return to My applications to submit.";
            return RedirectToAction(nameof(Profile));
        }
        if (!app.Scholarship.IsActive || app.Scholarship.Deadline < DateTime.UtcNow ||
            app.Scholarship.Requirements.Any(r => !app.Documents.Any(d => d.RequirementId == r.RequirementId)))
        {
            TempData["Notice"] = "Check the deadline and upload every required document before submitting.";
            return RedirectToAction(nameof(Upload), new { id });
        }
        app.Status = ApplicationStatus.Pending;
        app.DateSubmitted = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["Submitted"] = app.ApplicationId;
        return RedirectToAction(nameof(Applications));
    }

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = (await users.GetUserAsync(User))!;
        return await ProfileView(user, new ProfileFields {
            FirstName = user.StudentProfile == null && user.FirstName == "New" ? "" : user.FirstName,
            LastName = user.StudentProfile == null && user.LastName == "Student" ? "" : user.LastName,
            StudentNumber = user.StudentNumber,
            Details = JsonSerializer.Deserialize<Dictionary<string,string?>>(user.StudentProfile ?? "{}")!
        });
    }

    private async Task<IActionResult> ProfileView(ApplicationUser user, ProfileFields model)
    {
        ViewBag.Photo = user.Portrait != null;
        ViewBag.Apps = await Mine.ToListAsync();
        return View("Profile", model);
    }

    [HttpPost, RequestSizeLimit(2500000)]
    public async Task<IActionResult> Profile(ProfileFields model, IFormFile? photo)
    {
        var user = (await users.GetUserAsync(User))!;
        if (model.StudentNumber != null && await db.Users.AnyAsync(u => u.Id != user.Id && u.StudentNumber == model.StudentNumber))
            ModelState.AddModelError("", "That student number is already registered.");
        if (model.Details.Any(p => !ProfileFields.Sections.SelectMany(s => s).Contains(p.Key) || p.Value?.Length > 200))
            ModelState.AddModelError("", "Use up to 200 characters per field.");
        if (photo != null)
        {
            using var stream = new MemoryStream();
            await photo.CopyToAsync(stream);
            var bytes = stream.ToArray();
            if (bytes.Length > 2097152 || !(bytes.AsSpan().StartsWith(new byte[] {255,216,255}) ||
                bytes.AsSpan().StartsWith(new byte[] {137,80,78,71,13,10,26,10})))
                ModelState.AddModelError("", "Choose a PNG or JPEG photo up to 2 MB.");
            else user.Portrait = bytes;
        }
        if (!ModelState.IsValid) return await ProfileView(user, model);
        user.FirstName = model.FirstName.Trim();
        user.LastName = model.LastName.Trim();
        user.StudentNumber = model.StudentNumber?.Trim();
        user.StudentProfile = JsonSerializer.Serialize(model.Details);
        await db.SaveChangesAsync();
        TempData["Notice"] = "Profile saved.";
        return RedirectToAction(nameof(Profile));
    }

    [ResponseCache(NoStore = true)]
    public async Task<IActionResult> Photo()
    {
        var bytes = (await users.GetUserAsync(User))?.Portrait;
        return bytes == null ? NotFound() : File(bytes, bytes[0] == 255 ? "image/jpeg" : "image/png");
    }

    [HttpPost]
    public async Task<IActionResult> Password(string currentPassword, string newPassword)
    {
        var user = (await users.GetUserAsync(User))!;
        if (!ModelState.IsValid) return BadRequest();
        var result = await users.ChangePasswordAsync(user, currentPassword, newPassword);
        if (result.Succeeded) await signIn.RefreshSignInAsync(user);
        TempData["Notice"] = result.Succeeded ? "Password updated." : string.Join(" ", result.Errors.Select(e => e.Description));
        return RedirectToAction(nameof(Profile));
    }

    public async Task<IActionResult> Notifications()
    {
        var user = (await users.GetUserAsync(User))!;
        var items = new List<Notice>();
        foreach (var a in await Mine.ToListAsync())
        {
            items.Add(new(a.ReviewedAt ?? a.DateSubmitted, a.Scholarship.Name, (a.Status == ApplicationStatus.Cancelled ? "Withdrawn" : a.Status) + " " + a.AdminRemarks,
                "Status updates", a.ApplicationId));
            if (a.Status == ApplicationStatus.Pending && a.ReviewedAt != null &&
                !string.IsNullOrWhiteSpace(a.AdminRemarks) && !a.Documents.Any(d => d.UploadedAt > a.ReviewedAt))
                items.Add(new(a.ReviewedAt.Value, a.Scholarship.Name, a.AdminRemarks, "Action needed", a.ApplicationId));
            if (a.Status == ApplicationStatus.Draft)
                items.Add(new(a.DateSubmitted, a.Scholarship.Name, $"Finish requirements. Deadline {a.Scholarship.Deadline?.ToString("d MMM yyyy") ?? "not set"}.",
                    "Action needed", a.ApplicationId));
        }
        foreach (var s in await Open.OrderByDescending(s => s.DateCreated).Take(10).ToListAsync())
            items.Add(new(s.DateCreated, s.Name, "Open for applications", "Scholarships", null));
        return View(new Inbox(items.OrderByDescending(n => n.Date).ToList(), user.NotificationsReadAt));
    }

    [HttpPost]
    public async Task<IActionResult> Read()
    {
        var user = (await users.GetUserAsync(User))!;
        user.NotificationsReadAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Notifications));
    }

    [AllowAnonymous, HttpGet]
    public IActionResult Help() => View();

    [HttpPost]
    public async Task<IActionResult> Contact(string topic, string message)
    {
        if (!ModelState.IsValid || topic.Length > 100 || message.Length > 2000) return BadRequest();
        db.SupportMessages.Add(new SupportMessage { Email = User.Identity!.Name!, Topic = topic, Message = message });
        await db.SaveChangesAsync();
        TempData["Sent"] = true;
        return RedirectToAction(nameof(Help));
    }
}
