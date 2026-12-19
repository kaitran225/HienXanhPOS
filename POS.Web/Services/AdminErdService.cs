using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using POS.Application.Features.Admin;

namespace POS.Web.Services;

public sealed record AdminErdResult(string Svg, int TableCount, int EdgeCount, DateTime GeneratedAt, bool FromCache);

public sealed class AdminErdService(AdminQueryService queryService, IWebHostEnvironment env, ILogger<AdminErdService> logger)
{
    private sealed record CacheEntry(string Hash, string Svg, DateTime GeneratedAt);
    private sealed record Node(AdminSchemaTable Table, double X, double Y, double W, double H);
    private sealed record Edge(string From, string FromColumn, string To, string ToColumn);

    private const double NodeWidth = 180, HeadHeight = 26, RowHeight = 15, PaddingBottom = 8, ColumnGap = 96, RowGap = 22, Margin = 18;

    private readonly object _gate = new();
    private CacheEntry? _memory;
    private string CachePath => Path.Combine(env.ContentRootPath, "data", "admin-erd-cache.json");

    public async Task EnsureAsync(CancellationToken ct = default)
    {
        try
        {
            var result = await queryService.GetSchemaAsync(ct).ConfigureAwait(false);
            if (result.IsSuccess && result.Value is { Count: > 0 } tables) GetErd(tables);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not pre-build admin ERD");
        }
    }

    public AdminErdResult GetErd(IReadOnlyList<AdminSchemaTable> tables)
    {
        var hash = ComputeHash(tables);
        lock (_gate)
        {
            var cached = _memory ?? TryReadDisk();
            if (cached is not null && cached.Hash == hash && cached.Svg.Length > 0)
            {
                _memory = cached;
                return new AdminErdResult(cached.Svg, tables.Count, CountEdges(tables), cached.GeneratedAt, true);
            }
            var edges = CollectEdges(tables);
            var svg = BuildSvg(tables, edges);
            var entry = new CacheEntry(hash, svg, DateTime.UtcNow);
            _memory = entry;
            TryWriteDisk(entry);
            return new AdminErdResult(svg, tables.Count, edges.Count, entry.GeneratedAt, false);
        }
    }

