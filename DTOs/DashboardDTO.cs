public record StatMetricDto(
    decimal Value,
    decimal ChangePercent,
    string Label
);

public record MonthlyRevenueDto(
    decimal Amount,
    decimal ChangePercent,
    int ActiveLeasesCount
);

public record DashboardKpiStatsDto(
    StatMetricDto ActiveListings,
    StatMetricDto RentedUnits,
    StatMetricDto AvailableUnits,
    StatMetricDto PendingViewings,
    MonthlyRevenueDto MonthlyRevenue
);

public sealed record OccupancyMixDto(
    int TotalUnits,
    int AvailableUnits,
    int RentedUnits,
    decimal AvailablePercent,
    decimal RentedPercent
);

public sealed record ViewingFunnelDto(
    int TotalDispatches,
    int ConfirmedAppointments,
    int PendingAppointments,
    int CancelledAppointments,
    decimal ConversionRatePercent
);

public sealed record RevenueTrendPointDto(
    string Label,
    DateOnly MonthStart,
    decimal Revenue
);

public sealed record RevenueTrendDto(
    string PeriodLabel,
    decimal StartingAmount,
    decimal LatestAmount,
    decimal PeriodChangePercent,
    string PeriodSummaryLabel, // e.g. "H1 Total"
    IReadOnlyList<RevenueTrendPointDto> Points
);

public sealed record TerritorySpreadItemDto(
    string Territory,
    int PropertyCount
);

public sealed record TerritorySpreadDto(
    int TopLimit,
    IReadOnlyList<TerritorySpreadItemDto> Items, // preserves Top 5 order
    string? HighestDemandNote
);

public sealed record DashboardGraphStatsDto(
    OccupancyMixDto OccupancyMix,
    ViewingFunnelDto ViewingFunnel,
    RevenueTrendDto RevenueTrend,
    TerritorySpreadDto TerritorySpread
);