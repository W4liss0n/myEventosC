using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MyEventos.UI.ViewModels;

public abstract class BaseViewModel : ObservableObject, IDisposable
{
    public virtual void Dispose()
    {
        GC.SuppressFinalize(this);
    }

    // Conveniência para cenários assíncronos onde a base precisa liberar recursos
    public virtual ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
