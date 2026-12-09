namespace RecipeApi.Dtos;

// a page of results + paging info for the client
public record PagedResponse<T>(
    List<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);
