using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyEventos.Application.Services;
using MyEventos.Domain.Entities;

namespace MyEventos.UI.ViewModels;

public partial class CalendarViewModel : BaseViewModel
{
    private readonly EventoService _eventoService;
    private readonly Dictionary<int, List<CalendarEventItem>> _monthEventsCache = new();

    public ObservableCollection<MonthCardItem> Months { get; } = new();
    public ObservableCollection<DayItem> Days { get; } = new();
    public int Year { get; }
    public IReadOnlyList<MonthTab> MonthTabs { get; } = MonthLabels.Labels
        .Select((l, i) => new MonthTab(i, l[..3]))
        .ToList();

    public IAsyncRelayCommand LoadCommand { get; }
    public IAsyncRelayCommand BackToMonthsCommand { get; }

    [ObservableProperty] private bool _isMonthsView = true;
    [ObservableProperty] private int _selectedMonthIndex;
    [ObservableProperty] private string _currentMonthTitle = string.Empty;

    public CalendarViewModel(EventoService eventoService)
    {
        _eventoService = eventoService;
        Year = DateTime.Now.Year;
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

    private async Task LoadAsync()
    {
        Debug.WriteLine("[Calendar] LoadAsync start");
        Months.Clear();
        _monthEventsCache.Clear();

        // Busca todos os eventos do ano em uma única ida ao banco e só então
        // distribui por mês. Evita 12 consultas sequenciais (uma por mês),
        // reduzindo bastante a latência ao abrir o calendário.
        var allYearEvents = await _eventoService.ListByYearAsync(Year);
        var eventsByMonth = allYearEvents
            .GroupBy(e => e.Data.Month)
            .ToDictionary(g => g.Key, g => g.ToList());

        var monthCards = new List<MonthCardItem>(12);
        for (var i = 1; i <= 12; i++)
        {
            eventsByMonth.TryGetValue(i, out var evts);
            evts ??= new List<Evento>();
            var mapped = evts.Select(ev => new CalendarEventItem(
                ev.Id,
                ev.Data.ToDateTime(TimeOnly.MinValue),
                ev.Descricao,
                ev.Responsavel,
                ev.Status ?? "Planejado",
                ev.Hora ?? string.Empty,
                ev.Observacoes ?? string.Empty,
                ev.ValorConcreto,
                ev.ValorPrevisto)).ToList();
            _monthEventsCache[i] = mapped;

            Debug.WriteLine($"[Calendar] Month {i} '{MonthLabels.Labels[i - 1]}' events: {mapped.Count}");
            var daysPreview = BuildMonthPreview(Year, i, mapped);
            monthCards.Add(new MonthCardItem(
                MonthLabels.Labels[i - 1],
                mapped.Count,
                daysPreview,
                mapped));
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
        if (!_monthEventsCache.TryGetValue(month, out var mapped))
        {
            var list = await _eventoService.ListByMonthAsync(Year, month);
            mapped = list.Select(ev => new CalendarEventItem(
                ev.Id,
                ev.Data.ToDateTime(TimeOnly.MinValue),
                ev.Descricao,
                ev.Responsavel,
                ev.Status ?? "Planejado",
                ev.Hora ?? string.Empty,
                ev.Observacoes ?? string.Empty,
                ev.ValorConcreto,
                ev.ValorPrevisto)).ToList();
            _monthEventsCache[month] = mapped;
        }

        var eventsByDay = mapped.GroupBy(e => e.Date.Day).ToDictionary(g => g.Key, g => g.ToList());

        var firstDay = new DateOnly(Year, month, 1);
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
            AddDay(date, true);
        }

        // Current month days
        for (var day = 1; day <= totalDays; day++)
        {
            eventsByDay.TryGetValue(day, out var evts);
            var date = new DateOnly(Year, month, day);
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
                AddDay(date, true);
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

        var date = day.Date;
        Debug.WriteLine($"[Calendar] CreateEventAsync {date:yyyy-MM-dd} - {data.Title}");

        await _eventoService.CreateAsync(
            date.Year,
            date.Month,
            date.Day,
            data.Title,
            data.Responsible,
            data.Status,
            data.ValorPrevisto,
            data.Time,
            null,
            data.Observacoes);

        InvalidateMonthCache(date.Month);
        await LoadDaysAsync();
        await RefreshMonthCardAsync(date.Month - 1);
    }

    public void BeginCreateEventFor(DayItem day)
    {
        _currentDayForEvent = day;
    }

    public async Task DeleteEventAsync(CalendarEventItem ev)
    {
        await _eventoService.DeleteAsync(ev.Id);
        InvalidateMonthCache(ev.Date.Month);
        await LoadDaysAsync();
        await RefreshMonthCardAsync(ev.Date.Month - 1);
    }

    public async Task EditEventAsync(CalendarEventItem ev, NewEventData data)
    {
        await _eventoService.UpdateAsync(
            ev.Id,
            status: data.Status,
            valorConcreto: data.ValorPrevisto, // usando campo de atualização rápida para valor realizado
            descricao: data.Title,
            responsavel: data.Responsible,
            hora: data.Time,
            observacoes: data.Observacoes);

        InvalidateMonthCache(ev.Date.Month);
        await LoadDaysAsync();
        await RefreshMonthCardAsync(ev.Date.Month - 1);
    }

    public async Task QuickUpdateAsync(CalendarEventItem ev, string status, decimal? valorConcreto)
    {
        await _eventoService.UpdateAsync(ev.Id, status: status, valorConcreto: valorConcreto);
        InvalidateMonthCache(ev.Date.Month);
        await LoadDaysAsync();
        await RefreshMonthCardAsync(ev.Date.Month - 1);
    }

    private async Task RefreshMonthCardAsync(int monthIndex)
    {
        if (monthIndex is < 0 or > 11)
            return;

        var month = monthIndex + 1;
        var evts = await _eventoService.ListByMonthAsync(Year, month);
        var mapped = evts.Select(ev => new CalendarEventItem(
            ev.Id,
            ev.Data.ToDateTime(TimeOnly.MinValue),
            ev.Descricao,
            ev.Responsavel,
            ev.Status ?? "Planejado",
            ev.Hora ?? string.Empty,
            ev.Observacoes ?? string.Empty,
            ev.ValorConcreto,
            ev.ValorPrevisto)).ToList();
        _monthEventsCache[month] = mapped;
        var daysPreview = BuildMonthPreview(Year, month, mapped);

        if (monthIndex < Months.Count)
        {
            Months[monthIndex] = new MonthCardItem(
                MonthLabels.Labels[monthIndex],
                mapped.Count,
                daysPreview,
                mapped);
        }
    }

    private void InvalidateMonthCache(int month)
    {
        if (_monthEventsCache.ContainsKey(month))
        {
            _monthEventsCache.Remove(month);
        }
    }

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

            previews.Add(new MonthDayPreview(
                dayNumber,
                isCurrentMonth,
                eventsOfDay.Count > 0,
                eventsOfDay,
                date));
        }

        return previews;
    }
}

public record MonthCardItem(string MonthLabel, int Count, IReadOnlyList<MonthDayPreview> Days, IReadOnlyList<CalendarEventItem> Events)
{
    public bool HasEvents => Count > 0;
}
public record CalendarEventItem(int Id, DateTime Date, string Title, string Responsible, string Status, string Time, string Notes, decimal? ActualValue = null, decimal PlannedValue = 0);
public record DayItem(int Day, string MonthLabel, string WeekdayLabel, IReadOnlyList<CalendarEventItem> Events, bool IsOtherMonth = false, bool IsWeekend = false, int Row = 0, int Column = 0, DateOnly Date = new());
public record MonthTab(int Index, string Label);
public record NewEventData(string Title, string Responsible, string Status, decimal ValorPrevisto, string? Time, string? Observacoes);
public record MonthDayPreview(int DayNumber, bool IsCurrentMonth, bool HasEvents, IReadOnlyList<CalendarEventItem> Events, DateOnly Date);
