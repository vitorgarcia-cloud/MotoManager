using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;

namespace MotoManager;

[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        if (Window is not null && !OperatingSystem.IsAndroidVersionAtLeast(35))
        {
            var darkBg = Android.Graphics.Color.ParseColor("#0E1116");
            Window.SetStatusBarColor(darkBg);
            Window.SetNavigationBarColor(Android.Graphics.Color.ParseColor("#12161E"));
        }
    }
}
