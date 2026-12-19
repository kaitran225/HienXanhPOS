using System.Data.Common;
using POS.Data;
using POS.Core.Contracts;
using POS.Core.Models;

namespace POS.Data.Repositories;

public sealed class OrderDetailOptionRepository : IOrderDetailOptionRepository
{
    private readonly IDbConnectionFactory _factory;

    public OrderDetailOptionRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<IReadOnlyList<OrderDetailOption>> GetByOrderDetailIdAsync(int orderDetailId, CancellationToken cancellationToken = default)
    {
        var list = new List<OrderDetailOption>();
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var cmd = conn.CreateTextCommand("SELECT id, order_detail_id, option_type, option_value_id, note, option_label, option_value_label, extra_price FROM order_detail_options WHERE order_detail_id = @Id");
        cmd.Parameters.AddWithValue("@Id", orderDetailId);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            list.Add(new OrderDetailOption
            {
                Id = reader.GetInt32(0),
                OrderDetailId = reader.GetInt32(1),
                OptionType = reader.GetString(2),
                OptionValueId = reader.IsDBNull(3) ? null : reader.GetInt32(3),
                Note = reader.IsDBNull(4) ? null : reader.GetString(4),
                OptionLabel = reader.FieldCount > 5 && !reader.IsDBNull(5) ? reader.GetString(5) : null,
                OptionValueLabel = reader.FieldCount > 6 && !reader.IsDBNull(6) ? reader.GetString(6) : null,
                ExtraPrice = reader.FieldCount > 7 && !reader.IsDBNull(7) ? reader.GetDecimal(7) : null
            });
        return list;
    }

}
