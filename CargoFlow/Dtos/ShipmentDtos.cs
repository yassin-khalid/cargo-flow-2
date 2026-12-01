using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using CargoFlow.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace CargoFlow.Dtos;

public enum ShipmentSortBy
{
    Weight,
    Id,
}

public enum ShipmentSortDirection
{
    Asc,
    Desc,
}

public record ShipmentDto(
    [property: JsonPropertyName("id")] int Id,
    [property: JsonPropertyName("customer_id")] int CustomerId,
    [property: JsonPropertyName("pickup_id")] int PickupId,
    [property: JsonPropertyName("destination_id")] int DestinationId,
    [property: JsonPropertyName("weight")] decimal Weight,
    [property: JsonPropertyName("weight_type_id")] int WeightTypeId,
    [property: JsonPropertyName("shipment_status_id")] int ShipmentStatusId,
    [property: JsonPropertyName("description")]
    [MaxLength(250, ErrorMessage = "Description must have 250 charachters maximum")]
        string Description,
    [property: JsonPropertyName("shipment_status_name")] string ShipmentStatusName,
    [property: JsonPropertyName("created_at")] DateTimeOffset CreatedAt
);

public record PaginatedShipmentsDto(
    [property: JsonPropertyName("items")] List<ShipmentDto> Items,
    [property: JsonPropertyName("page")] int Page,
    [property: JsonPropertyName("page_size")] int PageSize,
    [property: JsonPropertyName("total_count")] int TotalCount
);

public record GetShipmentQuery(
    int? CustomerId,
    int? ShipmentStatus,
    int? PickupAddress,
    int? DestinationAddress,
    int Page,
    int PageSize,
    ShipmentSortBy SortBy,
    ShipmentSortDirection SortOrder
);

public class GetPaginatedShipmentsRequestDto
{
    [FromQuery(Name = "customer_id")]
    public int? CustomerId { get; set; }

    [FromQuery(Name = "shipment_status")]
    public int? ShipmentStatus { get; set; }

    [FromQuery(Name = "pickup_address")]
    public int? PickupAddress { get; set; }

    [FromQuery(Name = "destination_address")]
    public int? DestinationAddress { get; set; }

    [FromQuery(Name = "page")]
    public int? Page { get; set; }

    [FromQuery(Name = "page_size")]
    public int? PageSize { get; set; }

    [FromQuery(Name = "sort_by")]
    public string? SortBy { get; set; }

    [FromQuery(Name = "sort_order")]
    public string? SortOrder { get; set; }
}

public record CreateShipmentRequestDto(
    // int CustomerId,
    int PickupId,
    int DestinationId,
    [Required]
    [Range(1, double.MaxValue, ErrorMessage = "Weight must be greater than zero")]
        decimal Weight,
    int WeightTypeId,
    [Required]
    [MaxLength(250, ErrorMessage = "Description must have 250 charachters maximum")]
        string Description
);

public record ShipmentStatusTransitionRequest(
    [property: JsonPropertyName(name: "status_id")] int StatusId
);

public record ShipmentStatusHistoryDto(
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("date_time")] DateTime DateTime
);

public record ShipmentSearchRequestDto(
    [FromQuery(Name = "keyword")] string? Keyword,
    [FromQuery(Name = "origin")] int? Origin,
    [FromQuery(Name = "destination")] int? Destination,
    [FromQuery(Name = "status")] ShipmentSearchStatusParam? Status,
    [FromQuery(Name = "min_weight")] decimal? MinWeight,
    [FromQuery(Name = "max_weight")] decimal? MaxWeight,
    [FromQuery(Name = "created_from")] DateOnly? CreatedFrom,
    [FromQuery(Name = "created_to")] DateOnly? CreatedTo,
    [FromQuery(Name = "sort_by")] ShipmentSearchSortFieldParam[]? SortBy,
    [FromQuery(Name = "sort_direction")] ShipmentSearchSortDirectionParam? SortDirection,
    [FromQuery(Name = "page")] int Page = 1,
    [FromQuery(Name = "page_size")] int PageSize = 20
);

public enum ShipmentSearchSortField
{
    CreatedAt,
    Weight,
    Destination,
    Origin,
}

public enum ShipmentSearchSortDirection
{
    Ascending,
    Descending,
}

