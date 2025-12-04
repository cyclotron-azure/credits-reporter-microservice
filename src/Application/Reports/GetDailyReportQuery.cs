using MediatR;

namespace Credits.Reporter.Application.Reports;

/// <summary>
/// Query to retrieve daily credit aggregation for a tenant.
/// </summary>
public class GetDailyReportQuery : IRequest<DailyReportResponse>
{
    public string TenantId { get; set; } = string.Empty;
    public DateTime Date { get; set; }
}

/// <summary>
/// Response DTO for daily reports.
/// </summary>
public class DailyReportResponse
{
    public string TenantId { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public decimal TotalCreditsUsed { get; set; }
    public int TransactionCount { get; set; }
    public List<TransactionSummary> Transactions { get; set; } = new();
}

/// <summary>
/// Summary of a transaction in the report.
/// </summary>
public class TransactionSummary
{
    public string Id { get; set; } = string.Empty;
    public string Operation { get; set; } = string.Empty;
    public decimal Credits { get; set; }
    public DateTime Timestamp { get; set; }
}
