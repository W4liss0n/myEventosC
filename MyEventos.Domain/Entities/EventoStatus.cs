using System;
using System.Collections.Generic;

namespace MyEventos.Domain.Entities;

public enum EventoStatus
{
    Planejado,
    Concluido,
    Cancelado
}

public static class EventoStatusHelper
{
    public const string DefaultStorage = "planejado";

    private static readonly IReadOnlyDictionary<EventoStatus, string> StorageMap = new Dictionary<EventoStatus, string>
    {
        { EventoStatus.Planejado, DefaultStorage },
        { EventoStatus.Concluido, "concluido" },
        { EventoStatus.Cancelado, "cancelado" }
    };

    private static readonly IReadOnlyDictionary<EventoStatus, string> DisplayMap = new Dictionary<EventoStatus, string>
    {
        { EventoStatus.Planejado, "Planejado" },
        { EventoStatus.Concluido, "Concluído" },
        { EventoStatus.Cancelado, "Cancelado" }
    };

    public static IReadOnlyList<string> DisplayNames { get; } = new[]
    {
        DisplayMap[EventoStatus.Planejado],
        DisplayMap[EventoStatus.Concluido],
        DisplayMap[EventoStatus.Cancelado]
    };

    public static EventoStatus FromString(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return EventoStatus.Planejado;

        var normalized = value.Trim().ToLowerInvariant();

        if (normalized.Contains("cancel"))
            return EventoStatus.Cancelado;

        if (normalized.Contains("concl") || normalized.Contains("realiz"))
            return EventoStatus.Concluido;

        return EventoStatus.Planejado;
    }

    public static string ToStorageString(EventoStatus status)
        => StorageMap.TryGetValue(status, out var stored) ? stored : StorageMap[EventoStatus.Planejado];

    public static string ToDisplayName(EventoStatus status)
        => DisplayMap.TryGetValue(status, out var display) ? display : DisplayMap[EventoStatus.Planejado];

    public static bool IsCancelled(string? value) => FromString(value) == EventoStatus.Cancelado;
    public static bool IsCompleted(string? value) => FromString(value) == EventoStatus.Concluido;
    public static bool IsPlanned(string? value) => FromString(value) == EventoStatus.Planejado;
}
