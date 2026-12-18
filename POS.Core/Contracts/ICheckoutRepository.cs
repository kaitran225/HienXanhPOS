using POS.Core.Models;

namespace POS.Core.Contracts;

public interface ICheckoutRepository
{
    Task<CheckoutResult> CompleteSaleAsync(CheckoutRequest request, CancellationToken cancellationToken = default);
}
