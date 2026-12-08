using Android.AccessibilityServices;
using Android.Content;
using Android.Runtime;
using Android.Views.Accessibility;
using MotoManager.Services;
using MotoManager.Services.Parsers;
using MotoOverlayService = MotoManager.Platforms.Android.Services.OverlayService;

namespace MotoManager.Platforms.Android.Services;

/// <summary>
/// Serviço nativo de Acessibilidade que monitora exclusivamente Uber, 99 e inDrive
/// para capturar ofertas de corrida em tempo real.
/// </summary>
[Register("com.motomanager.app.RideAccessibilityService")]
public class RideAccessibilityService : AccessibilityService
{
    private readonly RideOfferParserFactory _parserFactory = RideOfferParserFactory.CreateDefault();
    private string _lastOfferSignature = string.Empty;
    private DateTime _lastOfferTimestamp = DateTime.MinValue;

    public override void OnAccessibilityEvent(AccessibilityEvent? e)
    {
        if (e is null) return;

        // Respeita o switch de monitoramento configurado pelo motorista no Dashboard.
        var isMonitoringEnabled = Preferences.Default.Get(SettingsService.KeyMonitoringEnabled, false);
        if (!isMonitoringEnabled) return;

        var packageName = e.PackageName;
        if (string.IsNullOrWhiteSpace(packageName)) return;

        var parser = _parserFactory.GetParser(packageName);
        if (parser is null) return;

        var rootNode = RootInActiveWindow;
        if (rootNode is null) return;

        var screenTexts = new List<string>(32);
        CollectNodeTexts(rootNode, screenTexts);

        if (screenTexts.Count == 0) return;

        var offer = parser.Parse(screenTexts);
        if (offer is null) return;

        // Evita reexibir o mesmo card repetidamente durante atualizações incrementais da mesma tela.
        var signature = $"{offer.AppSource}|{offer.Amount:F2}|{offer.PickupDistanceKm:F2}|{offer.TripDistanceKm:F2}|{offer.EstimatedMinutes}";
        var now = DateTime.UtcNow;
        if (signature == _lastOfferSignature && (now - _lastOfferTimestamp).TotalSeconds < 4)
        {
            return;
        }

        _lastOfferSignature = signature;
        _lastOfferTimestamp = now;

        LaunchOverlayWithOffer(offer);
    }

    public override void OnInterrupt()
    {
        // Sem estado persistente para liberar na interrupção.
    }

    private static void CollectNodeTexts(AccessibilityNodeInfo? node, List<string> texts)
    {
        if (node is null || texts.Count >= 120) return;

        var nodeText = node.Text?.Trim();
        if (!string.IsNullOrWhiteSpace(nodeText))
        {
            texts.Add(nodeText);
        }

        var contentDesc = node.ContentDescription?.Trim();
        if (!string.IsNullOrWhiteSpace(contentDesc) && !string.Equals(contentDesc, nodeText, StringComparison.Ordinal))
        {
            texts.Add(contentDesc);
        }

        var childCount = node.ChildCount;
        for (int i = 0; i < childCount; i++)
        {
            var child = node.GetChild(i);
            if (child is not null)
            {
                CollectNodeTexts(child, texts);
            }
        }
    }

    private void LaunchOverlayWithOffer(Models.RideOffer offer)
    {
        if (!AndroidPermissionsHelper.IsOverlayPermissionGranted(this))
        {
            return;
        }

        var intent = new Intent(this, typeof(MotoOverlayService));
        intent.SetAction(MotoOverlayService.ActionShowOffer);
        intent.PutExtra(MotoOverlayService.ExtraAppSource, offer.AppSource);
        intent.PutExtra(MotoOverlayService.ExtraAmount, (double)offer.Amount);
        intent.PutExtra(MotoOverlayService.ExtraPickupKm, offer.PickupDistanceKm);
        intent.PutExtra(MotoOverlayService.ExtraTripKm, offer.TripDistanceKm);
        intent.PutExtra(MotoOverlayService.ExtraMinutes, offer.EstimatedMinutes);

        StartForegroundService(intent);
    }
}
