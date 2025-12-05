using System.Collections.Concurrent;
using MyEventos.Application.Extensions;
using MyEventos.Domain.Entities;

namespace MyEventos.Application.Services;

public class YearSnapshotService
{
    private readonly EventoService _eventoService;
    private readonly OrcamentoService _orcamentoService;
    private readonly ConcurrentDictionary<int, Task<YearSnapshot>> _cache = new();

    public YearSnapshotService(EventoService eventoService, OrcamentoService orcamentoService)
    {
        _eventoService = eventoService;
        _orcamentoService = orcamentoService;
    }

    public Task<YearSnapshot> GetAsync(int year, bool forceRefresh = false)
    {
        if (forceRefresh)
        {
            _cache.TryRemove(year, out _);
        }

        return _cache.GetOrAdd(year, BuildAsync);
    }

    public void Invalidate(int year)
    {
        _cache.TryRemove(year, out _);
    }

    private async Task<YearSnapshot> BuildAsync(int year)
    {
        var events = await _eventoService.ListByYearAsync(year);
        var finance = await _orcamentoService.GetFinanceSnapshotAsync(year);

        var eventsByMonth = MonthInfos.All.ToDictionary(
            m => m.Index,
            m => (IReadOnlyList<Evento>)events.Where(e => e.MesRef == m.Index).ToList());

        var monthSummaries = MonthInfos.All.Select(month =>
        {
            var list = eventsByMonth.TryGetValue(month.Index, out var evs) ? evs : Array.Empty<Evento>();
            var activeEvents = list.WhereActive().ToList();
            decimal planned = 0;
            decimal actual = 0;
            foreach (var ev in activeEvents)
            {
                planned += ev.ValorPrevisto;
                if (ev.ValorConcreto is not null) actual += ev.ValorConcreto.Value;
            }

            return new MonthSummary(month.Name, planned, actual, activeEvents.Count);
        }).ToList();

        return new YearSnapshot(year, eventsByMonth, monthSummaries, finance);
    }
}

public record YearSnapshot(
    int Year,
    IReadOnlyDictionary<int, IReadOnlyList<Evento>> EventsByMonth,
    IReadOnlyList<MonthSummary> MonthSummaries,
    FinanceSnapshot Finance);
