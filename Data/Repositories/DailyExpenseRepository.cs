using MotoManager.Models;

namespace MotoManager.Data.Repositories;

public interface IDailyExpenseRepository
{
    Task<List<DailyExpense>> GetByDateAsync(DateTime date);
    Task<List<DailyExpense>> GetByDateRangeAsync(DateTime startDate, DateTime endDate);
    Task<List<DailyExpense>> GetByShiftIdAsync(int shiftId);
    Task<int> SaveAsync(DailyExpense expense);
    Task<int> DeleteAsync(DailyExpense expense);
}

public class DailyExpenseRepository : IDailyExpenseRepository
{
    private readonly MotoDatabase _database;

    public DailyExpenseRepository(MotoDatabase database)
    {
        _database = database;
    }

    public async Task<List<DailyExpense>> GetByDateAsync(DateTime date)
    {
        var start = date.Date;
        var endExclusive = start.AddDays(1);
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        return await conn.Table<DailyExpense>()
            .Where(e => e.Date >= start && e.Date < endExclusive)
            .OrderByDescending(e => e.Date)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    public async Task<List<DailyExpense>> GetByDateRangeAsync(DateTime startDate, DateTime endDate)
    {
        var start = startDate.Date;
        var endExclusive = endDate.Date.AddDays(1);
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        return await conn.Table<DailyExpense>()
            .Where(e => e.Date >= start && e.Date < endExclusive)
            .OrderByDescending(e => e.Date)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    public async Task<List<DailyExpense>> GetByShiftIdAsync(int shiftId)
    {
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        return await conn.Table<DailyExpense>()
            .Where(e => e.ShiftId == shiftId)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    public async Task<int> SaveAsync(DailyExpense expense)
    {
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        if (expense.Id == 0)
        {
            return await conn.InsertAsync(expense).ConfigureAwait(false);
        }
        return await conn.UpdateAsync(expense).ConfigureAwait(false);
    }

    public async Task<int> DeleteAsync(DailyExpense expense)
    {
        var conn = await _database.GetConnectionAsync().ConfigureAwait(false);
        return await conn.DeleteAsync(expense).ConfigureAwait(false);
    }
}
