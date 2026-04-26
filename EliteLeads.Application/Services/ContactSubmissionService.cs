using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EliteLeads.Application.Services;

public class ContactSubmissionService : IContactSubmissionService
{
    private readonly EliteLeadsDbContext _context;
    private readonly ILogger<ContactSubmissionService> _logger;

    public ContactSubmissionService(EliteLeadsDbContext context, ILogger<ContactSubmissionService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ApiResponse<ContactSubmissionResponseDto>> SubmitContactFormAsync(ContactSubmissionRequestDto dto)
    {
        try
        {
            // Validate input
            if (string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Message))
            {
                _logger.LogWarning("Invalid contact submission: missing required fields");
                return ApiResponse<ContactSubmissionResponseDto>.Fail("All fields are required");
            }

            // Create entity
            var submission = new ContactSubmission
            {
                Name = dto.Name.Trim(),
                Email = dto.Email.Trim().ToLowerInvariant(),
                Message = dto.Message.Trim(),
                Status = "New",
                CreatedAt = DateTime.UtcNow
            };

            // Add to context and save
            _context.ContactSubmissions.Add(submission);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"Contact submission created: ID={submission.ContactSubmissionId}, Email={submission.Email}");

            // Map to response DTO
            var responseDto = new ContactSubmissionResponseDto
            {
                ContactSubmissionId = submission.ContactSubmissionId,
                Name = submission.Name,
                Email = submission.Email,
                Message = submission.Message,
                Status = submission.Status,
                CreatedAt = submission.CreatedAt
            };

            return ApiResponse<ContactSubmissionResponseDto>.Ok(responseDto, "Contact form submitted successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error submitting contact form: {ex.Message}");
            return ApiResponse<ContactSubmissionResponseDto>.Fail("Failed to submit contact form. Please try again later.");
        }
    }

    public async Task<ApiResponse> MarkAsReadAsync(long submissionId)
    {
        try
        {
            var submission = await _context.ContactSubmissions.FirstOrDefaultAsync(x => x.ContactSubmissionId == submissionId && !x.IsDeleted);
            if (submission == null)
            {
                return ApiResponse.Fail("Submission not found");
            }

            submission.Status = "Read";
            submission.UpdatedAt = DateTime.UtcNow;

            _context.ContactSubmissions.Update(submission);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"Contact submission marked as read: ID={submissionId}");
            return ApiResponse.Ok("Submission marked as read");
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error marking submission as read: {ex.Message}");
            return ApiResponse.Fail("Failed to update submission status");
        }
    }

    public async Task<ApiResponse<List<ContactSubmissionResponseDto>>> GetAllSubmissionsAsync()
    {
        try
        {
            var submissions = await _context.ContactSubmissions
                .Where(x => !x.IsDeleted)
                .OrderByDescending(x => x.CreatedAt)
                .Select(x => new ContactSubmissionResponseDto
                {
                    ContactSubmissionId = x.ContactSubmissionId,
                    Name = x.Name,
                    Email = x.Email,
                    Message = x.Message,
                    Status = x.Status,
                    CreatedAt = x.CreatedAt
                })
                .ToListAsync();

            return ApiResponse<List<ContactSubmissionResponseDto>>.Ok(submissions);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error retrieving contact submissions: {ex.Message}");
            return ApiResponse<List<ContactSubmissionResponseDto>>.Fail("Failed to retrieve submissions");
        }
    }
}
