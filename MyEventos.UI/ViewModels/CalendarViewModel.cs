using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.ComponentModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyEventos.Application.Services;
using MyEventos.Domain.Entities;

namespace MyEventos.UI.ViewModels;

public partial class CalendarViewModel : BaseViewModel
{
    private readonly EventoService _eventoService;
    private readonly ActiveYearState _yearState;
    private readonly Dictionary<string, List<CalendarEventItem>> _monthEventsCache = new();

    public ObservableCollection<MonthCardItem> Months { get; } = new();
    public ObservableCollection<DayItem> Days { get; } = new();
    public int Year
    {
        get => _year;
        private set => SetProperty(ref _year, value);
    }
    private int _year;
    public IReadOnlyList<MonthTab> MonthTabs { get; } = MonthLabels.Labels
        .Select((l, i) => new MonthTab(i, l[..3]))
        .ToList();

    public IAsyncRelayCommand LoadCommand { get; }
    public IAsyncRelayCommand BackToMonthsCommand { get; }

    [ObservableProperty] private bool _isMonthsView = true;
    [ObservableProperty] private int _selectedMonthIndex;
    [ObservableProperty] private string _currentMonthTitle = string.Empty;

    public CalendarViewModel(EventoService eventoService, ActiveYearState yearState)
    {
        _eventoService = eventoService;
        _yearState = yearState;
        Year = _yearState.Year;
        _yearState.PropertyChanged += OnYearStateChanged;
        SelectedMonthIndex = DateTime.Now.Month - 1;
        LoadCommand = new AsyncRelayCommand(LoadAsync);
        BackToMonthsCommand = new AsyncRelayCommand(BackToMonthsAsync);
        GoToMonthCommand = new AsyncRelayCommand<int>(GoToMonthByIndexAsync);
        CreateEventCommand = new AsyncRelayCommand<NewEventData?>(async data =>
        {
            // Este comando é preenchido pela View passando o dia via CurrentDayForEvent
            if (data is null || _currentDayForEvent is null)
                return;
            await CreateEventAsync(_currentDayForEvent, data);
        });
        CurrentMonthTitle = $"Agenda de {MonthLabels.Labels[SelectedMonthIndex]} ({Year})";
    }

    private DayItem? _currentDayForEvent;

