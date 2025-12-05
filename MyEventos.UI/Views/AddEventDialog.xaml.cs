using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using MyEventos.UI.ViewModels;

namespace MyEventos.UI.Views;

public partial class AddEventDialog : Window
{
    public NewEventData? Result { get; private set; }
    private readonly CultureInfo _culture = CultureInfo.CurrentCulture;
    private bool _suppressTimeChange;
    private bool _suppressValueChange;
    private readonly DayItem _day;
    private const double PaddingMargin = 24; // folga para bordas/título

    public AddEventDialog(DayItem day, NewEventData? initial = null, bool isEdit = false)
    {
        InitializeComponent();
        Title = isEdit ? "Editar evento" : "Novo evento";
        DayLabel.Text = $"Dia {day.Day:00} • {day.MonthLabel}";
        _day = day;
        StatusCombo.ItemsSource = new[] { "Planejado", "Concluído", "Cancelado" };
        StatusCombo.SelectedIndex = 0;
        ValueBox.Text = FormatCurrency(0);
        DataObject.AddPastingHandler(TimeBox, TimeBox_OnPaste);
        DataObject.AddPastingHandler(ValueBox, ValueBox_OnPaste);
        DataObject.AddPastingHandler(OccurrencesBox, OccurrencesBox_OnPaste);
        Helpers.CurrencyInputHelper.AttachRegisterStyle(ValueBox, _culture);
        Helpers.TimeInputHelper.Attach(TimeBox);
        RecurrenceTypeCombo.SelectedIndex = 0;
        UpdateRecurrenceSummary();

        if (initial is not null)
        {
            TitleBox.Text = initial.Title;
            ResponsibleBox.Text = initial.Responsible;
            DepartmentBox.Text = initial.Department;
            TimeBox.Text = initial.Time ?? string.Empty;
            StatusCombo.SelectedItem = initial.Status;
            NotesBox.Text = initial.Observacoes ?? string.Empty;
        }
    }

    private void Window_OnLoaded(object sender, RoutedEventArgs e)
    {
        FitToWorkArea();
    }

    private void FitToWorkArea()
    {
        if (RootLayout is null) return;

        var workArea = SystemParameters.WorkArea; // já desconta barra de tarefas
        const double safetyMargin = 48; // folga para não encostar no taskbar
        var availableWidth = Math.Max(320, workArea.Width - safetyMargin);
        var availableHeight = Math.Max(320, workArea.Height - safetyMargin);

        RootLayout.LayoutTransform = Transform.Identity;
        RootLayout.UpdateLayout();
        RootLayout.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var desired = RootLayout.DesiredSize;

        var scaleWidth = availableWidth / desired.Width;
        var scaleHeight = availableHeight / desired.Height;
        var scale = Math.Min(1.0, Math.Min(scaleWidth, scaleHeight));

        // aplicar escala quando necessário (vetorial, sem blur) para caber sem scroll
        RootLayout.LayoutTransform = scale < 1.0
            ? new ScaleTransform(scale, scale)
            : Transform.Identity;

        var scaledWidth = desired.Width * scale;
        var scaledHeight = desired.Height * scale;

        Width = Math.Min(scaledWidth + PaddingMargin, availableWidth);
        Height = Math.Min(scaledHeight + PaddingMargin, availableHeight);

        Left = workArea.Left + (workArea.Width - Width) / 2;
        Top = workArea.Top + (workArea.Height - Height) / 2;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var title = TitleBox.Text.Trim();
        var responsible = ResponsibleBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            TitleBox.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(responsible))
        {
            ResponsibleBox.Focus();
            return;
        }
        var department = DepartmentBox.Text.Trim();

        var status = StatusCombo.SelectedItem?.ToString() ?? "Planejado";
        var time = string.IsNullOrWhiteSpace(TimeBox.Text) ? null : TimeBox.Text.Trim();
        var notes = string.IsNullOrWhiteSpace(NotesBox.Text) ? null : NotesBox.Text.Trim();

        decimal valorPrevisto = 0;
        if (!string.IsNullOrWhiteSpace(ValueBox.Text))
        {
            decimal.TryParse(ValueBox.Text, NumberStyles.Number, _culture, out valorPrevisto);
        }

        if (RecurrenceToggle.IsChecked == true && GetSelectedRecurrenceKind() == RecurrenceKind.None)
        {
            EnsureRecurrenceTypeSelected();
        }

        var recurrence = BuildRecurrence();

