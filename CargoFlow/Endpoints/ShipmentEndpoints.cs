using System.Diagnostics;
using System.Linq.Expressions;
using System.Security.Claims;
using CargoFlow.Data;
using CargoFlow.Domain.Entities;
using CargoFlow.Domain.Enums;
using CargoFlow.Dtos;
using CargoFlow.Endpoints.Filters;
using CargoFlow.Extensions;
using CargoFlow.Helpers;
using CargoFlow.Services;
using CargoFlow.Services.ShipmentAssignmentServices;
using CargoFlow.Services.Shipments;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace CargoFlow.Endpoints;

public static class ShipmentEndpoints
{
    public static RouteGroupBuilder MapShipmentEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/", GetPaginatedShipments).AddEndpointFilter<ShipmentValidationFilter>();
        group.MapGet("/{id:int}", GetShipment).WithName(EndpointRouteNames.GetShipmentByIdRoute);
        group.MapPost("/", CreateShipment);
        group.MapPost("/{id:int}/open-for-offers", OpenForOffers);
        group.MapPost("/{id:int}/cancel", CancelShipment);
        group.MapPost("/{id:int}/start", StartShipment);
        group.MapPost("/{id:int}/deliver", DeliverShipment);
        // group.MapPatch("/{id:int}/status", TransitionShipmentStatus);
        group.MapGet("/{id:int}/status-history", GetShipmentStatusHistory);
        group.MapGet("/search", SearchShipments).AddEndpointFilter<ShipmentSearchFilter>();
        return group;
    }

    private static ShipmentDto ToDto(Shipment shipment)
    {
        return new(
            shipment.Id,
            shipment.CustomerId,
            shipment.PickupId,
            shipment.DestinationId,
            shipment.Weight,
            shipment.WeightTypeId,
            shipment.ShipmentStatusId,
            shipment.Description,
            shipment.CreatedAt
        );
    }

    private static async Task<Ok<PaginatedShipmentsDto>> GetPaginatedShipments(
        CargoFlowDbContext db,
        [AsParameters] GetPaginatedShipmentsRequestDto dto
    )
    {
        var query = dto.ToQuery();
        var (
            customerId,
            shipmentStatus,
            pickupAddress,
            destinationAddress,
            page,
            pageSize,
            sortBy,
            sortOrder
        ) = query;

        var shipments = db.Shipments.AsNoTracking();
        if (customerId is not null)
        {
            shipments = shipments.Where(s => s.CustomerId == customerId);
        }

        if (shipmentStatus is not null)
        {
            shipments = shipments.Where(s => s.ShipmentStatusId == shipmentStatus);
        }

        if (pickupAddress is not null)
        {
            shipments = shipments.Where(s => s.PickupId == pickupAddress);
        }

        if (destinationAddress is not null)
        {
            shipments = shipments.Where(s => s.DestinationId == destinationAddress);
        }

        // I have no 'CreatedAt' in my entity, I'll use 'Id' instead
        if (sortOrder == ShipmentSortDirection.Desc)
        {
            shipments = sortBy switch
            {
                ShipmentSortBy.Id => shipments.OrderByDescending(s => s.Id),
                _ => shipments.OrderByDescending(s => s.Weight).ThenBy(s => s.Id),
            };
        }
        else
        {
            shipments = sortBy switch
            {
                ShipmentSortBy.Id => shipments.OrderBy(s => s.Id),
                _ => shipments.OrderBy(s => s.Weight).ThenBy(s => s.Id),
            };
        }

        var totalCount = await shipments.CountAsync();
        var skip = (long)(page - 1) * pageSize;
        shipments = shipments.Skip((int)skip).Take(pageSize);

        var items = await shipments
            .Select(s => new ShipmentDto(
                s.Id,
                s.CustomerId,
                s.PickupId,
                s.DestinationId,
                s.Weight,
                s.WeightTypeId,
                s.ShipmentStatusId,
                s.Description,
                s.CreatedAt
            ))
            .ToListAsync();

        return TypedResults.Ok(new PaginatedShipmentsDto(items, page, pageSize, totalCount));
    }

    private static async Task<Ok<ShipmentDto>> GetShipment(
        int id,
        IShipmentService shipmentService,
        IShipmentAssignmentService shipmentAssignmentService,
        IAuthService authService,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    )
    {
        var (userType, userId) = authService.GetCurrentUser(user);

        if (userType is UserType.Company)
        {
            await shipmentAssignmentService.EnsureCompanyHasActiveAssignmentAsync(
                id,
                userId,
                cancellationToken
            );
        }

        var shipment = userType switch
        {
            UserType.Company => await shipmentService.GetShipmentAsync(id, cancellationToken),
            UserType.Customer => await shipmentService.GetCustomerShipmentAsync(
                id,
                userId,
                cancellationToken
            ),
            _ => throw new UnauthorizedAccessException($"Invalid user type '{userType}'"),
        };

        return TypedResults.Ok(ToDto(shipment));
    }

    private static async Task<CreatedAtRoute<ShipmentDto>> CreateShipment(
        CreateShipmentRequestDto dto,
        ClaimsPrincipal user,
        ICreateShipmentService createShipmentService,
        CancellationToken cancellationToken = default
    )
    {
        var shipment = await createShipmentService.ExecuteAsync(dto, user, cancellationToken);
        return TypedResults.CreatedAtRoute(
            value: ToDto(shipment),
            routeValues: new { shipment.Id },
            routeName: EndpointRouteNames.GetShipmentByIdRoute
        );
    }

    private static async Task<NoContent> OpenForOffers(
        int id,
        IOpenForOffersService openForOffersService,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    )
    {
        await openForOffersService.ExecuteAsync(id, user, cancellationToken);
        return TypedResults.NoContent();
    }

    private static async Task<NoContent> CancelShipment(
        int id,
        ClaimsPrincipal user,
        ICancelShipmentService cancelShipmentService,
        CancellationToken cancellationToken = default
    )
    {
        await cancelShipmentService.ExecuteAsync(id, user, cancellationToken);
        return TypedResults.NoContent();
    }

    public static async Task<NoContent> StartShipment(
        int id,
        IStartShipmentOrchestratorService startShipmentService,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    )
    {
        await startShipmentService.ExecuteAsync(id, user, cancellationToken);
        return TypedResults.NoContent();
    }

    public static async Task<NoContent> DeliverShipment(
        int id,
        IDeliverShipmentOrchestratorService deliverShipmentService,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    )
    {
        await deliverShipmentService.ExecuteAsync(id, user, cancellationToken);
        return TypedResults.NoContent();
    }

    private static async Task<Ok<List<ShipmentStatusHistoryDto>>> GetShipmentStatusHistory(
        int id,
        IShipmentService shipmentService,
        CancellationToken cancellationToken = default
    )
    {
        var histories = await shipmentService.GetShipmentStatusHistoryAsync(id, cancellationToken);
        return TypedResults.Ok(
            histories
                .Select(h => new ShipmentStatusHistoryDto(
                    h.ShipmentStatus.Name.ToString(),
                    h.DateTime.DateTime
                ))
                .ToList()
        );
    }

    private static async Task<
        Results<Ok<PaginatedResult<ShipmentDto>>, ProblemHttpResult>
    > SearchShipments(
        [AsParameters] ShipmentSearchRequestDto query,
        CargoFlowDbContext db,
        IRecipientsReferenceData recipientsReferenceData,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    )
    {
        var userId = recipientsReferenceData.GetRecipientId(user);
        if (userId is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "User Not Found",
                detail: "Couldn't find profile associated with current user"
            );
        }

        var userType = user.FindFirst("user_type")?.Value;

        if (string.IsNullOrWhiteSpace(userType))
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "User Type Not Found",
                detail: "Couldn't find user type"
            );
        }
        if (
            !Enum.TryParse<RecipientType>(userType, ignoreCase: true, out var recipientType)
            || !Enum.IsDefined(recipientType)
        )
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Unknown User Type",
                detail: "Couldn't recognize user type"
            );
        }

        var shipments = recipientType switch
        {
            RecipientType.Customer => db
                .Shipments.Where(s => s.CustomerId == userId)
                .AsNoTracking(),
            RecipientType.Company => db
                .Shipments.Where(s => s.ShipmentStatus.Name == ShipmentStatusName.OpenForOffers)
                .AsNoTracking(),
            _ => throw new UnreachableException($"Unhandled user type {userType}"),
        };

        var sortFields =
            query.SortBy?.Select(s => s.Value).ToArray() ?? [ShipmentSearchSortField.CreatedAt];
        var sortDirection = query.SortDirection?.Value ?? ShipmentSearchSortDirection.Descending;
        var status = query.Status?.Value;

        shipments = ApplySorting(shipments, sortFields, sortDirection);

        if (status is not null)
        {
            shipments = shipments.Where(s => s.ShipmentStatus.Name == status.Value);
        }

        if (query.CreatedFrom is { } from)
        {
            var start = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            shipments = shipments.Where(s => s.CreatedAt >= start);
        }
        if (query.CreatedTo is { } to)
        {
            var endExclusive = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            shipments = shipments.Where(s => s.CreatedAt < endExclusive);
        }
        if (query.Destination is { } destination)
        {
            shipments = shipments.Where(s => s.DestinationId == destination);
        }
        if (query.Origin is { } origin)
        {
            shipments = shipments.Where(s => s.PickupId == origin);
        }
        if (query.MinWeight is { } min)
        {
            shipments = shipments.Where(s => s.Weight >= min);
        }
        if (query.MaxWeight is { } max)
        {
            shipments = shipments.Where(s => s.Weight <= max);
        }
        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            shipments = shipments.Where(s =>
                EF.Functions.Like(s.Description, $"%{query.Keyword}%")
            );
        }

        var totalCount = await shipments.CountAsync(cancellationToken);
        var skip = (long)(query.Page - 1) * query.PageSize;
        var totalPages = (int)Math.Ceiling((double)totalCount / query.PageSize);
        shipments = shipments.Skip((int)skip).Take(query.PageSize);

        var items = await shipments
            .Select(s => new ShipmentDto(
                s.Id,
                s.CustomerId,
                s.PickupId,
                s.DestinationId,
                s.Weight,
                s.WeightTypeId,
                s.ShipmentStatusId,
                s.Description,
                s.CreatedAt
            ))
            .ToArrayAsync(cancellationToken);

        return TypedResults.Ok(
            new PaginatedResult<ShipmentDto>(
                items,
                query.Page,
                query.PageSize,
                totalCount,
                totalPages
            )
        );
    }

    private static IQueryable<Shipment> ApplySorting(
        IQueryable<Shipment> query,
        ShipmentSearchSortField[] sortFields,
        ShipmentSearchSortDirection sortDirection
    )
    {
        IOrderedQueryable<Shipment> ordered =
            sortFields.Length == 0
                ? query.OrderByDescending(s => s.CreatedAt)
                : ApplyRequestedSorts(query, sortFields, sortDirection);
        return ordered.ThenBy(o => o.Id);
    }

    private static IOrderedQueryable<Shipment> ApplyRequestedSorts(
        IQueryable<Shipment> query,
        ShipmentSearchSortField[] sortFields,
        ShipmentSearchSortDirection sortDirection
    )
    {
        IOrderedQueryable<Shipment>? ordered = null;

        foreach (var field in sortFields)
        {
            ordered = field switch
            {
                ShipmentSearchSortField.CreatedAt => ApplyKey(
                    query,
                    ordered,
                    s => s.CreatedAt,
                    sortDirection
                ),
                ShipmentSearchSortField.Destination => ApplyKey(
                    query,
                    ordered,
                    s => s.DestinationId,
                    sortDirection
                ),
                ShipmentSearchSortField.Origin => ApplyKey(
                    query,
                    ordered,
                    s => s.PickupId,
                    sortDirection
                ),
                ShipmentSearchSortField.Weight => ApplyKey(
                    query,
                    ordered,
                    s => s.Weight,
                    sortDirection
                ),
                _ => throw new ArgumentOutOfRangeException(
                    nameof(sortFields),
                    sortFields,
                    $"Unsupported sort field '{field}'"
                ),
            };
        }
        return ordered!;
    }

    private static IOrderedQueryable<Shipment> ApplyKey<TKey>(
        IQueryable<Shipment> source,
        IOrderedQueryable<Shipment>? ordered,
        Expression<Func<Shipment, TKey>> keySelector,
        ShipmentSearchSortDirection direction
    )
    {
        if (ordered is null)
        {
            return direction == ShipmentSearchSortDirection.Ascending
                ? source.OrderBy(keySelector)
                : source.OrderByDescending(keySelector);
        }

        return direction == ShipmentSearchSortDirection.Ascending
            ? ordered.ThenBy(keySelector)
            : ordered.ThenByDescending(keySelector);
    }
}
