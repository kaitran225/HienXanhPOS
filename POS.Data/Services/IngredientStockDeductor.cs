using POS.Core.Services;
using POS.Data.Persistence;

namespace POS.Data.Services;

/// <summary>Deducts ingredient batch remaining quantities (FIFO by expiry) after a successful checkout.</summary>
public static class IngredientStockDeductor
{
    private sealed class UnitGraph
    {
        private readonly Dictionary<string, List<(string To, decimal Factor)>> _edges = new(StringComparer.OrdinalIgnoreCase);
        public void Add(string from, string to, decimal factor)
        {
            from = Normalize(from); to = Normalize(to);
            if (from.Length == 0 || to.Length == 0 || from == to || factor <= 0) return;
            AddDirected(from, to, factor); AddDirected(to, from, 1m / factor);
        }
        private void AddDirected(string from, string to, decimal factor)
        {
            if (!_edges.TryGetValue(from, out var list)) _edges[from] = list = new List<(string, decimal)>();
            if (!list.Any(e => string.Equals(e.To, to, StringComparison.OrdinalIgnoreCase))) list.Add((to, factor));
        }
        public decimal? Factor(string from, string to)
        {
            from = Normalize(from); to = Normalize(to);
            if (from == to) return 1m;
            if (from.Length == 0 || to.Length == 0) return null;
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { from };
            var queue = new Queue<(string Unit, decimal Factor)>(); queue.Enqueue((from, 1m));
            while (queue.Count > 0)
            {
                var (unit, current) = queue.Dequeue();
                if (!_edges.TryGetValue(unit, out var next)) continue;
                foreach (var (target, factor) in next)
                {
                    if (!visited.Add(target)) continue;
                    var value = current * factor;
                    if (string.Equals(target, to, StringComparison.OrdinalIgnoreCase)) return value;
                    queue.Enqueue((target, value));
                }
            }
            return null;
        }
    }

    private static string Normalize(string? unit) => (unit ?? string.Empty).Trim().ToLowerInvariant();

    public static async Task DeductAsync(SqliteTransactionContext ctx, IReadOnlyDictionary<int, int> menuQty, string today, CancellationToken ct = default)
    {
        if (menuQty.Count == 0) return;
        var ingredientUnits = new Dictionary<int, string>();
        await using (var cmd = ctx.CreateCommand("SELECT id, COALESCE(unit, '') FROM ingredients"))
        await using (var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false))
            while (await reader.ReadAsync(ct).ConfigureAwait(false)) ingredientUnits[reader.GetInt32(0)] = reader.GetString(1).Trim();

        var ingredientEdges = new Dictionary<int, List<(string From, string To, decimal Factor)>>();
        await using (var cmd = ctx.CreateCommand("SELECT ingredient_id, from_unit, to_unit, factor FROM ingredient_conversions"))
        await using (var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false))
            while (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                var id = reader.GetInt32(0);
                if (!ingredientEdges.TryGetValue(id, out var list)) ingredientEdges[id] = list = new List<(string, string, decimal)>();
                list.Add((reader.GetString(1), reader.GetString(2), reader.GetDecimal(3)));
            }

        var graphs = new Dictionary<int, UnitGraph>();
        UnitGraph GraphFor(int ingredientId)
        {
            if (graphs.TryGetValue(ingredientId, out var existing)) return existing;
            var graph = new UnitGraph();
            foreach (var (from, to) in new[] { ("mg", "g"), ("kg", "g"), ("ml", "l") })
            {
                var f = StandardMeasurement.Factor(from, to);
                if (f.HasValue) graph.Add(from, to, f.Value);
            }
            if (ingredientEdges.TryGetValue(ingredientId, out var custom))
                foreach (var edge in custom) graph.Add(edge.From, edge.To, edge.Factor);
            graphs[ingredientId] = graph;
            return graph;
        }

        var required = new Dictionary<int, decimal>();
        await using (var cmd = ctx.CreateCommand(
            "SELECT r.menu_item_id, ri.ingredient_id, COALESCE(ri.quantity, 0), COALESCE(ri.unit, '') " +
            "FROM recipe_ingredients ri JOIN notebook_recipes r ON r.id = ri.recipe_id " +
            "WHERE r.menu_item_id IS NOT NULL AND ri.ingredient_id IS NOT NULL"))
        await using (var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                var menuId = reader.GetInt32(0);
                if (!menuQty.TryGetValue(menuId, out var sold) || sold <= 0) continue;
                var ingredientId = reader.GetInt32(1);
                var qty = reader.GetDecimal(2) * sold;
                var lineUnit = reader.GetString(3).Trim();
                if (qty <= 0 || !ingredientUnits.TryGetValue(ingredientId, out var baseUnit)) continue;
                decimal? requiredBase;
                if (baseUnit.Length == 0 || string.Equals(Normalize(lineUnit), Normalize(baseUnit), StringComparison.OrdinalIgnoreCase))
                    requiredBase = qty;
                else
                {
                    var factor = GraphFor(ingredientId).Factor(lineUnit, baseUnit);
                    requiredBase = factor.HasValue ? qty * factor.Value : null;
                }
                if (!requiredBase.HasValue) continue;
                required[ingredientId] = required.GetValueOrDefault(ingredientId) + requiredBase.Value;
            }
        }

        foreach (var (ingredientId, needBase) in required)
        {
            var remainingNeed = needBase;
            var baseUnit = ingredientUnits.TryGetValue(ingredientId, out var bu) ? bu.Trim() : string.Empty;
            var batches = new List<(int Id, string Unit, decimal Remaining)>();
            await using (var cmd = ctx.CreateCommand(
                "SELECT id, COALESCE(unit, ''), COALESCE(remaining_qty, quantity, 0) FROM ingredient_tracking " +
                "WHERE ingredient_id = @Id AND (finished_date IS NULL OR TRIM(finished_date) = '') " +
                "AND (expiry_date IS NULL OR TRIM(expiry_date) = '' OR expiry_date >= @Today) " +
                "ORDER BY (expiry_date IS NULL OR TRIM(expiry_date) = ''), expiry_date, COALESCE(purchase_date, ''), id"))
            {
                cmd.Parameters.AddWithValue("@Id", ingredientId);
                cmd.Parameters.AddWithValue("@Today", today);
                await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
                while (await reader.ReadAsync(ct).ConfigureAwait(false))
                    batches.Add((reader.GetInt32(0), reader.GetString(1).Trim(), reader.GetDecimal(2)));
            }
            foreach (var batch in batches)
            {
                if (remainingNeed <= 0 || batch.Remaining <= 0) break;
                decimal factor = 1m;
                if (baseUnit.Length > 0 && !string.Equals(Normalize(batch.Unit), Normalize(baseUnit), StringComparison.OrdinalIgnoreCase))
                {
                    var found = GraphFor(ingredientId).Factor(batch.Unit, baseUnit);
                    if (!found.HasValue) continue;
                    factor = found.Value;
                }
                var availableBase = batch.Remaining * factor;
                var consumedBase = Math.Min(availableBase, remainingNeed);
                var consumedUnit = consumedBase / factor;
                var newRemaining = Math.Max(0m, batch.Remaining - consumedUnit);
                await using var update = ctx.CreateCommand("UPDATE ingredient_tracking SET remaining_qty = @Remaining WHERE id = @Id");
                update.Parameters.AddWithValue("@Remaining", newRemaining);
                update.Parameters.AddWithValue("@Id", batch.Id);
                await update.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
                remainingNeed -= consumedBase;
            }
        }
    }
}
