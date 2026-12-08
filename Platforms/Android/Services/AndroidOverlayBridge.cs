using Android.Content;
using MotoManager.Services;
using Application = Android.App.Application;

namespace MotoManager.Platforms.Android.Services;

/// <summary>
/// Implementação Android da ponte de Overlay e Permissões para os ViewModels.
/// </summary>
public class AndroidOverlayBridge : IPlatformOverlayService
{
    public bool IsOverlayPermissionGranted()
        => AndroidPermissionsHelper.IsOverlayPermissionGranted(Application.Context);

    public void RequestOverlayPermission()
        => AndroidPermissionsHelper.OpenOverlaySettings(Application.Context);

    public bool IsAccessibilityServiceEnabled()
        => AndroidPermissionsHelper.IsAccessibilityServiceEnabled(Application.Context);

    public void RequestAccessibilityPermission()
        => AndroidPermissionsHelper.OpenAccessibilitySettings(Application.Context);

    public bool IsNotificationPermissionGranted()
        => AndroidPermissionsHelper.IsNotificationPermissionGranted(Application.Context);

    public Task<bool> RequestNotificationPermissionAsync()
        => AndroidPermissionsHelper.RequestNotificationPermissionAsync();

    public void StartMonitoringService()
    {
        var context = Application.Context;
        var intent = new Intent(context, typeof(OverlayService));
        intent.SetAction(OverlayService.ActionStartMonitoring);
        context.StartForegroundService(intent);
    }

    public void StopMonitoringService()
    {
        var context = Application.Context;
        var intent = new Intent(context, typeof(OverlayService));
        intent.SetAction(OverlayService.ActionStopMonitoring);
        context.StartService(intent);
    }

    public void ShowTestOverlay()
    {
        var context = Application.Context;
        if (!AndroidPermissionsHelper.IsOverlayPermissionGranted(context))
        {
            AndroidPermissionsHelper.OpenOverlaySettings(context);
            return;
        }

        var intent = new Intent(context, typeof(OverlayService));
        intent.SetAction(OverlayService.ActionShowOffer);
        intent.PutExtra(OverlayService.ExtraAppSource, "Uber");
        intent.PutExtra(OverlayService.ExtraAmount, 18.50d);
        intent.PutExtra(OverlayService.ExtraPickupKm, 1.2d);
        intent.PutExtra(OverlayService.ExtraTripKm, 5.8d);
        intent.PutExtra(OverlayService.ExtraMinutes, 16);
        context.StartForegroundService(intent);
    }
}
