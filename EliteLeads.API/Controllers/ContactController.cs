using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ContactController : ControllerBase
{
    private readonly IContactSubmissionService _contactSubmissionService;
    private readonly ILogger<ContactController> _logger;

    public ContactController(IContactSubmissionService contactSubmissionService, ILogger<ContactController> logger)
    {
        _contactSubmissionService = contactSubmissionService;
        _logger = logger;
    }

    /// <summary>
    /// Submit a contact form from the public Contact page.
    /// No authentication required - public endpoint.
    /// </summary>
    [HttpPost]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<ContactSubmissionResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SubmitForm([FromBody] ContactSubmissionRequestDto dto)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage)).ToList();
            return BadRequest(ApiResponse.Fail("Validation failed", errors));
        }

        var result = await _contactSubmissionService.SubmitContactFormAsync(dto);

        if (result.Success)
        {
            return Ok(result);
        }

        return BadRequest(result);
    }

    /// <summary>
    /// Mark a contact submission as read (admin only).
    /// </summary>
    [HttpPut("{id:long}/read")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> MarkAsRead(long id)
    {
        var result = await _contactSubmissionService.MarkAsReadAsync(id);

        if (result.Success)
        {
            return Ok(result);
        }

        return NotFound(result);
    }

    /// <summary>
    /// Get all contact submissions (admin only).
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<List<ContactSubmissionResponseDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetAll()
    {
        var result = await _contactSubmissionService.GetAllSubmissionsAsync();
        return Ok(result);
    }
}
