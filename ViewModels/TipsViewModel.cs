using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MotoManager.Data.Repositories;
using MotoManager.Models;
using MotoManager.Services;

namespace MotoManager.ViewModels;

public partial class TipsViewModel : BaseViewModel,
    IRecipient<DataChangedMessage>
{
    private readonly ITipRepository _tipRepo;
    private readonly IShiftRepository _shiftRepo;

    private int _editingTipId;

    public ObservableCollection<Tip> Tips { get; } = [];

    public List<string> PaymentMethods { get; } = ["Pix", "Dinheiro", "App"];

    [ObservableProperty]
    private decimal todayTotal;

    [ObservableProperty]
    private decimal monthTotal;

    [ObservableProperty]
    private bool isFormVisible;

    [ObservableProperty]
    private string formTitle = "Nova Gorjeta";

    [ObservableProperty]
    private string amountInput = string.Empty;

    [ObservableProperty]
    private string selectedPaymentMethod = "Pix";

    [ObservableProperty]
    private string notesInput = string.Empty;

    [ObservableProperty]
    private DateTime tipDate = DateTime.Today;

    public TipsViewModel(ITipRepository tipRepo, IShiftRepository shiftRepo)
    {
        _tipRepo = tipRepo;
        _shiftRepo = shiftRepo;
        Title = "Gorjetas";
        WeakReferenceMessenger.Default.RegisterAll(this);
    }

    public void Receive(DataChangedMessage message)
        => MainThread.BeginInvokeOnMainThread(async () => await LoadAsync());

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsBusy) return;
        IsBusy = true;

        try
        {
            var today = DateTime.Today;
            var monthStart = new DateTime(today.Year, today.Month, 1);
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);

            var todayTips = await _tipRepo.GetByDateAsync(today);
            var monthTips = await _tipRepo.GetByDateRangeAsync(monthStart, monthEnd);

            TodayTotal = todayTips.Sum(t => t.Amount);
            MonthTotal = monthTips.Sum(t => t.Amount);

            Tips.Clear();
            foreach (var tip in monthTips)
            {
                Tips.Add(tip);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void OpenNewTipForm()
    {
        _editingTipId = 0;
        FormTitle = "Nova Gorjeta";
        AmountInput = string.Empty;
        SelectedPaymentMethod = "Pix";
        NotesInput = string.Empty;
        TipDate = DateTime.Today;
        IsFormVisible = true;
    }

    [RelayCommand]
    private void EditTip(Tip? tip)
    {
        if (tip is null) return;

        _editingTipId = tip.Id;
        FormTitle = "Editar Gorjeta";
        AmountInput = tip.Amount.ToString("F2");
        SelectedPaymentMethod = PaymentMethods.Contains(tip.PaymentMethod) ? tip.PaymentMethod : "Pix";
        NotesInput = tip.Notes ?? string.Empty;
        TipDate = tip.Date.Date;
        IsFormVisible = true;
    }

    [RelayCommand]
    private void CancelForm()
    {
        IsFormVisible = false;
        _editingTipId = 0;
    }

    [RelayCommand]
    private async Task SaveTipAsync()
    {
        if (!TryParseFlexibleDecimal(AmountInput, out var amount) || amount <= 0m)
        {
            await Shell.Current.DisplayAlertAsync("Valor Inválido", "Informe um valor de gorjeta maior que zero.", "OK");
            return;
        }

        int? shiftId = null;
        if (_editingTipId == 0)
        {
            var openShift = await _shiftRepo.GetOpenShiftAsync();
            shiftId = openShift?.Id;
        }
        else
        {
            var existing = Tips.FirstOrDefault(t => t.Id == _editingTipId);
            shiftId = existing?.ShiftId;
        }

        var tip = new Tip
        {
            Id = _editingTipId,
            ShiftId = shiftId,
            Date = TipDate.Date,
            Amount = amount,
            PaymentMethod = string.IsNullOrWhiteSpace(SelectedPaymentMethod) ? "Pix" : SelectedPaymentMethod,
            Notes = string.IsNullOrWhiteSpace(NotesInput) ? null : NotesInput.Trim()
        };

        await _tipRepo.SaveAsync(tip);
        IsFormVisible = false;
        _editingTipId = 0;

        WeakReferenceMessenger.Default.Send(new DataChangedMessage("TipSaved"));
        await LoadAsync();
    }

    [RelayCommand]
    private async Task DeleteTipAsync(Tip? tip)
    {
        if (tip is null) return;

        var confirm = await Shell.Current.DisplayAlertAsync(
            "Excluir Gorjeta",
            $"Remover gorjeta de {tip.Amount:C2} ({tip.PaymentMethod})?",
            "Excluir",
            "Cancelar");

        if (!confirm) return;

        await _tipRepo.DeleteAsync(tip);
        WeakReferenceMessenger.Default.Send(new DataChangedMessage("TipDeleted"));
        await LoadAsync();
    }
}
