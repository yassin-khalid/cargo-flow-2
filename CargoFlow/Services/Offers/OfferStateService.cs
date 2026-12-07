using CargoFlow.Data;
using CargoFlow.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CargoFlow.Services;

public interface IOfferStateService
{
    Task<int> GetOfferStateId(
        OfferStateName stateName,
        CancellationToken cancellationToken = default
    );
}

public class OfferStateService(CargoFlowDbContext db) : IOfferStateService
{
    public async Task<int> GetOfferStateId(
        OfferStateName stateName,
        CancellationToken cancellationToken = default
    )
    {
        return await db
            .OfferStates.AsNoTracking()
            .Where(os => os.Name == stateName)
            .Select(os => (int?)os.Id)
            .SingleOrDefaultAsync(cancellationToken) switch
        {
            { } id => id,
            null => throw new KeyNotFoundException($"Offer State '{stateName}' not found"),
        };
    }
}
