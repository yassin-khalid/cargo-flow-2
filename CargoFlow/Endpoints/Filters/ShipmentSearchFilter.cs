using CargoFlow.Dtos;

namespace CargoFlow.Endpoints.Filters;

public sealed class ShipmentSearchFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next
    )
    {
        var query = context.Arguments.OfType<ShipmentSearchRequestDto>().FirstOrDefault();
        if (query is null)
        {
            return await next(context);
        }

        var errors = new Dictionary<string, string[]>();

        if (query.Page < 1)
        {
            errors[nameof(query.Page)] = ["Page must be at least 1"];
        }
        if (query.PageSize is < 1 or > 100)
        {
            errors[nameof(query.PageSize)] = ["PageSize must be between 1 and 100"];
        }
        if (query.SortBy is { Length: > 4 })
        {
            errors[nameof(query.SortBy)] = ["You can sort by at most 4 fields"];
        }
        if (query.SortBy is { Length: > 1 })
        {
            var duplicates = query
                .SortBy.Select(x => x.Value)
                .GroupBy(x => x)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key.ToString())
                .ToArray();

            if (duplicates is { Length: > 0 })
            {
                errors[nameof(query.SortBy)] =
                [
                    $"Duplicate sort fields: {string.Join(", ", duplicates)}",
                ];
            }
        }
        if (query.SortDirection is not null && query.SortBy is null or { Length: 0 })
        {
            errors[nameof(query.SortDirection)] =
            [
                "SortDirection requires at least one SortBy field",
            ];
        }

        if (query.MinWeight is { } min && query.MaxWeight is { } max && min > max)
        {
            errors[nameof(query.MinWeight)] =
            [
                "Min Weight must be less than or equal to Max Weight",
            ];
        }
        if (
            query.CreatedFrom is not null
            && query.CreatedTo is not null
            && query.CreatedFrom > query.CreatedTo
        )
        {
            errors[nameof(query.CreatedFrom)] = ["CreatedFrom must be on or before CreatedTo"];
        }

        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        return await next(context);
    }
}
