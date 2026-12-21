using POS.Core.Models;

namespace POS.Core.Contracts;

public interface IOrderDetailRepository
{
    Task<IReadOnlyList<OrderDetail>> GetByOrderIdAsync(int orderId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrderDetail>> GetAllAsync(CancellationToken cancellationToken = default);


}
