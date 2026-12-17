namespace IskoLink.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalScholarships { get; set; }
        public int ActiveScholarships { get; set; }
        public int PendingApplications { get; set; }
        public int ApprovedApplications { get; set; }
        public Dictionary<string, int> StatusCounts { get; set; } = new();
        public long OpenSlots { get; set; }
        public int ReturnedDocuments { get; set; }
        public DateTime? OldestPending { get; set; }
        public DashboardProgram? NextDeadline { get; set; }
        public List<DashboardProgram> Programs { get; set; } = new();
        public int TotalApplications { get; set; }
        public List<RecentApplicationItem> RecentApplications { get; set; } = new();
    }

    public record DashboardProgram(int Id, string Name, DateTime? Deadline, bool IsActive,
        int? Slots, int Approved, int Submissions);

    public class RecentApplicationItem
    {
        public int ApplicationId { get; set; }
        public string ApplicantName { get; set; } = "";
        public string ScholarshipName { get; set; } = "";
        public string Status { get; set; } = "";
        public DateTime DateSubmitted { get; set; }
    }
}
