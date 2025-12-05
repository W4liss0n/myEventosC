using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MyEventos.UI.Helpers;

public static class InputBehaviors
{
    public static readonly DependencyProperty TimeMaskEnabledProperty =
        DependencyProperty.RegisterAttached(
            "TimeMaskEnabled",
            typeof(bool),
            typeof(InputBehaviors),
            new PropertyMetadata(false, OnTimeMaskChanged));

    public static void SetTimeMaskEnabled(DependencyObject element, bool value) =>
        element.SetValue(TimeMaskEnabledProperty, value);

    public static bool GetTimeMaskEnabled(DependencyObject element) =>
        (bool)element.GetValue(TimeMaskEnabledProperty);

    private static void OnTimeMaskChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBox tb && e.NewValue is true)
        {
            TimeInputHelper.Attach(tb);
        }
    }

    public static readonly DependencyProperty CurrencyRegisterEnabledProperty =
        DependencyProperty.RegisterAttached(
            "CurrencyRegisterEnabled",
            typeof(bool),
            typeof(InputBehaviors),
            new PropertyMetadata(false, OnCurrencyRegisterChanged));

    public static void SetCurrencyRegisterEnabled(DependencyObject element, bool value) =>
        element.SetValue(CurrencyRegisterEnabledProperty, value);

    public static bool GetCurrencyRegisterEnabled(DependencyObject element) =>
        (bool)element.GetValue(CurrencyRegisterEnabledProperty);

    private static void OnCurrencyRegisterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBox tb && e.NewValue is true)
        {
            var culture = CultureInfo.CurrentCulture;
            CurrencyInputHelper.AttachRegisterStyle(tb, culture);
        }
    }

    public static readonly DependencyProperty DigitsOnlyEnabledProperty =
        DependencyProperty.RegisterAttached(
            "DigitsOnlyEnabled",
            typeof(bool),
            typeof(InputBehaviors),
            new PropertyMetadata(false, OnDigitsOnlyChanged));

    public static void SetDigitsOnlyEnabled(DependencyObject element, bool value) =>
        element.SetValue(DigitsOnlyEnabledProperty, value);

    public static bool GetDigitsOnlyEnabled(DependencyObject element) =>
        (bool)element.GetValue(DigitsOnlyEnabledProperty);

    private static void OnDigitsOnlyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBox tb || e.NewValue is not true) return;

        void PreviewHandler(object? sender, TextCompositionEventArgs args)
        {
            args.Handled = !args.Text.All(char.IsDigit);
        }

        void PastingHandler(object? sender, DataObjectPastingEventArgs args)
        {
            if (!args.DataObject.GetDataPresent(DataFormats.UnicodeText))
            {
                args.CancelCommand();
                return;
            }

            var text = (string?)args.DataObject.GetData(DataFormats.UnicodeText) ?? string.Empty;
            if (!text.All(char.IsDigit))
            {
                args.CancelCommand();
            }
        }

        void LostFocusHandler(object? sender, RoutedEventArgs args)
        {
            if (int.TryParse(tb.Text, out var val))
            {
                tb.Text = Math.Max(0, val).ToString();
            }
            else
            {
                tb.Text = "0";
            }
        }

        tb.PreviewTextInput += PreviewHandler;
        DataObject.AddPastingHandler(tb, PastingHandler);
        tb.LostFocus += LostFocusHandler;
    }
}
