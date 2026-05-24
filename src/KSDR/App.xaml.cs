using System.Windows;
using System.Windows.Threading;
using KSDR.Services;
using KSDR.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace KSDR;

public partial class App : Application
{
    public static ServiceProvider Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        AppDomain.CurrentDomain.UnhandledException += OnAppDomainUnhandledException;
        Current.DispatcherUnhandledException += OnDispatcherUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        try
        {
            var collection = new ServiceCollection();
            collection.AddSingleton<PresetManager>();
            collection.AddSingleton<SegmentationService>();
            collection.AddSingleton<CompressionService>();
            collection.AddSingleton<LicenseService>();
            collection.AddSingleton<ImageProcessingService>();
            collection.AddTransient<MainViewModel>();
            Services = collection.BuildServiceProvider();

            LoggingService.Info("Application started");
            LoggingService.Info($"OS: {Environment.OSVersion}");
            LoggingService.Info($".NET: {Environment.Version}");
            LoggingService.Info($"HWID: {HwIdService.GetHardwareId()}");
        }
        catch (Exception ex)
        {
            LoggingService.Exception("Startup failed", ex);
            MessageBox.Show(
                $"Application failed to initialize:\n{ex.Message}",
                "KSDR Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        LoggingService.Info($"Application closed (exit code: {e.ApplicationExitCode})");
        base.OnExit(e);
    }

    private static void OnAppDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        var ex = e.ExceptionObject as Exception;
        LoggingService.Exception("AppDomain unhandled exception", ex!);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        LoggingService.Exception("Dispatcher unhandled exception", e.Exception);
        e.Handled = true;
    }

    private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        LoggingService.Exception("Task unobserved exception", e.Exception);
        e.SetObserved();
    }
}