    private async void OnYearStateChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ActiveYearState.Year))
            return;

        Year = _yearState.Year;
        _monthEventsCache.Clear();
        Months.Clear();
        Days.Clear();
        if (LoadCommand.CanExecute(null))
        {
            await LoadCommand.ExecuteAsync(null);
        }
    }

    private async Task LoadAsync()
    {
        Debug.WriteLine("[Calendar] LoadAsync start");
        Months.Clear();
        _monthEventsCache.Clear();

        // Busca todos os eventos do ano em uma única ida ao banco e só então
        // distribui por mês. Evita 12 consultas sequenciais (uma por mês),
        // reduzindo bastante a latência ao abrir o calendário.
        var monthCards = new List<MonthCardItem>(12);
        for (var i = 1; i <= 12; i++)
        {
            var current = await GetMonthEventsAsync(Year, i);
            var date = new DateOnly(Year, i, 1);
            var prevDate = date.AddMonths(-1);
            var nextDate = date.AddMonths(1);
            var prev = await GetMonthEventsAsync(prevDate.Year, prevDate.Month);
            var next = await GetMonthEventsAsync(nextDate.Year, nextDate.Month);
            var combined = current.Concat(prev).Concat(next).ToList();

            Debug.WriteLine($"[Calendar] Month {i} '{MonthLabels.Labels[i - 1]}' events: {current.Count}");
            var daysPreview = BuildMonthPreview(Year, i, combined);
            monthCards.Add(new MonthCardItem(
                MonthLabels.Labels[i - 1],
                current.Count,
                daysPreview,
                current));
        }
        foreach (var card in monthCards)
        {
            Months.Add(card);
        }

        // prepara dias do mês atual
        await GoToMonthAsync(SelectedMonthIndex, false);
        IsMonthsView = true;
        Debug.WriteLine("[Calendar] LoadAsync end");
    }

    public async Task GoToMonthAsync(int monthIndex, bool switchView = true)
    {
        Debug.WriteLine($"[Calendar] GoToMonthAsync -> index {monthIndex}");
        SelectedMonthIndex = monthIndex;
        CurrentMonthTitle = $"{MonthLabels.Labels[monthIndex]} ({Year})";
        await LoadDaysAsync();
        if (switchView)
        {
            IsMonthsView = false;
            Debug.WriteLine("[Calendar] Switching to days view");
        }
    }

    private async Task LoadDaysAsync()
    {
        Debug.WriteLine($"[Calendar] LoadDaysAsync month {SelectedMonthIndex + 1}");
        var month = SelectedMonthIndex + 1;
        var firstDay = new DateOnly(Year, month, 1);
        var prevDate = firstDay.AddMonths(-1);
        var nextDate = firstDay.AddMonths(1);

        var current = await GetMonthEventsAsync(Year, month);
        var prev = await GetMonthEventsAsync(prevDate.Year, prevDate.Month);
        var next = await GetMonthEventsAsync(nextDate.Year, nextDate.Month);
        var allEvents = current.Concat(prev).Concat(next).ToList();

        var eventsByDay = allEvents
            .GroupBy(e => DateOnly.FromDateTime(e.Date))
            .ToDictionary(g => g.Key, g => g.ToList());

        var firstDow = (int)firstDay.DayOfWeek; // 0 = Sunday
        var totalDays = DateTime.DaysInMonth(Year, month);

        var position = 0;
        var dayItems = new List<DayItem>(42);

        DayItem AddDay(DateOnly date, bool isOtherMonth, IReadOnlyList<CalendarEventItem>? evs = null)
        {
            var dow = (int)date.DayOfWeek;
            var isWeekend = date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            var row = position / 7;
            var col = position % 7;
            var item = new DayItem(
                date.Day,
                MonthLabels.Labels[date.Month - 1],
                WeekdayLabel(dow),
                evs ?? Array.Empty<CalendarEventItem>(),
                isOtherMonth,
                isWeekend,
                row,
                col,
                date);
            dayItems.Add(item);
            position++;
            return item;
        }

        // Leading days from previous month
        for (var offset = firstDow; offset > 0; offset--)
        {
            var date = firstDay.AddDays(-offset);
            eventsByDay.TryGetValue(date, out var evs);
            AddDay(date, true, evs);
        }

        // Current month days
        for (var day = 1; day <= totalDays; day++)
        {
            var date = new DateOnly(Year, month, day);
            eventsByDay.TryGetValue(date, out var evts);
            AddDay(date, false, evts ?? new List<CalendarEventItem>());
        }

        // Trailing days to complete the last week
        var remainder = dayItems.Count % 7;
        if (remainder != 0)
        {
            var filler = 7 - remainder;
            var nextStart = firstDay.AddDays(totalDays);
            for (var i = 0; i < filler; i++)
            {
                var date = nextStart.AddDays(i);
                eventsByDay.TryGetValue(date, out var evs);
                AddDay(date, true, evs);
            }
        }

        Days.Clear();
        foreach (var day in dayItems)
        {
            Days.Add(day);
        }
        Debug.WriteLine($"[Calendar] Days built: {Days.Count}");
    }

    private Task BackToMonthsAsync()
    {
        IsMonthsView = true;
        return Task.CompletedTask;
    }

    public IAsyncRelayCommand<int> GoToMonthCommand { get; }
    public IAsyncRelayCommand<NewEventData?> CreateEventCommand { get; }

    private async Task GoToMonthByIndexAsync(int index)
    {
        if (index < 0 || index > 11)
            return;
        await GoToMonthAsync(index, true);
    }

    public async Task CreateEventAsync(DayItem day, NewEventData data)
    {
        _currentDayForEvent = null;

        var baseDate = day.Date;
        var dates = BuildRecurrenceDates(baseDate, data.Recurrence);
        Debug.WriteLine($"[Calendar] CreateEventAsync {baseDate:yyyy-MM-dd} - {data.Title} ({dates.Count} datas)");
        Guid? recurrenceId = data.Recurrence is null ? null : Guid.NewGuid();

        var affectedMonths = new HashSet<(int year, int month)>();
        foreach (var date in dates)
        {
            await _eventoService.CreateAsync(
                date.Year,
                date.Month,
                date.Day,
                data.Title,
                data.Responsible,
                data.Department,
                data.Status,
                data.ValorPrevisto,
                data.Time,
                null,
                data.Observacoes,
                recurrenceId);
            affectedMonths.Add((date.Year, date.Month));
        }

        foreach (var entry in affectedMonths)
        {
            InvalidateMonthCache(entry.year, entry.month);
        }

        await LoadDaysAsync();
        for (var i = 0; i < 12; i++)
        {
            await RefreshMonthCardAsync(i);
        }
    }

    public void BeginCreateEventFor(DayItem day)
    {
        _currentDayForEvent = day;
    }

    public async Task DeleteEventAsync(CalendarEventItem ev, RecurrenceDeletionScope scope = RecurrenceDeletionScope.Single)
    {
        if (scope == RecurrenceDeletionScope.Single || ev.RecurrenceId is null)
        {
            await _eventoService.DeleteAsync(ev.Id);
            InvalidateMonthCache(ev.Date.Year, ev.Date.Month);
            await LoadDaysAsync();
            await RefreshMonthCardAsync(ev.Date.Month - 1);
            return;
        }

        var dateOnly = DateOnly.FromDateTime(ev.Date);
        if (scope == RecurrenceDeletionScope.ThisAndFuture)
        {
            await _eventoService.DeleteSeriesFromAsync(ev.RecurrenceId.Value, dateOnly);
        }
        else
        {
            await _eventoService.DeleteSeriesAsync(ev.RecurrenceId.Value);
        }

        _monthEventsCache.Clear();
        await LoadDaysAsync();
        for (var i = 0; i < 12; i++)
        {
            await RefreshMonthCardAsync(i);
        }
    }

    public async Task EditEventAsync(CalendarEventItem ev, NewEventData data)
    {
        await _eventoService.UpdateAsync(
            ev.Id,
            status: data.Status,
            valorConcreto: data.ValorPrevisto, // usando campo de atualização rápida para valor realizado
            descricao: data.Title,
            responsavel: data.Responsible,
            departamento: data.Department,
            hora: data.Time,
            observacoes: data.Observacoes);

        InvalidateMonthCache(ev.Date.Year, ev.Date.Month);
        await LoadDaysAsync();
        await RefreshMonthCardAsync(ev.Date.Month - 1);
    }

    public async Task QuickUpdateAsync(CalendarEventItem ev, string status, decimal? valorConcreto)
    {
        await _eventoService.UpdateAsync(ev.Id, status: status, valorConcreto: valorConcreto);
        InvalidateMonthCache(ev.Date.Year, ev.Date.Month);
        await LoadDaysAsync();
        await RefreshMonthCardAsync(ev.Date.Month - 1);
    }

    private static IReadOnlyList<DateOnly> BuildRecurrenceDates(DateOnly start, RecurrenceRequest? recurrence)
    {
        if (recurrence is null || recurrence.Kind == RecurrenceKind.None)
        {
            return new List<DateOnly> { start };
        }

        var count = Math.Max(1, recurrence.Occurrences);
        var dates = new List<DateOnly>(count);

        switch (recurrence.Kind)
        {
            case RecurrenceKind.Weekly:
                for (var i = 0; i < count; i++)
                {
                    dates.Add(start.AddDays(i * 7));
                }
                break;
            case RecurrenceKind.Monthly:
                var targetDay = start.Day;
                var ordinal = GetOrdinalInMonth(start);
                var dow = start.DayOfWeek;
                for (var i = 0; i < count; i++)
                {
                    var candidateMonth = start.AddMonths(i);
                    DateOnly date;
                    if (recurrence.UseDayOfMonth)
                    {
                        var daysInMonth = DateTime.DaysInMonth(candidateMonth.Year, candidateMonth.Month);
                        var dayNumber = Math.Min(targetDay, daysInMonth);
                        date = new DateOnly(candidateMonth.Year, candidateMonth.Month, dayNumber);
                    }
                    else
                    {
                        date = GetNthWeekdayOfMonth(candidateMonth.Year, candidateMonth.Month, ordinal, dow);
                    }
                    dates.Add(date);
                }
                break;
            default:
                dates.Add(start);
                break;
        }

        return dates;
    }

    private static int GetOrdinalInMonth(DateOnly date)
    {
        return ((date.Day - 1) / 7) + 1;
    }

    private static DateOnly GetNthWeekdayOfMonth(int year, int month, int occurrence, DayOfWeek dayOfWeek)
    {
        var firstDay = new DateOnly(year, month, 1);
        var offset = ((int)dayOfWeek - (int)firstDay.DayOfWeek + 7) % 7;
        var day = 1 + offset + (occurrence - 1) * 7;
        var daysInMonth = DateTime.DaysInMonth(year, month);
        if (day > daysInMonth)
        {
            day -= 7;
            if (day < 1) day = daysInMonth;
        }
        return new DateOnly(year, month, day);
    }

    private async Task RefreshMonthCardAsync(int monthIndex)
    {
        if (monthIndex is < 0 or > 11)
            return;

        var month = monthIndex + 1;
        var mapped = await GetMonthEventsAsync(Year, month);
        var date = new DateOnly(Year, month, 1);
        var prevDate = date.AddMonths(-1);
        var nextDate = date.AddMonths(1);
        var prev = await GetMonthEventsAsync(prevDate.Year, prevDate.Month);
        var next = await GetMonthEventsAsync(nextDate.Year, nextDate.Month);
        var combined = mapped.Concat(prev).Concat(next).ToList();

        var daysPreview = BuildMonthPreview(Year, month, combined);

        if (monthIndex < Months.Count)
        {
            Months[monthIndex] = new MonthCardItem(
                MonthLabels.Labels[monthIndex],
                mapped.Count,
                daysPreview,
                mapped);
        }
    }

    private void InvalidateMonthCache(int year, int month)
        => _monthEventsCache.Remove(CacheKey(year, month));

    private async Task<List<CalendarEventItem>> GetMonthEventsAsync(int year, int month)
    {
        var key = CacheKey(year, month);
        if (_monthEventsCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var list = await _eventoService.ListByMonthAsync(year, month);
        var mapped = list.Select(MapEvent).ToList();
        _monthEventsCache[key] = mapped;
        return mapped;
    }

    private static string CacheKey(int year, int month) => $"{year:D4}-{month:D2}";

    private static CalendarEventItem MapEvent(Evento ev) => new(
        ev.Id,
        ev.Data.ToDateTime(TimeOnly.MinValue),
        ev.Descricao,
        ev.Responsavel,
        ev.Departamento ?? string.Empty,
        ev.Status ?? "Planejado",
        ev.Hora ?? string.Empty,
        ev.Observacoes ?? string.Empty,
        ev.ValorConcreto,
        ev.ValorPrevisto,
        ev.RecurrenceId);

    private static string WeekdayLabel(int dow)
    {
        return dow switch
        {
            0 => "DOM",
            1 => "SEG",
            2 => "TER",
            3 => "QUA",
            4 => "QUI",
            5 => "SEX",
            6 => "SÁB",
            _ => string.Empty
        };
    }

    private static IReadOnlyList<MonthDayPreview> BuildMonthPreview(
        int year,
        int month,
        IReadOnlyList<CalendarEventItem> events)
    {
        var previews = new List<MonthDayPreview>(42);
        var firstDay = new DateOnly(year, month, 1);
        var firstDow = (int)firstDay.DayOfWeek; // 0 = Sunday
        var startDate = firstDay.AddDays(-firstDow);
        const int totalCells = 42; // 6 weeks grid to keep layout stable

        for (var i = 0; i < totalCells; i++)
        {
            var date = startDate.AddDays(i);
            var isCurrentMonth = date.Month == month;
            var dayNumber = date.Day;
            var eventsOfDay = events
                .Where(e => e.Date.Year == date.Year &&
                            e.Date.Month == date.Month &&
                            e.Date.Day == date.Day)
                .ToList();
            if (!isCurrentMonth)
            {
                // No destaque de mês, não mostramos eventos dos dias de outros meses
                eventsOfDay.Clear();
            }
            var status = ComputeDayStatus(eventsOfDay);

            previews.Add(new MonthDayPreview(
                dayNumber,
                isCurrentMonth,
                eventsOfDay.Count > 0,
                eventsOfDay,
                date,
                status));
        }

        return previews;
    }

    private static DayEventStatus ComputeDayStatus(IReadOnlyList<CalendarEventItem> events)
    {
        if (events.Count == 0) return DayEventStatus.None;

        var hasCancelled = events.Any(e => IsCancelled(e.Status));
        var hasCompleted = events.Any(e => IsCompleted(e.Status));
        var hasPlanned = events.Any(e => IsPlanned(e.Status));

        if (hasCompleted) return DayEventStatus.Completed;
        if (hasCancelled && !hasPlanned) return DayEventStatus.Cancelled;
        return DayEventStatus.Planned;
    }

    private static bool IsCancelled(string status)
        => status.Contains("cancel", StringComparison.OrdinalIgnoreCase);

    private static bool IsCompleted(string status)
        => status.Contains("realiz", StringComparison.OrdinalIgnoreCase) ||
           status.Contains("conclu", StringComparison.OrdinalIgnoreCase);

    private static bool IsPlanned(string status)
    {
        if (string.IsNullOrWhiteSpace(status)) return true;
        return !IsCancelled(status) && !IsCompleted(status);
    }
}

