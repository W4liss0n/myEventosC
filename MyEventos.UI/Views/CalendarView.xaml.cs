using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using MyEventos.Application;
using MyEventos.UI.ViewModels;
using MyEventos.UI.Views;

namespace MyEventos.UI.Views;

public partial class CalendarView : UserControl
{
    public CalendarView()
    {
        InitializeComponent();
        Loaded += async (_, __) =>
        {
            if (DataContext is ViewModels.CalendarViewModel vm && vm.LoadCommand.CanExecute(null))
            {
                System.Diagnostics.Debug.WriteLine("[Calendar] View Loaded -> LoadCommand");
                await vm.LoadCommand.ExecuteAsync(null);
            }
        };
    }

    private async void AddEventButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not CalendarViewModel vm)
            return;

        if (sender is not Button { DataContext: DayItem day })
            return;

        vm.BeginCreateEventFor(day);
        var dialog = new AddEventDialog(day)
        {
            Owner = Window.GetWindow(this)
        };

        var result = dialog.ShowDialog();
        if (result == true && dialog.Result is NewEventData data && vm.CreateEventCommand.CanExecute(data))
        {
            await vm.CreateEventCommand.ExecuteAsync(data);
        }
    }

    private async void MonthCard_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not CalendarViewModel vm)
            return;

        if (sender is Border { DataContext: MonthCardItem item })
        {
            var index = Array.FindIndex(MyEventos.Application.MonthInfos.All.ToArray(), m => m.Name == item.MonthLabel);
            System.Diagnostics.Debug.WriteLine($"[Calendar] Card click '{item.MonthLabel}' idx {index}");
            if (index >= 0)
            {
                await vm.GoToMonthAsync(index);
            }
        }
    }

    private async void DayEventCard_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not Border { DataContext: CalendarEventItem ev })
            return;

        if (DataContext is not CalendarViewModel vm)
            return;

        var dialog = new EventDetailsDialog(ev)
        {
            Owner = Window.GetWindow(this)
        };
        dialog.ShowDialog();

        if (dialog.DeleteRequested)
        {
            await vm.DeleteEventAsync(ev, dialog.DeletionScope);
            return;
        }

        if (dialog.EditRequested)
        {
            if (dialog.EditedData is not null)
            {
                await vm.EditEventAsync(ev, dialog.EditedData);
            }
        }

        if (dialog.QuickUpdateRequested)
        {
            await vm.QuickUpdateAsync(ev, dialog.QuickStatus ?? ev.Status, dialog.QuickActualValue);
        }
    }

    private void DayEventsScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not ScrollViewer scrollViewer)
            return;

        // If the inner ScrollViewer can't scroll, forward the wheel to the parent so the page scrolls.
        if (scrollViewer.ScrollableHeight <= 0)
        {
            e.Handled = true;
            var parentEvent = new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta)
            {
                RoutedEvent = UIElement.MouseWheelEvent,
                Source = sender
            };

            if (scrollViewer.Parent is UIElement parent)
            {
                parent.RaiseEvent(parentEvent);
            }
        }
    }

    private void MonthDay_ToolTipOpening(object sender, ToolTipEventArgs e)
    {
        if (sender is not Border { DataContext: MonthDayPreview preview } border)
        {
            e.Handled = true;
            return;
        }

        if (!preview.HasEvents)
        {
            e.Handled = true;
            return;
        }

        if (FindResource("MonthPreviewToolTipTemplate") is not DataTemplate template)
        {
            e.Handled = true;
            return;
        }

        var tooltipContent = template.LoadContent();
        if (tooltipContent is FrameworkElement fe)
        {
            fe.DataContext = preview;
        }

        var tooltip = new ToolTip
        {
            Content = tooltipContent,
            Placement = PlacementMode.Mouse,
            Padding = new Thickness(12),
            Background = (Brush)FindResource("Brush.Surface"),
            BorderBrush = (Brush)FindResource("Brush.Border"),
            BorderThickness = new Thickness(1),
            MaxWidth = 360,
            Language = System.Windows.Markup.XmlLanguage.GetLanguage("pt-BR")
        };

        border.ToolTip = tooltip;
    }

    private void MonthDay_ToolTipClosing(object sender, ToolTipEventArgs e)
    {
        if (sender is Border border)
        {
            border.ToolTip = null;
        }
    }
}
