using MotoManager.ViewModels;

namespace MotoManager.Views;

public partial class FuelPage : ContentPage
{
    private readonly FuelViewModel _viewModel;

    public FuelPage(FuelViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }
}
