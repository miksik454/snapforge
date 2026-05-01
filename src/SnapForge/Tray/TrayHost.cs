using System.Windows;
using System.Windows.Controls;
using H.NotifyIcon;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SnapForge.Core.Capture;
using SnapForge.Core.Settings;
using SnapForge.Hotkeys;
using SnapForge.Services;
using SnapForge.Views;

namespace SnapForge.Tray;

/// <summary>
/// Top-level tray icon + context menu. Wires hotkeys → coordinator and
/// keeps the app process alive without a visible main window.
/// </summary>
public sealed class TrayHost : IDisposable
{
    private readonly IServiceProvider _services;
    private readonly HotkeyManager _hotkeys;
    private readonly CaptureCoordinator _coordinator;
    private readonly ISettingsStore _settingsStore;
    private readonly ILogger<TrayHost> _logger;

    private TaskbarIcon? _icon;

    public TrayHost(
        IServiceProvider services,
        HotkeyManager hotkeys,
        CaptureCoordinator coordinator,
        ISettingsStore settingsStore,
        ILogger<TrayHost> logger)
    {
        _services = services;
        _hotkeys = hotkeys;
        _coordinator = coordinator;
        _settingsStore = settingsStore;
        _logger = logger;
    }

    public TaskbarIcon? Icon => _icon;

    public void Start()
    {
        _icon = new TaskbarIcon
        {
            ToolTipText = "SnapForge — screenshot tool",
            ContextMenu = BuildContextMenu(),
        };

        _icon.TrayLeftMouseDown += async (_, _) =>
            await _coordinator.TriggerAsync(CaptureMode.Region).ConfigureAwait(false);

        _hotkeys.HotkeyPressed += async (_, mode) =>
            await _coordinator.TriggerAsync(mode).ConfigureAwait(false);

        _ = ApplySettingsAsync();
    }

    private ContextMenu BuildContextMenu()
    {
        var menu = new ContextMenu();

        menu.Items.Add(BuildItem("Capture region", () => _coordinator.TriggerAsync(CaptureMode.Region)));
        menu.Items.Add(BuildItem("Capture window", () => _coordinator.TriggerAsync(CaptureMode.Window)));
        menu.Items.Add(BuildItem("Capture active monitor", () => _coordinator.TriggerAsync(CaptureMode.ActiveMonitor)));
        menu.Items.Add(BuildItem("Capture all monitors", () => _coordinator.TriggerAsync(CaptureMode.AllMonitors)));
        menu.Items.Add(BuildItem("Repeat last region", () => _coordinator.TriggerAsync(CaptureMode.LastRegion)));
        menu.Items.Add(new Separator());
        menu.Items.Add(BuildItem("Settings…", OpenSettingsAsync));
        menu.Items.Add(new Separator());
        menu.Items.Add(BuildItem("Exit", ExitAsync));
        return menu;
    }

    private static MenuItem BuildItem(string header, Func<Task> handler)
    {
        var item = new MenuItem { Header = header };
        item.Click += async (_, _) =>
        {
            try
            {
                await handler().ConfigureAwait(false);
            }
            catch
            {
                // Errors are surfaced through the notification service.
            }
        };
        return item;
    }

    private async Task OpenSettingsAsync()
    {
        await Application.Current.Dispatcher.InvokeAsync(() =>
        {
            var window = _services.GetRequiredService<SettingsWindow>();
            window.Closed += async (_, _) => await ApplySettingsAsync().ConfigureAwait(false);
            window.Show();
        });
    }

    private async Task ExitAsync()
    {
        _logger.LogInformation("User requested exit from tray menu.");
        await Task.CompletedTask;
        Application.Current.Shutdown();
    }

    private async Task ApplySettingsAsync()
    {
        try
        {
            var settings = await _settingsStore.LoadAsync().ConfigureAwait(false);
            _hotkeys.Update(settings.Hotkeys);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to apply settings.");
        }
    }

    public void Dispose()
    {
        _hotkeys.Dispose();
        _icon?.Dispose();
    }
}
