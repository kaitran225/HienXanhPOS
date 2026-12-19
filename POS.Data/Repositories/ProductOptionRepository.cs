using System.Data.Common;
using POS.Core.Contracts;
using POS.Core.Models;
namespace POS.Data.Repositories;
public sealed class ProductOptionRepository : IProductOptionRepository
{
    private readonly IDbConnectionFactory _factory;
    public ProductOptionRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<IReadOnlyList<ProductOptionGroup>> GetOptionGroupsAsync(CancellationToken cancellationToken = default)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        return await LoadGroupsAsync(conn, "SELECT id, name, option_type FROM product_option_groups ORDER BY id", null, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<IReadOnlyList<ProductOptionGroup>> LoadGroupsAsync(
        DbConnection conn, string groupSql, int? menuItemId, CancellationToken cancellationToken)
    {
        var groups = new List<ProductOptionGroup>();
        await using (var cmd = conn.CreateTextCommand(groupSql))
        {
            if (menuItemId.HasValue) cmd.Parameters.AddWithValue("@Id", menuItemId.Value);
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                groups.Add(new ProductOptionGroup { Id = reader.GetInt32(0), Name = reader.GetString(1), OptionType = reader.GetString(2) });
        }
        var byId = groups.ToDictionary(g => g.Id);
        await using (var valueCmd = conn.CreateTextCommand(
            "SELECT id, option_group_id, name, extra_price, is_default FROM product_option_values ORDER BY option_group_id, id"))
        await using (var valueReader = await valueCmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await valueReader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var value = new ProductOptionValue
                {
                    Id = valueReader.GetInt32(0),
                    OptionGroupId = valueReader.GetInt32(1),
                    Name = valueReader.GetString(2),
                    ExtraPrice = valueReader.IsDBNull(3) ? null : valueReader.GetDecimal(3),
                    IsDefault = valueReader.GetInt32(4) != 0
                };
                if (byId.TryGetValue(value.OptionGroupId, out var group)) group.Values.Add(value);
            }
        }
        return groups;
    }

    public async Task<IReadOnlyDictionary<int, List<int>>> GetOptionGroupIdsByMenuItemAsync(CancellationToken cancellationToken = default)
    {
        var map = new Dictionary<int, List<int>>();
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("SELECT menu_item_id, option_group_id FROM menu_item_option_groups ORDER BY menu_item_id, option_group_id");
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var itemId = reader.GetInt32(0);
            if (!map.TryGetValue(itemId, out var groups))
                map[itemId] = groups = new List<int>();
            groups.Add(reader.GetInt32(1));
        }
        return map;
    }

}
