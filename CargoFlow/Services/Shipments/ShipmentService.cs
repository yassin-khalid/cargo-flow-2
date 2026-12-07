// using CargoFlow.Data;
// using CargoFlow.Domain.Entities;
// using CargoFlow.Dtos;
// using CargoFlow.Helpers;
// using Microsoft.EntityFrameworkCore;
//
// namespace CargoFlow.Services;
//
// public interface IShipmentService
// {
//     Task<Shipment> GetCustomerShipmentAsync(
//         int id,
//         int customerId,
//         CancellationToken cancellationToken = default
//     );
//     Task<Shipment> GetShipmentAsync(int id, CancellationToken cancellationToken = default);
//     Task<Shipment> CreateShipmentAsync(
//         int customerId,
//         CreateShipmentRequestDto dto,
//         int shipmentStatusId,
//         CancellationToken cancellationToken = default
//     );
//     Task EnsureShipmentExistsAsync(int id, CancellationToken cancellationToken = default);
//     Task EnsureAvailabeForOffersAsync(int id, CancellationToken cancellationToken = default);
//     void EnsureAvailabeForOffers(Shipment shipment);
//     Task EnsureAwardedToCompanyAsync(
//         int id,
//         int companyId,
//         CancellationToken cancellationToken = default
//     );
//     Task<Shipment> GetCompanyShipmentAsync(
//         int id,
//         int companyId,
//         CancellationToken cancellationToken = default
//     );
//     Task<List<ShipmentStatusHistory>> GetShipmentStatusHistoryAsync(
//         int id,
//         CancellationToken cancellationToken = default
//     );
//     Task ChangeShipmentStatusAsync(
//         int id,
//         ShipmentStatus targetStatus,
//         CancellationToken cancellationToken = default
//     );
//     Task EnsureAvailableForAssignmentAsync(int id, CancellationToken cancellationToken = default);
//     Task EnsureBelongsToCustomerAsync(
//         int id,
//         int customerId,
//         CancellationToken cancellationToken = default
//     );
//     Task AcceptOfferAsync(
//         int id,
//         Offer winningOffer,
//         int rejectedStateId,
//         int acceptedStateId,
//         int awardedStatusId,
//         CancellationToken cancellationToken = default
//     );
// }
//
// public class ShipmentService(CargoFlowDbContext db, TimeProvider timeProvider) : IShipmentService
// {
//     public async Task ChangeShipmentStatusAsync(
//         int id,
//         ShipmentStatus targetStatus,
//         CancellationToken cancellationToken = default
//     )
//     {
//         var shipment =
//             await db.Shipments.FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
//             ?? throw new KeyNotFoundException($"Shipment {id} not found");
//         if (!shipment.ShipmentStatus.Name.CanBeTransitionTo(targetStatus.Name))
//         {
//             throw new InvalidOperationException(
//                 $"Shipment Status '{shipment.ShipmentStatus.Name}' can not be changed to '{targetStatus.Name}'"
//             );
//         }
//         shipment.ShipmentStatusId = targetStatus.Id;
//         await db.SaveChangesAsync(cancellationToken);
//     }
//
//     public async Task<Shipment> CreateShipmentAsync(
//         int customerId,
//         CreateShipmentRequestDto dto,
//         int shipmentStatusId,
//         CancellationToken cancellationToken = default
//     )
//     {
//         var shipment = new Shipment()
//         {
//             CustomerId = customerId,
//             DestinationId = dto.DestinationId,
//             PickupId = dto.PickupId,
//             WeightTypeId = dto.WeightTypeId,
//             ShipmentStatusId = shipmentStatusId,
//             Weight = dto.Weight,
//             Description = dto.Description,
//             CreatedAt = timeProvider.GetUtcNow(),
//         };
//
//         db.Shipments.Add(shipment);
//         await db.SaveChangesAsync(cancellationToken);
//         return shipment;
//     }
//
//     public async Task EnsureAvailableForAssignmentAsync(
//         int id,
//         CancellationToken cancellationToken = default
//     )
//     {
//         var notAvailable = await db.ShipmentAssignments.AnyAsync(
//             a => a.ShipmentId == id && ShipmentAssignmentStatuses.IsActive(a.Status),
//             cancellationToken
//         );
//
//         if (notAvailable)
//         {
//             throw new InvalidOperationException($"Shipment {id} already has an active assignment");
//         }
//     }
//
//     public async Task EnsureBelongsToCustomerAsync(
//         int id,
//         int customerId,
//         CancellationToken cancellationToken = default
//     )
//     {
//         var exists = await db.Shipments.AnyAsync(
//             s => s.Id == id && s.CustomerId == customerId,
//             cancellationToken
//         );
//
//         if (!exists)
//         {
//             throw new UnauthorizedAccessException(
//                 $"Shipment {id} does not belong to Customer {customerId}"
//             );
//         }
//     }
//
//     public async Task EnsureShipmentExistsAsync(
//         int id,
//         CancellationToken cancellationToken = default
//     )
//     {
//         var isExists = await db.Shipments.AnyAsync(s => s.Id == id, cancellationToken);
//         if (!isExists)
//         {
//             throw new KeyNotFoundException($"Shipment {id} not found");
//         }
//     }
//
//     public async Task<Shipment> GetCustomerShipmentAsync(
//         int id,
//         int customerId,
//         CancellationToken cancellationToken = default
//     )
//     {
//         var shipment =
//             await db
//                 .Shipments.Include(s => s.ShipmentStatus)
//                 .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
//             ?? throw new KeyNotFoundException($"Shipment {id} not found");
//
//         if (shipment.CustomerId != customerId)
//         {
//             throw new UnauthorizedAccessException(
//                 $"Shipment {id} does not belong to Customer {customerId}"
//             );
//         }
//         return shipment;
//     }
//
//     public async Task EnsureAwardedToCompanyAsync(
//         int id,
//         int companyId,
//         CancellationToken cancellationToken = default
//     )
//     {
//         var awarded = await db.Offers.AnyAsync(
//             o => o.HasWon && o.CompanyId == companyId && o.ShipmentId == id,
//             cancellationToken
//         );
//
//         if (!awarded)
//         {
//             throw new UnauthorizedAccessException(
//                 $"Shipment {id} is not awarded by Company {companyId}"
//             );
//         }
//     }
//
//     public async Task<Shipment> GetCompanyShipmentAsync(
//         int id,
//         int companyId,
//         CancellationToken cancellationToken = default
//     )
//     {
//         var shipment =
//             await db
//                 .Shipments.Include(s => s.ShipmentStatus)
//                 .FirstOrDefaultAsync(
//                     s => s.Id == id && s.AssignedCompanyId == companyId,
//                     cancellationToken
//                 )
//             ?? throw new KeyNotFoundException($"Shipment {id} not found for Company {companyId}");
//         return shipment;
//     }
//
//     public async Task<List<ShipmentStatusHistory>> GetShipmentStatusHistoryAsync(
//         int id,
//         CancellationToken cancellationToken = default
//     )
//     {
//         await EnsureShipmentExistsAsync(id, cancellationToken);
//
//         return await db
//             .ShipmentStatusHistories.AsNoTracking()
//             .Where(ssh => ssh.ShipmentId == id)
//             .OrderBy(ssh => ssh.DateTime)
//             .ThenBy(ssh => ssh.Id)
//             .ToListAsync(cancellationToken);
//     }
//
//     public async Task EnsureAvailabeForOffersAsync(
//         int id,
//         CancellationToken cancellationToken = default
//     )
//     {
//         var isAvailable = await db.Shipments.AnyAsync(
//             s => s.Id == id && s.ShipmentStatus.Name.IsAvailableForOffers(),
//             cancellationToken
//         );
//
//         if (!isAvailable)
//         {
//             throw new InvalidOperationException(
//                 $"Shipment {id} is not available for offer submitting"
//             );
//         }
//     }
//
//     public void EnsureAvailabeForOffers(Shipment shipment)
//     {
//         if (!shipment.ShipmentStatus.Name.IsAvailableForOffers())
//         {
//             throw new InvalidOperationException(
//                 $"Shipment {shipment.Id} is not available for offer submitting"
//             );
//         }
//     }
//
//     public async Task<Shipment> GetShipmentAsync(
//         int id,
//         CancellationToken cancellationToken = default
//     )
//     {
//         return await db.Shipments.FirstOrDefaultAsync(s => s.Id == id, cancellationToken) switch
//         {
//             { } shipment => shipment,
//             null => throw new KeyNotFoundException($"Shipment {id} not found"),
//         };
//     }
//
//     public async Task AcceptOfferAsync(
//         int id,
//         Offer winningOffer,
//         int rejectedStateId,
//         int acceptedStateId,
//         int awardedStatusId,
//         CancellationToken cancellationToken = default
//     )
//     {
//         var shipment =
//             await db
//                 .Shipments.Include(s => s.Offers)
//                 .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
//             ?? throw new KeyNotFoundException($"Shipment {id} not found");
//
//         foreach (var offer in shipment.Offers)
//         {
//             if (offer.Id == winningOffer.Id)
//             {
//                 offer.OfferStateId = acceptedStateId;
//                 offer.HasWon = true;
//             }
//             else
//             {
//                 offer.OfferStateId = rejectedStateId;
//             }
//         }
//
//         shipment.AssignedCompanyId = winningOffer.CompanyId;
//         shipment.ShipmentStatusId = awardedStatusId;
//
//         await db.SaveChangesAsync(cancellationToken);
//     }
// }

