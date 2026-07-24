// EliteLeads.Application/DTOs/SubscriptionRequestDto.cs
using System.ComponentModel.DataAnnotations;

namespace EliteLeads.Application.DTOs;

public class CreateSubscriptionRequestDto
{
    [Required]
    public long RequestedPlanId { get; set; }

    [MaxLength(200)]
    public string? RequestedAgencyName { get; set; }
}

public class SubscriptionRequestDto
{
    public long SubscriptionRequestId { get; set; }
    public long UserId { get; set; }
    public string UserFullName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public long RequestedPlanId { get; set; }
    public string RequestedPlanName { get; set; } = string.Empty;
    public string? RequestedAgencyName { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? RejectionReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
}

public class RejectSubscriptionRequestDto
{
    [Required]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
}
