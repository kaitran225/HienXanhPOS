using System.Globalization;
using POS.Application.Abstractions;
using POS.Application.Abstractions.Persistence;
using POS.Application.Features.Menu;
using POS.Core.Contracts;

namespace POS.Data.Services;

public sealed class MenuStockEstimator(IDbConnectionFactory factory, IBusinessClock clock) : IMenuStockEstimator
{
    private sealed class UnitGraph
    {
        private readonly Dictionary<string, List<(string To, decimal Factor)>> _edges = new(StringComparer.OrdinalIgnoreCase);

        public void Add(string from, string to, decimal factor)
        {
            from = Normalize(from);
            to = Normalize(to);
            if (from.Length == 0 || to.Length == 0 || from == to || factor <= 0) return;
            AddDirected(from, to, factor);
            AddDirected(to, from, 1m / factor);
        }

        private void AddDirected(string from, string to, decimal factor)
        {
            if (!_edges.TryGetValue(from, out var list)) _edges[from] = list = new List<(string, decimal)>();
            if (!list.Any(e => string.Equals(e.To, to, StringComparison.OrdinalIgnoreCase))) list.Add((to, factor));
        }

        public decimal? Factor(string from, string to)
        {
            from = Normalize(from);
            to = Normalize(to);
            if (from == to) return 1m;
            if (from.Length == 0 || to.Length == 0) return null;
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { from };
            var queue = new Queue<(string Unit, decimal Factor)>();
            queue.Enqueue((from, 1m));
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

    private sealed record RecipeLine(int IngredientId, decimal Quantity, string Unit);
    private sealed record ConversionEdge(string From, string To, decimal Factor);

    public async Task<IReadOnlyDictionary<int, int>> EstimateAsync(CancellationToken ct = default)
    {
        var today = clock.BusinessToday().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync(ct).ConfigureAwait(false);

        var ingredientUnits = new Dictionary<int, string>();
        await using (var cmd = conn.CreateTextCommand("SELECT id, COALESCE(unit, '') FROM ingredients"))
        await using (var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(ct).ConfigureAwait(false))
                ingredientUnits[reader.GetInt32(0)] = reader.GetString(1).Trim();
        }

        var globalEdges = new List<ConversionEdge>();
        await using (var cmd = conn.CreateTextCommand("SELECT from_unit, to_unit, factor FROM unit_conversions"))
        await using (var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(ct).ConfigureAwait(false))
                globalEdges.Add(new ConversionEdge(reader.GetString(0), reader.GetString(1), reader.GetDecimal(2)));
        }

        var ingredientEdges = new Dictionary<int, List<ConversionEdge>>();
        await using (var cmd = conn.CreateTextCommand("SELECT ingredient_id, from_unit, to_unit, factor FROM ingredient_conversions"))
        await using (var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                var id = reader.GetInt32(0);
                if (!ingredientEdges.TryGetValue(id, out var list)) ingredientEdges[id] = list = new List<ConversionEdge>();
                list.Add(new ConversionEdge(reader.GetString(1), reader.GetString(2), reader.GetDecimal(3)));
            }
        }

        var graphs = new Dictionary<int, UnitGraph>();
        UnitGraph GraphFor(int ingredientId)
        {
            if (graphs.TryGetValue(ingredientId, out var existing)) return existing;
            var graph = new UnitGraph();
            foreach (var edge in globalEdges) graph.Add(edge.From, edge.To, edge.Factor);
            if (ingredientEdges.TryGetValue(ingredientId, out var custom))
                foreach (var edge in custom) graph.Add(edge.From, edge.To, edge.Factor);
            graphs[ingredientId] = graph;
            return graph;
        }

