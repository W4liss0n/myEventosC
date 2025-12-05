using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MyEventos.Application.Services;
using MyEventos.Infrastructure;
using MyEventos.UI.ViewModels;
using SQLitePCL;

namespace MyEventos.UI;

public partial class App : System.Windows.Application
{
    private IHost? _host;
    private static string? _logPath;

    protected override void OnStartup(StartupEventArgs e)
    {
        try
        {
            var dpiMode = EnableDpiAwareness();
            InitializeLogging();
            Log($"DPI awareness configurado: {dpiMode}");
            SetupGlobalExceptionHandlers();
            Log("Inicializando aplicação...");

            SQLitePCL.Batteries_V2.Init();
            Log("SQLite inicializado.");

            _host = Host.CreateDefaultBuilder(e.Args)
                .ConfigureServices(services =>
                {
                    // Infra
                    services.AddDbContext<MyEventosContext>(options =>
                        options.UseSqlite(MyEventosContext.BuildConnectionString()));

                    // Serviços de aplicação
                    services.AddScoped<CargoService>();
                    services.AddScoped<OrcamentoService>();
                    services.AddScoped<EventoService>();
                    services.AddScoped<YearSnapshotService>();

                    // Estado compartilhado
                    services.AddSingleton<ActiveYearState>();

                    // ViewModels
                    services.AddSingleton<NavigationViewModel>();
                    services.AddSingleton<DashboardViewModel>();
                    services.AddSingleton<CalendarViewModel>();
                    services.AddSingleton<FinanceViewModel>();
                    services.AddSingleton<ReportsViewModel>();
                    services.AddSingleton<ConfigViewModel>();

                    // UI
                    services.AddSingleton<MainWindow>();
                })
                .Build();

            _host.Start();
            Log("Host iniciado.");

            // Garante que o banco SQLite exista e esteja migrado antes de abrir a UI
            using (var scope = _host.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<MyEventosContext>();
                Log("Aplicando migrações...");
                db.Database.Migrate();
                Log("Migrações concluídas.");
            }

            var window = _host.Services.GetRequiredService<MainWindow>();
            Log("Abrindo janela principal...");
            window.Show();
            base.OnStartup(e);
            Log("Aplicação iniciada com sucesso.");
        }
        catch (Exception ex)
        {
            Log($"Falha na inicialização: {ex}");
            MessageBox.Show("Erro ao iniciar o aplicativo. Consulte o log para detalhes.", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(-1);
        }
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            await _host.StopAsync(TimeSpan.FromSeconds(2));
            _host.Dispose();
        }
        base.OnExit(e);
    }

    private static void InitializeLogging()
    {
        var baseDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MyEventos",
            "logs");
        Directory.CreateDirectory(baseDir);
        _logPath = Path.Combine(baseDir, "app.log");
        File.WriteAllText(_logPath, $"[{DateTime.Now:O}] Log inicializado.{Environment.NewLine}");
    }

    private static void Log(string message)
    {
        if (string.IsNullOrEmpty(_logPath)) return;
        try
        {
            File.AppendAllText(_logPath, $"[{DateTime.Now:O}] {message}{Environment.NewLine}");
        }
        catch
        {
            // Evita crash por erro de log
        }
    }

    private static void SetupGlobalExceptionHandlers()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            Log($"UnhandledException: {args.ExceptionObject}");
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            Log($"UnobservedTaskException: {args.Exception}");
            args.SetObserved();
        };

        System.Windows.Application.Current.DispatcherUnhandledException += (_, args) =>
        {
            Log($"DispatcherUnhandledException: {args.Exception}");
            args.Handled = true;
            MessageBox.Show("Erro inesperado. Consulte o log em %LocalAppData%/MyEventos/logs/app.log", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
        };
    }

    private static string EnableDpiAwareness()
    {
        try
        {
            if (NativeMethods.SetProcessDpiAwarenessContext(NativeMethods.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2))
            {
                return "PerMonitorV2 (user32)";
            }

            var hr = NativeMethods.SetProcessDpiAwareness(NativeMethods.PROCESS_DPI_AWARENESS.PROCESS_PER_MONITOR_DPI_AWARE);
            if (hr == 0) // S_OK
            {
                return "PerMonitor (shcore)";
            }
        }
        catch
        {
            // Ignora e tenta fallback antigo
        }

        try
        {
            if (NativeMethods.SetProcessDPIAware())
            {
                return "System DPI aware (fallback)";
            }
        }
        catch
        {
            // Último recurso falhou, segue sem alterar DPI awareness
        }

        return "Sem alteração";
    }

    private static class NativeMethods
    {
        public static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new(-4);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr dpiContext);

        public enum PROCESS_DPI_AWARENESS
        {
            PROCESS_DPI_UNAWARE = 0,
            PROCESS_SYSTEM_DPI_AWARE = 1,
            PROCESS_PER_MONITOR_DPI_AWARE = 2
        }

        [DllImport("shcore.dll")]
        public static extern int SetProcessDpiAwareness(PROCESS_DPI_AWARENESS value);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();
    }
}
