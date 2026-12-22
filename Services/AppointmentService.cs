using Aqar.API.Data;
using Aqar.API.DTOs;
using Aqar.API.Enums;
using Aqar.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Aqar.API.Services
{
    public interface IAppointmentService
    {
        // Returns null when the booking worked, or an error message when it didn't
        Task<string?> BookAsync(Guid userId, BookAppointmentRequest request);
    }

    public class AppointmentService : IAppointmentService
    {
        private readonly AqarDbContext _context;

        public AppointmentService(AqarDbContext context)
        {
            _context = context;
        }

        public async Task<string?> BookAsync(Guid userId, BookAppointmentRequest request)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            // 1. The property must exist
            var propertyExists = await _context.Properties
                .AnyAsync(p => p.PropertyId == request.PropertyId);
            if (!propertyExists)
            {
                return "Property not found.";
            }

            // 2. The date can't be in the past
            if (request.PreferredDate < today)
            {
                return "You can't book a date in the past.";
            }

            // 3. No second pending booking for the same property
            var alreadyPending = await _context.Appointments
                .AnyAsync(a => a.ClientId == userId
                            && a.PropertyId == request.PropertyId
                            && a.AppointmentStatus == AppointmentStatus.Pending);
            if (alreadyPending)
            {
                return "You already have a pending request for this property.";
            }

            // 4. Create the appointment and save it
            var appointment = new ViewingAppointment
            {
                AppointmentId = Guid.NewGuid(),
                ClientId = userId,
                PropertyId = request.PropertyId,
                PreferredDate = request.PreferredDate,
                TimeSlot = request.TimeSlot,
                Notes = request.Notes
            };

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

            return null;
        }
    }
}