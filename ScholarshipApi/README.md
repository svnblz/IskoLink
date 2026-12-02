# Scholarship API - backend only (ASP.NET Core Web API, C#)

No views, no Razor pages: every endpoint returns JSON, so any frontend (React, Angular, mobile, or the IskoLink MVC site calling it with HttpClient) can use it.
Stack: .NET 10, EF Core + SQL Server (LocalDB), ASP.NET Core Identity (no UI), JWT bearer tokens.

## Run
```
dotnet ef migrations add InitialCreate      # Package Manager Console: Add-Migration InitialCreate
dotnet run                                   # creates the DB, roles, admin and 3 sample scholarships
```
Admin (dev only): `admin@scholarship.local` / `ChangeMe!12345` (appsettings.Development.json - move to user-secrets).
Test with `ScholarshipApi.http` (Visual Studio) or Postman. Send `Authorization: Bearer <token>` after `POST /api/account/login`.
Verification emails are logged to the console; in Development the register response also returns `verificationUrl`.

## Task coverage
| Task | Endpoints / classes |
|---|---|
| Authentication + accounts | `AccountController` (`/api/account`): `POST register` (firstName, lastName, studentNumber, email, password, confirmPassword; unique email + student number, hashed password, Applicant role, verification email), `GET confirm-email`, `POST resend-confirmation`, `POST login` (JWT, lockout after 5 failures), `POST logout` (invalidates the token), `GET/POST access-denied` (403 JSON), `GET me`, `POST /api/admin/accounts/staff` (Administrator role) - `AuthService`, `JwtTokenService` |
| Scholarship management | `GET/POST /api/admin/scholarships`, `PUT /api/admin/scholarships/{id}` (requirements, dates, slots), `PATCH /api/admin/scholarships/{id}/active` (IsActive=false, records kept); public `GET /api/scholarships` - `ScholarshipService` |
| Application management | applicant `POST /api/applications`; admin `GET /api/admin/applications?status=&scholarshipId=&search=`, `GET .../{id}`, `PUT .../{id}/status` - `ApplicationService` |
| Document management | upload with the application (multipart, PDF/JPG/PNG, 5 MB); `GET /api/documents/{id}` owner or admin only; files stored in `App_Data/uploads/{userId}` (not web-reachable) - `LocalFileStorageService` |
| Application tracking | `GET /api/applications` (history + status), `GET /api/applications/{id}`; statuses Pending, UnderReview, Approved, Rejected (final states cannot change) |
| Slot control | `ScholarshipService.TryReserveSlotAsync`: one atomic `UPDATE ... WHERE AvailableSlots > 0`; SQL CHECK constraint; `RowVersion` tokens; rejecting returns the slot |
| Admin dashboard | `GET /api/admin/dashboard` (counts by status, open/active listings, total available slots, all listings) |
| Account maintenance | `GET /api/admin/accounts/duplicates`, `DELETE /api/admin/accounts/{id}` (removes applications + files), `POST /api/admin/accounts/purge-stagnant`, plus `StagnantAccountCleanupWorker` running daily (90 days, `Cleanup:StagnantDays`) - `AccountCleanupService` |

## MVC breakdown (feature: Submit an application)
- **Model:** `Models/ScholarshipApplication.cs`, `ApplicationDocument.cs`, `Scholarship.cs` (data shape + `[Required]`, `[StringLength]`, `[Range]`).
- **View:** in an API the view is the JSON representation: `Dtos/Responses.cs` (`ApplicationDto`) built by `Dtos/Mapping.cs`, so entities never leave the API.
- **Controller:** `ApplicationsController` receives `POST /api/applications`, calls `IApplicationService.SubmitAsync`, returns `201 Created` or an error.
- Separation of concerns: rules (slots, duplicates, status transitions, file checks) live in `Services/`; mapping and validation shapes live in `Dtos/`; persistence in `Data/`.

## OOP pillars
- **Encapsulation:** `Scholarship.TotalSlots/AvailableSlots` have `private set`, changed only by `SetTotalSlots()` or the atomic SQL.
- **Inheritance:** `Scholarship : BaseEntity`; `ApplicationUser : IdentityUser`; every controller `: ApiControllerBase`; `StagnantAccountCleanupWorker : BackgroundService`.
- **Polymorphism:** `IEmailService` (`ConsoleEmailService` now, SMTP later), `IFileStorageService` (local disk now, cloud later).
- **Abstraction:** controllers depend on `IAuthService`, `IScholarshipService`, `IApplicationService`, `IAccountCleanupService`, not on their implementations.

## SOLID snippet (Dependency Inversion)
```csharp
public class ApplicationsController : ApiControllerBase
{
    private readonly IApplicationService _applications;
    public ApplicationsController(IApplicationService applications) => _applications = applications;
}
// Program.cs
builder.Services.AddScoped<IApplicationService, ApplicationService>();
builder.Services.AddSingleton<IEmailService, ConsoleEmailService>();
```
SRP: one service per concern. OCP: replace storage or email by adding a class and changing one DI line. ISP: small interfaces. LSP: any `IEmailService` can replace another.

## Before deploying
Set `Jwt:Key` through user-secrets or environment variables (32+ chars), set `Cors:AllowedOrigins`, change the seeded admin password, and implement a real `IEmailService`.
