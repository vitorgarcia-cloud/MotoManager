namespace MotoManager.Services;

/// <summary>
/// Contrato de ponte entre a camada compartilhada MAUI e os serviços nativos Android (Overlay e Acessibilidade).
/// </summary>
public interface IPlatformOverlayService
{
    bool IsOverlayPermissionGranted();
    void RequestOverlayPermission();

    bool IsAccessibilityServiceEnabled();
    void RequestAccessibilityPermission();

    bool IsNotificationPermissionGranted();
    Task<bool> RequestNotificationPermissionAsync();

    void StartMonitoringService();
    void StopMonitoringService();
    void ShowTestOverlay();
}
