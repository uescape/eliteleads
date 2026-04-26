namespace EliteLeads.Domain.Entities;

public class ContactSubmission
{
    public long ContactSubmissionId { get; set; }
    public string Name { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string Message { get; set; } = null!;
    public string Status { get; set; } = "New";
    public string? SubmittedFrom { get; set; }
    public string? UserAgent { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public bool IsDeleted { get; set; } = false;
}
