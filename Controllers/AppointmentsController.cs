using System.Security.Claims;
using Aqar.API.DTOs;
using Aqar.API.Enums;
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

        // GET /api/appointments/property/{propertyId}/booked-slots?date=2026-12-25
        [AllowAnonymous]
        [HttpGet("property/{propertyId:guid}/booked-slots")]
        public async Task<ActionResult<List<string>>> GetBookedSlots(Guid propertyId, [FromQuery] DateOnly date)
        {
            var slots = await _appointmentService.GetBookedSlotsAsync(propertyId, date);
            return Ok(slots);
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

        // GET /api/appointments/mine?status=Pending&searchString=maadi&sort=upcoming&page=1
        [HttpGet("mine")]
        public async Task<IActionResult> GetMine([FromQuery] AppointmentFilterRequest filter)
        {
            var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var page = await _appointmentService.GetMineAsync(userId, filter);

            return Ok(page);
        }

        // GET /api/appointments/mine/stats
        [HttpGet("mine/stats")]
        public async Task<IActionResult> GetMyStats()
        {
            var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var stats = await _appointmentService.GetMyStatsAsync(userId);

            return Ok(stats);
        }

        // PUT /api/appointments/{id}/cancel
        [HttpPut("{id:guid}/cancel")]
        public async Task<IActionResult> Cancel(Guid id)
        {
            var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var error = await _appointmentService.CancelAsync(userId, id);
            if (error != null)
            {
                return BadRequest(new { message = error });
            }

            return Ok(new { message = "Appointment cancelled." });
        }

        // PUT /api/appointments/{id}/notes
        [HttpPut("{id:guid}/notes")]
        public async Task<IActionResult> UpdateNotes(Guid id, UpdateNotesRequest request)
        {
            var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var error = await _appointmentService.UpdateNotesAsync(userId, id, request.Notes);
            if (error != null)
            {
                return BadRequest(new { message = error });
            }

            return Ok(new { message = "Notes updated." });
        }

        // GET /api/appointments/admin
        [Authorize(Policy = "RequireAdmin")]
        [HttpGet("admin")]
        public async Task<ActionResult<List<AdminAppointmentResponse>>> GetAllForAdmin()
        {
            var items = await _appointmentService.GetAllForAdminAsync();
            return Ok(items);
        }

        // PUT /api/appointments/{id}/status
        [Authorize(Policy = "RequireAdmin")]
        [HttpPut("{id:guid}/status")]
        public async Task<IActionResult> UpdateStatusAsAdmin(Guid id, UpdateAppointmentStatusRequest request)
        {
            if (!Enum.TryParse<AppointmentStatus>(request.Status, true, out var newStatus)
                || (newStatus != AppointmentStatus.Confirmed && newStatus != AppointmentStatus.Cancelled))
            {
                return BadRequest(new { message = "Status must be Confirmed or Cancelled." });
            }

            var error = await _appointmentService.UpdateStatusAsAdminAsync(id, newStatus);
            if (error != null)
            {
                return BadRequest(new { message = error });
            }

            return Ok(new { message = "Appointment status updated." });
        }
    }
}
