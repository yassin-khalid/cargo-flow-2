// using CargoFlow.Data;
// using CargoFlow.Domain.Entities;
// using CargoFlow.Domain.Enums;
// using CargoFlow.Helpers;
// using Microsoft.EntityFrameworkCore;
//
// namespace CargoFlow.Services;
//
// public interface IOfferService
// {
//     Task EnsureBelongsToShipmentAsync(
//         int id,
//         int shipmentId,
//         CancellationToken cancellationToken = default
//     );
//
//     Task EnsureOfferExistsAsync(int id, CancellationToken cancellationToken = default);
//
//     Task EnsureOfferNotExpiredAsync(int id, CancellationToken cancellationToken = default);
//     void EnsureOfferNotExpired(Offer offer);
//
//     // Task EnsureOfferSubmittedAsync(int id, CancellationToken cancellationToken = default);
//     void EnsureOfferSubmitted(Offer offer);
//
//     Task<List<Offer>> GetShipmentOffersAsync(
//         int shipmentId,
//         CancellationToken cancellationToken = default
//     );
//
//     Task<Offer> GetShipmentOfferAsync(
//         int id,
//         int shipmentId,
//         CancellationToken cancellationToken = default
//     );
//
//     Task<Offer> CreateOfferAsync(
//         int shipmentId,
//         decimal price,
//         int offerStateId,
//         int companyId,
//         CancellationToken cancellationToken = default
//     );
//
//     Task EnsureCompanyHasNoActiveOfferOnShipmentAsync(
//         int shipmentId,
//         int companyId,
//         CancellationToken cancellationToken = default
//     );
//
//     Task WithdrawOffer(
//         Offer offer,
//         int withdrawnStateId,
//         CancellationToken cancellationToken = default
//     );
// }
//
// public class OfferService(CargoFlowDbContext db, TimeProvider timeProvider) : IOfferService
// {
//     public async Task EnsureBelongsToShipmentAsync(
//         int id,
//         int shipmentId,
//         CancellationToken cancellationToken = default
//     )
//     {
//         var exists = await db.Offers.AnyAsync(
//             o => o.Id == id && o.ShipmentId == shipmentId,
//             cancellationToken
//         );
//         if (!exists)
//         {
//             throw new KeyNotFoundException($"Offer {id} does not belong to Shipment {shipmentId}");
//         }
//     }
//
//     public async Task EnsureCompanyHasNoActiveOfferOnShipmentAsync(
//         int shipmentId,
//         int companyId,
//         CancellationToken cancellationToken = default
//     )
//     {
//         var hasActiveOffer = await db.Offers.AnyAsync(
//             o =>
//                 o.OfferState.Name.IsActive()
//                 && o.ShipmentId == shipmentId
//                 && o.CompanyId == companyId,
//             cancellationToken
//         );
//         if (hasActiveOffer)
//         {
//             throw new InvalidOperationException(
//                 $"Company {companyId} already have an active offer on shipment {shipmentId}"
//             );
//         }
//     }
//
//     public async Task EnsureOfferExistsAsync(int id, CancellationToken cancellationToken = default)
//     {
//         var exists = await db.Offers.AnyAsync(o => o.Id == id, cancellationToken);
//         if (!exists)
//         {
//             throw new KeyNotFoundException($"Offer {id} not found");
//         }
//     }
//
//     public async Task<Offer> GetShipmentOfferAsync(
//         int id,
//         int shipmentId,
//         CancellationToken cancellationToken = default
//     )
//     {
//         var offer =
//             await db
//                 .Offers.Include(o => o.OfferState)
//                 .AsNoTracking()
//                 .FirstOrDefaultAsync(
//                     o => o.Id == id && o.ShipmentId == shipmentId,
//                     cancellationToken
//                 )
//             ?? throw new KeyNotFoundException($"Offer {id} not found for shipment {shipmentId}");
//
//         return offer;
//     }
//
//     public async Task<List<Offer>> GetShipmentOffersAsync(
//         int shipmentId,
//         CancellationToken cancellationToken = default
//     )
//     {
//         return await db
//             .Offers.AsNoTracking()
//             .Where(o => o.ShipmentId == shipmentId)
//             .ToListAsync(cancellationToken);
//     }
//
//     public async Task<Offer> CreateOfferAsync(
//         int shipmentId,
//         decimal price,
//         int offerStateId,
//         int companyId,
//         CancellationToken cancellationToken = default
//     )
//     {
//         var offer = new Offer
//         {
//             CompanyId = companyId,
//             ShipmentId = shipmentId,
//             HasWon = false,
//             SubmittedDate = timeProvider.GetUtcNow(),
//             ExpirationDate = timeProvider.GetUtcNow().AddDays(3),
//             OfferStateId = offerStateId,
//             Price = price,
//         };
//
//         db.Offers.Add(offer);
//         await db.SaveChangesAsync(cancellationToken);
//         return offer;
//     }
//
//     public async Task EnsureOfferNotExpiredAsync(
//         int id,
//         CancellationToken cancellationToken = default
//     )
//     {
//         var offer =
//             await db
//                 .Offers.Include(o => o.OfferState)
//                 .FirstOrDefaultAsync(o => o.Id == id, cancellationToken)
//             ?? throw new KeyNotFoundException($"Offer {id} not found");
//
//         EnsureOfferSubmitted(offer);
//     }
//
//     // public async Task EnsureOfferSubmittedAsync(
//     //     int id,
//     //     CancellationToken cancellationToken = default
//     // )
//     // {
//     //     var offer =
//     //         await db
//     //             .Offers.Include(o => o.OfferState)
//     //             .FirstOrDefaultAsync(o => o.Id == id, cancellationToken)
//     //         ?? throw new KeyNotFoundException($"Offer {id} submitted");
//     //     EnsureOfferSubmitted(offer);
//     // }
//
//     public void EnsureOfferNotExpired(Offer offer)
//     {
//         if (
//             offer.OfferState.Name == OfferStateName.Expired
//             || offer.ExpirationDate <= timeProvider.GetUtcNow()
//         )
//         {
//             throw new InvalidOperationException($"Offer {offer.Id} has expired");
//         }
//     }
//
//     public void EnsureOfferSubmitted(Offer offer)
//     {
//         if (offer.OfferState.Name != OfferStateName.Submitted)
//         {
//             throw new InvalidOperationException($"Offer {offer.Id} is not submitted");
//         }
//     }
//
//     public async Task WithdrawOffer(
//         Offer offer,
//         int withdrawnStateId,
//         CancellationToken cancellationToken = default
//     )
//     {
//         offer.OfferStateId = withdrawnStateId;
//         try
//         {
//             await db.SaveChangesAsync(cancellationToken);
//         }
//         catch (DbUpdateConcurrencyException)
//         {
//             throw new InvalidOperationException(
//                 $"offer #{offer.Id} was modified or awarded by another process concurrently. Please reload and try again."
//             );
//         }
//         catch
//         {
//             throw;
//         }
//     }
// }

