namespace MotoManager;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();

        // Dark Mode Nativo Obrigatório em todo o aplicativo e diálogos do sistema
        UserAppTheme = AppTheme.Dark;
        MainPage = new AppShell();
    }
}
