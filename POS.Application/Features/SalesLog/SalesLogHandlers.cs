using POS.Application.Abstractions;
using POS.Application.Abstractions.Persistence;
using POS.Application.Common;
using POS.Core.Contracts;
using POS.Core.Models;
using POS.Core.Services;

namespace POS.Application.Features.SalesLog;

public sealed record SalesLogSummary(
    decimal TotalRevenue,
    decimal CountedRevenue,
    int TotalQuantity,
    int CountedQuantity,
    int ExcludedCount,
    int AutoExcludedCount,
    int Days,
    int Items,
    decimal PosRevenue = 0m,
    int PosQuantity = 0,
    int PosOrderCount = 0,
    decimal ManualRawCost = 0m,
    int ManualCostMissingCount = 0);
public sealed record PosSalesLineDto(
    int OrderId, string SaleDate, string ItemName, int Quantity, decimal UnitPrice, decimal LineTotal, string PaymentMethod, decimal GrossLineTotal = 0m);
public sealed record SalesLogPageDto(
    IReadOnlyList<DailySaleEntry> Entries,
    SalesLogSummary Summary,
    IReadOnlyList<PosSalesLineDto> PosLines);
public sealed class GetSalesLogHandler(
    ISalesLogRepository repo,
    IOrderRepository orders,
    IOrderDetailRepository details,
    IRefundRepository refunds,
    IBusinessClock clock)
{
    public async Task<Result<SalesLogPageDto>> HandleAsync(string? from, string? to, CancellationToken ct = default)
    {
        var entries = await repo.GetDailySalesAsync(from, to, ct).ConfigureAwait(false);
        var counted = entries.Where(e => SalesLogPolicy.Counts(e.ReportMode, e.HasPosOrders)).ToList();
        var posLines = new List<PosSalesLineDto>();
        decimal posRevenue = 0m;
        var posOrders = 0;
        var detailsByOrder = (await details.GetAllAsync(ct).ConfigureAwait(false)).GroupBy(d => d.OrderId).ToDictionary(g => g.Key, g => g.ToList());
        var refundedByOrder = (await refunds.GetAllAsync(ct).ConfigureAwait(false)).GroupBy(r => r.OrderId).ToDictionary(g => g.Key, g => g.Sum(r => r.Amount));
        foreach (var order in await orders.GetAllAsync(ct).ConfigureAwait(false))
        {
            var local = POS.Core.Services.BusinessTime.FromUtc(order.CreatedAt, clock.TimeZone);
            var saleDate = POS.Core.Services.BusinessTime.DateKey(local);
            if (!string.IsNullOrWhiteSpace(from) && string.CompareOrdinal(saleDate, from.Trim()) < 0) continue;
            if (!string.IsNullOrWhiteSpace(to) && string.CompareOrdinal(saleDate, to.Trim()) > 0) continue;
            var refunded = refundedByOrder.GetValueOrDefault(order.Id);
            var orderNet = Math.Max(0m, order.TotalPrice - refunded);
            posRevenue += orderNet;
            posOrders++;
            var orderLines = detailsByOrder.GetValueOrDefault(order.Id) ?? new List<OrderDetail>();
            var grossSubtotal = orderLines.Sum(l => l.Quantity * l.Price);
            var allocated = 0m;
            for (var index = 0; index < orderLines.Count; index++)
            {
                var line = orderLines[index];
                var name = string.IsNullOrWhiteSpace(line.ItemName) ? $"Món #{line.MenuItemId}" : line.ItemName!.Trim();
                var gross = line.Quantity * line.Price;
                var net = index == orderLines.Count - 1
                    ? Math.Max(0m, orderNet - allocated)
                    : grossSubtotal > 0m ? Math.Round(gross * orderNet / grossSubtotal, 0, MidpointRounding.AwayFromZero) : 0m;
                allocated += net;
                posLines.Add(new PosSalesLineDto(order.Id, saleDate, name, line.Quantity, line.Price, net, order.PaymentMethod ?? "Cash", gross));
            }
        }
        var manualTotal = entries.Sum(e => e.LineTotal);
        var manualCounted = counted.Sum(e => e.LineTotal);
        var posQuantity = posLines.Sum(l => l.Quantity);
        var dates = entries.Select(e => e.SaleDate).Concat(posLines.Select(l => l.SaleDate)).Distinct().ToList();
        var items = entries.Select(e => e.ItemName).Concat(posLines.Select(l => l.ItemName)).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        var summary = new SalesLogSummary(
            manualTotal + posRevenue,
            manualCounted + posRevenue,
            counted.Sum(e => e.Quantity) + posQuantity,
            counted.Sum(e => e.Quantity) + posQuantity,
            entries.Count - counted.Count,
            entries.Count(e => SalesLogPolicy.NormalizeReportMode(e.ReportMode) == "auto" && !SalesLogPolicy.Counts(e.ReportMode, e.HasPosOrders)),
            dates.Count,
            items,
            posRevenue,
            posQuantity,
            posOrders,
            counted.Where(e => e.RawCostTotal.HasValue).Sum(e => e.RawCostTotal!.Value),
            counted.Count(e => !e.RawCostTotal.HasValue));
        return Result<SalesLogPageDto>.Success(new SalesLogPageDto(entries, summary, posLines));
    }
}
public sealed record SaveSalesLogRequest(
    int? Id,
    string? SaleDate,
    string? ItemName,
    int Quantity,
    decimal UnitPrice,
    string? Note,
    string? ReportMode);

