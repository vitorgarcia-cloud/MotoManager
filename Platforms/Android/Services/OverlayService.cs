using System.Globalization;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.OS;
using Android.Runtime;
using Android.Util;
using Android.Views;
using Android.Widget;
using AndroidX.Core.App;
using CommunityToolkit.Mvvm.Messaging;
using MotoManager.Data;
using MotoManager.Data.Repositories;
using MotoManager.Models;
using MotoManager.Services;
using MotoManager.Services.Calculations;
using Button = Android.Widget.Button;
using Color = Android.Graphics.Color;
using View = Android.Views.View;

namespace MotoManager.Platforms.Android.Services;

/// <summary>
/// Foreground Service com WindowManager (SYSTEM_ALERT_WINDOW) que exibe o card flutuante
/// arrastável com métricas do Semáforo e botão de 1 toque para registrar a corrida.
/// </summary>
[Register("com.motomanager.app.OverlayService")]
public class OverlayService : Service
{
    public const string ActionStartMonitoring = "com.motomanager.app.ACTION_START_MONITORING";
    public const string ActionStopMonitoring = "com.motomanager.app.ACTION_STOP_MONITORING";
    public const string ActionShowOffer = "com.motomanager.app.ACTION_SHOW_OFFER";
    public const string ActionDismissCard = "com.motomanager.app.ACTION_DISMISS_CARD";

    public const string ExtraAppSource = "extra_app_source";
    public const string ExtraAmount = "extra_amount";
    public const string ExtraPickupKm = "extra_pickup_km";
    public const string ExtraTripKm = "extra_trip_km";
    public const string ExtraMinutes = "extra_minutes";

    private const string ChannelId = "motomanager_monitoring_channel";
    private const int NotificationId = 7001;

    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    private IWindowManager? _windowManager;
    private View? _overlayView;
    private WindowManagerLayoutParams? _layoutParams;
    private readonly ShiftCalculatorService _calculator = new();
    private readonly SettingsService _settings = new();

    public override IBinder? OnBind(Intent? intent) => null;

    public override void OnCreate()
    {
        base.OnCreate();
        _windowManager = GetSystemService(WindowService) as IWindowManager;
        CreateNotificationChannel();
    }

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        var action = intent?.Action;

        if (action == ActionStopMonitoring)
        {
            RemoveOverlayView();
            StopForeground(StopForegroundFlags.Remove);
            StopSelf();
            return StartCommandResult.NotSticky;
        }

        EnsureForegroundNotification();

        if (action == ActionShowOffer && intent is not null)
        {
            var offer = new RideOffer
            {
                AppSource = intent.GetStringExtra(ExtraAppSource) ?? "App",
                Amount = (decimal)intent.GetDoubleExtra(ExtraAmount, 0d),
                PickupDistanceKm = intent.GetDoubleExtra(ExtraPickupKm, 0d),
                TripDistanceKm = intent.GetDoubleExtra(ExtraTripKm, 0d),
                EstimatedMinutes = intent.GetIntExtra(ExtraMinutes, 10),
                DetectedAt = DateTime.Now
            };

            if (offer.Amount > 0m && AndroidPermissionsHelper.IsOverlayPermissionGranted(this))
            {
                ShowOfferCard(offer);
            }
        }
        else if (action == ActionDismissCard)
        {
            RemoveOverlayView();
        }

