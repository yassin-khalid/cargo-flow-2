using CargoFlow.Data;
using Microsoft.EntityFrameworkCore;

namespace CargoFlow.Services;

public interface IAddressService
{
    Task EnsureAddressExistsAsync(int id, CancellationToken cancellationToken = default);
}

public class AddressService(CargoFlowDbContext db) : IAddressService
{
    public async Task EnsureAddressExistsAsync(
        int id,
        CancellationToken cancellationToken = default
    )
    {
        var exists = await db.Addresses.AnyAsync(a => a.Id == id, cancellationToken);

        if (!exists)
        {
            throw new KeyNotFoundException($"Address {id} not found");
        }
    }
}
