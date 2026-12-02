namespace ScholarshipApi.Controllers;

/// <summary>Administrator dashboard: listings, applications and available slots at a glance.</summary>
[Route("api/admin/dashboard"), Authorize(Roles = AppRoles.Admin)]
public class AdminDashboardController : ApiControllerBase
{
    private readonly IApplicationService _applications;
    private readonly IScholarshipService _scholarships;

    public AdminDashboardController(IApplicationService applications, IScholarshipService scholarships)
    { _applications = applications; _scholarships = scholarships; }

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var scholarships = (await _scholarships.GetAllAsync()).Select(s => s.ToDto()).ToList();
        var byStatus = await _applications.CountByStatusAsync();

        return Ok(new DashboardDto(
            TotalScholarships: scholarships.Count,
            ActiveScholarships: scholarships.Count(s => s.IsActive),
            OpenScholarships: scholarships.Count(s => s.IsOpen),
            TotalApplications: byStatus.Values.Sum(),
            TotalAvailableSlots: scholarships.Where(s => s.IsActive).Sum(s => s.AvailableSlots),
            ApplicationsByStatus: byStatus,
            Scholarships: scholarships));
    }
}