        return StartCommandResult.Sticky;
    }

    public override void OnDestroy()
    {
        RemoveOverlayView();
        base.OnDestroy();
    }

    private void EnsureForegroundNotification()
    {
        var launchIntent = PackageManager?.GetLaunchIntentForPackage(PackageName ?? "com.motomanager.app");
        PendingIntent? pendingIntent = null;
        if (launchIntent is not null)
        {
            pendingIntent = PendingIntent.GetActivity(
                this,
                0,
                launchIntent,
                PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);
        }

        var builder = new NotificationCompat.Builder(this, ChannelId);
        builder.SetContentTitle("MotoManager ativo");
        builder.SetContentText("MotoManager ativo — aguardando chamadas");
        builder.SetSmallIcon(global::Android.Resource.Drawable.IcDialogInfo);
        builder.SetOngoing(true);
        builder.SetPriority(NotificationCompat.PriorityLow);
        if (pendingIntent is not null)
        {
            builder.SetContentIntent(pendingIntent);
        }

        var notification = builder.Build()!;

        if (OperatingSystem.IsAndroidVersionAtLeast(34))
        {
            StartForeground(NotificationId, notification, ForegroundService.TypeSpecialUse);
        }
        else
        {
            StartForeground(NotificationId, notification);
        }
    }

    private void CreateNotificationChannel()
    {
        var channel = new NotificationChannel(
            ChannelId,
            "Monitoramento de Corridas",
            NotificationImportance.Low)
        {
            Description = "Mantém o leitor de ofertas e o card flutuante ativos em segundo plano."
        };

        var manager = GetSystemService(NotificationService) as NotificationManager;
        manager?.CreateNotificationChannel(channel);
    }

    private void ShowOfferCard(RideOffer offer)
    {
        RemoveOverlayView();
        if (_windowManager is null) return;

        var goals = _settings.GetTrafficLightGoals();
        var evaluation = _calculator.EvaluateRideOffer(offer, goals);

        var trafficColorHex = evaluation.Status switch
        {
            TrafficLightStatus.Green => "#10B981",
            TrafficLightStatus.Yellow => "#F59E0B",
            TrafficLightStatus.Red => "#EF4444",
            _ => "#9CA3AF"
        };
        var trafficColor = Color.ParseColor(trafficColorHex);

        var cardWidthPx = Dp(296);
        _layoutParams = new WindowManagerLayoutParams(
            cardWidthPx,
            ViewGroup.LayoutParams.WrapContent,
            WindowManagerTypes.ApplicationOverlay,
            WindowManagerFlags.NotFocusable | WindowManagerFlags.LayoutInScreen,
            Format.Translucent)
        {
            Gravity = GravityFlags.Top | GravityFlags.Start,
            X = Dp(24),
            Y = Dp(120)
        };

        // Container principal escuro (#181C24) com borda semântica do Semáforo
        var card = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };
        card.SetPadding(Dp(14), Dp(12), Dp(14), Dp(12));
        card.Background = CreateRoundedDrawable(Color.ParseColor("#181C24"), trafficColor, Dp(2), Dp(18));

        // Cabeçalho (Arrastável): AppSource + Badge Semáforo
        var header = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal
        };
        header.SetGravity(GravityFlags.CenterVertical);

        var appTitle = new TextView(this)
        {
            Text = $"{offer.AppSource.ToUpperInvariant()} • OFERTA",
            TextSize = 11f
        };
        appTitle.SetTextColor(Color.ParseColor("#9CA3AF"));
        appTitle.SetTypeface(Typeface.DefaultBold, TypefaceStyle.Bold);
        var titleParams = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
        header.AddView(appTitle, titleParams);

        var badge = new TextView(this)
        {
            Text = $"  {evaluation.StatusLabel}  ",
            TextSize = 10f
        };
        badge.SetTextColor(Color.ParseColor("#08120E"));
        badge.SetTypeface(Typeface.DefaultBold, TypefaceStyle.Bold);
        badge.SetPadding(Dp(6), Dp(3), Dp(6), Dp(3));
        badge.Background = CreateRoundedDrawable(trafficColor, trafficColor, 0, Dp(10));
        header.AddView(badge);

        card.AddView(header);

        // Linha principal: Valor da Corrida e Distância Total
        var valueRow = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal
        };
        valueRow.SetPadding(0, Dp(8), 0, Dp(8));
        valueRow.SetGravity(GravityFlags.CenterVertical);

        var amountText = new TextView(this)
        {
            Text = offer.Amount.ToString("C2", PtBr),
            TextSize = 24f
        };
        amountText.SetTextColor(Color.White);
        amountText.SetTypeface(Typeface.DefaultBold, TypefaceStyle.Bold);
        valueRow.AddView(amountText, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f));

        var distText = new TextView(this)
        {
            Text = $"{evaluation.TotalDistanceKm:F1} km • {offer.EstimatedMinutes} min",
            TextSize = 12f
        };
        distText.SetTextColor(Color.ParseColor("#9CA3AF"));
        valueRow.AddView(distText);

        card.AddView(valueRow);

        // Linha de Métricas: R$/KM e R$/H
        var metricsRow = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal
        };
        metricsRow.SetPadding(Dp(10), Dp(8), Dp(10), Dp(8));
        metricsRow.Background = CreateRoundedDrawable(Color.ParseColor("#202632"), Color.ParseColor("#262D3B"), Dp(1), Dp(12));

        var kmMetric = CreateMetricColumn("R$/KM", $"{evaluation.RevenuePerKm:C2}", trafficColor);
        var hourMetric = CreateMetricColumn("R$/HORA", $"{evaluation.RevenuePerHour:C2}", trafficColor);
        metricsRow.AddView(kmMetric, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f));
        metricsRow.AddView(hourMetric, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f));

        card.AddView(metricsRow);

        // Botões de ação (1 toque para Registrar Corrida + Fechar)
        var actionsRow = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal
        };
        actionsRow.SetPadding(0, Dp(10), 0, 0);

        var closeBtn = new Button(this)
        {
            Text = "Fechar",
            TextSize = 12f
        };
        closeBtn.SetAllCaps(false);
        closeBtn.SetTextColor(Color.ParseColor("#9CA3AF"));
        closeBtn.Background = CreateRoundedDrawable(Color.ParseColor("#202632"), Color.ParseColor("#262D3B"), Dp(1), Dp(12));
        closeBtn.Click += (_, _) => RemoveOverlayView();

        var registerBtn = new Button(this)
        {
            Text = "Registrar Corrida",
            TextSize = 12f
        };
        registerBtn.SetAllCaps(false);
        registerBtn.SetTextColor(Color.ParseColor("#08120E"));
        registerBtn.SetTypeface(Typeface.DefaultBold, TypefaceStyle.Bold);
        registerBtn.Background = CreateRoundedDrawable(trafficColor, trafficColor, 0, Dp(12));
        registerBtn.Click += async (_, _) => await RegisterRideAndDismissAsync(offer);

        var closeParams = new LinearLayout.LayoutParams(0, Dp(40), 0.38f) { RightMargin = Dp(8) };
        var registerParams = new LinearLayout.LayoutParams(0, Dp(40), 0.62f);
        actionsRow.AddView(closeBtn, closeParams);
        actionsRow.AddView(registerBtn, registerParams);

        card.AddView(actionsRow);

        card.SetOnTouchListener(new DragTouchListener(_windowManager, card, _layoutParams));

        _overlayView = card;
        _windowManager.AddView(_overlayView, _layoutParams);
    }

    private LinearLayout CreateMetricColumn(string title, string value, Color accentColor)
    {
        var col = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };
        col.SetGravity(GravityFlags.CenterHorizontal);

        var titleView = new TextView(this)
        {
            Text = title,
            TextSize = 10f
        };
        titleView.SetTextColor(Color.ParseColor("#9CA3AF"));
        titleView.SetTypeface(Typeface.DefaultBold, TypefaceStyle.Bold);

        var valueView = new TextView(this)
        {
            Text = value,
            TextSize = 16f
        };
        valueView.SetTextColor(accentColor);
        valueView.SetTypeface(Typeface.DefaultBold, TypefaceStyle.Bold);

        col.AddView(titleView);
        col.AddView(valueView);
        return col;
    }

    private async Task RegisterRideAndDismissAsync(RideOffer offer)
    {
        try
        {
            var services = IPlatformApplication.Current?.Services;
            var shiftRepo = services?.GetService<IShiftRepository>();
            var rideRepo = services?.GetService<IRideRepository>();

            if (shiftRepo is null || rideRepo is null)
            {
                var db = new MotoDatabase();
                shiftRepo ??= new ShiftRepository(db);
                rideRepo ??= new RideRepository(db);
            }

            var openShift = await shiftRepo.GetOpenShiftAsync();
            if (openShift is null)
            {
                Toast.MakeText(this, "Abra um turno no MotoManager para registrar a corrida.", ToastLength.Long)?.Show();
                RemoveOverlayView();
                return;
            }

            var ride = new Ride
            {
                ShiftId = openShift.Id,
                AppSource = offer.AppSource,
                Amount = offer.Amount,
                PickupDistanceKm = offer.PickupDistanceKm,
                TripDistanceKm = offer.TripDistanceKm,
                EstimatedMinutes = offer.EstimatedMinutes,
                CapturedAt = DateTime.Now
            };

            await rideRepo.SaveAsync(ride);
            await shiftRepo.AddRevenueAsync(openShift.Id, offer.Amount);

            WeakReferenceMessenger.Default.Send(new RideCapturedMessage(ride));
            Toast.MakeText(this, $"Corrida registrada: {offer.Amount.ToString("C2", PtBr)}", ToastLength.Short)?.Show();
        }
        catch
        {
            Toast.MakeText(this, "Erro ao registrar corrida no turno.", ToastLength.Short)?.Show();
        }
        finally
        {
            RemoveOverlayView();
        }
    }

    private void RemoveOverlayView()
    {
        if (_overlayView is not null && _windowManager is not null)
        {
            try
            {
                _windowManager.RemoveViewImmediate(_overlayView);
            }
            catch
            {
                // Ignora se a view já foi destacada da janela.
            }
            finally
            {
                _overlayView = null;
            }
        }
    }

    private int Dp(int value)
    {
        var density = Resources?.DisplayMetrics?.Density ?? 1f;
        return (int)Math.Round(value * density);
    }

    private static GradientDrawable CreateRoundedDrawable(Color fill, Color stroke, int strokeWidthPx, int radiusPx)
    {
        var drawable = new GradientDrawable();
        drawable.SetShape(ShapeType.Rectangle);
        drawable.SetColor(fill);
        drawable.SetCornerRadius(radiusPx);
        if (strokeWidthPx > 0)
        {
            drawable.SetStroke(strokeWidthPx, stroke);
        }
        return drawable;
    }

    private sealed class DragTouchListener : Java.Lang.Object, View.IOnTouchListener
    {
        private readonly IWindowManager _windowManager;
        private readonly View _targetView;
        private readonly WindowManagerLayoutParams _params;
        private int _initialX;
        private int _initialY;
        private float _initialTouchX;
        private float _initialTouchY;

        public DragTouchListener(IWindowManager windowManager, View targetView, WindowManagerLayoutParams layoutParams)
        {
            _windowManager = windowManager;
            _targetView = targetView;
            _params = layoutParams;
        }

        public bool OnTouch(View? v, MotionEvent? e)
        {
            if (e is null) return false;

            switch (e.Action)
            {
                case MotionEventActions.Down:
                    _initialX = _params.X;
                    _initialY = _params.Y;
                    _initialTouchX = e.RawX;
                    _initialTouchY = e.RawY;
                    return false;

                case MotionEventActions.Move:
                    var dx = (int)(e.RawX - _initialTouchX);
                    var dy = (int)(e.RawY - _initialTouchY);
                    if (Math.Abs(dx) > 4 || Math.Abs(dy) > 4)
                    {
                        _params.X = _initialX + dx;
                        _params.Y = _initialY + dy;
                        _windowManager.UpdateViewLayout(_targetView, _params);
                        return true;
                    }
                    return false;
            }

            return false;
        }
    }
}
