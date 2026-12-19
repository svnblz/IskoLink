namespace IskoLink.Models;

public static class ScholarshipDeadline
{
    // The admin form stores a calendar date, inclusive through midnight in Manila.
    public static DateTime Today => DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8)).Date;

    public static bool IsOpen(Scholarship scholarship, DateTime today) =>
        scholarship.IsActive && (scholarship.Deadline == null || scholarship.Deadline >= today);

    public static string Countdown(DateTime deadline, DateTime today) =>
        (deadline.Date - today).Days switch
        {
            < 0 => "Deadline passed",
            0 => "Due today",
            1 => "Due tomorrow",
            var days => $"{days} days left"
        };
}
