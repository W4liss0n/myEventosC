using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MyEventos.UI.Helpers;

public static class CurrencyInputHelper
{
    public static void AttachRegisterStyle(TextBox box, CultureInfo culture)
    {
        var suppress = false;

        string GetDigits() => new string(box.Text.Where(char.IsDigit).ToArray());

        void SetFromDigits(string digits)
        {
            if (string.IsNullOrWhiteSpace(digits))
                digits = "0";
            if (digits.Length == 1)
                digits = "0" + digits;

            var valor = decimal.Parse(digits, NumberStyles.None, CultureInfo.InvariantCulture) / 100m;
            suppress = true;
            box.Text = valor.ToString("N2", culture);
            box.CaretIndex = box.Text.Length;
            suppress = false;
        }

        void ApplyFormat()
        {
            var digits = GetDigits();

            // Comportamento igual ao entry de "novo evento": máscara de caixa registradora com 2 casas decimais.
            if (box.IsKeyboardFocused)
            {
                SetFromDigits(digits);
                return;
            }

            // Sem foco: tenta parsear normalmente na cultura (inclusive valores inteiros já formatados pelo binding).
            if (!decimal.TryParse(box.Text, NumberStyles.Number | NumberStyles.AllowCurrencySymbol, culture, out var valor))
            {
                if (string.IsNullOrWhiteSpace(digits))
                {
                    SetFromDigits(string.Empty);
                }
                else
                {
                    // Quando não está em foco e não conseguiu parsear, tenta fallback para a máscara de centavos.
                    SetFromDigits(digits);
                }
                return;
            }

            suppress = true;
            box.Text = valor.ToString("N2", culture);
            box.CaretIndex = box.Text.Length;
            suppress = false;
        }

        box.PreviewTextInput += (s, e) =>
        {
            if (string.IsNullOrEmpty(e.Text) || !char.IsDigit(e.Text[0]))
            {
                e.Handled = true;
                return;
            }

            var digits = GetDigits() + e.Text;
            SetFromDigits(digits);
            e.Handled = true;
        };

        box.PreviewKeyDown += (s, e) =>
        {
            if (e.Key is Key.Back or Key.Delete)
            {
                var digits = GetDigits();
                if (digits.Length > 0)
                    digits = digits[..^1];
                SetFromDigits(digits);
                e.Handled = true;
            }
        };

        DataObject.AddPastingHandler(box, (s, e) =>
        {
            if (e.DataObject.GetDataPresent(DataFormats.UnicodeText))
            {
                var text = (string?)e.DataObject.GetData(DataFormats.UnicodeText) ?? string.Empty;
                e.CancelCommand();
                box.Text = text;
                ApplyFormat();
            }
            else
            {
                e.CancelCommand();
            }
        });

        box.GotFocus += (s, e) => box.Dispatcher.InvokeAsync(() => box.SelectAll(), System.Windows.Threading.DispatcherPriority.Input);

        box.TextChanged += (s, e) =>
        {
            if (suppress) return;
            ApplyFormat();
        };

        // Sincroniza estado inicial com o texto atual
        ApplyFormat();
    }
}