using CargoFlow.Data;
using CargoFlow.Domain.Entities;
using CargoFlow.Dtos;
using CargoFlow.Helpers;
using Microsoft.EntityFrameworkCore;

namespace CargoFlow.Services.Shipments;

public interface IShipmentService
{
    Task<Shipment> GetShipmentAsync(int id, CancellationToken cancellationToken = default);
    Task<List<Offer>> GetCustomerShipmentOffersAsync(
        int id,
        int customerId,
        CancellationToken cancellationToken = default
    );

    // Task<Shipment> GetCompanyShipmentAsync(
    //     int id,
    //     int companyId,
    //     CancellationToken cancellationToken = default
    // );
    Task<Shipment> GetCustomerShipmentAsync(
        int id,
        int customerId,
        CancellationToken cancellationToken = default
    );
    Task ChangeShipmentStatusAsync(
        Shipment shipment,
        ShipmentStatus targetStatus,
        CancellationToken cancellationToken = default
    );

    Task<Shipment> CreateShipmentAsync(
        int customerId,
        CreateShipmentRequestDto dto,
        int shipmentStatusId,
        CancellationToken cancellationToken = default
    );

    Task EnsureBelongsToCustomerAsync(
        int id,
        int customerId,
        CancellationToken cancellationToken = default
    );

