using MotoManager.Models;

namespace MotoManager.Services;

/// <summary>
/// Persiste configurações leves do app e metas do semáforo via Microsoft.Maui.Storage.Preferences.
/// </summary>
public class SettingsService : ISettingsService
{
    public const string KeyActiveMotorcycleId = "active_motorcycle_id";
    public const string KeyMonitoringEnabled = "monitoring_enabled";
    public const string KeyMinRevenuePerKm = "goal_min_rev_km";
    public const string KeyIdealRevenuePerKm = "goal_ideal_rev_km";
    public const string KeyMinRevenuePerHour = "goal_min_rev_hour";
    public const string KeyIdealRevenuePerHour = "goal_ideal_rev_hour";

    public int ActiveMotorcycleId
    {
        get => Preferences.Default.Get(KeyActiveMotorcycleId, 0);
        set => Preferences.Default.Set(KeyActiveMotorcycleId, value);
    }

    public bool IsMonitoringEnabled
    {
        get => Preferences.Default.Get(KeyMonitoringEnabled, false);
        set => Preferences.Default.Set(KeyMonitoringEnabled, value);
    }

    public TrafficLightGoals GetTrafficLightGoals()
    {
        return new TrafficLightGoals
        {
            MinRevenuePerKm = (decimal)Preferences.Default.Get(KeyMinRevenuePerKm, 1.50),
            IdealRevenuePerKm = (decimal)Preferences.Default.Get(KeyIdealRevenuePerKm, 2.20),
            MinRevenuePerHour = (decimal)Preferences.Default.Get(KeyMinRevenuePerHour, 25.00),
            IdealRevenuePerHour = (decimal)Preferences.Default.Get(KeyIdealRevenuePerHour, 40.00)
        };
    }

    public void SaveTrafficLightGoals(TrafficLightGoals goals)
    {
        Preferences.Default.Set(KeyMinRevenuePerKm, (double)goals.MinRevenuePerKm);
        Preferences.Default.Set(KeyIdealRevenuePerKm, (double)goals.IdealRevenuePerKm);
        Preferences.Default.Set(KeyMinRevenuePerHour, (double)goals.MinRevenuePerHour);
        Preferences.Default.Set(KeyIdealRevenuePerHour, (double)goals.IdealRevenuePerHour);
    }
}
