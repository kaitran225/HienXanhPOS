namespace POS.Web.ViewModels;
public sealed class PagerModel
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public int TotalCount { get; init; }
    public string BaseUrl { get; init; } = "/";
    // Razor Pages reserves "page" as a route value; never use it as the pager query key.
    public string ParamName { get; init; } = "p";
    public string Label { get; init; } = "Phân trang";
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)Math.Max(1, PageSize)));
    public string UrlFor(int page)
    {
        var sep = BaseUrl.Contains('?') ? "&" : "?";
        return $"{BaseUrl}{sep}{ParamName}={Math.Clamp(page, 1, TotalPages)}";
    }
    public static (IReadOnlyList<T> Items, int Page, int TotalPages, int TotalCount) Slice<T>(IReadOnlyList<T> source, int requestedPage, int pageSize)
    {
        var totalPages = Math.Max(1, (int)Math.Ceiling(source.Count / (double)Math.Max(1, pageSize)));
        var page = Math.Clamp(requestedPage <= 0 ? 1 : requestedPage, 1, totalPages);
        var items = source.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return (items, page, totalPages, source.Count);
    }
}
