using System;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MyEventos.Application.Services;
using MyEventos.Infrastructure;
using MyEventos.UI.ViewModels;

namespace MyEventos.UI;

public partial class App : System.Windows.Application
{
    private IHost? _host;

    protected override void OnStartup(StartupEventArgs e)
    {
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

        var window = _host.Services.GetRequiredService<MainWindow>();
        window.Show();
        base.OnStartup(e);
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
}
