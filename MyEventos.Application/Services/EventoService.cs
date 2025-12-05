using Microsoft.EntityFrameworkCore;
using MyEventos.Domain.Entities;
using MyEventos.Infrastructure;

namespace MyEventos.Application.Services;

public static class MonthLabels
{
    public static readonly string[] Labels = new[]
    {
        "Janeiro", "Fevereiro", "Março", "Abril", "Maio", "Junho",
        "Julho", "Agosto", "Setembro", "Outubro", "Novembro", "Dezembro"
    };
}

public class EventoService
{
    private readonly MyEventosContext _ctx;

    public EventoService(MyEventosContext ctx)
    {
        _ctx = ctx;
    }

    public async Task<Evento> CreateAsync(
        int year,
        int month,
        int day,
        string titulo,
        string responsavel,
        string departamento,
        string status,
        decimal valorPrevisto,
        string? hora = null,
        decimal? valorConcreto = null,
        string? observacoes = null,
        Guid? recurrenceId = null,
        CancellationToken ct = default)
    {
        var evt = new Evento
        {
            Data = new DateOnly(year, month, day),
            Descricao = titulo,
            Responsavel = responsavel,
            Departamento = departamento,
            Status = status,
            Hora = hora,
            ValorPrevisto = valorPrevisto,
            ValorConcreto = valorConcreto,
            Observacoes = observacoes,
            RecurrenceId = recurrenceId
        };
        evt.NormalizarValores();
        evt.SincronizarPeriodo();

        _ctx.Eventos.Add(evt);
        await _ctx.SaveChangesAsync(ct);
        return evt;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var evt = await _ctx.Eventos.FindAsync(new object?[] { id }, ct);
        if (evt is null) return false;
        _ctx.Eventos.Remove(evt);
        await _ctx.SaveChangesAsync(ct);
        return true;
    }

    public async Task<int> DeleteSeriesAsync(Guid recurrenceId, CancellationToken ct = default)
    {
        var events = await _ctx.Eventos.Where(e => e.RecurrenceId == recurrenceId).ToListAsync(ct);
        if (events.Count == 0) return 0;
        _ctx.Eventos.RemoveRange(events);
        await _ctx.SaveChangesAsync(ct);
        return events.Count;
    }

    public async Task<int> DeleteSeriesFromAsync(Guid recurrenceId, DateOnly fromDateInclusive, CancellationToken ct = default)
    {
        var events = await _ctx.Eventos
            .Where(e => e.RecurrenceId == recurrenceId && e.Data >= fromDateInclusive)
            .ToListAsync(ct);
        if (events.Count == 0) return 0;
        _ctx.Eventos.RemoveRange(events);
        await _ctx.SaveChangesAsync(ct);
        return events.Count;
    }

    public async Task<Evento?> UpdateAsync(
        int id,
        string? status = null,
        decimal? valorConcreto = null,
        string? descricao = null,
        string? responsavel = null,
        string? departamento = null,
        string? hora = null,
        decimal? valorPrevisto = null,
        string? observacoes = null,
        CancellationToken ct = default)
    {
        var evt = await _ctx.Eventos.FindAsync(new object?[] { id }, ct);
        if (evt is null) return null;

        if (status is not null) evt.Status = status;
        if (valorConcreto is not null) evt.ValorConcreto = Math.Max(0, valorConcreto.Value);
        if (descricao is not null) evt.Descricao = descricao;
        if (responsavel is not null) evt.Responsavel = responsavel;
        if (departamento is not null) evt.Departamento = departamento;
        if (hora is not null) evt.Hora = hora;
        if (valorPrevisto is not null) evt.ValorPrevisto = Math.Max(0, valorPrevisto.Value);
        if (observacoes is not null) evt.Observacoes = observacoes;

        evt.NormalizarValores();
        await _ctx.SaveChangesAsync(ct);
        return evt;
    }

    public async Task<List<Evento>> ListByMonthAsync(int year, int month, CancellationToken ct = default)
    {
        return await _ctx.Eventos
            .AsNoTracking()
            .Where(e => e.AnoRef == year && e.MesRef == month)
            .OrderBy(e => e.Data)
            .ToListAsync(ct);
    }

    public async Task<List<Evento>> ListByYearAsync(int year, CancellationToken ct = default)
    {
        return await _ctx.Eventos
            .AsNoTracking()
            .Where(e => e.AnoRef == year)
            .OrderBy(e => e.MesRef)
            .ThenBy(e => e.Data)
            .ThenBy(e => e.Hora)
            .ToListAsync(ct);
    }

    public async Task<List<Evento>> ListUpcomingAsync(DateOnly start, int limit = 8, CancellationToken ct = default)
    {
        var query = _ctx.Eventos
            .Where(e => e.Data >= start)
            .OrderBy(e => e.Data)
            .ThenBy(e => e.Hora);

        var events = new List<Evento>();
        await foreach (var ev in query.AsAsyncEnumerable().WithCancellation(ct))
        {
            if (IsCancelled(ev.Status)) continue;
            events.Add(ev);
            if (events.Count >= limit) break;
        }
        return events;
    }

    public async Task<List<Evento>> ListLatestAsync(int limit = 8, CancellationToken ct = default)
    {
        var raw = await _ctx.Eventos
            .OrderByDescending(e => e.Data)
            .ThenByDescending(e => e.Hora)
            .Take(limit * 2)
            .ToListAsync(ct);

        var events = new List<Evento>();
        foreach (var ev in raw)
        {
            if (IsCancelled(ev.Status)) continue;
            events.Add(ev);
            if (events.Count >= limit) break;
        }
        return events;
    }

    public async Task<int> CountConcludedAsync(int year, CancellationToken ct = default)
    {
        var events = await _ctx.Eventos.Where(e => e.AnoRef == year).ToListAsync(ct);
        var count = 0;
        foreach (var ev in events)
        {
            if (IsCancelled(ev.Status)) continue;
            if ((ev.Status ?? string.Empty).Contains("realiz", StringComparison.OrdinalIgnoreCase))
                count++;
        }
        return count;
    }

    public async Task<List<MonthSummary>> SummariesByMonthAsync(int year, CancellationToken ct = default)
    {
        var summaries = new List<MonthSummary>();
        for (var month = 1; month <= 12; month++)
        {
            var events = await _ctx.Eventos
                .Where(e => e.AnoRef == year && e.MesRef == month)
                .ToListAsync(ct);
            decimal planned = 0;
            decimal actual = 0;
            var count = 0;
            foreach (var ev in events)
            {
                if (IsCancelled(ev.Status)) continue;
                planned += ev.ValorPrevisto;
                if (ev.ValorConcreto is not null) actual += ev.ValorConcreto.Value;
                count++;
            }
            summaries.Add(new MonthSummary(MonthLabels.Labels[month - 1], planned, actual, count));
        }
        return summaries;
    }

    private static bool IsCancelled(string? status)
        => (status ?? string.Empty).Contains("cancel", StringComparison.OrdinalIgnoreCase);
}

public record MonthSummary(string Month, decimal Planned, decimal Actual, int Events);
