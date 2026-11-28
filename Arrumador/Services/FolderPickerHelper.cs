using Windows.Storage.Pickers;

namespace Arrumador.Services;

public static class FolderPickerHelper
{
    /// <summary>Abre o seletor de pastas do Windows. Retorna null se o usuário cancelar.</summary>
    public static async Task<string?> PickAsync()
    {
        var picker = new FolderPicker { SuggestedStartLocation = PickerLocationId.Downloads };
        picker.FileTypeFilter.Add("*");

        // Em WinUI 3 o seletor precisa saber qual é a janela dona dele.
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(App.Window);
        WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);

        var folder = await picker.PickSingleFolderAsync();
        return folder?.Path;
    }
}
