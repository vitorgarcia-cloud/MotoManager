using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MotoManager.Data.Repositories;
using MotoManager.Models;
using MotoManager.Services;

namespace MotoManager.ViewModels;

public partial class SettingsViewModel : BaseViewModel
{
    private readonly IMotorcycleRepository _motorcycleRepo;
    private readonly ISettingsService _settings;
    private readonly IPlatformOverlayService _overlayService;

    private int _editingMotoId;

    public ObservableCollection<Motorcycle> Motorcycles { get; } = [];

    // Formulário de Moto
    [ObservableProperty]
    private bool isMotoFormVisible;

    [ObservableProperty]
    private string motoFormTitle = "Nova Moto";

    [ObservableProperty]
    private string motoNameInput = string.Empty;

    [ObservableProperty]
    private string motoPlateInput = string.Empty;

    [ObservableProperty]
    private string motoAvgKmPerLiterInput = "38";

    [ObservableProperty]
    private string motoPricePerLiterInput = "6,00";

    // Metas do Semáforo
    [ObservableProperty]
    private string minRevenuePerKmInput = "1,50";

    [ObservableProperty]
    private string idealRevenuePerKmInput = "2,20";

    [ObservableProperty]
    private string minRevenuePerHourInput = "25,00";

    [ObservableProperty]
    private string idealRevenuePerHourInput = "40,00";

    // Permissões Android
    [ObservableProperty]
    private bool isAccessibilityGranted;

    [ObservableProperty]
    private bool isOverlayGranted;

    [ObservableProperty]
    private bool isNotificationGranted;

    public SettingsViewModel(
        IMotorcycleRepository motorcycleRepo,
        ISettingsService settings,
        IPlatformOverlayService overlayService)
    {
        _motorcycleRepo = motorcycleRepo;
        _settings = settings;
        _overlayService = overlayService;
        Title = "Ajustes";
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsBusy) return;
        IsBusy = true;

