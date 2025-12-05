using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Threading.Tasks;
using MyEventos.Domain.Entities;
using MyEventos.UI.Helpers;
using MyEventos.UI.ViewModels;

namespace MyEventos.UI.Views;

public partial class AddEventDialog : Window
{
    public NewEventData? Result { get; private set; }
    private readonly CultureInfo _culture = CultureInfo.CurrentCulture;
    private readonly DayItem _day;
    private const double PaddingMargin = 24; // folga para bordas/título

    public AddEventDialog(DayItem day, NewEventData? initial = null, bool isEdit = false)
    {
        InitializeComponent();
        Title = isEdit ? "Editar evento" : "Novo evento";
        DayLabel.Text = $"Dia {day.Day:00} • {day.MonthLabel}";
        _day = day;
        StatusCombo.ItemsSource = StatusPalette.DisplayNames;
        StatusCombo.SelectedIndex = 0;
        ValueBox.Text = FormatCurrency(0);
        DataObject.AddPastingHandler(OccurrencesBox, OccurrencesBox_OnPaste);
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

        string? time = null;
        if (!string.IsNullOrWhiteSpace(TimeBox.Text))
        {
            if (!TryNormalizeTime(TimeBox.Text, out var normalized))
            {
                ShowValidationTooltip(TimeBox, "Informe o horário no formato hh:mm entre 00:00 e 23:59.");
                TimeBox.Focus();
                return;
            }
            time = normalized;
            TimeBox.Text = normalized; // garante texto normalizado
        }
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

        var recurrence = BuildRecurrence();
        RecurrenceSummary.Text = RecurrenceHelper.BuildSummary(_day.Date, recurrence, _culture);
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
            return Math.Min(val, RecurrenceHelper.MaxOccurrences);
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

    private static bool TryNormalizeTime(string input, out string normalized)
    {
        var digits = new string(input.Where(char.IsDigit).ToArray());
        normalized = string.Empty;
        if (digits.Length == 3) digits = "0" + digits;
        if (digits.Length != 4)
        {
            return false;
        }

        if (!int.TryParse(digits[..2], out var h) || !int.TryParse(digits[2..], out var m))
        {
            return false;
        }

        if (h is < 0 or > 23 || m is < 0 or > 59)
        {
            return false;
        }

        normalized = $"{h:00}:{m:00}";
        return true;
    }

    private static void ShowValidationTooltip(Control target, string message)
    {
        var tooltip = new ToolTip
        {
            Content = message,
            Placement = System.Windows.Controls.Primitives.PlacementMode.Top,
            IsOpen = true,
            StaysOpen = false,
            PlacementTarget = target
        };
        target.ToolTip = tooltip;

        target.Dispatcher.InvokeAsync(async () =>
        {
            await Task.Delay(2000);
            tooltip.IsOpen = false;
        });
    }
}
