using Microsoft.Extensions.Logging;
using MotoManager.Data;
using MotoManager.Data.Repositories;
using MotoManager.Services;
using MotoManager.Services.Calculations;
using MotoManager.Services.Parsers;
using MotoManager.ViewModels;
using MotoManager.Views;

#if ANDROID
using MotoManager.Platforms.Android.Services;
#endif

namespace MotoManager;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        // Banco SQLite e Repositórios desacoplados
        builder.Services.AddSingleton<MotoDatabase>();
        builder.Services.AddSingleton<IMotorcycleRepository, MotorcycleRepository>();
        builder.Services.AddSingleton<IShiftRepository, ShiftRepository>();
        builder.Services.AddSingleton<IRideRepository, RideRepository>();
        builder.Services.AddSingleton<ITipRepository, TipRepository>();
        builder.Services.AddSingleton<IFuelRepository, FuelRepository>();
        builder.Services.AddSingleton<IDailyExpenseRepository, DailyExpenseRepository>();

        // Serviços de Negócio, Cálculos, Configurações e Parsers
        builder.Services.AddSingleton<ShiftCalculatorService>();
        builder.Services.AddSingleton<ISettingsService, SettingsService>();
        builder.Services.AddSingleton<IRideOfferParser, UberParser>();
        builder.Services.AddSingleton<IRideOfferParser, NineNineParser>();
        builder.Services.AddSingleton<IRideOfferParser, InDriveParser>();
        builder.Services.AddSingleton<RideOfferParserFactory>();

#if ANDROID
        builder.Services.AddSingleton<IPlatformOverlayService, AndroidOverlayBridge>();
#endif

        // ViewModels
        builder.Services.AddTransient<DashboardViewModel>();
        builder.Services.AddTransient<ShiftViewModel>();
        builder.Services.AddTransient<FuelViewModel>();
        builder.Services.AddTransient<TipsViewModel>();
        builder.Services.AddTransient<ReportsViewModel>();
        builder.Services.AddTransient<SettingsViewModel>();

        // Views
        builder.Services.AddTransient<DashboardPage>();
        builder.Services.AddTransient<ShiftActionPage>();
        builder.Services.AddTransient<FuelPage>();
        builder.Services.AddTransient<TipsPage>();
        builder.Services.AddTransient<ReportsPage>();
        builder.Services.AddTransient<SettingsPage>();

        return builder.Build();
    }
}