        try
        {
            var motos = await _motorcycleRepo.GetAllAsync();
            Motorcycles.Clear();
            foreach (var moto in motos)
            {
                Motorcycles.Add(moto);
            }

            var goals = _settings.GetTrafficLightGoals();
            MinRevenuePerKmInput = goals.MinRevenuePerKm.ToString("F2");
            IdealRevenuePerKmInput = goals.IdealRevenuePerKm.ToString("F2");
            MinRevenuePerHourInput = goals.MinRevenuePerHour.ToString("F2");
            IdealRevenuePerHourInput = goals.IdealRevenuePerHour.ToString("F2");

            RefreshPermissionsStatus();
        }
        finally
        {
            IsBusy = false;
        }
    }

    public void RefreshPermissionsStatus()
    {
        IsAccessibilityGranted = _overlayService.IsAccessibilityServiceEnabled();
        IsOverlayGranted = _overlayService.IsOverlayPermissionGranted();
        IsNotificationGranted = _overlayService.IsNotificationPermissionGranted();
    }

    [RelayCommand]
    private void OpenNewMotoForm()
    {
        _editingMotoId = 0;
        MotoFormTitle = "Nova Moto";
        MotoNameInput = string.Empty;
        MotoPlateInput = string.Empty;
        MotoAvgKmPerLiterInput = "38,0";
        MotoPricePerLiterInput = "6,00";
        IsMotoFormVisible = true;
    }

    [RelayCommand]
    private void EditMoto(Motorcycle? moto)
    {
        if (moto is null) return;

        _editingMotoId = moto.Id;
        MotoFormTitle = "Editar Moto";
        MotoNameInput = moto.Name;
        MotoPlateInput = moto.Plate ?? string.Empty;
        MotoAvgKmPerLiterInput = moto.AvgKmPerLiter.ToString("F1");
        MotoPricePerLiterInput = moto.LastFuelPricePerLiter.ToString("F2");
        IsMotoFormVisible = true;
    }

    [RelayCommand]
    private void CancelMotoForm()
    {
        IsMotoFormVisible = false;
        _editingMotoId = 0;
    }

    [RelayCommand]
    private async Task SaveMotoAsync()
    {
        if (string.IsNullOrWhiteSpace(MotoNameInput))
        {
            await Shell.Current.DisplayAlertAsync("Nome Obrigatório", "Informe o modelo/nome da moto.", "OK");
            return;
        }

        if (!TryParseFlexibleDouble(MotoAvgKmPerLiterInput, out var avgKm) || avgKm <= 0d)
        {
            await Shell.Current.DisplayAlertAsync("Consumo Inválido", "Informe o consumo médio em km/L (ex.: 38).", "OK");
            return;
        }

        if (!TryParseFlexibleDecimal(MotoPricePerLiterInput, out var price) || price <= 0m)
        {
            price = 6.00m;
        }

        var isActive = _editingMotoId != 0
            && Motorcycles.FirstOrDefault(m => m.Id == _editingMotoId)?.IsActive == true;

        var moto = new Motorcycle
        {
            Id = _editingMotoId,
            Name = MotoNameInput.Trim(),
            Plate = string.IsNullOrWhiteSpace(MotoPlateInput) ? null : MotoPlateInput.Trim().ToUpperInvariant(),
            AvgKmPerLiter = Math.Round(avgKm, 1),
            LastFuelPricePerLiter = Math.Round(price, 2),
            IsActive = isActive
        };

        await _motorcycleRepo.SaveAsync(moto);
        IsMotoFormVisible = false;
        _editingMotoId = 0;

        WeakReferenceMessenger.Default.Send(new DataChangedMessage("MotorcycleSaved"));
        await LoadAsync();
    }

    [RelayCommand]
    private async Task ActivateMotoAsync(Motorcycle? moto)
    {
        if (moto is null) return;
        await _motorcycleRepo.SetActiveAsync(moto.Id);
        _settings.ActiveMotorcycleId = moto.Id;
        WeakReferenceMessenger.Default.Send(new DataChangedMessage("MotorcycleActivated"));
        await LoadAsync();
    }

    [RelayCommand]
    private async Task DeleteMotoAsync(Motorcycle? moto)
    {
        if (moto is null) return;

        if (Motorcycles.Count <= 1)
        {
            await Shell.Current.DisplayAlertAsync("Atenção", "É necessário manter pelo menos uma moto cadastrada.", "OK");
            return;
        }

        var confirm = await Shell.Current.DisplayAlertAsync(
            "Excluir Moto",
            $"Remover {moto.DisplayName}?",
            "Excluir",
            "Cancelar");

        if (!confirm) return;

        await _motorcycleRepo.DeleteAsync(moto);
        WeakReferenceMessenger.Default.Send(new DataChangedMessage("MotorcycleDeleted"));
        await LoadAsync();
    }

    [RelayCommand]
    private async Task SaveTrafficLightGoalsAsync()
    {
        if (!TryParseFlexibleDecimal(MinRevenuePerKmInput, out var minKm)
            || !TryParseFlexibleDecimal(IdealRevenuePerKmInput, out var idealKm)
            || !TryParseFlexibleDecimal(MinRevenuePerHourInput, out var minHour)
            || !TryParseFlexibleDecimal(IdealRevenuePerHourInput, out var idealHour))
        {
            await Shell.Current.DisplayAlertAsync("Valores Inválidos", "Verifique os valores numéricos informados nas metas.", "OK");
            return;
        }

        if (minKm <= 0m || idealKm < minKm || minHour <= 0m || idealHour < minHour)
        {
            await Shell.Current.DisplayAlertAsync(
                "Metas Inconsistentes",
                "A meta ótima deve ser maior ou igual à meta mínima.",
                "OK");
            return;
        }

        _settings.SaveTrafficLightGoals(new TrafficLightGoals
        {
            MinRevenuePerKm = Math.Round(minKm, 2),
            IdealRevenuePerKm = Math.Round(idealKm, 2),
            MinRevenuePerHour = Math.Round(minHour, 2),
            IdealRevenuePerHour = Math.Round(idealHour, 2)
        });

        WeakReferenceMessenger.Default.Send(new DataChangedMessage("GoalsSaved"));
        await Shell.Current.DisplayAlertAsync("Salvo", "Metas do Semáforo atualizadas.", "OK");
    }

    [RelayCommand]
    private void RequestAccessibilityPermission()
    {
        _overlayService.RequestAccessibilityPermission();
    }

    [RelayCommand]
    private void RequestOverlayPermission()
    {
        _overlayService.RequestOverlayPermission();
    }

    [RelayCommand]
    private async Task RequestNotificationPermissionAsync()
    {
        await _overlayService.RequestNotificationPermissionAsync();
        RefreshPermissionsStatus();
    }

    [RelayCommand]
    private void TestOverlayCard()
    {
        _overlayService.ShowTestOverlay();
    }
}
