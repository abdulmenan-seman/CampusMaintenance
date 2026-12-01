namespace FixMyCampus.Application.DTOs.Common;

public record PaginatedResponse<T>(
    IReadOnlyList<T> Items,
    int              TotalCount,
    int              Page,
    int              PageSize)
{
    public int  TotalPages   => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasNextPage  => Page < TotalPages;
    public bool HasPrevPage  => Page > 1;
}

