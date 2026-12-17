namespace IskoLink.Models;

public class SupportMessage
{
    public int Id { get; set; }
    public required string Email { get; set; }
    public required string Topic { get; set; }
    public required string Message { get; set; }
    public DateTime Created { get; set; } = DateTime.UtcNow;
}
