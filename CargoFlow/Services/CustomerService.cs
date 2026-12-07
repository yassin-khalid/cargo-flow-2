using CargoFlow.Data;
using Microsoft.EntityFrameworkCore;

namespace CargoFlow.Services;

public interface ICustomerService
{
    Task EnsureCustomerExistsAsync(int id, CancellationToken cancellationToken = default);
}

public class CustomerService(CargoFlowDbContext db) : ICustomerService
{
    public async Task EnsureCustomerExistsAsync(
        int id,
        CancellationToken cancellationToken = default
    )
    {
        var isExists = await db.Customers.AnyAsync(c => c.Id == id, cancellationToken);

        if (!isExists)
        {
            throw new KeyNotFoundException($"Customer {id} not found");
        }
    }
}
