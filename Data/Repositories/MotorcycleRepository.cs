using MotoManager.Models;

namespace MotoManager.Data.Repositories;

public interface IMotorcycleRepository
{
    Task<List<Motorcycle>> GetAllAsync();
    Task<Motorcycle?> GetByIdAsync(int id);
    Task<Motorcycle?> GetActiveAsync();
    Task<int> SaveAsync(Motorcycle motorcycle);
    Task SetActiveAsync(int motorcycleId);
    Task UpdateLastFuelPriceAsync(int motorcycleId, decimal pricePerLiter);
    Task<int> DeleteAsync(Motorcycle motorcycle);
}

public class MotorcycleRepository : IMotorcycleRepository
{
    private readonly MotoDatabase _database;

    public MotorcycleRepository(MotoDatabase database)
    {
        _database = database;
    }

    public async Task<List<Motorcycle>> GetAllAsync()
    {
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        return await conn.Table<Motorcycle>()
            .OrderByDescending(m => m.IsActive)
            .ThenBy(m => m.Name)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    public async Task<Motorcycle?> GetByIdAsync(int id)
    {
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        return await conn.Table<Motorcycle>()
            .Where(m => m.Id == id)
            .FirstOrDefaultAsync()
            .ConfigureAwait(false);
    }

    public async Task<Motorcycle?> GetActiveAsync()
    {
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        var active = await conn.Table<Motorcycle>()
            .Where(m => m.IsActive)
            .FirstOrDefaultAsync()
            .ConfigureAwait(false);

        return active ?? await conn.Table<Motorcycle>().FirstOrDefaultAsync().ConfigureAwait(false);
    }

    public async Task<int> SaveAsync(Motorcycle motorcycle)
    {
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        if (motorcycle.Id == 0)
        {
            var count = await conn.Table<Motorcycle>().CountAsync().ConfigureAwait(false);
            if (count == 0)
            {
                motorcycle.IsActive = true;
            }
            return await conn.InsertAsync(motorcycle).ConfigureAwait(false);
        }

        return await conn.UpdateAsync(motorcycle).ConfigureAwait(false);
    }

    public async Task SetActiveAsync(int motorcycleId)
    {
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        await conn.RunInTransactionAsync(syncConn =>
        {
            var all = syncConn.Table<Motorcycle>().ToList();
            foreach (var moto in all)
            {
                var shouldBeActive = moto.Id == motorcycleId;
                if (moto.IsActive != shouldBeActive)
                {
                    moto.IsActive = shouldBeActive;
                    syncConn.Update(moto);
                }
            }
        }).ConfigureAwait(false);
    }

    public async Task UpdateLastFuelPriceAsync(int motorcycleId, decimal pricePerLiter)
    {
        if (pricePerLiter <= 0m) return;

        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        var moto = await conn.Table<Motorcycle>()
            .Where(m => m.Id == motorcycleId)
            .FirstOrDefaultAsync()
            .ConfigureAwait(false);

        if (moto is not null)
        {
            moto.LastFuelPricePerLiter = pricePerLiter;
            await conn.UpdateAsync(moto).ConfigureAwait(false);
        }
    }

    public async Task<int> DeleteAsync(Motorcycle motorcycle)
    {
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        var result = await conn.DeleteAsync(motorcycle).ConfigureAwait(false);

        if (motorcycle.IsActive)
        {
            var remaining = await conn.Table<Motorcycle>().FirstOrDefaultAsync().ConfigureAwait(false);
            if (remaining is not null)
            {
                remaining.IsActive = true;
                await conn.UpdateAsync(remaining).ConfigureAwait(false);
            }
        }

        return result;
    }
}
