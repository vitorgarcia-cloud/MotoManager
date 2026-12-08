using MotoManager.Models;
using SQLite;

namespace MotoManager.Data;

/// <summary>
/// Gerencia a conexão SQLite local (100% offline-first) e inicialização das tabelas.
/// </summary>
public class MotoDatabase
{
    private SQLiteAsyncConnection? _connection;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private readonly string _databasePath;

    public MotoDatabase()
    {
        SQLitePCL.Batteries_V2.Init();
        _databasePath = Path.Combine(FileSystem.AppDataDirectory, "motomanager.db3");
    }

    public async Task<SQLiteAsyncConnection> GetConnectionAsync()
    {
        if (_connection is not null)
        {
            return _connection;
        }

        await _initLock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_connection is not null)
            {
                return _connection;
            }

            var flags = SQLiteOpenFlags.ReadWrite
                      | SQLiteOpenFlags.Create
                      | SQLiteOpenFlags.SharedCache;

            var conn = new SQLiteAsyncConnection(_databasePath, flags);

            await conn.CreateTableAsync<Motorcycle>().ConfigureAwait(false);
            await conn.CreateTableAsync<Shift>().ConfigureAwait(false);
            await conn.CreateTableAsync<Ride>().ConfigureAwait(false);
            await conn.CreateTableAsync<Tip>().ConfigureAwait(false);
            await conn.CreateTableAsync<FuelRefill>().ConfigureAwait(false);
            await conn.CreateTableAsync<DailyExpense>().ConfigureAwait(false);

            // Cria uma moto padrão na primeira execução para início imediato.
            var existingCount = await conn.Table<Motorcycle>().CountAsync().ConfigureAwait(false);
            if (existingCount == 0)
            {
                await conn.InsertAsync(new Motorcycle
                {
                    Name = "CG 160 Fan",
                    Plate = null,
                    AvgKmPerLiter = 38.0,
                    LastFuelPricePerLiter = 6.00m,
                    IsActive = true
                }).ConfigureAwait(false);
            }

            _connection = conn;
            return _connection;
        }
        finally
        {
            _initLock.Release();
        }
    }
}
