using POS.Core.Models;

namespace POS.Core.Contracts;

public interface ISalesReportService
{
    /// <summary>
    /// One shared sales aggregation used by both the dashboard summary and the reports page.
    /// POS revenue comes from paid orders; Sổ bán hàng is a separate manual ledger.
    /// Dates are inclusive local calendar dates.
    /// </summary>
    Task<SalesReportResult> GetReportAsync(DateTime fromDate, DateTime toDate, CancellationToken cancellationToken = default);
}
