using POS.Core.Models;
namespace POS.Core.Contracts;
public interface IAnalyticsRepository
{
    Task<SalesSummaryDto> GetSalesSummaryAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<KeyValuePair<string, float>>> GetTopSellingAsync(DateTime from, DateTime to, int limit = 10, CancellationToken cancellationToken = default);
    /// <summary>Revenue per local hour (24 entries, index = hour 0-23) across the inclusive local date range.</summary>
    Task<IReadOnlyList<float>> GetSalesByHourAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SalesReportItem>> GetItemSalesAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SalesReportBreakdown>> GetPaymentMethodBreakdownAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SalesReportBreakdown>> GetServiceTypeBreakdownAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SalesDailyRevenue>> GetDailyPosSalesAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);
}
