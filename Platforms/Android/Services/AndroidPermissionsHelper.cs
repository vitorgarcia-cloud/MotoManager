using Android;
using Android.Content;
using Android.Content.PM;
using Android.Provider;
using Android.Text;
using AndroidX.Core.Content;
using Uri = Android.Net.Uri;

namespace MotoManager.Platforms.Android.Services;

/// <summary>
/// Utilitário para verificar e solicitar permissões nativas críticas do Android (Overlay, Acessibilidade e Notificações).
/// </summary>
public static class AndroidPermissionsHelper
{
    public static bool IsOverlayPermissionGranted(Context context)
    {
        return Settings.CanDrawOverlays(context);
    }

    public static void OpenOverlaySettings(Context context)
    {
        var intent = new Intent(
            Settings.ActionManageOverlayPermission,
            Uri.Parse($"package:{context.PackageName}"));
        intent.AddFlags(ActivityFlags.NewTask);
        context.StartActivity(intent);
    }

    public static bool IsAccessibilityServiceEnabled(Context context)
    {
        try
        {
            var expectedId = $"{context.PackageName}/com.motomanager.app.RideAccessibilityService";
            var enabled = Settings.Secure.GetInt(
                context.ContentResolver,
                Settings.Secure.AccessibilityEnabled,
                0);

            if (enabled != 1)
            {
                return false;
            }

            var enabledServices = Settings.Secure.GetString(
                context.ContentResolver,
                Settings.Secure.EnabledAccessibilityServices);

            if (string.IsNullOrWhiteSpace(enabledServices))
            {
                return false;
            }

            var splitter = new TextUtils.SimpleStringSplitter(':');
            splitter.SetString(enabledServices);
            while (splitter.HasNext)
            {
                var service = splitter.Next();
                if (string.Equals(service, expectedId, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }
        catch
        {
            // Ignora falhas de leitura de configuração e retorna falso com segurança.
        }

        return false;
    }

    public static void OpenAccessibilitySettings(Context context)
    {
        var intent = new Intent(Settings.ActionAccessibilitySettings);
        intent.AddFlags(ActivityFlags.NewTask);
        context.StartActivity(intent);
    }

    public static bool IsNotificationPermissionGranted(Context context)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            return true;
        }

        return ContextCompat.CheckSelfPermission(context, Manifest.Permission.PostNotifications) == Permission.Granted;
    }

    public static async Task<bool> RequestNotificationPermissionAsync()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            return true;
        }

        var status = await Permissions.CheckStatusAsync<Permissions.PostNotifications>();
        if (status != PermissionStatus.Granted)
        {
            status = await Permissions.RequestAsync<Permissions.PostNotifications>();
        }

        return status == PermissionStatus.Granted;
    }
}
