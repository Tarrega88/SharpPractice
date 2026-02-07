using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using SharpPractice.Services;
using SharpPractice.ViewModels;

namespace SharpPractice;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Setup DI
        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        // Show main window
        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    private void ConfigureServices(IServiceCollection services)
    {
        // Services
        services.AddSingleton<CodeCompilerService>();
        services.AddSingleton<ProblemService>();
        services.AddSingleton<ProgressService>();
        services.AddSingleton<StyleAnalyzerService>();
        services.AddSingleton<TestRunnerService>();

        // ViewModels
        services.AddTransient<MainViewModel>();

        // Views
        services.AddTransient<MainWindow>();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }
}
