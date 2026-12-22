using Aqar.API.Enums;
using Aqar.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Aqar.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DashboardController : ControllerBase
    {
        private readonly DashboardService _dashboardService;

        public DashboardController(DashboardService dashboardService){
            _dashboardService = dashboardService;
        }

        [Authorize(Policy = "RequireAdmin")]
        [HttpGet("GetDashboardStats")]
        public async Task<ActionResult<DashboardResultDto>> GetDashboardStatsAsync(
            [FromQuery] DashboardDateModes kpiDateMode = DashboardDateModes.Month,
            [FromQuery] DashboardDateModes graphDateMode = DashboardDateModes.HalfYear,
            [FromQuery] DateOnly? referenceMonth = null,
            [FromQuery] int viewingRequestsLimit = 5,
            [FromQuery] int newlyListedLimit = 4,
            [FromQuery] string regionLabel = "Cairo Metro",
            CancellationToken ct = default)
        {
            var kpiStats = await _dashboardService.GetKpiStatsAsync(kpiDateMode, referenceMonth, ct);
            var graphStats = await _dashboardService.GetGraphStatsAsync(graphDateMode, referenceMonth, ct);
            var recentViewingRequests = await _dashboardService.GetRecentViewingRequestsAsync(viewingRequestsLimit, ct);
            var newlyListed = await _dashboardService.GetNewlyListingsAsync(newlyListedLimit, regionLabel, ct);

            var result = new DashboardResultDto(
                kpiStats,
                graphStats,
                recentViewingRequests,
                newlyListed
            );

            return Ok(result);
        }
    }
}
