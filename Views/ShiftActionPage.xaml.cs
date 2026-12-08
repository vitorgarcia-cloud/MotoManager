using MotoManager.ViewModels;

namespace MotoManager.Views;

public partial class ShiftActionPage : ContentPage
{
    private readonly ShiftViewModel _viewModel;

    public ShiftActionPage(ShiftViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.InitializeAsync();
    }
}
