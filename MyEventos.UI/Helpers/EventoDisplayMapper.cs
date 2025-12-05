using System;
using MyEventos.Domain.Entities;

namespace MyEventos.UI.Helpers;

public static class EventoDisplayMapper
{
    public static EventDisplay ToDisplay(Evento ev)
    {
        var statusEnum = EventoStatusHelper.FromString(ev.Status);
        var displayStatus = EventoStatusHelper.ToDisplayName(statusEnum);
        var department = ev.Departamento ?? string.Empty;
        var time = string.IsNullOrWhiteSpace(ev.Hora) ? string.Empty : ev.Hora;

        return new EventDisplay(
            ev.Id,
            BuildDateTime(ev),
            ev.Data.ToDateTime(TimeOnly.MinValue),
            ev.Descricao,
            ev.Responsavel,
            department,
            displayStatus,
            time,
            ev.Observacoes ?? string.Empty,
            ev.ValorConcreto,
            ev.ValorPrevisto,
            ev.RecurrenceId);
    }

    private static DateTime BuildDateTime(Evento ev)
    {
        var date = ev.Data.ToDateTime(TimeOnly.MinValue);
        if (string.IsNullOrWhiteSpace(ev.Hora))
            return date;

        if (TimeSpan.TryParse(ev.Hora, out var time))
        {
            return ev.Data.ToDateTime(TimeOnly.FromTimeSpan(time));
        }

        return date;
    }
}

public record EventDisplay(
    int Id,
    DateTime Date,
    DateTime DateOnlyValue,
    string Title,
    string Responsible,
    string Department,
    string Status,
    string Time,
    string Notes,
    decimal? ActualValue,
    decimal PlannedValue,
    Guid? RecurrenceId);
