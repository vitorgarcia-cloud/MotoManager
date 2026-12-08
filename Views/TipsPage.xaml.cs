using MotoManager.ViewModels;

namespace MotoManager.Views;

public partial class TipsPage : ContentPage
{
    private readonly TipsViewModel _viewModel;

    public TipsPage(TipsViewModel viewModel)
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
