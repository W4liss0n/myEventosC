using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MyEventos.UI.ViewModels;

namespace MyEventos.UI.Views;

public partial class AddEventDialog : Window
{
    public NewEventData? Result { get; private set; }
    private readonly CultureInfo _culture = CultureInfo.CurrentCulture;
    private bool _suppressTimeChange;
    private bool _suppressValueChange;

    public AddEventDialog(DayItem day, NewEventData? initial = null, bool isEdit = false)
    {
        InitializeComponent();
        Title = isEdit ? "Editar evento" : "Novo evento";
        DayLabel.Text = $"Dia {day.Day:00} • {day.MonthLabel}";
        StatusCombo.ItemsSource = new[] { "Planejado", "Realizado", "Cancelado" };
        StatusCombo.SelectedIndex = 0;
        ValueBox.Text = FormatCurrency(0);
        DataObject.AddPastingHandler(TimeBox, TimeBox_OnPaste);
        DataObject.AddPastingHandler(ValueBox, ValueBox_OnPaste);
        Helpers.CurrencyInputHelper.AttachRegisterStyle(ValueBox, _culture);
        Helpers.TimeInputHelper.Attach(TimeBox);

        if (initial is not null)
        {
            TitleBox.Text = initial.Title;
            ResponsibleBox.Text = initial.Responsible;
            TimeBox.Text = initial.Time ?? string.Empty;
            StatusCombo.SelectedItem = initial.Status;
            NotesBox.Text = initial.Observacoes ?? string.Empty;
        }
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

        var status = StatusCombo.SelectedItem?.ToString() ?? "Planejado";
        var time = string.IsNullOrWhiteSpace(TimeBox.Text) ? null : TimeBox.Text.Trim();
        var notes = string.IsNullOrWhiteSpace(NotesBox.Text) ? null : NotesBox.Text.Trim();

        decimal valorPrevisto = 0;
        if (!string.IsNullOrWhiteSpace(ValueBox.Text))
        {
            decimal.TryParse(ValueBox.Text, NumberStyles.Number, _culture, out valorPrevisto);
        }

        Result = new NewEventData(title, responsible, status, valorPrevisto, time, notes);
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
}
