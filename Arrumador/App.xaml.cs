using Microsoft.UI.Xaml;

namespace Arrumador;

public partial class App : Application
{
    /// <summary>Janela principal (usada para obter o HWND dos seletores de pasta).</summary>
    public static Window? Window { get; private set; }

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        AppState.Initialize();
        Window = new MainWindow();
        Window.Activate();
    }
}
