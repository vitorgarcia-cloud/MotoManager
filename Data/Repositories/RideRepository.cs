using MotoManager.Models;

namespace MotoManager.Data.Repositories;

public interface IRideRepository
{
    Task<List<Ride>> GetByShiftIdAsync(int shiftId);
    Task<decimal> GetTotalRevenueByShiftIdAsync(int shiftId);
    Task<int> SaveAsync(Ride ride);
    Task<int> DeleteAsync(Ride ride);
}

public class RideRepository : IRideRepository
{
    private readonly MotoDatabase _database;

    public RideRepository(MotoDatabase database)
    {
        _database = database;
    }

    public async Task<List<Ride>> GetByShiftIdAsync(int shiftId)
    {
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        return await conn.Table<Ride>()
            .Where(r => r.ShiftId == shiftId)
            .OrderByDescending(r => r.CapturedAt)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    public async Task<decimal> GetTotalRevenueByShiftIdAsync(int shiftId)
    {
        var rides = await GetByShiftIdAsync(shiftId).ConfigureAwait(false);
        return rides.Sum(r => r.Amount);
    }

    public async Task<int> SaveAsync(Ride ride)
    {
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        if (ride.Id == 0)
        {
            return await conn.InsertAsync(ride).ConfigureAwait(false);
        }
        return await conn.UpdateAsync(ride).ConfigureAwait(false);
    }

    public async Task<int> DeleteAsync(Ride ride)
    {
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        return await conn.DeleteAsync(ride).ConfigureAwait(false);
    }
}