    // Task AssignToCompanyAsync(
    //     Shipment shipment,
    //     int companyId,
    //     CancellationToken cancellationToken = default
    // );

    Task EnsureShipmentExistsAsync(int id, CancellationToken cancellationToken = default);
    Task<List<ShipmentStatusHistory>> GetShipmentStatusHistoryAsync(
        int id,
        CancellationToken cancellationToken = default
    );

    // void AssignToCompany(Shipment shipment, int companyId);

    void ChangeShipmentStatus(Shipment shipment, ShipmentStatus targetStatus);
    void EnsureCanAwardOrAcceptOffer(Shipment shipment);

    void EnsureBelongsToCustomer(Shipment shipment, int customerId);

    Shipment CreateShipment(int customerId, CreateShipmentRequestDto dto, int shipmentStatusId);
}

public class ShipmentService(CargoFlowDbContext db, TimeProvider timeProvider) : IShipmentService
{
    public async Task ChangeShipmentStatusAsync(
        Shipment shipment,
        ShipmentStatus targetStatus,
        CancellationToken cancellationToken = default
    )
    {
        ChangeShipmentStatus(shipment, targetStatus);
        await db.SaveChangesAsync(cancellationToken);
    }

    public void EnsureCanAwardOrAcceptOffer(Shipment shipment)
    {
        if (!shipment.ShipmentStatus.Name.IsAvailableForOffers())
        {
            throw new InvalidOperationException(
                $"Shipment {shipment.Id} is not available for offer submitting/accepting"
            );
        }
    }

