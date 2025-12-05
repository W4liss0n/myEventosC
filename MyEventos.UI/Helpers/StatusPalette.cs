using System.Collections.Generic;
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
    public const string DisplayPlanned = "Planejado";
    public const string DisplayCompleted = "Concluído";
    public const string DisplayCancelled = "Cancelado";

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

    public static IReadOnlyList<string> DisplayNames { get; } = new[]
    {
        DisplayPlanned,
        DisplayCompleted,
        DisplayCancelled
    };

    public static StatusInfo Get(string? status)
    {
        if (string.IsNullOrWhiteSpace(status)) return Map[DisplayPlanned];
        var normalized = status.Trim();
        if (Map.TryGetValue(normalized, out var info)) return info;

        var enumValue = EventoStatusHelper.FromString(normalized);
        var display = EventoStatusHelper.ToDisplayName(enumValue);
        return Map.TryGetValue(display, out var mapped) ? mapped : Map[DisplayPlanned];
    }

    private static Dictionary<string, StatusInfo> BuildMap()
    {
        var plannedStorage = EventoStatusHelper.ToStorageString(EventoStatus.Planejado);
        var completedStorage = EventoStatusHelper.ToStorageString(EventoStatus.Concluido);
        var cancelledStorage = EventoStatusHelper.ToStorageString(EventoStatus.Cancelado);

        return new Dictionary<string, StatusInfo>
        {
            { DisplayPlanned, new StatusInfo(plannedStorage, DisplayPlanned, PlannedFg, PlannedBg, PlannedBorder, PlannedAccent) },
            { plannedStorage, new StatusInfo(plannedStorage, DisplayPlanned, PlannedFg, PlannedBg, PlannedBorder, PlannedAccent) },

            { DisplayCompleted, new StatusInfo(completedStorage, DisplayCompleted, CompletedFg, CompletedBg, CompletedBorder, CompletedAccent) },
            { completedStorage, new StatusInfo(completedStorage, DisplayCompleted, CompletedFg, CompletedBg, CompletedBorder, CompletedAccent) },

            { DisplayCancelled, new StatusInfo(cancelledStorage, DisplayCancelled, CancelledFg, CancelledBg, CancelledBorder, CancelledAccent) },
            { cancelledStorage, new StatusInfo(cancelledStorage, DisplayCancelled, CancelledFg, CancelledBg, CancelledBorder, CancelledAccent) },
        };
    }

    private static SolidColorBrush Brush(string hex)
    {
        var color = (Color)ColorConverter.ConvertFromString(hex);
        return new SolidColorBrush(color);
    }
}
