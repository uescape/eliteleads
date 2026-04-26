namespace EliteLeads.Application.DTOs;

public class ContactSubmissionResponseDto
{
    public long ContactSubmissionId { get; set; }
    public string Name { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string Message { get; set; } = null!;
    public string Status { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}
