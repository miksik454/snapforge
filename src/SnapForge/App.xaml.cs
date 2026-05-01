using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using SnapForge.Core.Imaging;
using SnapForge.Core.Ocr;
using SnapForge.Core.PostCapture;
using SnapForge.Core.Settings;
using SnapForge.Hotkeys;
using SnapForge.Services;
using SnapForge.Tray;
using SnapForge.Views;

namespace SnapForge;

public partial class App : Application
{
    private const string SingleInstanceMutexName = "Global\\SnapForge.Instance.Mutex";

    private Mutex? _instanceMutex;
    private AppHost? _host;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (!TryAcquireSingleInstance())
        {
            // Another instance is already running; quietly exit.
            Shutdown(0);
            return;
        }

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        string appData = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "SnapForge");
        Directory.CreateDirectory(appData);

        ConfigureSerilog(Path.Combine(appData, "logs"));

        var services = new ServiceCollection();
        ConfigureServices(services, appData);
        _host = new AppHost(services.BuildServiceProvider());

        var trayHost = _host.Services.GetRequiredService<TrayHost>();
        trayHost.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            _host?.Dispose();
        }
        finally
        {
            _instanceMutex?.ReleaseMutex();
            _instanceMutex?.Dispose();
            Log.CloseAndFlush();
        }

        base.OnExit(e);
    }

    private bool TryAcquireSingleInstance()
    {
        bool createdNew;
        _instanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out createdNew);
        return createdNew;
    }

    private static void ConfigureSerilog(string logDirectory)
    {
        Directory.CreateDirectory(logDirectory);
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(
                Path.Combine(logDirectory, "snapforge-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7)
            .CreateLogger();
    }

    private static void ConfigureServices(IServiceCollection services, string appDataDirectory)
    {
        services.AddLogging(builder =>
        {
            builder.ClearProviders();
            builder.AddSerilog(dispose: false);
        });

        // Settings
        string settingsPath = Path.Combine(appDataDirectory, "settings.json");
        services.AddSingleton<ISettingsStore>(_ => new JsonSettingsStore(settingsPath));

        // Cross-platform helpers
        services.AddSingleton<IFileSystem, SystemFileSystem>();
        services.AddSingleton<IDefaultDirectoryProvider, DefaultDirectoryProvider>();

        // Windows-specific services
        services.AddSingleton<Core.Capture.IScreenCaptureService, Win32CaptureService>();
        services.AddSingleton<IImageEncoder, WicImageEncoder>();
        services.AddSingleton<IClipboardService, WpfClipboardService>();
        services.AddSingleton<IOcrService, WindowsOcrService>();
        services.AddSingleton<INotificationService, TrayNotificationService>();
        services.AddSingleton<IAnnotationEditor, WpfAnnotationEditor>();

        // Pipeline orchestrator
        services.AddSingleton<PostCapturePipeline>();

        // App-level coordinators
        services.AddSingleton<HotkeyManager>();
        services.AddSingleton<CaptureCoordinator>();
        services.AddSingleton<TrayHost>();

        // Window factories
        services.AddTransient<SettingsWindow>();
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Logger.Error(e.Exception, "Unhandled dispatcher exception");
        e.Handled = true;
    }

    private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            Log.Logger.Error(ex, "Unhandled domain exception");
        }
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        Log.Logger.Error(e.Exception, "Unobserved task exception");
        e.SetObserved();
    }

    /// <summary>Tiny IServiceProvider wrapper that owns the underlying provider.</summary>
    private sealed class AppHost : IDisposable
    {
        public AppHost(ServiceProvider services) => Services = services;

        public IServiceProvider Services { get; }

        public void Dispose()
        {
            (Services as IDisposable)?.Dispose();
        }
    }
}
