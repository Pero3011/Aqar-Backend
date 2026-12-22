using System.Security.Claims;
using Aqar.API.DTOs;
using Aqar.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aqar.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class AppointmentsController : ControllerBase
    {
        private readonly IAppointmentService _appointmentService;

        public AppointmentsController(IAppointmentService appointmentService)
        {
            _appointmentService = appointmentService;
        }

        // POST /api/appointments
        [HttpPost]
        public async Task<IActionResult> Book(BookAppointmentRequest request)
        {
            var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var error = await _appointmentService.BookAsync(userId, request);
            if (error != null)
            {
                return BadRequest(new { message = error });
            }

            return Ok(new { message = "Viewing requested." });
        }
    }
}