    public async Task<Shipment> GetShipmentAsync(
        int id,
        CancellationToken cancellationToken = default
    )
    {
        return await db
            .Shipments.Include(s => s.ShipmentStatus)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken) switch
        {
            { } shipment => shipment,
            null => throw new KeyNotFoundException($"Shipment {id} not found"),
        };
    }

    public async Task<Shipment> GetCustomerShipmentAsync(
        int id,
        int customerId,
        CancellationToken cancellationToken = default
    )
    {
        var shipment =
            await db
                .Shipments.Include(s => s.ShipmentStatus)
                .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Shipment {id} not found");

        if (shipment.CustomerId != customerId)
        {
            throw new UnauthorizedAccessException(
                $"Shipment {id} does not belong to Customer {customerId}"
            );
        }
        return shipment;
    }

    // public async Task AssignToCompanyAsync(
    //     Shipment shipment,
    //     int companyId,
    //     CancellationToken cancellationToken = default
    // )
    // {
    //     shipment.AssignedCompanyId = companyId;
    //     await db.SaveChangesAsync(cancellationToken);
    // }
    //
    public async Task<List<Offer>> GetCustomerShipmentOffersAsync(
        int id,
        int customerId,
        CancellationToken cancellationToken = default
    )
    {
        return await db
            .Offers.Where(o => o.ShipmentId == id && o.Shipment.CustomerId == customerId)
            .ToListAsync(cancellationToken);
    }

    // public void AssignToCompany(Shipment shipment, int companyId)
    // {
    //     shipment.AssignedCompanyId = companyId;
    // }

    public void ChangeShipmentStatus(Shipment shipment, ShipmentStatus targetStatus)
    {
        if (!shipment.ShipmentStatus.Name.CanBeTransitionTo(targetStatus.Name))
        {
            throw new InvalidOperationException(
                $"Shipment {shipment.Id} cannot be transitioned to '{targetStatus.Name}' status"
            );
        }
        shipment.ShipmentStatusId = targetStatus.Id;
    }

    // public async Task<Shipment> GetCompanyShipmentAsync(
    //     int id,
    //     int companyId,
    //     CancellationToken cancellationToken = default
    // )
    // {
    //     var shipment =
    //         await db
    //             .Shipments.Include(s => s.ShipmentStatus)
    //             .FirstOrDefaultAsync(
    //                 s => s.Id == id && s.AssignedCompanyId == companyId,
    //                 cancellationToken
    //             )
    //         ?? throw new KeyNotFoundException($"Shipment {id} not found for Company {companyId}");
    //     return shipment;
    // }

    public async Task<Shipment> CreateShipmentAsync(
        int customerId,
        CreateShipmentRequestDto dto,
        int shipmentStatusId,
        CancellationToken cancellationToken = default
    )
    {
        var shipment = CreateShipment(customerId, dto, shipmentStatusId);
        await db.SaveChangesAsync(cancellationToken);
        return shipment;
    }

    public Shipment CreateShipment(
        int customerId,
        CreateShipmentRequestDto dto,
        int shipmentStatusId
    )
    {
        var shipment = new Shipment()
        {
            CustomerId = customerId,
            DestinationId = dto.DestinationId,
            PickupId = dto.PickupId,
            WeightTypeId = dto.WeightTypeId,
            ShipmentStatusId = shipmentStatusId,
            Weight = dto.Weight,
            Description = dto.Description,
            CreatedAt = timeProvider.GetUtcNow(),
        };

        db.Shipments.Add(shipment);
        return shipment;
    }

    public void EnsureBelongsToCustomer(Shipment shipment, int customerId)
    {
        if (shipment.CustomerId != customerId)
        {
            throw new UnauthorizedAccessException(
                $"Shipment {shipment.Id} doesn't belong to {customerId}"
            );
        }
    }

    public async Task EnsureBelongsToCustomerAsync(
        int id,
        int customerId,
        CancellationToken cancellationToken = default
    )
    {
        var shipment =
            await db.Shipments.FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Shipment {id} not found");
        EnsureBelongsToCustomer(shipment, customerId);
    }

    public async Task EnsureShipmentExistsAsync(
        int id,
        CancellationToken cancellationToken = default
    )
    {
        var isExists = await db.Shipments.AnyAsync(s => s.Id == id, cancellationToken);
        if (!isExists)
        {
            throw new KeyNotFoundException($"Shipment {id} not found");
        }
    }

    public async Task<List<ShipmentStatusHistory>> GetShipmentStatusHistoryAsync(
        int id,
        CancellationToken cancellationToken = default
    )
    {
        await EnsureShipmentExistsAsync(id, cancellationToken);

        return await db
            .ShipmentStatusHistories.AsNoTracking()
            .Where(ssh => ssh.ShipmentId == id)
            .OrderBy(ssh => ssh.DateTime)
            .ThenBy(ssh => ssh.Id)
            .ToListAsync(cancellationToken);
    }
}