        var trackingTotals = new Dictionary<int, int>();
        var stockInBase = new Dictionary<int, decimal>();
        await using (var cmd = conn.CreateTextCommand(
            "SELECT ingredient_id, COALESCE(unit, ''), COALESCE(quantity, 0), COALESCE(expiry_date, ''), COALESCE(finished_date, '') " +
            "FROM ingredient_tracking WHERE ingredient_id IS NOT NULL"))
        await using (var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                var id = reader.GetInt32(0);
                var unit = reader.GetString(1);
                var quantity = reader.GetDecimal(2);
                var expiry = reader.GetString(3).Trim();
                var finished = reader.GetString(4).Trim();
                trackingTotals[id] = trackingTotals.GetValueOrDefault(id) + 1;
                var active = finished.Length == 0 && (expiry.Length == 0 || string.CompareOrdinal(expiry, today) >= 0);
                if (!active || quantity <= 0) continue;
                ingredientUnits.TryGetValue(id, out var baseUnit);
                baseUnit = (baseUnit ?? string.Empty).Trim();
                decimal baseQuantity;
                if (baseUnit.Length == 0 || string.Equals(Normalize(unit), Normalize(baseUnit), StringComparison.OrdinalIgnoreCase))
                    baseQuantity = quantity;
                else
                {
                    var factor = GraphFor(id).Factor(unit, baseUnit);
                    if (!factor.HasValue) continue;
                    baseQuantity = quantity * factor.Value;
                }
                stockInBase[id] = stockInBase.GetValueOrDefault(id) + baseQuantity;
            }
        }

        var linesByMenu = new Dictionary<int, List<RecipeLine>>();
        await using (var cmd = conn.CreateTextCommand(
            "SELECT r.menu_item_id, ri.ingredient_id, COALESCE(ri.quantity, 0), COALESCE(ri.unit, '') " +
            "FROM recipe_ingredients ri JOIN notebook_recipes r ON r.id = ri.recipe_id " +
            "WHERE r.menu_item_id IS NOT NULL AND ri.ingredient_id IS NOT NULL"))
        await using (var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                var menuId = reader.GetInt32(0);
                var line = new RecipeLine(reader.GetInt32(1), reader.GetDecimal(2), reader.GetString(3).Trim());
                if (!linesByMenu.TryGetValue(menuId, out var lines)) linesByMenu[menuId] = lines = new List<RecipeLine>();
                lines.Add(line);
            }
        }

        var result = new Dictionary<int, int>();
        foreach (var (menuItemId, lines) in linesByMenu)
        {
            var requiredByIngredient = new Dictionary<int, decimal>();
            foreach (var line in lines)
            {
                if (line.Quantity <= 0) continue;
                if (!ingredientUnits.TryGetValue(line.IngredientId, out var baseUnit)) continue;
                if (!trackingTotals.TryGetValue(line.IngredientId, out var tracked) || tracked == 0) continue;
                baseUnit = baseUnit.Trim();
                decimal? required;
                if (baseUnit.Length == 0 || string.Equals(Normalize(line.Unit), Normalize(baseUnit), StringComparison.OrdinalIgnoreCase))
                    required = line.Quantity;
                else
                {
                    var factor = GraphFor(line.IngredientId).Factor(line.Unit, baseUnit);
                    required = factor.HasValue ? line.Quantity * factor.Value : null;
                }
                if (!required.HasValue || required.Value <= 0) continue;
                requiredByIngredient[line.IngredientId] = requiredByIngredient.GetValueOrDefault(line.IngredientId) + required.Value;
            }
            if (requiredByIngredient.Count == 0) continue;
            var estimate = int.MaxValue;
            foreach (var (ingredientId, required) in requiredByIngredient)
            {
                var available = stockInBase.GetValueOrDefault(ingredientId);
                var servings = available <= 0 || required <= 0 ? 0 : (int)Math.Floor(available / required);
                if (servings < estimate) estimate = servings;
                if (estimate == 0) break;
            }
            if (estimate != int.MaxValue) result[menuItemId] = Math.Max(0, estimate);
        }
        return result;
    }

    private static string Normalize(string? unit) => (unit ?? string.Empty).Trim().ToLowerInvariant();
}
