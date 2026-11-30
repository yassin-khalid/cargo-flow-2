using System.Text.Json.Serialization;

namespace CargoFlow.Dtos;

public record PaginatedResult<T>(
    [property: JsonPropertyName("items")] T[] Items,
    [property: JsonPropertyName("page")] int Page,
    [property: JsonPropertyName("page_size")] int PageSize,
    [property: JsonPropertyName("total_count")] int TotalCount,
    [property: JsonPropertyName("total_pages")] int TotalPages
);
