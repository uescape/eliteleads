using System.Security.Claims;
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/workflow")]
[Authorize(Roles = "Admin,Sales Manager,Sales Rep")]
public class WorkflowController : ControllerBase
{
    private readonly ILeadWorkflowService _workflow;
    private readonly ILeadTagService _tagService;

    public WorkflowController(ILeadWorkflowService workflow, ILeadTagService tagService)
    {
        _workflow = workflow;
        _tagService = tagService;
    }

    // ── Acquired leads ────────────────────────────────────────────────────────

    [HttpGet("acquired-leads")]
    public async Task<IActionResult> GetAcquiredLeads(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result = await _workflow.GetAcquiredLeadsAsync(GetCurrentUserId(), page, pageSize);
        return Ok(result);
    }

    [HttpGet("acquired-leads/{id:long}")]
    public async Task<IActionResult> GetAcquiredLead(long id)
    {
        var result = await _workflow.GetAcquiredLeadByIdAsync(id, GetCurrentUserId());
        return result.Success ? Ok(result) : NotFound(result);
    }

    // ── Pipeline stages ───────────────────────────────────────────────────────

    [HttpGet("pipeline-stages")]
    public async Task<IActionResult> GetPipelineStages()
    {
        var result = await _workflow.GetPipelineStagesAsync(GetCurrentUserId());
        return Ok(result);
    }

    [HttpPut("acquired-leads/{id:long}/stage")]
    public async Task<IActionResult> MoveToStage(long id, [FromBody] MoveStageDto dto)
    {
        var result = await _workflow.MoveToStageAsync(id, dto.StageId, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    // ── Activity log ──────────────────────────────────────────────────────────

    [HttpGet("acquired-leads/{id:long}/activities")]
    public async Task<IActionResult> GetActivities(long id)
    {
        var result = await _workflow.GetActivitiesAsync(id, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    // ── Tasks ─────────────────────────────────────────────────────────────────

    [HttpGet("acquired-leads/{id:long}/tasks")]
    public async Task<IActionResult> GetTasks(long id)
    {
        var result = await _workflow.GetTasksAsync(id, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("acquired-leads/{id:long}/tasks")]
    public async Task<IActionResult> CreateTask(long id, [FromBody] CreateTaskDto dto)
    {
        var result = await _workflow.CreateTaskAsync(id, dto, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPut("tasks/{taskId:long}")]
    public async Task<IActionResult> UpdateTask(long taskId, [FromBody] UpdateTaskDto dto)
    {
        var result = await _workflow.UpdateTaskAsync(taskId, dto, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPut("tasks/{taskId:long}/complete")]
    public async Task<IActionResult> CompleteTask(long taskId)
    {
        var result = await _workflow.CompleteTaskAsync(taskId, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpDelete("tasks/{taskId:long}")]
    public async Task<IActionResult> DeleteTask(long taskId)
    {
        var result = await _workflow.DeleteTaskAsync(taskId, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("tasks")]
    public async Task<IActionResult> GetAllTasks(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? status = null,
        [FromQuery] string? priority = null)
    {
        var result = await _workflow.GetAllTasksAsync(GetCurrentUserId(), page, pageSize, status, priority);
        return Ok(result);
    }

    // ── Acquired lead deal fields ─────────────────────────────────────────────

    [HttpPut("acquired-leads/{id:long}")]
    public async Task<IActionResult> UpdateAcquiredLead(long id, [FromBody] UpdateAcquiredLeadDto dto)
    {
        var result = await _workflow.UpdateAcquiredLeadAsync(id, dto, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    // ── Acquired lead tags ────────────────────────────────────────────────────

    [HttpGet("acquired-leads/{id:long}/tags")]
    public async Task<IActionResult> GetAcquisitionTags(long id)
    {
        var result = await _tagService.GetAcquisitionTagsAsync(id, GetCurrentUserId());
        return result.Success ? Ok(result) : NotFound(result);
    }

    [HttpPost("acquired-leads/{id:long}/tags")]
    public async Task<IActionResult> AssignTags(long id, [FromBody] AssignTagsDto dto)
    {
        var result = await _tagService.AssignTagsAsync(id, dto, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    private long GetCurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return long.Parse(claim!);
    }
}
