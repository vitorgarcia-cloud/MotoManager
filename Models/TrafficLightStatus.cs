namespace MotoManager.Models;

public enum TrafficLightStatus
{
    Green,
    Yellow,
    Red
}

public class TrafficLightGoals
{
    public decimal MinRevenuePerKm { get; set; } = 1.50m;
    public decimal IdealRevenuePerKm { get; set; } = 2.20m;
    public decimal MinRevenuePerHour { get; set; } = 25.00m;
    public decimal IdealRevenuePerHour { get; set; } = 40.00m;
}

public class RideOfferEvaluation
{
    public RideOffer Offer { get; set; } = new();
    public double TotalDistanceKm { get; set; }
    public decimal RevenuePerKm { get; set; }
    public decimal RevenuePerHour { get; set; }
    public TrafficLightStatus Status { get; set; }
    public string StatusLabel => Status switch
    {
        TrafficLightStatus.Green => "ÓTIMA",
        TrafficLightStatus.Yellow => "ATENÇÃO",
        TrafficLightStatus.Red => "ABAIXO DA META",
        _ => "NEUTRA"
    };
}