using CargoFlow.Data;
using CargoFlow.Domain.Entities;
using CargoFlow.Domain.Enums;
using CargoFlow.Helpers;
using Microsoft.EntityFrameworkCore;

namespace CargoFlow.Services.Offers;

public interface IOfferService
{
    Task<List<Offer>> GetShipmentOffersAsync(
        int shipmentId,
        CancellationToken cancellationToken = default
    );

    Task<Offer> GetCompanyOfferAsync(
        int id,
        int companyId,
        CancellationToken cancellationToken = default
    );

    Task<Offer> GetShipmentOfferAsync(
        int id,
        int shipmentId,
        CancellationToken cancellationToken = default
    );

    Task<Offer> CreateOfferAsync(
        int companyId,
        int shipmentId,
        int submittedStateId,
        decimal price,
        CancellationToken cancellationToken = default
    );
    Task ChangeOfferStateAsync(
        Offer offer,
        int targetStateId,
        CancellationToken cancellationToken = default
    );
    Task EnsureCompanyCanSubmitOffer(
        int companyId,
        int shipmentId,
        CancellationToken cancellationToken = default
    );
    void EnsureOfferAwardableOrWithdrawable(Offer offer);
    void ChangeOfferState(Offer offer, int targetStateId);
    void EnsureBelongsToCompany(Offer offer, int companyId);
    Offer CreateOffer(int companyId, int shipmentId, int submittedStateId, decimal price);
}

