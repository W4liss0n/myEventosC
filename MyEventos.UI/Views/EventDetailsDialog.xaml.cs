using System;
using System.Windows;
using MyEventos.UI.ViewModels;
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Media;

namespace MyEventos.UI.Views;

public partial class EventDetailsDialog : Window
{
    public bool DeleteRequested { get; private set; }
    public bool EditRequested { get; private set; }
    public bool QuickUpdateRequested { get; private set; }
    public string? QuickStatus { get; private set; }
    public decimal? QuickActualValue { get; private set; }
    public NewEventData? EditedData { get; private set; }
    public RecurrenceDeletionScope DeletionScope { get; private set; } = RecurrenceDeletionScope.Single;
    private bool _isEditing;
    private readonly decimal _plannedValue;
    private readonly CalendarEventItem _ev;

    public EventDetailsDialog(CalendarEventItem ev)
    {
        InitializeComponent();
        _ev = ev;
        TitleLabel.Text = ev.Title;
        DateLabel.Text = $"{ev.Date:dd/MM/yyyy}";
        TitleBox.Text = ev.Title;
        ResponsibleBox.Text = ev.Responsible;
        DepartmentBox.Text = ev.Department;
        TimeBox.Text = string.IsNullOrWhiteSpace(ev.Time) ? "—" : ev.Time;
        StatusLabel.Text = ev.Status;
        DateBox.Text = ev.Date.ToString("dd/MM/yyyy");
        NotesBox.Text = string.IsNullOrWhiteSpace(ev.Notes) ? string.Empty : ev.Notes;
        PlannedBox.Text = ev.PlannedValue.ToString("N2");
        _plannedValue = ev.PlannedValue;
        QuickStatusCombo.SelectedIndex = StatusToIndex(ev.Status);
        QuickActualValueBox.Text = ev.ActualValue.HasValue ? ev.ActualValue.Value.ToString("N2") : string.Empty;
        Helpers.CurrencyInputHelper.AttachRegisterStyle(QuickActualValueBox, CultureInfo.CurrentCulture);
        Helpers.TimeInputHelper.Attach(TimeBox);
        SetReadOnly(true);
    }

    private void Window_OnLoaded(object sender, RoutedEventArgs e)
    {
        FitToWorkArea();
    }

    private void FitToWorkArea()
    {
        if (RootLayout is null) return;

        var workArea = SystemParameters.WorkArea; // já desconta taskbar
        const double padding = 48;
        var availableWidth = Math.Max(320, workArea.Width - padding);
        var availableHeight = Math.Max(320, workArea.Height - padding);

        RootLayout.LayoutTransform = Transform.Identity;
        RootLayout.UpdateLayout();
        RootLayout.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var desired = RootLayout.DesiredSize;

        var scaleWidth = availableWidth / desired.Width;
        var scaleHeight = availableHeight / desired.Height;
        var scale = Math.Min(1.0, Math.Min(scaleWidth, scaleHeight));

        RootLayout.LayoutTransform = scale < 1.0
            ? new ScaleTransform(scale, scale)
            : Transform.Identity;

        var scaledWidth = desired.Width * scale;
        var scaledHeight = desired.Height * scale;

        Width = Math.Min(scaledWidth + padding, availableWidth);
        Height = Math.Min(scaledHeight + padding, availableHeight);

        Left = workArea.Left + (workArea.Width - Width) / 2;
        Top = workArea.Top + (workArea.Height - Height) / 2;
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (_ev.RecurrenceId is not null)
        {
            var dialog = new DeleteRecurrenceDialog
            {
                Owner = this
            };
            var result = dialog.ShowDialog();
            if (result != true)
            {
                return;
            }

            DeletionScope = dialog.Scope;
        }
        else
        {
            DeletionScope = RecurrenceDeletionScope.Single;
        }

        DeleteRequested = true;
        DialogResult = true;
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (!_isEditing)
        {
            _isEditing = true;
            EditButton.Content = "Salvar alterações";
            SetReadOnly(false);
            TitleBox.Focus();
            TitleBox.SelectAll();
            return;
        }

        var title = TitleBox.Text.Trim();
        var resp = ResponsibleBox.Text.Trim();
        var dept = DepartmentBox.Text.Trim();
        var status = StatusLabel.Text.Trim();
        var time = TimeBox.Text.Trim();
        var notes = NotesBox.Text.Trim();

        var statusValue = string.IsNullOrWhiteSpace(status) ? "Planejado" : status;

        EditedData = new NewEventData(title, resp, dept, statusValue, _plannedValue, string.IsNullOrWhiteSpace(time) ? null : time, notes);
        EditRequested = true;
        _isEditing = false;
        EditButton.Content = "Editar Evento";
        // atualiza header imediatamente
        TitleLabel.Text = string.IsNullOrWhiteSpace(title) ? TitleLabel.Text : title;
        StatusLabel.Text = statusValue;
        SetReadOnly(true);
    }

    private void QuickUpdate_Click(object sender, RoutedEventArgs e)
    {
        var status = (QuickStatusCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Planejado";
        decimal? valor = null;
        if (decimal.TryParse(QuickActualValueBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var v))
        {
            valor = v;
        }
        QuickStatus = status;
        QuickActualValue = valor;
        QuickUpdateRequested = true;
        StatusLabel.Text = status;
    }

    private void SaveAndClose_Click(object sender, RoutedEventArgs e)
    {
        var status = (QuickStatusCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? _ev.Status ?? "Planejado";
        decimal? valor = null;
        if (decimal.TryParse(QuickActualValueBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var parsed))
        {
            valor = parsed;
        }

        var hasStatusChange = !string.Equals(status, _ev.Status, StringComparison.OrdinalIgnoreCase);
        var hasValueChange = _ev.ActualValue != valor;

        if (hasStatusChange || hasValueChange)
        {
            QuickStatus = status;
            QuickActualValue = valor;
            QuickUpdateRequested = true;
            StatusLabel.Text = status;
        }

        DialogResult = true;
    }

    private static int StatusToIndex(string status)
    {
        var s = status.ToLowerInvariant();
        if (s.Contains("concl")) return 1;
        if (s.Contains("realiz")) return 1;
        if (s.Contains("cancel")) return 2;
        return 0;
    }

    private void SetReadOnly(bool isReadOnly)
    {
        ApplyReadOnly(TitleBox, isReadOnly);
        ApplyReadOnly(ResponsibleBox, isReadOnly);
        ApplyReadOnly(DepartmentBox, isReadOnly);
        ApplyReadOnly(TimeBox, isReadOnly);
        ApplyReadOnly(NotesBox, isReadOnly);
        ApplyReadOnly(PlannedBox, isReadOnly);
    }

    private static void ApplyReadOnly(System.Windows.Controls.TextBox box, bool isReadOnly)
    {
        box.IsReadOnly = isReadOnly;
        var bg = isReadOnly ? "#f1f5f9" : "White";
        var border = isReadOnly ? "#e2e8f0" : "#cbd5e1";
        var converter = new BrushConverter();
        box.Background = (Brush?)converter.ConvertFromString(bg) ?? Brushes.Transparent;
        box.BorderBrush = (Brush?)converter.ConvertFromString(border) ?? Brushes.Transparent;
    }
}