public record MonthCardItem(string MonthLabel, int Count, IReadOnlyList<MonthDayPreview> Days, IReadOnlyList<CalendarEventItem> Events)
{
    public bool HasEvents => Count > 0;
}
public record CalendarEventItem(int Id, DateTime Date, string Title, string Responsible, string Department, string Status, string Time, string Notes, decimal? ActualValue = null, decimal PlannedValue = 0, Guid? RecurrenceId = null);
public record DayItem(int Day, string MonthLabel, string WeekdayLabel, IReadOnlyList<CalendarEventItem> Events, bool IsOtherMonth = false, bool IsWeekend = false, int Row = 0, int Column = 0, DateOnly Date = new());
public record MonthTab(int Index, string Label);
public record NewEventData(string Title, string Responsible, string Department, string Status, decimal ValorPrevisto, string? Time, string? Observacoes, RecurrenceRequest? Recurrence = null);
public record RecurrenceRequest(RecurrenceKind Kind, bool UseDayOfMonth, int Occurrences);
public enum RecurrenceKind
{
    None,
    Weekly,
    Monthly
}
public enum RecurrenceDeletionScope
{
    Single,
    ThisAndFuture,
    WholeSeries
}
public record MonthDayPreview(int DayNumber, bool IsCurrentMonth, bool HasEvents, IReadOnlyList<CalendarEventItem> Events, DateOnly Date, DayEventStatus DayStatus);
public enum DayEventStatus
{
    None,
    Planned,
    Completed,
    Cancelled
}
