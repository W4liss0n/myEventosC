using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MyEventos.UI.Helpers;

public static class TimeInputHelper
{
    private class State
    {
        public bool Suppress;
    }

    public static void Attach(TextBox box)
    {
        var state = new State();

        DataObject.AddPastingHandler(box, (s, e) =>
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
        });

        box.PreviewTextInput += (s, e) =>
        {
            e.Handled = !e.Text.All(ch => char.IsDigit(ch) || ch == ':');
        };

        box.TextChanged += (s, e) =>
        {
            if (state.Suppress) return;
            state.Suppress = true;

            var digits = new string(box.Text.Where(char.IsDigit).ToArray());
            if (digits.Length > 4) digits = digits[..4];

            string formatted = digits.Length switch
            {
                0 => string.Empty,
                <= 2 => digits,
                _ => $"{digits[..2]}:{digits[2..]}"
            };

            box.Text = formatted;
            box.CaretIndex = box.Text.Length;
            state.Suppress = false;
        };

        box.LostFocus += (s, e) =>
        {
            var raw = new string(box.Text.Where(char.IsDigit).ToArray());
            if (string.IsNullOrWhiteSpace(raw))
            {
                box.Text = string.Empty;
                return;
            }

            if (raw.Length == 3) raw = "0" + raw;
            if (raw.Length != 4)
            {
                box.Text = string.Empty;
                return;
            }

            if (!int.TryParse(raw[..2], out var h) || !int.TryParse(raw[2..], out var m) || h is < 0 or > 23 || m is < 0 or > 59)
            {
                box.Text = string.Empty;
                return;
            }

            box.Text = $"{h:00}:{m:00}";
        };

        box.GotFocus += (s, e) => box.Dispatcher.InvokeAsync(() => box.SelectAll(), System.Windows.Threading.DispatcherPriority.Input);
    }
}
