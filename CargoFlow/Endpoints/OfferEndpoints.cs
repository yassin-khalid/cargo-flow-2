using System.Security.Claims;
using CargoFlow.Domain.Entities;
using CargoFlow.Dtos;
using CargoFlow.Helpers;
using CargoFlow.Services;
using CargoFlow.Services.Offers;
using CargoFlow.Services.Shipments;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CargoFlow.Endpoints;

public static class OfferEndpoints
{
    public static RouteGroupBuilder MapOfferEndpoints(this RouteGroupBuilder group)
    {
        group
            .MapPost("/{shipmentId:int}/offers", SubmitOffer)
            .RequireAuthorization(policy => policy.RequireRole("Company"));
        group
            .MapPost("/{shipmentId:int}/offers/{offerId:int}/award", AwardOffer)
            .RequireAuthorization(policy => policy.RequireRole("Customer"));
        group
            .MapPost("/{shipmentId:int}/offers/{offerId:int}/withdraw", WithdrawOffer)
            .RequireAuthorization(policy => policy.RequireRole("Company"));
        group
            .MapGet("/{shipmentId:int}/offers/{id:int}", GetShipmentOffer)
            .WithName(EndpointRouteNames.GetShipmentOfferByIdRoute);
        group
            .MapGet("/{shipmentId:int}/offers", GetShipmentOffers)
            .RequireAuthorization(policy => policy.RequireRole("Customer"));
        return group;
    }

    private static OfferDto ToDto(Offer offer) =>
        new(
            offer.Id,
            offer.ShipmentId,
            offer.CompanyId,
            offer.SubmittedDate.DateTime,
            offer.Price,
            offer.OfferStateId,
            offer.HasWon
        );

    private static async Task<Ok<List<OfferDto>>> GetShipmentOffers(
        int shipmentId,
        IShipmentService shipmentService,
        IAuthService authService,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    )
    {
        var currentUser = authService.GetCurrentUser(user);
        var offers = await shipmentService.GetCustomerShipmentOffersAsync(
            shipmentId,
            currentUser.UserId,
            cancellationToken
        );

        return TypedResults.Ok(offers.Select(ToDto).ToList());
    }

    private static async Task<Ok<OfferDto>> GetShipmentOffer(
        int id,
        int shipmentId,
        IOfferService offerService,
        CancellationToken cancellationToken = default
    )
    {
        var offer = await offerService.GetShipmentOfferAsync(id, shipmentId, cancellationToken);
        return TypedResults.Ok(ToDto(offer));
    }

    private static async Task<CreatedAtRoute<OfferDto>> SubmitOffer(
        int shipmentId,
        SubmitOfferRequestBody body,
        ClaimsPrincipal user,
        ISubmitOfferService submitOfferService,
        CancellationToken cancellationToken = default
    )
    {
        var offer = await submitOfferService.ExecuteAsync(
            shipmentId,
            body.Price,
            user,
            cancellationToken
        );
        return TypedResults.CreatedAtRoute(
            routeName: EndpointRouteNames.GetShipmentOfferByIdRoute,
            routeValues: new { offer.Id },
            value: ToDto(offer)
        );
    }

    private static async Task<NoContent> AwardOffer(
        int shipmentId,
        int offerId,
        ClaimsPrincipal user,
        IAwardOfferService awardOfferService,
        CancellationToken cancellationToken
    )
    {
        await awardOfferService.ExecuteAsync(offerId, shipmentId, user, cancellationToken);
        return TypedResults.NoContent();
    }

    private static async Task<NoContent> WithdrawOffer(
        int shipmentId,
        int offerId,
        ClaimsPrincipal user,
        IWithdrawOfferService withdrawOfferService,
        CancellationToken cancellationToken = default
    )
    {
        await withdrawOfferService.ExecuteAsync(offerId, shipmentId, user, cancellationToken);
        return TypedResults.NoContent();
    }
}
