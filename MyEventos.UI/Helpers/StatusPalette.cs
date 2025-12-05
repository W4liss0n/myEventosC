using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using MyEventos.Domain.Entities;

namespace MyEventos.UI.Helpers;

public record StatusInfo(
    string Storage,
    string Display,
    SolidColorBrush Foreground,
    SolidColorBrush Background,
    SolidColorBrush Border,
    SolidColorBrush Accent);

public static class StatusPalette
{
    private static readonly SolidColorBrush PlannedBg = Brush("#e0edff");
    private static readonly SolidColorBrush PlannedBorder = Brush("#93c5fd");
    private static readonly SolidColorBrush PlannedFg = Brush("#1d4ed8");
    private static readonly SolidColorBrush PlannedAccent = Brush("#2563eb");

    private static readonly SolidColorBrush CompletedBg = Brush("#dcfce7");
    private static readonly SolidColorBrush CompletedBorder = Brush("#86efac");
    private static readonly SolidColorBrush CompletedFg = Brush("#15803d");
    private static readonly SolidColorBrush CompletedAccent = Brush("#16a34a");

    private static readonly SolidColorBrush CancelledBg = Brush("#fee2e2");
    private static readonly SolidColorBrush CancelledBorder = Brush("#fecdd3");
    private static readonly SolidColorBrush CancelledFg = Brush("#b91c1c");
    private static readonly SolidColorBrush CancelledAccent = Brush("#ef4444");

    private static readonly Dictionary<string, StatusInfo> Map = BuildMap();

    public static IReadOnlyList<string> DisplayNames => EventoStatusHelper.DisplayNames;

    public static StatusInfo Get(string? status)
    {
        var defaultDisplay = EventoStatusHelper.ToDisplayName(EventoStatus.Planejado);
        if (string.IsNullOrWhiteSpace(status)) return Map[defaultDisplay];
        var normalized = status.Trim();
        if (Map.TryGetValue(normalized, out var info)) return info;

        var enumValue = EventoStatusHelper.FromString(normalized);
        var display = EventoStatusHelper.ToDisplayName(enumValue);
        return Map.TryGetValue(display, out var mapped) ? mapped : Map[defaultDisplay];
    }

    private static Dictionary<string, StatusInfo> BuildMap()
    {
        var planned = EventoStatusHelper.Infos.First(i => i.Enum == EventoStatus.Planejado);
        var completed = EventoStatusHelper.Infos.First(i => i.Enum == EventoStatus.Concluido);
        var cancelled = EventoStatusHelper.Infos.First(i => i.Enum == EventoStatus.Cancelado);

        return new Dictionary<string, StatusInfo>
        {
            { planned.Display, new StatusInfo(planned.Storage, planned.Display, PlannedFg, PlannedBg, PlannedBorder, PlannedAccent) },
            { planned.Storage, new StatusInfo(planned.Storage, planned.Display, PlannedFg, PlannedBg, PlannedBorder, PlannedAccent) },

            { completed.Display, new StatusInfo(completed.Storage, completed.Display, CompletedFg, CompletedBg, CompletedBorder, CompletedAccent) },
            { completed.Storage, new StatusInfo(completed.Storage, completed.Display, CompletedFg, CompletedBg, CompletedBorder, CompletedAccent) },

            { cancelled.Display, new StatusInfo(cancelled.Storage, cancelled.Display, CancelledFg, CancelledBg, CancelledBorder, CancelledAccent) },
            { cancelled.Storage, new StatusInfo(cancelled.Storage, cancelled.Display, CancelledFg, CancelledBg, CancelledBorder, CancelledAccent) },
        };
    }

    private static SolidColorBrush Brush(string hex)
    {
        var color = (Color)ColorConverter.ConvertFromString(hex);
        return new SolidColorBrush(color);
    }
}
