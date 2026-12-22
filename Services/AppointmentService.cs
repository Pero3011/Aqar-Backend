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

        // One page of this user's appointments, filtered and sorted
        Task<AppointmentsPage> GetMineAsync(Guid userId, AppointmentFilterRequest filter);

        // The 4 numbers for the cards at the top
        Task<AppointmentStats> GetMyStatsAsync(Guid userId);

        // Both return null when it worked, or an error message when it didn't
        Task<string?> CancelAsync(Guid userId, Guid appointmentId);
        Task<string?> UpdateNotesAsync(Guid userId, Guid appointmentId, string? notes);

        // Returns time slots already taken (Pending or Confirmed) for a property on a given date
        Task<List<string>> GetBookedSlotsAsync(Guid propertyId, DateOnly date);

        // Admin-wide requests list and status dispatch
        Task<List<AdminAppointmentResponse>> GetAllForAdminAsync();
        Task<string?> UpdateStatusAsAdminAsync(Guid appointmentId, AppointmentStatus newStatus);
    }

    public class AppointmentService : IAppointmentService
    {
        private static readonly HashSet<string> AllowedTimeSlots = new(StringComparer.OrdinalIgnoreCase)
        {
            "10:00 AM",
            "12:30 PM",
            "3:00 PM",
            "4:30 PM"
        };

        private readonly AqarDbContext _context;

        public AppointmentService(AqarDbContext context)
        {
            _context = context;
        }

        public async Task<string?> BookAsync(Guid userId, BookAppointmentRequest request)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            // 1. The property must exist and be available
            var property = await _context.Properties
                .AsNoTracking()
                .Where(p => p.PropertyId == request.PropertyId)
                .Select(p => new { p.PropertyStatus })
                .FirstOrDefaultAsync();

            if (property == null)
            {
                return "Property not found.";
            }

            if (property.PropertyStatus != PropertyStatus.Available)
            {
                return "This property is currently not available for viewing.";
            }

            // 2. The date can't be in the past
            if (request.PreferredDate < today)
            {
                return "You can't book a date in the past.";
            }

            // 3. A valid time slot is required
            var normalizedSlot = request.TimeSlot?.Trim();
            if (string.IsNullOrEmpty(normalizedSlot) || !AllowedTimeSlots.TryGetValue(normalizedSlot, out var canonicalSlot))
            {
                return "Please select a valid time slot (10:00 AM, 12:30 PM, 3:00 PM, or 4:30 PM).";
            }

            // 4. No second pending booking for the same property by this client
            var alreadyPending = await _context.Appointments
                .AnyAsync(a => a.ClientId == userId
                            && a.PropertyId == request.PropertyId
                            && a.AppointmentStatus == AppointmentStatus.Pending);
            if (alreadyPending)
            {
                return "You already have a pending request for this property.";
            }

            // 5. Exclusive time slot: no other active (Pending or Confirmed) booking on this property, date, and slot
            var slotTaken = await _context.Appointments
                .AnyAsync(a => a.PropertyId == request.PropertyId
                            && a.PreferredDate == request.PreferredDate
                            && a.TimeSlot == canonicalSlot
                            && (a.AppointmentStatus == AppointmentStatus.Pending
                             || a.AppointmentStatus == AppointmentStatus.Confirmed));
            if (slotTaken)
            {
                return "This time slot is already booked. Please choose another time.";
            }

            // 6. Create the appointment and save it
            var appointment = new ViewingAppointment
            {
                AppointmentId = Guid.NewGuid(),
                ClientId = userId,
                PropertyId = request.PropertyId,
                PreferredDate = request.PreferredDate,
                TimeSlot = canonicalSlot,
                Notes = request.Notes
            };

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

            return null;
        }

        public async Task<List<string>> GetBookedSlotsAsync(Guid propertyId, DateOnly date)
        {
            return await _context.Appointments
                .AsNoTracking()
                .Where(a => a.PropertyId == propertyId
                         && a.PreferredDate == date
                         && a.TimeSlot != null
                         && (a.AppointmentStatus == AppointmentStatus.Pending
                          || a.AppointmentStatus == AppointmentStatus.Confirmed))
                .Select(a => a.TimeSlot!)
                .Distinct()
                .ToListAsync();
        }

        public async Task<AppointmentsPage> GetMineAsync(Guid userId, AppointmentFilterRequest filter)
        {
            // 1. Start: only this user's appointments
            var query = _context.Appointments
                .Where(a => a.ClientId == userId);

            // 2. Status filter: only if the client chose a tab.
            //    The text ("Pending") is turned into the enum first.
            if (!string.IsNullOrWhiteSpace(filter.Status))
            {
                if (Enum.TryParse<AppointmentStatus>(filter.Status, true, out var status))
                {
                    query = query.Where(a => a.AppointmentStatus == status);
                }
                else
                {
                    // An unknown status like "Banana" matches nothing
                    query = query.Where(a => false);
                }
            }

            // 3. Search: the property's title or neighborhood, ignoring capital letters
            if (!string.IsNullOrWhiteSpace(filter.SearchString))
            {
                var search = filter.SearchString.Trim().ToLower();
                query = query.Where(a =>
                    a.Property.Title.ToLower().Contains(search) ||
                    a.Property.Neighborhood.ToLower().Contains(search));
            }

            // 4. Date range
            if (filter.StartDate != null)
            {
                query = query.Where(a => a.PreferredDate >= filter.StartDate);
            }

            if (filter.EndDate != null)
            {
                query = query.Where(a => a.PreferredDate <= filter.EndDate);
            }

            // 5. Count all matches, before taking one page
            var totalCount = await query.CountAsync();

            // 6. Sort by date: "oldest" = latest date first, anything else = nearest first
            query = filter.Sort == "oldest"
                ? query.OrderByDescending(a => a.PreferredDate).ThenByDescending(a => a.CreatedAt)
                : query.OrderBy(a => a.PreferredDate).ThenBy(a => a.CreatedAt);

            // 7. Take only this page, and turn each one into a card
            var items = await query
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(a => new AppointmentResponse(
                    a.AppointmentId,
                    a.AppointmentStatus.ToString(),
                    a.PreferredDate,
                    a.TimeSlot,
                    a.Notes,
                    a.CreatedAt,
                    a.PropertyId,
                    a.Property.Title,
                    a.Property.Neighborhood,
                    a.Property.City,
                    a.Property.MonthlyPrice,
                    a.Property.ImgUrl))
                .ToListAsync();

            // 8. Send back the page plus the numbers the page buttons need
            return new AppointmentsPage(items, totalCount, filter.Page, filter.PageSize);
        }

        public async Task<AppointmentStats> GetMyStatsAsync(Guid userId)
        {
            // Count this user's appointments per status, in one database question
            var counts = await _context.Appointments
                .Where(a => a.ClientId == userId)
                .GroupBy(a => a.AppointmentStatus)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync();

            // A status with no appointments isn't in the list, so it counts as 0
            int CountOf(AppointmentStatus status) =>
                counts.FirstOrDefault(c => c.Status == status)?.Count ?? 0;

            return new AppointmentStats(
                counts.Sum(c => c.Count),
                CountOf(AppointmentStatus.Pending),
                CountOf(AppointmentStatus.Confirmed),
                CountOf(AppointmentStatus.Cancelled));
        }

        public async Task<string?> CancelAsync(Guid userId, Guid appointmentId)
        {
            // Only look among this user's appointments, so nobody can cancel someone else's
            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId && a.ClientId == userId);
            if (appointment == null)
            {
                return "Appointment not found.";
            }

            if (appointment.AppointmentStatus == AppointmentStatus.Cancelled)
            {
                return "This appointment is already cancelled.";
            }

            // A confirmed viewing whose date has passed already happened
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            if (appointment.PreferredDate < today)
            {
                return "You can't cancel a viewing that has already taken place.";
            }

            // Change the status instead of deleting, so the history stays
            appointment.AppointmentStatus = AppointmentStatus.Cancelled;
            await _context.SaveChangesAsync();

            return null;
        }

        public async Task<string?> UpdateNotesAsync(Guid userId, Guid appointmentId, string? notes)
        {
            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId && a.ClientId == userId);
            if (appointment == null)
            {
                return "Appointment not found.";
            }

            // Notes can only change while the request is still waiting
            if (appointment.AppointmentStatus != AppointmentStatus.Pending)
            {
                return "Notes can only be changed while the request is pending.";
            }

            appointment.Notes = notes;
            await _context.SaveChangesAsync();

            return null;
        }

        public async Task<List<AdminAppointmentResponse>> GetAllForAdminAsync()
        {
            return await _context.Appointments
                .AsNoTracking()
                .OrderByDescending(a => a.CreatedAt)
                .Select(a => new AdminAppointmentResponse(
                    a.AppointmentId,
                    a.AppointmentStatus.ToString(),
                    a.PreferredDate,
                    a.TimeSlot,
                    a.Notes,
                    a.CreatedAt,
                    a.ClientId,
                    a.Client.FullName,
                    a.Client.Email,
                    a.Client.PhoneNumber,
                    a.PropertyId,
                    a.Property.Title,
                    a.Property.Neighborhood,
                    a.Property.City,
                    a.Property.MonthlyPrice,
                    a.Property.ImgUrl))
                .ToListAsync();
        }

        public async Task<string?> UpdateStatusAsAdminAsync(Guid appointmentId, AppointmentStatus newStatus)
        {
            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId);

            if (appointment == null)
                return "Appointment not found.";

            if (appointment.AppointmentStatus == AppointmentStatus.Cancelled)
                return "Cancelled appointments cannot be changed.";

            if (appointment.AppointmentStatus == newStatus)
                return null;

            if (appointment.AppointmentStatus == AppointmentStatus.Confirmed
                && newStatus == AppointmentStatus.Pending)
                return "Confirmed appointments cannot be reverted to pending.";

            // Cancelling a confirmed slot frees it immediately for other clients.
            appointment.AppointmentStatus = newStatus;
            await _context.SaveChangesAsync();

            return null;
        }
    }
}
