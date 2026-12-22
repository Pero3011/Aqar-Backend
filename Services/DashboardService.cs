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

        Task<RecentViewingRequestsDto> GetRecentViewingRequestsAsync(
            int limit = 5,
            CancellationToken ct = default
        );

        Task<NewlyListedDto> GetNewlyListingsAsync(
            int limit = 4,
            string regionLabel = "Cairo Metro",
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

            // Property counts & revenue
            var propertyStats = await _context.Properties
                .AsNoTracking()
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Total = g.Count(),
                    Rented = g.Count(p => p.PropertyStatus == PropertyStatus.Rented),
                    Available = g.Count(p => p.PropertyStatus == PropertyStatus.Available),
                    PrevTotal = g.Count(p => p.CreatedAt < previousEnd),
                    MonthlyRevenue = g.Where(p => p.PropertyStatus == PropertyStatus.Rented)
                                      .Sum(p => (decimal?)p.MonthlyPrice) ?? 0m,
                    PreviousRevenue = g.Where(p => p.PropertyStatus == PropertyStatus.Rented && p.CreatedAt < previousEnd)
                                       .Sum(p => (decimal?)p.MonthlyPrice) ?? 0m
                })
                .FirstOrDefaultAsync(ct);

            var activeListings = propertyStats?.Total ?? 0;
            var rentedUnits = propertyStats?.Rented ?? 0;
            var availableUnits = propertyStats?.Available ?? 0;
            var prevActiveListings = propertyStats?.PrevTotal ?? 0;
            var monthlyRevenue = propertyStats?.MonthlyRevenue ?? 0m;
            var previousRevenue = propertyStats?.PreviousRevenue ?? 0m;

            // Appointments / viewings
            var appointmentStats = await _context.Appointments
                .AsNoTracking()
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Total = g.Count(),
                    Pending = g.Count(a => a.AppointmentStatus == AppointmentStatus.Pending)
                })
                .FirstOrDefaultAsync(ct);

            var totalAppointments = appointmentStats?.Total ?? 0;
            var pendingViewings = appointmentStats?.Pending ?? 0;

            var activeLeasesCount = rentedUnits;

            // Derived percentages
            var listingsChangePct = CalcChangePercent(activeListings, prevActiveListings);
            var occupancyRate = activeListings > 0
                ? Math.Round((decimal)rentedUnits / activeListings * 100m, 1)
                : 0m;
            var readyForViewingPct = activeListings > 0
                ? Math.Round((decimal)availableUnits / activeListings * 100m, 1)
                : 0m;
            var needsReviewPct = totalAppointments > 0
                ? Math.Round((decimal)pendingViewings / totalAppointments * 100m, 1)
                : 0m;
            var revenueChangePct = CalcChangePercent(monthlyRevenue, previousRevenue);

            var comparisonLabel = dateMode == DashboardDateModes.Month ? "Last Month" : "Previous Period";

            return new DashboardKpiStatsDto(
                ActiveListings: new StatMetricDto(activeListings, listingsChangePct, comparisonLabel),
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
            var occupancy = await _context.Properties
                .AsNoTracking()
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Total = g.Count(),
                    Available = g.Count(p => p.PropertyStatus == PropertyStatus.Available),
                    Rented = g.Count(p => p.PropertyStatus == PropertyStatus.Rented)
                })
                .FirstOrDefaultAsync(ct);

            var totalUnits = occupancy?.Total ?? 0;
            var availableUnits = occupancy?.Available ?? 0;
            var rentedUnits = occupancy?.Rented ?? 0;

            var availablePct = totalUnits > 0 ? Math.Round((decimal)availableUnits / totalUnits * 100m, 1) : 0m;
            var rentedPct = totalUnits > 0 ? Math.Round((decimal)rentedUnits / totalUnits * 100m, 1) : 0m;

            var occupancyMix = new OccupancyMixDto(totalUnits, availableUnits, rentedUnits, availablePct, rentedPct);

            // 2. Viewing Funnel
            var funnel = await _context.Appointments
                .AsNoTracking()
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Total = g.Count(),
                    Confirmed = g.Count(a => a.AppointmentStatus == AppointmentStatus.Confirmed),
                    Pending = g.Count(a => a.AppointmentStatus == AppointmentStatus.Pending),
                    Cancelled = g.Count(a => a.AppointmentStatus == AppointmentStatus.Cancelled)
                })
                .FirstOrDefaultAsync(ct);

            var totalDispatches = funnel?.Total ?? 0;
            var confirmed = funnel?.Confirmed ?? 0;
            var pending = funnel?.Pending ?? 0;
            var cancelled = funnel?.Cancelled ?? 0;

            var conversionRate = totalDispatches > 0
                ? Math.Round((decimal)confirmed / totalDispatches * 100m, 1)
                : 0m;

            var viewingFunnel = new ViewingFunnelDto(totalDispatches, confirmed, pending, cancelled, conversionRate);

            // 3. Revenue Trend (grouped by year/month in SQL within the requested range)
            var monthlyRows = await _context.Properties
                .AsNoTracking()
                .Where(p => p.PropertyStatus == PropertyStatus.Rented
                         && p.CreatedAt >= rangeStart
                         && p.CreatedAt < rangeEnd)
                .GroupBy(p => new { p.CreatedAt.Year, p.CreatedAt.Month })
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
            var periodSummaryLabel = dateMode switch
            {
                DashboardDateModes.Month => "1M Total",
                DashboardDateModes.HalfYear => "H1 Total",
                DashboardDateModes.Year => "1Y Total",
                DashboardDateModes.TwoYears => "2Y Total",
                _ => "Period Total"
            };
            var revenueTrend = new RevenueTrendDto(
                PeriodLabel: periodLabel,
                StartingAmount: startingAmount,
                LatestAmount: latestAmount,
                PeriodChangePercent: periodChangePct,
                PeriodSummaryLabel: periodSummaryLabel,
                Points: points
            );

            // 4. Territory Spread (Top 5)
            var topTerritories = (await _context.Properties
                .GroupBy(p => p.City)
                .Select(g => new { Territory = g.Key, PropertyCount = g.Count() })
                .OrderByDescending(x => x.PropertyCount)
                .Take(5)
                .ToListAsync(ct))
                .Select(x => new TerritorySpreadItemDto(x.Territory, x.PropertyCount))
                .ToList();

            var highestDemandNote = topTerritories.FirstOrDefault() is { } top
                ? $"Highest demand volume: {top.Territory}"
                : null;

            var territorySpread = new TerritorySpreadDto(5, topTerritories, highestDemandNote);

            return new DashboardGraphStatsDto(occupancyMix, viewingFunnel, revenueTrend, territorySpread);
        }

        public async Task<RecentViewingRequestsDto> GetRecentViewingRequestsAsync(
            int limit = 5,
            CancellationToken ct = default)
        {
            var safeLimit = Math.Clamp(limit, 1, 50);

            var totalCount = await _context.Appointments.CountAsync(ct);

            var actionRequiredCount = await _context.Appointments.CountAsync(
                a => a.AppointmentStatus == AppointmentStatus.Pending, ct);

            var rawItems = await _context.Appointments
                .AsNoTracking()
                .OrderByDescending(a => a.PreferredDate)
                .ThenByDescending(a => a.CreatedAt)
                .Take(safeLimit)
                .Select(a => new
                {
                    a.AppointmentId,
                    ClientName = a.Client.FullName,
                    ClientEmail = a.Client.Email,
                    a.PropertyId,
                    PropertyTitle = a.Property.Title,
                    a.Property.Neighborhood,
                    a.Property.City,
                    a.PreferredDate,
                    a.TimeSlot,
                    a.CreatedAt,
                    a.AppointmentStatus
                })
                .ToListAsync(ct);

            var items = rawItems.Select(a => new RecentViewingRequestsItemDto(
                a.AppointmentId,
                a.ClientName,
                a.ClientEmail,
                GetInitials(a.ClientName),
                a.PropertyId,
                a.PropertyTitle,
                string.IsNullOrWhiteSpace(a.Neighborhood)
                    ? a.City
                    : $"{a.Neighborhood}, {a.City}",
                a.PreferredDate,
                TimeOnly.TryParse(a.TimeSlot, out var slotTime)
                    ? slotTime
                    : TimeOnly.FromDateTime(a.CreatedAt),
                a.AppointmentStatus
            )).ToList();

            return new RecentViewingRequestsDto(
                ActionRequiredCount: actionRequiredCount,
                TotalCount: totalCount,
                ShownCount: items.Count,
                Items: items
            );
        }

        public async Task<NewlyListedDto> GetNewlyListingsAsync(
            int limit = 4,
            string regionLabel = "Cairo Metro",
            CancellationToken ct = default)
        {
            var safeLimit = Math.Clamp(limit, 1, 50);

            var totalInventoryCount = await _context.Properties.CountAsync(ct);
            var nowUtc = DateTimeOffset.UtcNow;

            var rawItems = await _context.Properties
                .AsNoTracking()
                .OrderByDescending(p => p.CreatedAt)
                .Take(safeLimit)
                .Select(p => new
                {
                    p.PropertyId,
                    p.Title,
                    p.City,
                    p.Neighborhood,
                    p.Bedrooms,
                    p.AreaSqm,
                    p.MonthlyPrice,
                    p.PropertyStatus,
                    p.CreatedAt,
                    p.ImgUrl
                })
                .ToListAsync(ct);

            var items = rawItems.Select(p =>
            {
                var listedAt = new DateTimeOffset(DateTime.SpecifyKind(p.CreatedAt, DateTimeKind.Utc));
                var elapsed = nowUtc - listedAt;
                var relativeLabel = elapsed.TotalMinutes < 1
                    ? "Just now"
                    : elapsed.TotalHours < 1
                        ? $"{(int)elapsed.TotalMinutes}m ago"
                        : elapsed.TotalDays < 1
                            ? $"{(int)elapsed.TotalHours}h ago"
                            : $"{(int)elapsed.TotalDays}d ago";

                return new NewlyListedItemDto(
                    p.PropertyId,
                    p.Title,
                    string.IsNullOrWhiteSpace(p.Neighborhood)
                        ? p.City
                        : $"{p.Neighborhood}, {p.City}",
                    p.Bedrooms,
                    (int)Math.Round(p.AreaSqm),
                    p.MonthlyPrice,
                    "EGP",
                    p.PropertyStatus,
                    listedAt,
                    relativeLabel,
                    string.IsNullOrWhiteSpace(p.ImgUrl) ? null : p.ImgUrl
                );
            }).ToList();

            return new NewlyListedDto(
                RegionLabel: regionLabel,
                TotalInventoryCount: totalInventoryCount,
                Items: items
            );
        }

        private static string GetInitials(string? fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                return string.Empty;

            var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length == 1
                ? parts[0][0].ToString().ToUpperInvariant()
                : $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[^1][0])}";
        }
    }


}