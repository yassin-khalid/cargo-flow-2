using System.Diagnostics;
using System.Linq.Expressions;
using System.Security.Claims;
using CargoFlow.Data;
using CargoFlow.Domain;
using CargoFlow.Domain.Enums;
using CargoFlow.Dtos;
using CargoFlow.Endpoints.Filters;
using CargoFlow.Extensions;
using CargoFlow.Helpers;
using CargoFlow.Services;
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
        group.MapPatch("/{id:int}/status", TransitionShipmentStatus);
        group.MapGet("/{id:int}/status-history", GetShipmentStatusHistory);
        group.MapGet("/search", SearchShipments).AddEndpointFilter<ShipmentSearchFilter>();
        return group;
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
                s.ShipmentStatus.Name.ToString(),
                s.CreatedAt
            ))
            .ToListAsync();

        return TypedResults.Ok(new PaginatedShipmentsDto(items, page, pageSize, totalCount));
    }

    private static async Task<Results<Ok<ShipmentDto>, NotFound>> GetShipment(
        int id,
        CargoFlowDbContext db
    )
    {
        return await db
            .Shipments.AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new ShipmentDto(
                s.Id,
                s.CustomerId,
                s.PickupId,
                s.DestinationId,
                s.Weight,
                s.WeightTypeId,
                s.ShipmentStatusId,
                s.Description,
                s.ShipmentStatus.Name.ToString(),
                s.CreatedAt
            ))
            .FirstOrDefaultAsync() switch
        {
            { } dto => TypedResults.Ok(dto),
            _ => TypedResults.NotFound(),
        };
    }

    private static async Task<
        Results<CreatedAtRoute<ShipmentDto>, ValidationProblem, ProblemHttpResult>
    > CreateShipment(
        CargoFlowDbContext db,
        CreateShipmentRequestDto dto,
        IReferenceData referenceData,
        IRecipientsReferenceData recipientsReferenceData,
        ClaimsPrincipal user,
        TimeProvider timeProvider
    )
    {
        // var isCustomerExists = await db.Customers.AnyAsync(c => c.Id == dto.CustomerId);
        // if (!isCustomerExists)
        // {
        //     return HttpResultProblems.ValidationProblem("customer_id", ["customer_id not exists"]);
        // }

        var customerId = recipientsReferenceData.GetRecipientId(user);

        if (customerId == null)
        {
            return HttpResultProblems.ValidationProblem("customer_id", ["customer_id not exists"]);
        }

        var isPickupAddressExists = await db.Addresses.AnyAsync(a => a.Id == dto.PickupId);
        if (!isPickupAddressExists)
        {
            return HttpResultProblems.ValidationProblem("pickup_id", ["pickup_id not exists"]);
        }

        var isDestinationAddressExists = await db.Addresses.AnyAsync(a =>
            a.Id == dto.DestinationId
        );
        if (!isDestinationAddressExists)
        {
            return HttpResultProblems.ValidationProblem(
                "destination_id",
                ["destination_id not exists"]
            );
        }

        var isWeightTypeExists = await db.WeightTypes.AnyAsync(w => w.Id == dto.WeightTypeId);
        if (!isWeightTypeExists)
        {
            return HttpResultProblems.ValidationProblem(
                "weight_type_id",
                ["weight_type_id not exists"]
            );
        }

        var draftShipmentId = referenceData.GetShipmentStatusId(ShipmentStatusName.Draft);

        var shipment = new Shipment()
        {
            CustomerId = (int)customerId,
            DestinationId = dto.DestinationId,
            PickupId = dto.PickupId,
            WeightTypeId = dto.WeightTypeId,
            ShipmentStatusId = draftShipmentId,
            Weight = dto.Weight,
            CreatedAt = timeProvider.GetUtcNow(),
            Description = dto.Description,
            ShipmentStatusHistories =
            [
                new ShipmentStatusHistory()
                {
                    ShipmentStatusId = draftShipmentId,
                    DateTime = DateTime.UtcNow,
                },
            ],
        };

        db.Shipments.Add(shipment);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ExceptionsHelpers.IsForeignKeyViolation(ex, "FK_Shipments_Customers_CustomerId"))
        {
            return HttpResultProblems.ValidationProblem("customer_id", ["customer_id not exists"]);
        }
        catch (DbUpdateException ex)
            when (ExceptionsHelpers.IsForeignKeyViolation(ex, "FK_Shipments_Addresses_PickupId"))
        {
            return HttpResultProblems.ValidationProblem("pickup_id", ["pickup_id not exists"]);
        }
        catch (DbUpdateException ex)
            when (ExceptionsHelpers.IsForeignKeyViolation(
                    ex,
                    "FK_Shipments_Addresses_DestinationId"
                )
            )
        {
            return HttpResultProblems.ValidationProblem(
                "destination_id",
                ["destination_id not exists"]
            );
        }
        catch (DbUpdateException ex)
            when (ExceptionsHelpers.IsForeignKeyViolation(
                    ex,
                    "FK_Shipments_WeightTypes_WeightTypeId"
                )
            )
        {
            return HttpResultProblems.ValidationProblem(
                "weight_type_id",
                ["weight_type_id not exists"]
            );
        }

        return TypedResults.CreatedAtRoute(
            value: new ShipmentDto(
                shipment.Id,
                shipment.CustomerId,
                shipment.PickupId,
                shipment.DestinationId,
                shipment.Weight,
                shipment.WeightTypeId,
                shipment.ShipmentStatusId,
                shipment.Description,
                shipment.ShipmentStatus.Name.ToString(),
                shipment.CreatedAt
            ),
            routeName: EndpointRouteNames.GetShipmentByIdRoute,
            routeValues: new { id = shipment.Id }
        );
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> OpenForOffers(
        int id,
        CargoFlowDbContext db,
        IReferenceData referenceData,
        INotificationService notificationService
    )
    {
        var shipment = await db.Shipments.FirstOrDefaultAsync(s => s.Id == id);
        if (shipment is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Shipment Not Found",
                detail: $"shipment #{id} does not exists"
            );
        }

        var openForOffersStatusId = referenceData.GetShipmentStatusId(
            ShipmentStatusName.OpenForOffers
        );
        var draftStatusId = referenceData.GetShipmentStatusId(ShipmentStatusName.Draft);

        if (shipment.ShipmentStatusId == openForOffersStatusId)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Shipment Status Conflict",
                detail: $"Shipment #{id} is already opened for offers"
            );
        }

        if (shipment.ShipmentStatusId != draftStatusId)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Shipment Status Conflict",
                detail: $"Shipment #{id} is not Draft, only draft shipments can be opened for offers"
            );
        }

        shipment.ShipmentStatusId = openForOffersStatusId;

        var shipmentStatusHistory = new ShipmentStatusHistory()
        {
            ShipmentId = shipment.Id,
            ShipmentStatusId = openForOffersStatusId,
            DateTime = DateTime.UtcNow,
        };

        db.ShipmentStatusHistories.Add(shipmentStatusHistory);

        var notification = notificationService.CreateShipmentStatusChangedNotification(
            shipment,
            ShipmentStatusName.OpenForOffers
        );
        db.Notifications.Add(notification);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Concurrency Conflict",
                detail: $"Shipment #{id} was modified or opened for offers by another request"
            );
        }

        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> CancelShipment(
        int id,
        CargoFlowDbContext db,
        IReferenceData referenceData,
        INotificationService notificationService
    )
    {
        var shipment = await db.Shipments.FirstOrDefaultAsync(s => s.Id == id);
        if (shipment is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Shipment Not Found",
                detail: $"Shipment #{id} does not exist"
            );
        }

        var cancelledStatusId = referenceData.GetShipmentStatusId(ShipmentStatusName.Cancelled);

        if (shipment.ShipmentStatusId == cancelledStatusId)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Shipment Status Conflict",
                detail: $"Shipment #{id} already cancelled"
            );
        }

        var openStatusId = referenceData.GetShipmentStatusId(ShipmentStatusName.OpenForOffers);
        var draftStatusId = referenceData.GetShipmentStatusId(ShipmentStatusName.Draft);
        var receivedStatusId = referenceData.GetShipmentStatusId(ShipmentStatusName.OffersReceived);

        if (
            !new HashSet<int> { openStatusId, draftStatusId, receivedStatusId }.Contains(
                shipment.ShipmentStatusId
            )
        )
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Shipment Status Conflict",
                detail: $"Shipment #{id} has an invalid status, only 'Draft', 'Open for Offers' or 'Offers Received' shipment can be cancelled"
            );
        }

        shipment.ShipmentStatusId = cancelledStatusId;

        var notification = notificationService.CreateShipmentStatusChangedNotification(
            shipment,
            ShipmentStatusName.Cancelled
        );
        db.Notifications.Add(notification);

        var shipmentStatusHistory = new ShipmentStatusHistory()
        {
            ShipmentStatusId = cancelledStatusId,
            ShipmentId = shipment.Id,
            DateTime = DateTime.UtcNow,
        };

        db.ShipmentStatusHistories.Add(shipmentStatusHistory);
        try
        {
            await db.SaveChangesAsync();
            return TypedResults.NoContent();
        }
        catch (DbUpdateConcurrencyException)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Update Concurrency Conflict",
                detail: $"Shipment {id} has been modified by another concurrent request"
            );
        }
    }

    public static async Task<Results<NoContent, ProblemHttpResult>> StartShipment(
        int id,
        CargoFlowDbContext db,
        IReferenceData referenceData,
        INotificationService notificationService
    )
    {
        var shipment = await db.Shipments.FirstOrDefaultAsync(s => s.Id == id);
        if (shipment is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "No Shipment Found",
                detail: $"Shipment #{id} does not exist"
            );
        }

        var awardedStatusId = referenceData.GetShipmentStatusId(ShipmentStatusName.Awarded);

        if (shipment.ShipmentStatusId != awardedStatusId)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Shipment Status Conflict",
                detail: $"Shipment #{id} has invalid status, only 'Awarded' shipments can be started"
            );
        }

        var inTransitStatusId = referenceData.GetShipmentStatusId(ShipmentStatusName.InTransit);

        shipment.ShipmentStatusId = inTransitStatusId;

        var notification = notificationService.CreateShipmentStatusChangedNotification(
            shipment,
            ShipmentStatusName.InTransit
        );
        db.Notifications.Add(notification);

        var shipmentStatusHistory = new ShipmentStatusHistory()
        {
            ShipmentId = shipment.Id,
            ShipmentStatusId = inTransitStatusId,
            DateTime = DateTime.UtcNow,
        };
        db.ShipmentStatusHistories.Add(shipmentStatusHistory);

        try
        {
            await db.SaveChangesAsync();
            return TypedResults.NoContent();
        }
        catch (DbUpdateConcurrencyException)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Update Concurrency Exception",
                detail: $"Shipment #{id} was modified or started by another concurrent request"
            );
        }
    }

    public static async Task<Results<NoContent, ProblemHttpResult>> DeliverShipment(
        int id,
        CargoFlowDbContext db,
        IReferenceData referenceData,
        INotificationService notificationService
    )
    {
        var shipment = await db.Shipments.FirstOrDefaultAsync(s => s.Id == id);
        if (shipment is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Shipment Not Found",
                detail: $"Shipment #{id} does not exists"
            );
        }

        var inTransitStatusId = referenceData.GetShipmentStatusId(ShipmentStatusName.InTransit);
        if (shipment.ShipmentStatusId != inTransitStatusId)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Shipment Status Conflict",
                detail: $"Shipment #{id} has invalid status, only 'InTransit' shipments can be delivered"
            );
        }

        var deliveredStatusId = referenceData.GetShipmentStatusId(ShipmentStatusName.Delivered);

        shipment.ShipmentStatusId = deliveredStatusId;

        var notification = notificationService.CreateShipmentStatusChangedNotification(
            shipment,
            ShipmentStatusName.Delivered
        );
        db.Notifications.Add(notification);

        var shipmentStatusHistory = new ShipmentStatusHistory()
        {
            ShipmentId = shipment.Id,
            ShipmentStatusId = deliveredStatusId,
            DateTime = DateTime.UtcNow,
        };

        db.ShipmentStatusHistories.Add(shipmentStatusHistory);

        try
        {
            await db.SaveChangesAsync();
            return TypedResults.NoContent();
        }
        catch (DbUpdateConcurrencyException)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Update Concurrency Conflict",
                detail: $"Shipment {id} was modified or delivered by another concurrent request"
            );
        }
    }

    public static async Task<Results<NoContent, ProblemHttpResult>> TransitionShipmentStatus(
        int id,
        CargoFlowDbContext db,
        ShipmentStatusTransitionRequest body,
        INotificationService notificationService
    )
    {
        var shipment = await db
            .Shipments.Include(s => s.ShipmentStatus)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (shipment is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Shipment Not Found",
                detail: $"Shipment #{id} does not exist"
            );
        }

        var targetStatus = await db.ShipmentStatuses.FirstOrDefaultAsync(ss =>
            ss.Id == body.StatusId
        );
        if (targetStatus is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Shipment Status Not Found",
                detail: $"Shipment Status #{body.StatusId} does not exist"
            );
        }

        var allowedTransitions = ShipmentStatusTransitions.GetAllowedTransitions(
            shipment.ShipmentStatus.Name
        );
        if (allowedTransitions is { Count: 0 })
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid Transition Request",
                detail: $"Shipment #{id} has a '{shipment.ShipmentStatus.Name}' status and cannot be transitioned"
            );
        }

        var isTransitionAllowed = allowedTransitions.Contains(targetStatus.Name);

        if (!isTransitionAllowed)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Transition Not Allowed",
                detail: $"Shipment #{id} has a '{shipment.ShipmentStatus.Name}' status and cannot be transitioned to '{targetStatus.Name}' status"
            );
        }

        shipment.ShipmentStatusId = targetStatus.Id;

        var notification = notificationService.CreateShipmentStatusChangedNotification(
            shipment,
            targetStatus.Name
        );
        db.Notifications.Add(notification);

        var shipmentStatusHistory = new ShipmentStatusHistory()
        {
            ShipmentStatusId = targetStatus.Id,
            DateTime = DateTime.UtcNow,
            ShipmentId = shipment.Id,
        };

        db.ShipmentStatusHistories.Add(shipmentStatusHistory);

        try
        {
            await db.SaveChangesAsync();
            return TypedResults.NoContent();
        }
        catch (DbUpdateConcurrencyException)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Database Update Concurrency Conflict",
                detail: $"Shipment #{shipment.Id} status has been modified by another concurrent request"
            );
        }
    }

    private static async Task<
        Results<Ok<List<ShipmentStatusHistoryDto>>, ProblemHttpResult>
    > GetShipmentStatusHistory(int id, CargoFlowDbContext db)
    {
        var isShipmentExists = await db.Shipments.AnyAsync(s => s.Id == id);
        if (!isShipmentExists)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Shipment Not Found",
                detail: $"Shipment #{id} does not exist"
            );
        }

        var shipmentStatusHistories = await db
            .ShipmentStatusHistories.AsNoTracking()
            .Where(ssh => ssh.ShipmentId == id)
            .Select(ssh => new
            {
                ssh.Id,
                Status = ssh.ShipmentStatus.Name.ToString(),
                ssh.DateTime,
            })
            .OrderBy(ssh => ssh.DateTime)
            .ThenBy(ssh => ssh.Id)
            .ToListAsync();

        var shipmentStatusHistoryDtos = shipmentStatusHistories
            .Select(ssh => new ShipmentStatusHistoryDto(ssh.Status ?? "No Status", ssh.DateTime))
            .ToList();

        return TypedResults.Ok(shipmentStatusHistoryDtos);
    }

    private static async Task<
        Results<Ok<PaginatedResult<ShipmentDto>>, ProblemHttpResult>
    > SearchShipments(
        [AsParameters] ShipmentSearchRequestDto query,
        CargoFlowDbContext db,
        RecipientsReferenceData recipientsReferenceData,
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
                s.ShipmentStatus.Name.ToString(),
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
