using MotoManager.Models;

namespace MotoManager.Data.Repositories;

public interface IShiftRepository
{
    Task<Shift?> GetOpenShiftAsync();
    Task<Shift?> GetByIdAsync(int id);
    Task<List<Shift>> GetByStartDateAsync(DateTime date);
    Task<List<Shift>> GetByDateRangeAsync(DateTime startDate, DateTime endDate);
    Task<List<Shift>> GetByMotorcycleAndDateRangeAsync(int motorcycleId, DateTime startDate, DateTime endDate);
    Task<int> SaveAsync(Shift shift);
    Task AddRevenueAsync(int shiftId, decimal amount);
    Task<int> DeleteAsync(Shift shift);
}

public class ShiftRepository : IShiftRepository
{
    private readonly MotoDatabase _database;

    public ShiftRepository(MotoDatabase database)
    {
        _database = database;
    }

    public async Task<Shift?> GetOpenShiftAsync()
    {
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        return await conn.Table<Shift>()
            .Where(s => s.IsOpen)
            .OrderByDescending(s => s.StartDateTime)
            .FirstOrDefaultAsync()
            .ConfigureAwait(false);
    }

    public async Task<Shift?> GetByIdAsync(int id)
    {
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        return await conn.Table<Shift>()
            .Where(s => s.Id == id)
            .FirstOrDefaultAsync()
            .ConfigureAwait(false);
    }

    public async Task<List<Shift>> GetByStartDateAsync(DateTime date)
    {
        var day = date.Date;
        var nextDay = day.AddDays(1);
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        return await conn.Table<Shift>()
            .Where(s => s.StartDate >= day && s.StartDate < nextDay)
            .OrderByDescending(s => s.StartDateTime)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    public async Task<List<Shift>> GetByDateRangeAsync(DateTime startDate, DateTime endDate)
    {
        var start = startDate.Date;
        var endExclusive = endDate.Date.AddDays(1);
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        return await conn.Table<Shift>()
            .Where(s => s.StartDate >= start && s.StartDate < endExclusive)
            .OrderByDescending(s => s.StartDateTime)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    public async Task<List<Shift>> GetByMotorcycleAndDateRangeAsync(int motorcycleId, DateTime startDate, DateTime endDate)
    {
        var start = startDate.Date;
        var endExclusive = endDate.Date.AddDays(1);
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        return await conn.Table<Shift>()
            .Where(s => s.MotorcycleId == motorcycleId && s.StartDate >= start && s.StartDate < endExclusive)
            .OrderByDescending(s => s.StartDateTime)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    public async Task<int> SaveAsync(Shift shift)
    {
        shift.StartDate = shift.StartDateTime.Date;
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        if (shift.Id == 0)
        {
            return await conn.InsertAsync(shift).ConfigureAwait(false);
        }
        return await conn.UpdateAsync(shift).ConfigureAwait(false);
    }

    public async Task AddRevenueAsync(int shiftId, decimal amount)
    {
        if (amount <= 0m) return;

        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        await conn.RunInTransactionAsync(syncConn =>
        {
            var shift = syncConn.Table<Shift>().FirstOrDefault(s => s.Id == shiftId);
            if (shift is not null)
            {
                shift.GrossRevenue += amount;
                syncConn.Update(shift);
            }
        }).ConfigureAwait(false);
    }

    public async Task<int> DeleteAsync(Shift shift)
    {
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        return await conn.DeleteAsync(shift).ConfigureAwait(false);
    }
}
