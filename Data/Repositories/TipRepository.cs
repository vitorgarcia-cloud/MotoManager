using MotoManager.Models;

namespace MotoManager.Data.Repositories;

public interface ITipRepository
{
    Task<List<Tip>> GetByDateAsync(DateTime date);
    Task<List<Tip>> GetByDateRangeAsync(DateTime startDate, DateTime endDate);
    Task<List<Tip>> GetByShiftIdAsync(int shiftId);
    Task<int> SaveAsync(Tip tip);
    Task<int> DeleteAsync(Tip tip);
}

public class TipRepository : ITipRepository
{
    private readonly MotoDatabase _database;

    public TipRepository(MotoDatabase database)
    {
        _database = database;
    }

    public async Task<List<Tip>> GetByDateAsync(DateTime date)
    {
        var start = date.Date;
        var endExclusive = start.AddDays(1);
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        return await conn.Table<Tip>()
            .Where(t => t.Date >= start && t.Date < endExclusive)
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    public async Task<List<Tip>> GetByDateRangeAsync(DateTime startDate, DateTime endDate)
    {
        var start = startDate.Date;
        var endExclusive = endDate.Date.AddDays(1);
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        return await conn.Table<Tip>()
            .Where(t => t.Date >= start && t.Date < endExclusive)
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    public async Task<List<Tip>> GetByShiftIdAsync(int shiftId)
    {
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        return await conn.Table<Tip>()
            .Where(t => t.ShiftId == shiftId)
            .OrderByDescending(t => t.Date)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    public async Task<int> SaveAsync(Tip tip)
    {
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        if (tip.Id == 0)
        {
            return await conn.InsertAsync(tip).ConfigureAwait(false);
        }
        return await conn.UpdateAsync(tip).ConfigureAwait(false);
    }

    public async Task<int> DeleteAsync(Tip tip)
    {
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        return await conn.DeleteAsync(tip).ConfigureAwait(false);
    }
}
