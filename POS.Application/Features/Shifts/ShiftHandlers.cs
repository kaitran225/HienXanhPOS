using POS.Application.Abstractions;
using POS.Application.Common;
using POS.Application.Security;
using POS.Core.Contracts;
using POS.Core.Models;

namespace POS.Application.Features.Shifts;

public sealed class GetCurrentShiftHandler(IShiftSessionRepository repo)
{
    public async Task<Result<ShiftSession?>> HandleAsync(string actorUsername, CancellationToken ct = default) =>
        Result<ShiftSession?>.Success(await repo.GetCurrentAsync(actorUsername, ct).ConfigureAwait(false));
}

public sealed class StartShiftHandler(IShiftSessionRepository repo)
{
    public async Task<Result<int>> HandleAsync(string actorUsername, decimal openingCash, CancellationToken ct = default)
    {
        if (openingCash < 0) return Result<int>.Failure(new Error("validation", "Tiền mặt đầu ca không được âm."));
        if (await repo.GetCurrentAsync(actorUsername, ct).ConfigureAwait(false) is not null)
            return Result<int>.Failure(new Error("conflict", "Ca làm việc đang mở."));
        var id = await repo.StartShiftAsync(actorUsername, openingCash, ct).ConfigureAwait(false);
        return Result<int>.Success(id);
    }
}

public sealed class EndShiftHandler(IShiftSessionRepository repo, IBusinessClock clock)
{
    public async Task<Result> HandleAsync(int shiftId, decimal closingCash, string actorUsername, string actorRole, CancellationToken ct = default)
    {
        if (closingCash < 0) return Result.Failure(new Error("validation", "Tiền mặt cuối ca không được âm."));
        var today = clock.BusinessToday().ToDateTime(TimeOnly.MinValue);
        var shifts = await repo.GetByDateAsync(today, ct).ConfigureAwait(false);
        var shift = shifts.FirstOrDefault(s => s.Id == shiftId);
        if (shift is null)
        {
            var current = await repo.GetCurrentAsync(actorUsername, ct).ConfigureAwait(false);
            if (current?.Id == shiftId) shift = current;
        }
        if (shift is null) return Result.Failure(new Error("not_found", "Không tìm thấy ca làm việc."));
        if (shift.EndAt.HasValue) return Result.Failure(new Error("already_closed", "Ca làm việc đã đóng."));
        if (!string.Equals(shift.Username, actorUsername, StringComparison.OrdinalIgnoreCase) &&
            actorRole is not (UserRole.Admin or UserRole.Manager))
            return Result.Failure(new Error("forbidden", "Bạn không thể đóng ca của người khác."));
        await repo.EndShiftAsync(shiftId, closingCash, ct).ConfigureAwait(false);
        return Result.Success();
    }
}