        Result = new NewEventData(title, responsible, department, status, valorPrevisto, time, notes, recurrence);
        DialogResult = true;
    }

    private void SelectAllOnFocus(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox tb)
        {
            tb.Dispatcher.InvokeAsync(() => tb.SelectAll(), System.Windows.Threading.DispatcherPriority.Input);
        }
    }

    private void TimeBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = !e.Text.All(ch => char.IsDigit(ch) || ch == ':');
    }

    private void TimeBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_suppressTimeChange) return;
        _suppressTimeChange = true;

        var digits = new string(TimeBox.Text.Where(char.IsDigit).ToArray());
        if (digits.Length > 4) digits = digits[..4];

        string formatted = digits.Length switch
        {
            0 => string.Empty,
            <= 2 => digits,
            _ => $"{digits[..2]}:{digits[2..]}"
        };

        TimeBox.Text = formatted;
        TimeBox.CaretIndex = TimeBox.Text.Length;
        _suppressTimeChange = false;
    }

    private void TimeBox_LostFocus(object sender, RoutedEventArgs e)
    {
        var raw = new string(TimeBox.Text.Where(char.IsDigit).ToArray());
        if (string.IsNullOrWhiteSpace(raw))
        {
            TimeBox.Text = string.Empty;
            return;
        }

        if (raw.Length == 3) raw = "0" + raw;
        if (raw.Length != 4)
        {
            TimeBox.Text = string.Empty;
            return;
        }

        if (!int.TryParse(raw[..2], out var h) || !int.TryParse(raw[2..], out var m) || h is < 0 or > 23 || m is < 0 or > 59)
        {
            TimeBox.Text = string.Empty;
            return;
        }

        TimeBox.Text = $"{h:00}:{m:00}";
    }

    private void ValueBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_suppressValueChange) return;
        _suppressValueChange = true;

        var digits = new string(ValueBox.Text.Where(char.IsDigit).ToArray());
        if (string.IsNullOrWhiteSpace(digits))
        {
            ValueBox.Text = string.Empty;
            _suppressValueChange = false;
            return;
        }

        // estilo caixa registradora: últimos 2 dígitos são centavos
        if (digits.Length == 1) digits = "0" + digits;
        var valor = decimal.Parse(digits) / 100m;
        ValueBox.Text = valor.ToString("N2", _culture);
        ValueBox.CaretIndex = ValueBox.Text.Length;
        _suppressValueChange = false;
    }

    private void ValueBox_LostFocus(object sender, RoutedEventArgs e)
    {
        ValueBox.Text = FormatCurrency(ValueBox.Text);
    }

    private void ValueBox_GotFocus(object sender, RoutedEventArgs e)
    {
        SelectAllOnFocus(sender, e);
    }

    private void TimeBox_OnPaste(object sender, DataObjectPastingEventArgs e)
    {
        if (e.DataObject.GetDataPresent(DataFormats.UnicodeText))
        {
            var text = (string?)e.DataObject.GetData(DataFormats.UnicodeText) ?? string.Empty;
            if (!text.All(ch => char.IsDigit(ch) || ch == ':'))
                e.CancelCommand();
        }
        else
        {
            e.CancelCommand();
        }
    }

    private void ValueBox_OnPaste(object sender, DataObjectPastingEventArgs e)
    {
        if (e.DataObject.GetDataPresent(DataFormats.UnicodeText))
        {
            var text = (string?)e.DataObject.GetData(DataFormats.UnicodeText) ?? string.Empty;
            if (!text.All(char.IsDigit))
                e.CancelCommand();
        }
        else
        {
            e.CancelCommand();
        }
    }

    private string FormatCurrency(decimal value)
    {
        return value.ToString("N2", _culture);
    }

    private string FormatCurrency(string input)
    {
        return decimal.TryParse(input, NumberStyles.Number, _culture, out var value)
            ? value.ToString("N2", _culture)
            : FormatCurrency(0);
    }

    private void RecurrenceToggle_OnChecked(object sender, RoutedEventArgs e)
    {
        EnsureRecurrenceTypeSelected();
        RecurrenceCard.Visibility = Visibility.Visible;
        RecurrenceColumn.Width = new GridLength(400);
        UpdateRecurrenceSummary();
    }

    private void RecurrenceToggle_OnUnchecked(object sender, RoutedEventArgs e)
    {
        RecurrenceCard.Visibility = Visibility.Collapsed;
        RecurrenceColumn.Width = new GridLength(0);
    }

    private void EnsureRecurrenceTypeSelected()
    {
        if (GetSelectedRecurrenceKind() == RecurrenceKind.None && RecurrenceTypeCombo.Items.Count > 1)
        {
            RecurrenceTypeCombo.SelectedIndex = 1; // default to semanal quando ativar recorrência
        }
    }

    private void RecurrenceTypeCombo_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (UseDayOfMonthRadio is null || UseDayOfWeekRadio is null)
        {
            return;
        }

        var kind = GetSelectedRecurrenceKind();
        var isMonthly = kind == RecurrenceKind.Monthly;
        var isWeekly = kind == RecurrenceKind.Weekly;
        UseDayOfMonthRadio.IsEnabled = isMonthly;
        UseDayOfWeekRadio.IsEnabled = isMonthly || isWeekly;

        if (isWeekly)
        {
            UseDayOfWeekRadio.IsChecked = true;
        }
        else if (isMonthly && UseDayOfMonthRadio.IsChecked is not true && UseDayOfWeekRadio.IsChecked is not true)
        {
            UseDayOfMonthRadio.IsChecked = true;
        }

        UpdateRecurrenceSummary();
    }

    private void OccurrencesBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = !e.Text.All(char.IsDigit);
    }

    private void OccurrencesBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        UpdateRecurrenceSummary();
    }

    private void RecurrenceModeRadio_OnChecked(object sender, RoutedEventArgs e)
    {
        UpdateRecurrenceSummary();
    }

    private void OccurrencesBox_OnPaste(object sender, DataObjectPastingEventArgs e)
    {
        if (!e.DataObject.GetDataPresent(DataFormats.UnicodeText))
        {
            e.CancelCommand();
            return;
        }

        var text = (string?)e.DataObject.GetData(DataFormats.UnicodeText) ?? string.Empty;
        if (!text.All(char.IsDigit))
        {
            e.CancelCommand();
        }
    }

    private void UpdateRecurrenceSummary()
    {
        if (RecurrenceSummary is null)
        {
            return;
        }

        if (RecurrenceCard.Visibility != Visibility.Visible)
        {
            RecurrenceSummary.Text = "Ative a recorrência para repetir o evento automaticamente.";
            return;
        }

        var kind = GetSelectedRecurrenceKind();
        if (kind == RecurrenceKind.None)
        {
            RecurrenceSummary.Text = "Sem recorrência. O evento será criado apenas no dia selecionado.";
            return;
        }

        var occurrences = ParseOccurrences();
        var ordinal = GetOrdinalInMonth(_day.Date);
        var weekdayName = _day.Date.ToString("dddd", _culture);
        var baseDate = _day.Date.ToString("dd/MM/yyyy", _culture);

        if (kind == RecurrenceKind.Weekly)
        {
            RecurrenceSummary.Text = $"Será criado todas as semanas na mesma {weekdayName} a partir de {baseDate} ({occurrences} ocorrências).";
            return;
        }

        var dayLabel = $"{ordinal} {weekdayName} do mês";
        var mode = UseDayOfWeekRadio.IsChecked == true ? dayLabel : $"dia {_day.Date.Day} de cada mês";
        RecurrenceSummary.Text = $"Será criado todo mês, na {mode}, começando em {baseDate} ({occurrences} ocorrências).";
    }

    private RecurrenceKind GetSelectedRecurrenceKind()
    {
        if (RecurrenceTypeCombo.SelectedItem is ComboBoxItem item && item.Tag is string tag)
        {
            if (Enum.TryParse<RecurrenceKind>(tag, out var parsed))
            {
                return parsed;
            }
        }
        return RecurrenceKind.None;
    }

    private int ParseOccurrences()
    {
        if (int.TryParse(OccurrencesBox.Text, out var val) && val > 0)
        {
            return Math.Min(val, 24);
        }
        return 1;
    }

    private RecurrenceRequest? BuildRecurrence()
    {
        if (RecurrenceToggle.IsChecked != true)
        {
            return null;
        }

        var kind = GetSelectedRecurrenceKind();
        if (kind == RecurrenceKind.None)
        {
            return null;
        }

        var occurrences = ParseOccurrences();
        var useDayOfMonth = UseDayOfMonthRadio.IsChecked == true;
        if (kind == RecurrenceKind.Weekly)
        {
            useDayOfMonth = false;
        }

        return new RecurrenceRequest(kind, useDayOfMonth, occurrences);
    }

    private static int GetOrdinalInMonth(DateOnly date)
    {
        return ((date.Day - 1) / 7) + 1;
    }
}