public readonly record struct ShipmentSearchSortFieldParam(ShipmentSearchSortField Value)
    : IParsable<ShipmentSearchSortFieldParam>
{
    private static readonly Dictionary<string, ShipmentSearchSortField> Map = new(
        StringComparer.OrdinalIgnoreCase
    )
    {
        ["created_at"] = ShipmentSearchSortField.CreatedAt,
        ["weight"] = ShipmentSearchSortField.Weight,
        ["destination"] = ShipmentSearchSortField.Destination,
        ["origin"] = ShipmentSearchSortField.Origin,
    };

    public static ShipmentSearchSortFieldParam Parse(string s, IFormatProvider? provider)
    {
        return TryParse(s, provider, out var result)
            ? result
            : throw new FormatException($"Invalid sort field '{s}'");
    }

    public static bool TryParse(
        [NotNullWhen(true)] string? s,
        IFormatProvider? provider,
        [MaybeNullWhen(false)] out ShipmentSearchSortFieldParam result
    )
    {
        if (!string.IsNullOrWhiteSpace(s) && Map.TryGetValue(s, out var field))
        {
            result = new ShipmentSearchSortFieldParam(field);
            return true;
        }

        result = default;
        return false;
    }
}

public readonly record struct ShipmentSearchSortDirectionParam(ShipmentSearchSortDirection Value)
    : IParsable<ShipmentSearchSortDirectionParam>
{
    private static readonly Dictionary<string, ShipmentSearchSortDirection> Map = new(
        StringComparer.OrdinalIgnoreCase
    )
    {
        ["asc"] = ShipmentSearchSortDirectionOrDefault(ShipmentSearchSortDirection.Ascending),
        ["ascending"] = ShipmentSearchSortDirection.Ascending,
        ["desc"] = ShipmentSearchSortDirectionOrDefault(ShipmentSearchSortDirection.Descending),
        ["descending"] = ShipmentSearchSortDirection.Descending,
    };

    private static ShipmentSearchSortDirection ShipmentSearchSortDirectionOrDefault(
        ShipmentSearchSortDirection d
    ) => d;

    public static ShipmentSearchSortDirectionParam Parse(string s, IFormatProvider? provider)
    {
        return TryParse(s, provider, out var result)
            ? result
            : throw new FormatException($"Invalid sort direction '{s}'");
    }

    public static bool TryParse(
        [NotNullWhen(true)] string? s,
        IFormatProvider? provider,
        [MaybeNullWhen(false)] out ShipmentSearchSortDirectionParam result
    )
    {
        if (!string.IsNullOrWhiteSpace(s) && Map.TryGetValue(s, out var direction))
        {
            result = new ShipmentSearchSortDirectionParam(direction);
            return true;
        }
        result = default;
        return false;
    }
}

public readonly record struct ShipmentSearchStatusParam(ShipmentStatusName Value)
    : IParsable<ShipmentSearchStatusParam>
{
    private static readonly Dictionary<string, ShipmentStatusName> Map = new(
        StringComparer.OrdinalIgnoreCase
    )
    {
        ["draft"] = ShipmentStatusName.Draft,
        ["awarded"] = ShipmentStatusName.Awarded,
        ["offers_received"] = ShipmentStatusName.OffersReceived,
        ["open_for_offers"] = ShipmentStatusName.OpenForOffers,
        ["cancelled"] = ShipmentStatusName.Cancelled,
        ["completed"] = ShipmentStatusName.Completed,
        ["delivered"] = ShipmentStatusName.Delivered,
        ["in_transit"] = ShipmentStatusName.InTransit,
    };

    public static ShipmentSearchStatusParam Parse(string s, IFormatProvider? provider)
    {
        return TryParse(s, provider, out var result)
            ? result
            : throw new FormatException($"Invalid status name '{s}");
    }

    public static bool TryParse(
        [NotNullWhen(true)] string? s,
        IFormatProvider? provider,
        [MaybeNullWhen(false)] out ShipmentSearchStatusParam result
    )
    {
        if (!string.IsNullOrWhiteSpace(s) && Map.TryGetValue(s, out var statusName))
        {
            result = new ShipmentSearchStatusParam(statusName);
            return true;
        }
        result = default;
        return false;
    }
}
