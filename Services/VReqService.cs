using Aqar.API.Data;
using Aqar.API.DTOs;
using Aqar.API.Enums;
using Microsoft.EntityFrameworkCore;

namespace Aqar.API.Services;

public interface IVReqService
{
    Task<List<VReqResponse>> GetAllRequest();
    Task<List<VReqResponse>> FilterRequest(VReqFilter filter);
}

public class VReqService : IVReqService
{
    private readonly AqarDbContext _context;

    public VReqService(AqarDbContext context)
    {
        _context = context;
    }

    // 1) Get all viewing requests (for the table)
    public async Task<List<VReqResponse>> GetAllRequest()
    {
        var requests = await BuildBaseQuery()
            .OrderBy(a => a.PreferredDate)
            .ThenBy(a => a.CreatedAt)
            .Select(ToResponse())
            .ToListAsync();

        return requests;
    }

    // 2) Filter viewing requests (status/search/city/date/sort)
    public async Task<List<VReqResponse>> FilterRequest(VReqFilter filter)
    {
        var query = BuildBaseQuery();

        // status tab filter
        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            if (Enum.TryParse<AppointmentStatus>(filter.Status, true, out var status))
            {
                query = query.Where(a => a.AppointmentStatus == status);
            }
            else
            {
                // unknown status -> no matches
                query = query.Where(a => false);
            }
        }

        // search: client name/email or property title/neighborhood
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLower();
            query = query.Where(a =>
                a.Client.FullName.ToLower().Contains(search) ||
                a.Client.Email.ToLower().Contains(search) ||
                a.Property.Title.ToLower().Contains(search) ||
                a.Property.Neighborhood.ToLower().Contains(search));
        }

        // city filter
        if (!string.IsNullOrWhiteSpace(filter.City))
        {
            var city = filter.City.Trim().ToLower();
            query = query.Where(a => a.Property.City.ToLower() == city);
        }

        // date range filter (PreferredDate)
        if (filter.FromDate != null)
            query = query.Where(a => a.PreferredDate >= filter.FromDate);

        if (filter.ToDate != null)
            query = query.Where(a => a.PreferredDate <= filter.ToDate);

        // sort
        query = filter.Sort switch
        {
            "slot_latest" => query.OrderByDescending(a => a.PreferredDate).ThenByDescending(a => a.CreatedAt),
            "newest" => query.OrderByDescending(a => a.CreatedAt),
            _ => query.OrderBy(a => a.PreferredDate).ThenBy(a => a.CreatedAt) // slot_earliest (default)
        };

        return await query.Select(ToResponse()).ToListAsync();
    }

    // shared base query: includes client + property, read-only
    private IQueryable<Aqar.API.Models.ViewingAppointment> BuildBaseQuery()
    {
        return _context.Appointments
            .AsNoTracking()
            .Include(a => a.Client)
            .Include(a => a.Property);
    }

    // maps entity -> response (kept in one place so both methods stay consistent)
    private static System.Linq.Expressions.Expression<Func<Aqar.API.Models.ViewingAppointment, VReqResponse>> ToResponse()
    {
        return a => new VReqResponse(
            a.AppointmentId,
            a.ClientId,
            a.Client.FullName,
            a.Client.Email,
            a.PropertyId,
            a.Property.Title,
            a.Property.City,
            a.Property.Neighborhood,
            a.Property.MonthlyPrice,
            a.Property.ImgUrl,
            a.PreferredDate,
            a.TimeSlot,
            a.Notes,
            a.AppointmentStatus,
            a.CreatedAt
        );
    }
}