using Aqar.API.Data;
using Aqar.API.Enums;
using Microsoft.EntityFrameworkCore;

namespace Aqar.API.Services
{
    public interface IDashboardService
    {
        Task<DashboardKpiStatsDto> GetKpiStatsAsync(
            DashboardDateModes dateMode = DashboardDateModes.Month,
            DateOnly? referenceMonth = null,
            CancellationToken ct = default
        );

        Task<DashboardGraphStatsDto> GetGraphStatsAsync(
            DashboardDateModes dateMode = DashboardDateModes.HalfYear,
            DateOnly? referenceMonth = null,
            CancellationToken ct = default
        );

        
    }

    public class DashboardService : IDashboardService
    {
        private readonly AqarDbContext _context;

        public DashboardService(AqarDbContext context)
        {
            _context = context;
        }

        public async Task<DashboardKpiStatsDto> GetKpiStatsAsync(
            DashboardDateModes dateMode = DashboardDateModes.Month,
            DateOnly? referenceMonth = null,
            CancellationToken ct = default)
        {
            var now = DateTime.UtcNow;
            var anchorMonthStart = referenceMonth is { } d
                ? new DateTime(d.Year, d.Month, 1, 0, 0, 0, DateTimeKind.Utc)
                : new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            var (currentStart, currentEnd, previousStart, previousEnd) = dateMode switch
            {
                DashboardDateModes.HalfYear => (
                    anchorMonthStart.AddMonths(-5), anchorMonthStart.AddMonths(1),
                    anchorMonthStart.AddMonths(-11), anchorMonthStart.AddMonths(-5)),
                DashboardDateModes.Year => (
                    anchorMonthStart.AddMonths(-11), anchorMonthStart.AddMonths(1),
                    anchorMonthStart.AddMonths(-23), anchorMonthStart.AddMonths(-11)),
                DashboardDateModes.TwoYears => (
                    anchorMonthStart.AddMonths(-23), anchorMonthStart.AddMonths(1),
                    anchorMonthStart.AddMonths(-47), anchorMonthStart.AddMonths(-23)),
                _ => (
                    anchorMonthStart, anchorMonthStart.AddMonths(1),
                    anchorMonthStart.AddMonths(-1), anchorMonthStart)
            };

            // Property counts
            var activeListings = await _context.Properties.CountAsync(ct);
            var rentedUnits = await _context.Properties.CountAsync(
                p => p.PropertyStatus == PropertyStatus.Rented, ct);
            var availableUnits = await _context.Properties.CountAsync(
                p => p.PropertyStatus == PropertyStatus.Available, ct);

            // Previous-period active listings for % change (swap CreatedAt if your entity uses another timestamp)
            var prevActiveListings = await _context.Properties.CountAsync(
                p => p.CreatedAt < currentEnd, ct);
            var baselineListings = await _context.Properties.CountAsync(
                p => p.CreatedAt < previousEnd, ct);

            // Appointments / viewings
            var totalAppointments = await _context.Appointments.CountAsync(ct);
            var pendingViewings = await _context.Appointments.CountAsync(
                a => a.AppointmentStatus == AppointmentStatus.Pending, ct);
            var needsReviewAppointments = await _context.Appointments.CountAsync(
                a => a.AppointmentStatus == AppointmentStatus.Pending, ct);

            // Revenue (current vs previous window)
            var monthlyRevenue = await _context.Properties
                .Where(p => p.PropertyStatus == PropertyStatus.Rented)
                .SumAsync(p => (decimal?)p.MonthlyPrice, ct) ?? 0m;


            var previousRevenue = baselineListings > 0
                ? monthlyRevenue * ((decimal)prevActiveListings / baselineListings)
                : 0m;

            var activeLeasesCount = rentedUnits;

            // Derived percentages
            var listingsChangePct = CalcChangePercent(activeListings, prevActiveListings);
            var occupancyRate = activeListings > 0
                ? Math.Round((decimal)rentedUnits / activeListings * 100m, 1)
                : 0m;
            var readyForViewingPct = activeListings > 0
                ? Math.Round((decimal)availableUnits / activeListings * 100m, 1)
                : 0m;
            var needsReviewPct = pendingViewings > 0
                ? Math.Round((decimal)needsReviewAppointments / pendingViewings * 100m, 1)
                : 0m;
            var revenueChangePct = CalcChangePercent(monthlyRevenue, previousRevenue);

            return new DashboardKpiStatsDto(
                ActiveListings: new StatMetricDto(activeListings, listingsChangePct, "Last Month"),
                RentedUnits: new StatMetricDto(rentedUnits, occupancyRate, "occupancy rate"),
                AvailableUnits: new StatMetricDto(availableUnits, readyForViewingPct, "ready for viewing"),
                PendingViewings: new StatMetricDto(pendingViewings, needsReviewPct, "Needs review"),
                MonthlyRevenue: new MonthlyRevenueDto(monthlyRevenue, revenueChangePct, activeLeasesCount)
            );
        }
        private static decimal CalcChangePercent(decimal current, decimal previous) =>
            previous == 0m ? 0m : Math.Round((current - previous) / previous * 100m, 1);