public class OfferService(CargoFlowDbContext db, TimeProvider timeProvider) : IOfferService
{
    public async Task ChangeOfferStateAsync(
        Offer offer,
        int targetStateId,
        CancellationToken cancellationToken = default
    )
    {
        ChangeOfferState(offer, targetStateId);
        await db.SaveChangesAsync(cancellationToken);
    }

    public void ChangeOfferState(Offer offer, int targetStateId)
    {
        offer.OfferStateId = targetStateId;
    }

    public async Task<Offer> GetShipmentOfferAsync(
        int id,
        int shipmentId,
        CancellationToken cancellationToken = default
    )
    {
        var offer =
            await db
                .Offers.Include(o => o.OfferState)
                .FirstOrDefaultAsync(
                    o => o.Id == id && o.ShipmentId == shipmentId,
                    cancellationToken
                )
            ?? throw new KeyNotFoundException($"Offer {id} not found on Shipment {shipmentId}");

        return offer;
    }

    public async Task<List<Offer>> GetShipmentOffersAsync(
        int shipmentId,
        CancellationToken cancellationToken = default
    )
    {
        return await db
            .Offers.Include(o => o.OfferState)
            .Where(o => o.ShipmentId == shipmentId)
            .ToListAsync(cancellationToken);
    }

    private void EnsureOfferNotExpired(Offer offer)
    {
        if (
            offer.OfferState.Name == OfferStateName.Expired
            || offer.ExpirationDate <= timeProvider.GetUtcNow()
        )
        {
            throw new InvalidOperationException($"Offer {offer.Id} has expired");
        }
    }

    private static void EnsureOfferSubmitted(Offer offer)
    {
        if (offer.OfferState.Name != OfferStateName.Submitted)
        {
            throw new InvalidOperationException($"Offer {offer.Id} is not submitted");
        }
    }

    public void EnsureOfferAwardableOrWithdrawable(Offer offer)
    {
        EnsureOfferNotExpired(offer);
        EnsureOfferSubmitted(offer);
    }

    public async Task EnsureCompanyCanSubmitOffer(
        int companyId,
        int shipmentId,
        CancellationToken cancellationToken = default
    )
    {
        var hasActiveOffer = await db.Offers.AnyAsync(
            o =>
                o.ShipmentId == shipmentId
                && o.CompanyId == companyId
                && o.OfferState.Name.IsActive(),
            cancellationToken
        );

        if (hasActiveOffer)
        {
            throw new InvalidOperationException(
                $"Company {companyId} already have an active offer on Shipment {shipmentId}"
            );
        }
    }

    public async Task<Offer> CreateOfferAsync(
        int companyId,
        int shipmentId,
        int submittedStateId,
        decimal price,
        CancellationToken cancellationToken = default
    )
    {
        var offer = CreateOffer(companyId, shipmentId, submittedStateId, price);
        await db.SaveChangesAsync(cancellationToken);
        return offer;
    }

    public Offer CreateOffer(int companyId, int shipmentId, int submittedStateId, decimal price)
    {
        if (price <= 0)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(price, nameof(price));
        }

        var now = timeProvider.GetUtcNow();
        var offer = new Offer
        {
            CompanyId = companyId,
            ShipmentId = shipmentId,
            OfferStateId = submittedStateId,
            ExpirationDate = now.AddDays(3),
            SubmittedDate = now,
            Price = price,
            HasWon = false,
        };

        db.Offers.Add(offer);
        return offer;
    }

    public async Task<Offer> GetCompanyOfferAsync(
        int id,
        int companyId,
        CancellationToken cancellationToken = default
    )
    {
        var offer =
            await db
                .Offers.Include(o => o.OfferState)
                .FirstOrDefaultAsync(o => o.Id == id && o.CompanyId == companyId, cancellationToken)
            ?? throw new KeyNotFoundException($"Offer {id} not found for Company {companyId}");
        return offer;
    }

    public void EnsureBelongsToCompany(Offer offer, int companyId)
    {
        if (offer.CompanyId != companyId)
        {
            throw new UnauthorizedAccessException(
                $"Offer {offer.Id} does not belong to Company {companyId}"
            );
        }
    }
}
