// EliteLeads.Application/Interfaces/ISubscriptionRequestService.cs
using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface ISubscriptionRequestService
{
    Task<ApiResponse<SubscriptionRequestDto>> CreateAsync(CreateSubscriptionRequestDto dto, long userId);
    Task<ApiResponse<List<SubscriptionRequestDto>>> GetPendingAsync();
    Task<ApiResponse<List<SubscriptionRequestDto>>> GetMyRequestsAsync(long userId);
    Task<ApiResponse<SubscriptionRequestDto>> ApproveAsync(long requestId, long reviewerId);
    Task<ApiResponse<SubscriptionRequestDto>> RejectAsync(long requestId, string reason, long reviewerId);
}
