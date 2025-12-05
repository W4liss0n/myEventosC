using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyEventos.Application;
using MyEventos.Application.Services;
using MyEventos.Domain.Entities;
using MyEventos.UI.Helpers;

namespace MyEventos.UI.ViewModels;

public partial class CalendarViewModel : YearAwareViewModel
{
    private readonly EventoService _eventoService;
    private readonly YearSnapshotService _snapshotService;
    private readonly Dictionary<string, List<CalendarEventItem>> _monthEventsCache = new();

    public ObservableCollection<MonthCardItem> Months { get; } = new();
    public ObservableCollection<DayItem> Days { get; } = new();
    public IReadOnlyList<MonthTab> MonthTabs { get; } = MonthInfos.All
        .Select(m => new MonthTab(m.Index - 1, m.Abbrev))
        .ToList();

    public IAsyncRelayCommand LoadCommand { get; }
    public IAsyncRelayCommand BackToMonthsCommand { get; }

    [ObservableProperty] private bool _isMonthsView = true;
    [ObservableProperty] private int _selectedMonthIndex;
    [ObservableProperty] private string _currentMonthTitle = string.Empty;

    public CalendarViewModel(EventoService eventoService, YearSnapshotService snapshotService, ActiveYearState yearState)
        : base(yearState)
    {
        _eventoService = eventoService;
        _snapshotService = snapshotService;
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
        CurrentMonthTitle = $"Agenda de {MonthInfos.All[SelectedMonthIndex].Name} ({Year})";
    }

    private DayItem? _currentDayForEvent;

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

            Debug.WriteLine($"[Calendar] Month {i} '{MonthInfos.All[i - 1].Name}' events: {current.Count}");
            var daysPreview = BuildMonthPreview(Year, i, combined);
            monthCards.Add(new MonthCardItem(
                MonthInfos.All[i - 1].Name,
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
    protected override async Task ReloadAsync()
    {
        _monthEventsCache.Clear();
        Months.Clear();
        Days.Clear();
        if (LoadCommand.CanExecute(null))
        {
            await LoadCommand.ExecuteAsync(null);
        }
    }

    public async Task GoToMonthAsync(int monthIndex, bool switchView = true)
    {
        Debug.WriteLine($"[Calendar] GoToMonthAsync -> index {monthIndex}");
        SelectedMonthIndex = monthIndex;
        CurrentMonthTitle = $"{MonthInfos.All[monthIndex].Name} ({Year})";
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
                MonthInfos.All[date.Month - 1].Name,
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
        var dates = RecurrenceHelper.BuildDates(baseDate, data.Recurrence ?? new RecurrenceRequest(RecurrenceKind.None, true, 1));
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
            _snapshotService.Invalidate(entry.year);
        }

        await LoadDaysAsync();
        foreach (var month in MonthInfos.All)
        {
            await RefreshMonthCardAsync(month.Index - 1);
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
            _snapshotService.Invalidate(ev.Date.Year);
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
        _snapshotService.Invalidate(Year);
        await LoadDaysAsync();
        foreach (var month in MonthInfos.All)
        {
            await RefreshMonthCardAsync(month.Index - 1);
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
        _snapshotService.Invalidate(ev.Date.Year);
        await LoadDaysAsync();
        await RefreshMonthCardAsync(ev.Date.Month - 1);
    }

    public async Task QuickUpdateAsync(CalendarEventItem ev, string status, decimal? valorConcreto)
    {
        await _eventoService.UpdateAsync(ev.Id, status: status, valorConcreto: valorConcreto);
        InvalidateMonthCache(ev.Date.Year, ev.Date.Month);
        _snapshotService.Invalidate(ev.Date.Year);
        await LoadDaysAsync();
        await RefreshMonthCardAsync(ev.Date.Month - 1);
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
                MonthInfos.All[monthIndex].Name,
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

        var snapshot = await _snapshotService.GetAsync(year);
        snapshot.EventsByMonth.TryGetValue(month, out var list);
        list ??= new List<Evento>();
        var mapped = list.Select(MapEvent).ToList();
        _monthEventsCache[key] = mapped;
        return mapped;
    }

    private static string CacheKey(int year, int month) => $"{year:D4}-{month:D2}";

    private static CalendarEventItem MapEvent(Evento ev)
    {
        var display = EventoDisplayMapper.ToDisplay(ev);

        return new CalendarEventItem(
            display.Id,
            display.Date,
            display.Title,
            display.Responsible,
            display.Department,
            display.Status,
            display.Time,
            display.Notes,
            display.ActualValue,
            display.PlannedValue,
            display.RecurrenceId);
    }

    private static string WeekdayLabel(int dow)
    {
        return WeekdayInfos.GetLabel(dow);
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

        var hasCancelled = events.Any(e => EventoStatusHelper.IsCancelled(e.Status));
        var hasCompleted = events.Any(e => EventoStatusHelper.IsCompleted(e.Status));
        var hasPlanned = events.Any(e => EventoStatusHelper.IsPlanned(e.Status));

        if (hasCompleted) return DayEventStatus.Completed;
        if (hasCancelled && !hasPlanned) return DayEventStatus.Cancelled;
        return DayEventStatus.Planned;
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
