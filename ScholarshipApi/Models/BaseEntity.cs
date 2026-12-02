namespace ScholarshipApi.Models;

/// <summary>Base class (INHERITANCE): shared key + audit field for every domain entity.</summary>
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