public sealed class SaveSalesLogHandler(ISalesLogRepository repo, IMenuItemRepository menuItems, IRecipeCostService costService, IBusinessClock clock)
{
    public async Task<Result<int>> HandleAsync(SaveSalesLogRequest request, CancellationToken ct = default)
    {
        var date = string.IsNullOrWhiteSpace(request.SaleDate)
            ? clock.BusinessToday().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)
            : request.SaleDate.Trim();
        if (string.IsNullOrWhiteSpace(request.SaleDate) is false && !DateOnly.TryParseExact(date, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _))
            return Result<int>.Failure(new Error("validation", "Ngày bán không hợp lệ."));
        if (string.IsNullOrWhiteSpace(request.ItemName)) return Result<int>.Failure(new Error("validation", "Tên món không được trống."));
        if (request.Quantity <= 0) return Result<int>.Failure(new Error("validation", "Số lượng phải lớn hơn 0."));
        if (request.UnitPrice < 0) return Result<int>.Failure(new Error("validation", "Đơn giá không hợp lệ."));
        if (!SalesLogPolicy.IsValidReportMode(request.ReportMode))
            return Result<int>.Failure(new Error("validation", "Chế độ tính báo cáo không hợp lệ."));
        var itemName = request.ItemName.Trim();
        var existing = request.Id.HasValue
            ? (await repo.GetDailySalesAsync(null, null, ct).ConfigureAwait(false)).FirstOrDefault(e => e.Id == request.Id.Value)
            : null;
        decimal? unitCost = null;
        if (existing is not null && string.Equals(existing.ItemName?.Trim(), itemName, StringComparison.OrdinalIgnoreCase))
            unitCost = existing.UnitCost ?? (existing.RawCostTotal.HasValue && existing.Quantity > 0 ? existing.RawCostTotal.Value / existing.Quantity : null);
        if (unitCost is null) unitCost = await ResolveUnitCostAsync(itemName, ct).ConfigureAwait(false);
        var entry = new DailySaleEntry
        {
            Id = request.Id ?? 0,
            SaleDate = date,
            ItemName = itemName,
            Quantity = request.Quantity,
            UnitPrice = request.UnitPrice,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            ReportMode = SalesLogPolicy.NormalizeReportMode(request.ReportMode),
            UnitCost = unitCost,
            RawCostTotal = unitCost.HasValue ? unitCost.Value * request.Quantity : null,
            CostStatus = unitCost.HasValue ? "estimated" : "missing"
        };
        if (entry.Id == 0)
        {
            await repo.AddDailySaleAsync(entry, ct).ConfigureAwait(false);
        }
        else if (!await repo.UpdateDailySaleAsync(entry, ct).ConfigureAwait(false))
        {
            return Result<int>.Failure(new Error("not_found", "Không tìm thấy dòng bán hàng."));
        }
        return Result<int>.Success(entry.Id);
    }
    private async Task<decimal?> ResolveUnitCostAsync(string itemName, CancellationToken ct)
    {
        var menu = await menuItems.GetAllAsync(ct).ConfigureAwait(false);
        var item = menu.FirstOrDefault(m => string.Equals(m.Name?.Trim(), itemName.Trim(), StringComparison.OrdinalIgnoreCase));
        if (item is null) return null;
        if (item.CostOverride.HasValue) return item.CostOverride.Value;
        var costs = await costService.GetRecipeCostsAsync(ct).ConfigureAwait(false);
        var recipeCost = costs.FirstOrDefault(c => c.MenuItemId == item.Id);
        return recipeCost?.Complete == true ? recipeCost.TotalCost : null;
    }
}

public sealed class DeleteSalesLogHandler(ISalesLogRepository repo)
{
    public async Task<Result> HandleAsync(int id, CancellationToken ct = default)
    {
        var all = await repo.GetDailySalesAsync(null, null, ct).ConfigureAwait(false);
        if (all.All(e => e.Id != id)) return Result.Failure(new Error("not_found", "Không tìm thấy dòng bán hàng."));
        await repo.DeleteDailySaleAsync(id, ct).ConfigureAwait(false);
        return Result.Success();
    }
}
