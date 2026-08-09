using System.Security.Claims;
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LeadsController : ControllerBase
{
    private readonly ILeadService _leadService;
    private readonly IDataMaskingService _maskingService;

    public LeadsController(ILeadService leadService, IDataMaskingService maskingService)
    {
        _leadService = leadService;
        _maskingService = maskingService;
    }

    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] LeadSearchDto dto)
    {
        // Always scope to the caller's agency — client-supplied value is ignored
        dto.AgencyId = GetCurrentAgencyId();

        var result = await _leadService.SearchLeadsAsync(dto, GetCurrentUserId());
        if (result.Success && result.Data != null)
        {
            var userId = GetCurrentUserId();
            foreach (var lead in result.Data.Items.Where(l => l != null))
                await _maskingService.ApplyMasksAsync(lead, userId);
        }
        return Ok(result);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        var result = await _leadService.GetByIdAsync(id, GetCurrentUserId(), GetCurrentAgencyId());
        if (!result.Success)
            return NotFound(result);

        if (result.Data != null)
            await _maskingService.ApplyMasksAsync(result.Data, GetCurrentUserId());

        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Sales Manager,Sales Rep")]
    public async Task<IActionResult> Create([FromBody] CreateLeadDto dto)
    {
        var userId = GetCurrentUserId();
        var result = await _leadService.CreateAsync(dto, userId);
        if (!result.Success)
            return BadRequest(result);

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.LeadId }, result);
    }

    [HttpPut("{id:long}")]
    [Authorize(Roles = "Admin,Sales Manager,Sales Rep")]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateLeadDto dto)
    {
        var userId = GetCurrentUserId();
        var result = await _leadService.UpdateAsync(id, dto, userId, GetCurrentAgencyId());
        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    [HttpDelete("{id:long}")]
    [Authorize(Roles = "Admin,Sales Manager")]
    public async Task<IActionResult> Delete(long id)
    {
        var result = await _leadService.DeleteAsync(id, GetCurrentUserId(), GetCurrentAgencyId());
        if (!result.Success)
            return NotFound(result);

        return Ok(result);
    }

    [HttpPatch("{id:long}/notes")]
    [Authorize(Roles = "Admin,Sales Manager,Sales Rep")]
    public async Task<IActionResult> UpdateNotes(long id, [FromBody] UpdateNotesDto dto)
    {
        var userId = GetCurrentUserId();
        var result = await _leadService.UpdateNotesAsync(id, dto.Notes, userId, GetCurrentAgencyId());
        return result.Success ? Ok(result) : NotFound(result);
    }

    [HttpPut("{id:long}/assign/{ownerId:long}")]
    [Authorize(Roles = "Admin,Sales Manager")]
    public async Task<IActionResult> AssignOwner(long id, long ownerId)
    {
        var userId = GetCurrentUserId();
        var result = await _leadService.AssignOwnerAsync(id, ownerId, userId, GetCurrentAgencyId());
        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    [HttpPost("bulk-assign")]
    [Authorize(Roles = "Admin,Sales Manager")]
    public async Task<IActionResult> BulkAssign([FromBody] BulkAssignDto dto)
    {
        var userId = GetCurrentUserId();
        var result = await _leadService.BulkAssignAsync(dto, userId, GetCurrentAgencyId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("bulk-delete")]
    [Authorize(Roles = "Admin,Sales Manager")]
    public async Task<IActionResult> BulkDelete([FromBody] BulkDeleteDto dto)
    {
        var result = await _leadService.BulkDeleteAsync(dto, GetCurrentUserId(), GetCurrentAgencyId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("bulk-status")]
    [Authorize(Roles = "Admin,Sales Manager,Sales Rep")]
    public async Task<IActionResult> BulkStatusChange([FromBody] BulkStatusChangeDto dto)
    {
        var userId = GetCurrentUserId();
        var result = await _leadService.BulkStatusChangeAsync(dto, userId, GetCurrentAgencyId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("export")]
    [Authorize(Roles = "Admin,Sales Manager")]
    public async Task<IActionResult> ExportLeads([FromQuery] LeadSearchDto dto)
    {
        dto.AgencyId = GetCurrentAgencyId();
        var bytes = await _leadService.ExportLeadsToExcelAsync(dto, GetCurrentUserId());
        return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"EliteLeads_Export_{DateTime.UtcNow:yyyyMMdd}.xlsx");
    }

    [HttpGet("import/template")]
    public async Task<IActionResult> DownloadTemplate()
    {
        var bytes = await _leadService.GenerateImportTemplate();
        return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "EliteLeads_Import_Template.xlsx");
    }

    [HttpPost("import")]
    [Authorize(Roles = "Admin,Sales Manager")]
    public async Task<IActionResult> ImportLeads(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(Common.Models.ApiResponse.Fail("No file uploaded."));

        var userId = GetCurrentUserId();
        await using var stream = file.OpenReadStream();
        // agencyId is resolved server-side from the user record inside the service
        var result = await _leadService.ImportLeadsFromExcelAsync(stream, userId, null);

        return Ok(Common.Models.ApiResponse<ImportResultDto>.Ok(result,
            $"Import complete: {result.SuccessCount} succeeded, {result.Errors.Count} errors."));
    }

    [HttpPost("platform-import")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> ImportPlatformLeads(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(Common.Models.ApiResponse.Fail("No file uploaded."));

        var userId = GetCurrentUserId();
        await using var stream = file.OpenReadStream();
        var result = await _leadService.ImportPlatformLeadsFromExcelAsync(stream, userId);

        return Ok(Common.Models.ApiResponse<ImportResultDto>.Ok(result,
            $"Import complete: {result.SuccessCount} succeeded, {result.Errors.Count} errors."));
    }

    private long GetCurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return long.Parse(claim!);
    }

    private long? GetCurrentAgencyId()
    {
        var claim = User.FindFirstValue("AgencyId");
        return long.TryParse(claim, out var id) ? id : null;
    }
}
