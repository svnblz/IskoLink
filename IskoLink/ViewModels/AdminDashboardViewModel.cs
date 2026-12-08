namespace IskoLink.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalScholarships { get; set; }
        public int ActiveScholarships { get; set; }
        public int PendingApplications { get; set; }
        public int ApprovedApplications { get; set; }
        public int RejectedApplications { get; set; }
        public int TotalSlots { get; set; }
        public int TotalApplications { get; set; }
        public List<RecentApplicationItem> RecentApplications { get; set; } = new();
    }

    public class RecentApplicationItem
    {
        public int ApplicationId { get; set; }
        public string ApplicantName { get; set; } = "";
        public string ScholarshipName { get; set; } = "";
        public string Status { get; set; } = "";
        public DateTime DateSubmitted { get; set; }
    }
}
