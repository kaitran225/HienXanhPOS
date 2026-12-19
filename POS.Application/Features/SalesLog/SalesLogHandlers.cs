using POS.Application.Abstractions;
using POS.Application.Abstractions.Persistence;
using POS.Application.Common;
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
    int Items);

public sealed record SalesLogPageDto(IReadOnlyList<DailySaleEntry> Entries, SalesLogSummary Summary);

public sealed class GetSalesLogHandler(ISalesLogRepository repo)
{
    public async Task<Result<SalesLogPageDto>> HandleAsync(string? from, string? to, CancellationToken ct = default)
    {
        var entries = await repo.GetDailySalesAsync(from, to, ct).ConfigureAwait(false);
        var counted = entries.Where(e => SalesLogPolicy.Counts(e.ReportMode, e.HasPosOrders)).ToList();
        var summary = new SalesLogSummary(
            entries.Sum(e => e.LineTotal),
            counted.Sum(e => e.LineTotal),
            entries.Sum(e => e.Quantity),
            counted.Sum(e => e.Quantity),
            entries.Count - counted.Count,
            entries.Count(e => SalesLogPolicy.NormalizeReportMode(e.ReportMode) == "auto" && !SalesLogPolicy.Counts(e.ReportMode, e.HasPosOrders)),
            entries.Select(e => e.SaleDate).Distinct().Count(),
            entries.Select(e => e.ItemName).Distinct().Count());
        return Result<SalesLogPageDto>.Success(new SalesLogPageDto(entries, summary));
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

public sealed class SaveSalesLogHandler(ISalesLogRepository repo, IBusinessClock clock)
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
        var entry = new DailySaleEntry
        {
            Id = request.Id ?? 0,
            SaleDate = date,
            ItemName = request.ItemName.Trim(),
            Quantity = request.Quantity,
            UnitPrice = request.UnitPrice,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            ReportMode = SalesLogPolicy.NormalizeReportMode(request.ReportMode)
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
