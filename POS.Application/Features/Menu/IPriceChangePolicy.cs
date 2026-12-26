namespace POS.Application.Features.Menu;

public interface IPriceChangePolicy
{
    /// <summary>Returns true when changing an existing price is allowed at the current business time.</summary>
    bool CanChangePrice(out string message);
    string BusinessHoursLabel { get; }
}
