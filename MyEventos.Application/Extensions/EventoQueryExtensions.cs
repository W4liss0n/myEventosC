using System.Linq;
using MyEventos.Domain.Entities;

namespace MyEventos.Application.Extensions;

public static class EventoQueryExtensions
{
    private static readonly string Cancelled = EventoStatusHelper.ToStorageString(EventoStatus.Cancelado);
    private static readonly string Completed = EventoStatusHelper.ToStorageString(EventoStatus.Concluido);

    public static IQueryable<Evento> WhereActive(this IQueryable<Evento> source)
        => source.Where(e => e.Status != Cancelled);

    public static IEnumerable<Evento> WhereActive(this IEnumerable<Evento> source)
        => source.Where(e => !EventoStatusHelper.IsCancelled(e.Status));

    public static IQueryable<Evento> WhereCancelled(this IQueryable<Evento> source)
        => source.Where(e => e.Status == Cancelled);

    public static IEnumerable<Evento> WhereCancelled(this IEnumerable<Evento> source)
        => source.Where(e => EventoStatusHelper.IsCancelled(e.Status));

    public static IQueryable<Evento> WhereCompleted(this IQueryable<Evento> source)
        => source.Where(e => e.Status == Completed);

    public static IEnumerable<Evento> WhereCompleted(this IEnumerable<Evento> source)
        => source.Where(e => EventoStatusHelper.IsCompleted(e.Status));
}