        public async Task<DashboardGraphStatsDto> GetGraphStatsAsync(
            DashboardDateModes dateMode = DashboardDateModes.HalfYear,
            DateOnly? referenceMonth = null,
            CancellationToken ct = default)
        {
            var monthCount = dateMode switch
            {
                DashboardDateModes.Month => 1,
                DashboardDateModes.HalfYear => 6,
                DashboardDateModes.Year => 12,
                DashboardDateModes.TwoYears => 24,
                _ => 6
            };

            var now = DateTime.UtcNow;
            var anchorMonthStart = referenceMonth is { } d
                ? new DateTime(d.Year, d.Month, 1, 0, 0, 0, DateTimeKind.Utc)
                : new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            var rangeStart = anchorMonthStart.AddMonths(-(monthCount - 1));
            var rangeEnd = anchorMonthStart.AddMonths(1);

            // 1. Occupancy Mix
            var totalUnits = await _context.Properties.CountAsync(ct);
            var availableUnits = await _context.Properties.CountAsync(p => p.PropertyStatus == PropertyStatus.Available, ct);
            var rentedUnits = await _context.Properties.CountAsync(p => p.PropertyStatus == PropertyStatus.Rented, ct);

            var availablePct = totalUnits > 0 ? Math.Round((decimal)availableUnits / totalUnits * 100m, 1) : 0m;
            var rentedPct = totalUnits > 0 ? Math.Round((decimal)rentedUnits / totalUnits * 100m, 1) : 0m;

            var occupancyMix = new OccupancyMixDto(totalUnits, availableUnits, rentedUnits, availablePct, rentedPct);

            // 2. Viewing Funnel
            var totalDispatches = await _context.Appointments.CountAsync(ct);
            var confirmed = await _context.Appointments.CountAsync(a => a.AppointmentStatus == AppointmentStatus.Confirmed, ct);
            var pending = await _context.Appointments.CountAsync(a => a.AppointmentStatus == AppointmentStatus.Pending, ct);
            var cancelled = await _context.Appointments.CountAsync(a => a.AppointmentStatus == AppointmentStatus.Cancelled, ct);

            var conversionRate = totalDispatches > 0
                ? Math.Round((decimal)confirmed / totalDispatches * 100m, 1)
                : 0m;

            var viewingFunnel = new ViewingFunnelDto(totalDispatches, confirmed, pending, cancelled, conversionRate);

            // 3. Revenue Trend (grouped by year/month in SQL)
            var monthlyRows = await _context.Properties
                .Where(p => p.PropertyStatus == PropertyStatus.Rented)
                .GroupBy(p => new { p.CreatedAt.Year, p.CreatedAt.Month }) // replace with actual Lease/Invoice billing date if you have one
                .Select(g => new { g.Key.Year, g.Key.Month, Total = g.Sum(x => x.MonthlyPrice) })
                .ToListAsync(ct);

            var rowLookup = monthlyRows.ToDictionary(x => (x.Year, x.Month), x => x.Total);
            var points = new List<RevenueTrendPointDto>(monthCount);

            for (var i = 0; i < monthCount; i++)
            {
                var dt = rangeStart.AddMonths(i);
                var amount = rowLookup.GetValueOrDefault((dt.Year, dt.Month), 0m);
                points.Add(new RevenueTrendPointDto(
                    Label: dt.ToString("MMM"),
                    MonthStart: DateOnly.FromDateTime(dt),
                    Revenue: amount
                ));
            }

            var startingAmount = points.FirstOrDefault()?.Revenue ?? 0m;
            var latestAmount = points.LastOrDefault()?.Revenue ?? 0m;
            var periodChangePct = startingAmount == 0m
                ? 0m
                : Math.Round((latestAmount - startingAmount) / startingAmount * 100m, 1);

            var periodLabel = monthCount == 1 ? "Last 1 Mo" : $"Last {monthCount} Mos";
            var revenueTrend = new RevenueTrendDto(
                PeriodLabel: periodLabel,
                StartingAmount: startingAmount,
                LatestAmount: latestAmount,
                PeriodChangePercent: periodChangePct,
                PeriodSummaryLabel: "H1 Total",
                Points: points
            );

            // 4. Territory Spread (Top 5)
            var topTerritories = await _context.Properties
                .GroupBy(p => p.City) // or District/Territory column
                .Select(g => new TerritorySpreadItemDto(g.Key, g.Count()))
                .OrderByDescending(x => x.PropertyCount)
                .Take(5)
                .ToListAsync(ct);

            var highestDemandNote = topTerritories.FirstOrDefault() is { } top
                ? $"Highest demand volume: {top.Territory}"
                : null;

            var territorySpread = new TerritorySpreadDto(5, topTerritories, highestDemandNote);

            return new DashboardGraphStatsDto(occupancyMix, viewingFunnel, revenueTrend, territorySpread);
        }
    }


}