using MotoManager.Models;

namespace MotoManager.Data.Repositories;

public interface IFuelRepository
{
    Task<List<FuelRefill>> GetByMotorcycleAsync(int motorcycleId);
    Task<List<FuelRefill>> GetByDateRangeAsync(DateTime startDate, DateTime endDate);
    Task<List<FuelRefill>> GetByMotorcycleAndDateRangeAsync(int motorcycleId, DateTime startDate, DateTime endDate);
    Task<int> SaveAsync(FuelRefill refill);
    Task<int> DeleteAsync(FuelRefill refill);
}

public class FuelRepository : IFuelRepository
{
    private readonly MotoDatabase _database;

    public FuelRepository(MotoDatabase database)
    {
        _database = database;
    }

    public async Task<List<FuelRefill>> GetByMotorcycleAsync(int motorcycleId)
    {
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        return await conn.Table<FuelRefill>()
            .Where(f => f.MotorcycleId == motorcycleId)
            .OrderByDescending(f => f.Date)
            .ThenByDescending(f => f.Id)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    public async Task<List<FuelRefill>> GetByDateRangeAsync(DateTime startDate, DateTime endDate)
    {
        var start = startDate.Date;
        var endExclusive = endDate.Date.AddDays(1);
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        return await conn.Table<FuelRefill>()
            .Where(f => f.Date >= start && f.Date < endExclusive)
            .OrderByDescending(f => f.Date)
            .ThenByDescending(f => f.Id)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    public async Task<List<FuelRefill>> GetByMotorcycleAndDateRangeAsync(int motorcycleId, DateTime startDate, DateTime endDate)
    {
        var start = startDate.Date;
        var endExclusive = endDate.Date.AddDays(1);
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        return await conn.Table<FuelRefill>()
            .Where(f => f.MotorcycleId == motorcycleId && f.Date >= start && f.Date < endExclusive)
            .OrderByDescending(f => f.Date)
            .ThenByDescending(f => f.Id)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    public async Task<int> SaveAsync(FuelRefill refill)
    {
        if (refill.PricePerLiter > 0m)
        {
            refill.Liters = Math.Round((double)(refill.TotalPaid / refill.PricePerLiter), 2);
        }

        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        if (refill.Id == 0)
        {
            return await conn.InsertAsync(refill).ConfigureAwait(false);
        }
        return await conn.UpdateAsync(refill).ConfigureAwait(false);
    }

    public async Task<int> DeleteAsync(FuelRefill refill)
    {
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        return await conn.DeleteAsync(refill).ConfigureAwait(false);
    }
}
