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
        public async Task<DashboardKpiStatsDto> GetDashboardStatsAsync()
        {
            return await _dashboardService.GetKpiStatsAsync();
        }
    }
}
