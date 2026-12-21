using System.IO;
using System.Windows;
using System.Windows.Threading;
using LibrarySupport.App.Services;
using LibrarySupport.App.Views;
using LibrarySupport.Core.Abstractions;
using LibrarySupport.Core.Services;
using LibrarySupport.Core.ViewModels;
using LibrarySupport.Core.ViewModels.Pages;
using LibrarySupport.Data;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace LibrarySupport.App;

public partial class App : Application
{
    private IHost? _host;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            Args = e.Args,
            ContentRootPath = AppContext.BaseDirectory,
        });

        // 실제 접속 정보는 커밋하지 않는 appsettings.Local.json 또는 환경 변수로 넣습니다.
        builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true);
        builder.Configuration.AddEnvironmentVariables();

        // --demo: DB 없이 샘플 데이터로 실행
        if (e.Args.Contains("--demo", StringComparer.OrdinalIgnoreCase))
        {
            builder.Configuration.AddInMemoryCollection([new(ServiceCollectionExtensions.ProviderKey, "Demo")]);
        }

        var services = builder.Services;
        services.AddSingleton(TimeProvider.System);
        services.AddLibraryData(builder.Configuration);

        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IWindowService, WindowService>();
        services.AddSingleton<IPageFactory, PageFactory>();
        services.AddSingleton<INavigationService, NavigationService>();

        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();
        services.AddTransient<UserRegistrationViewModel>();
        services.AddTransient<UserRegistrationWindow>();

        services.AddTransient<HomePageViewModel>();
        services.AddTransient<BookSearchPageViewModel>();
        services.AddTransient<BookRegisterPageViewModel>();
        services.AddTransient<UserSearchPageViewModel>();
        services.AddTransient<BookRentalPageViewModel>();
        services.AddTransient<BookReturnPageViewModel>();

        _host = builder.Build();

        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Dispose();
        base.OnExit(e);
    }

    private bool _showingError;

    /// <summary>오류 로그: %LOCALAPPDATA%\\LibrarySupport\\error.log</summary>
    public static string ErrorLogPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LibrarySupport", "error.log");

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ErrorLogPath)!);
            File.AppendAllText(ErrorLogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {e.Exception}{Environment.NewLine}{Environment.NewLine}");
        }
        catch (IOException)
        {
            // 로그를 못 남겨도 앱은 계속 진행합니다.
        }

        // 메시지 상자가 메시지를 처리하는 동안 같은 오류가 다시 나면 대화상자가 계속 쌓이므로 하나만 띄웁니다.
        if (_showingError)
        {
            return;
        }

        _showingError = true;
        try
        {
            MessageBox.Show(e.Exception.Message, "오류", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            _showingError = false;
        }
    }
}
