namespace MotoManager;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();

        // Dark Mode Nativo Obrigatório em todo o aplicativo e diálogos do sistema
        UserAppTheme = AppTheme.Dark;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new AppShell());
    }
}
