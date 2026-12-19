using POS.Core.Models;

namespace POS.Core.Contracts;

public interface IProductOptionRepository
{
    Task<IReadOnlyList<ProductOptionGroup>> GetOptionGroupsAsync(CancellationToken cancellationToken = default);


    Task<IReadOnlyDictionary<int, List<int>>> GetOptionGroupIdsByMenuItemAsync(CancellationToken cancellationToken = default);


}
