using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface IContactSubmissionService
{
    Task<ApiResponse<ContactSubmissionResponseDto>> SubmitContactFormAsync(ContactSubmissionRequestDto dto);
    Task<ApiResponse> MarkAsReadAsync(long submissionId);
    Task<ApiResponse<List<ContactSubmissionResponseDto>>> GetAllSubmissionsAsync();
}
