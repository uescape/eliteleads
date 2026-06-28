using System.Security.Claims;
using EliteLeads.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet]
    public async Task<IActionResult> GetDashboard()
    {
        var agencyIdStr = User.FindFirstValue("AgencyId");
        long? agencyId = long.TryParse(agencyIdStr, out var parsed) ? parsed : null;
        var result = await _dashboardService.GetDashboardAsync(agencyId);
        return Ok(result);
    }
}
