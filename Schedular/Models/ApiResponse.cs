namespace Schedular.Models;

public record ApiResponse<T>
(
    bool Success,
    string Message,
    T? data,
    List<string>? Errors = null
);


public record PagedResult<T>(
    List<T> items, int TotalCount,int PageNumber,int PageSize)
{
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
}