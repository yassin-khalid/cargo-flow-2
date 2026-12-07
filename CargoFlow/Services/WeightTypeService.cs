using CargoFlow.Data;
using Microsoft.EntityFrameworkCore;

namespace CargoFlow.Services;

public interface IWeightTypeService
{
    Task EnsureWeightTypeExistsAsync(int id, CancellationToken cancellationToken = default);
}

public class WeightTypeService(CargoFlowDbContext db) : IWeightTypeService
{
    public async Task EnsureWeightTypeExistsAsync(
        int id,
        CancellationToken cancellationToken = default
    )
    {
        var exists = await db.WeightTypes.AnyAsync(wt => wt.Id == id, cancellationToken);
        if (!exists)
        {
            throw new KeyNotFoundException($"Weight Type {id} not found");
        }
    }
}
