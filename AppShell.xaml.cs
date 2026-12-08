using MotoManager.Views;

namespace MotoManager;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute(nameof(ShiftActionPage), typeof(ShiftActionPage));
    }
}
