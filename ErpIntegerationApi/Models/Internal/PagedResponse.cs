namespace ErpIntegerationApi.Models.Internal;

public class PagedResponse<T>
{
    public IEnumerable<T> Items { get; set; } = [];

    public int Page { get; set; }

    public int PageSize { get; set; }

    public long TotalCount { get; set; }

    public long TotalPages { get; set; }

    public bool HasPreviousPage => Page > 1;

    public bool HasNextPage => Page < TotalPages;
}