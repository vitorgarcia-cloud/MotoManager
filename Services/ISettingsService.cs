using MotoManager.Models;

namespace MotoManager.Services;

public interface ISettingsService
{
    int ActiveMotorcycleId { get; set; }
    bool IsMonitoringEnabled { get; set; }
    TrafficLightGoals GetTrafficLightGoals();
    void SaveTrafficLightGoals(TrafficLightGoals goals);
}
