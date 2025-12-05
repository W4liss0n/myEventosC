using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MyEventos.UI.ViewModels;

public class ActiveYearState : ObservableObject
{
    private int _year = DateTime.Now.Year;

    public int Year
    {
        get => _year;
        set
        {
            if (value < 1)
            {
                value = 1;
            }
            SetProperty(ref _year, value);
        }
    }
}