    private static string ComputeHash(IReadOnlyList<AdminSchemaTable> tables)
    {
        var sb = new StringBuilder();
        foreach (var t in tables.OrderBy(t => t.Name, StringComparer.Ordinal))
        {
            sb.Append(t.Name).Append('(').Append(string.Join(',', t.Columns)).Append(")[");
            foreach (var fk in (t.ForeignKeys ?? Array.Empty<AdminForeignKey>()).OrderBy(f => f.FromColumn, StringComparer.Ordinal))
                sb.Append(fk.FromColumn).Append('>').Append(fk.ToTable).Append('.').Append(fk.ToColumn).Append(';');
            sb.Append("]\n");
        }
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())));
    }

    private static List<Edge> CollectEdges(IReadOnlyList<AdminSchemaTable> tables)
    {
        var known = new HashSet<string>(tables.Select(t => t.Name), StringComparer.Ordinal);
        var edges = new List<Edge>();
        foreach (var t in tables)
        {
            foreach (var fk in t.ForeignKeys ?? Array.Empty<AdminForeignKey>())
            {
                if (string.Equals(fk.ToTable, t.Name, StringComparison.Ordinal) || !known.Contains(fk.ToTable)) continue;
                edges.Add(new Edge(t.Name, fk.FromColumn, fk.ToTable, fk.ToColumn));
            }
        }
        return edges;
    }

    private static int CountEdges(IReadOnlyList<AdminSchemaTable> tables) => CollectEdges(tables).Count;

    private static string BuildSvg(IReadOnlyList<AdminSchemaTable> tables, List<Edge> edges)
    {
        var memo = new Dictionary<string, int>(StringComparer.Ordinal);
        int DepthOf(string name, HashSet<string> stack)
        {
            if (memo.TryGetValue(name, out var known)) return known;
            if (!stack.Add(name)) return 0;
            var depth = 0;
            foreach (var edge in edges)
                if (edge.From == name) depth = Math.Max(depth, DepthOf(edge.To, stack) + 1);
            stack.Remove(name);
            memo[name] = depth;
            return depth;
        }

        var layers = new Dictionary<int, List<AdminSchemaTable>>();
        foreach (var t in tables)
        {
            var depth = DepthOf(t.Name, new HashSet<string>(StringComparer.Ordinal));
            if (!layers.TryGetValue(depth, out var list)) layers[depth] = list = new List<AdminSchemaTable>();
            list.Add(t);
        }
        var orderedLayers = layers.Keys.OrderBy(k => k).ToList();
        var nodes = new Dictionary<string, Node>(StringComparer.Ordinal);
        double maxY = Margin;
        for (var colIdx = 0; colIdx < orderedLayers.Count; colIdx++)
        {
            var list = layers[orderedLayers[colIdx]].OrderBy(t => t.Name, StringComparer.Ordinal).ToList();
            double y = Margin;
            foreach (var t in list)
            {
                var h = HeadHeight + t.Columns.Count * RowHeight + PaddingBottom;
                nodes[t.Name] = new Node(t, Margin + colIdx * (NodeWidth + ColumnGap), y, NodeWidth, h);
                y += h + RowGap;
            }
            maxY = Math.Max(maxY, y - RowGap + Margin);
        }
        var maxX = Margin + orderedLayers.Count * (NodeWidth + ColumnGap) - ColumnGap + Margin;

        double ColumnY(Node node, string? column)
        {
            var idx = 0;
            for (var i = 0; i < node.Table.Columns.Count; i++)
            {
                if (string.Equals(node.Table.Columns[i], column, StringComparison.OrdinalIgnoreCase)) { idx = i; break; }
            }
            return node.Y + HeadHeight + idx * RowHeight + RowHeight / 2;
        }

        var svg = new StringBuilder();
        svg.Append("<svg class=\"erd-svg\" xmlns=\"http://www.w3.org/2000/svg\" width=\"").Append(F(maxX))
            .Append("\" height=\"").Append(F(maxY)).Append("\" viewBox=\"0 0 ").Append(F(maxX)).Append(' ').Append(F(maxY))
            .Append("\" role=\"img\" aria-label=\"Sơ đồ quan hệ dữ liệu\">\n")
            .Append("  <defs>\n")
            .Append("    <marker id=\"erd-arrow\" viewBox=\"0 0 10 10\" refX=\"9\" refY=\"5\" markerWidth=\"7\" markerHeight=\"7\" orient=\"auto-start-reverse\">\n")
            .Append("      <path d=\"M 0 0 L 10 5 L 0 10 z\" class=\"erd-arrow-head\"></path>\n")
            .Append("    </marker>\n  </defs>\n  <g class=\"erd-edges\">\n");
        foreach (var edge in edges)
        {
            if (!nodes.TryGetValue(edge.From, out var child) || !nodes.TryGetValue(edge.To, out var parent)) continue;
            var x1 = child.X;
            var y1 = ColumnY(child, edge.FromColumn);
            var x2 = parent.X + parent.W;
            var y2 = ColumnY(parent, edge.ToColumn);
            var bend = Math.Max(30, Math.Abs(x1 - x2) * 0.38);
            var d = $"M {F(x1)} {F(y1)} C {F(x1 - bend)} {F(y1)}, {F(x2 + bend)} {F(y2)}, {F(x2)} {F(y2)}";
            svg.Append("    <path class=\"erd-edge\" d=\"").Append(d).Append("\" marker-end=\"url(#erd-arrow)\"><title>")
                .Append(Esc(edge.From)).Append('.').Append(Esc(edge.FromColumn)).Append(" → ")
                .Append(Esc(edge.To)).Append('.').Append(Esc(edge.ToColumn)).Append("</title></path>\n");
        }
        svg.Append("  </g>\n  <g class=\"erd-nodes\">\n");
        foreach (var node in nodes.Values)
        {
            var fkColumns = new HashSet<string>(edges.Where(e => e.From == node.Table.Name).Select(e => e.FromColumn), StringComparer.OrdinalIgnoreCase);
            svg.Append("    <g class=\"erd-node\" data-query-table=\"").Append(Esc(node.Table.Name)).Append("\">\n")
                .Append("      <title>").Append(Esc(node.Table.Name)).Append(": ").Append(Esc(string.Join(", ", node.Table.Columns))).Append("</title>\n")
                .Append("      <rect class=\"erd-box\" x=\"").Append(F(node.X)).Append("\" y=\"").Append(F(node.Y))
                .Append("\" width=\"").Append(F(node.W)).Append("\" height=\"").Append(F(node.H)).Append("\" rx=\"12\"></rect>\n")
                .Append("      <path class=\"erd-head\" d=\"M ").Append(F(node.X)).Append(' ').Append(F(node.Y + HeadHeight))
                .Append(" L ").Append(F(node.X)).Append(' ').Append(F(node.Y + 12))
                .Append(" Q ").Append(F(node.X)).Append(' ').Append(F(node.Y)).Append(' ').Append(F(node.X + 12)).Append(' ').Append(F(node.Y))
                .Append(" L ").Append(F(node.X + node.W - 12)).Append(' ').Append(F(node.Y))
                .Append(" Q ").Append(F(node.X + node.W)).Append(' ').Append(F(node.Y)).Append(' ').Append(F(node.X + node.W)).Append(' ').Append(F(node.Y + 12))
                .Append(" L ").Append(F(node.X + node.W)).Append(' ').Append(F(node.Y + HeadHeight)).Append(" Z\"></path>\n")
                .Append("      <text x=\"").Append(F(node.X + 12)).Append("\" y=\"").Append(F(node.Y + 17)).Append("\" class=\"erd-title\">")
                .Append(Esc(node.Table.Name)).Append("</text>\n");
            for (var i = 0; i < node.Table.Columns.Count; i++)
            {
                var col = node.Table.Columns[i];
                var y = node.Y + HeadHeight + i * RowHeight + 11;
                svg.Append("      <text x=\"").Append(F(node.X + 12)).Append("\" y=\"").Append(F(y)).Append("\" class=\"erd-col")
                    .Append(fkColumns.Contains(col) ? " erd-col-fk" : string.Empty).Append("\">").Append(Esc(col)).Append("</text>\n");
            }
            svg.Append("    </g>\n");
        }
        svg.Append("  </g>\n</svg>");
        return svg.ToString();
    }

    private static string F(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    private static string Esc(string value) => System.Net.WebUtility.HtmlEncode(value);

    private CacheEntry? TryReadDisk()
    {
        try
        {
            if (!File.Exists(CachePath)) return null;
            return JsonSerializer.Deserialize<CacheEntry>(File.ReadAllText(CachePath), new JsonSerializerOptions(JsonSerializerDefaults.Web));
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Ignoring unreadable admin ERD cache");
            return null;
        }
    }

    private void TryWriteDisk(CacheEntry entry)
    {
        try
        {
            var dir = Path.GetDirectoryName(CachePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(CachePath, JsonSerializer.Serialize(entry, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Could not persist admin ERD cache");
        }
    }
}
