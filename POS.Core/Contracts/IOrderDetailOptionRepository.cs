using POS.Core.Models;

namespace POS.Core.Contracts;

public interface IOrderDetailOptionRepository
{
    Task<IReadOnlyList<OrderDetailOption>> GetByOrderDetailIdAsync(int orderDetailId, CancellationToken cancellationToken = default);


}
