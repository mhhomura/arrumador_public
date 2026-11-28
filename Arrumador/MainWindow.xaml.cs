using System.Diagnostics;
using Arrumador.Services;
using Arrumador.Views;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Arrumador;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.Resize(new Windows.Graphics.SizeInt32(1240, 840));

        ShowFolder();
        AppState.FolderChanged += (_, _) => ShowFolder();

        Nav.SelectedItem = Nav.MenuItems[0];
    }

    private void ShowFolder()
    {
        FolderText.Text = PathDisplay.Friendly(AppState.CurrentFolder);
        ToolTipService.SetToolTip(FolderText, AppState.CurrentFolder); // caminho completo ao passar o mouse
    }

    private void Nav_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is not NavigationViewItem item)
            return;

        var page = (item.Tag as string) switch
        {
            "rules" => typeof(RulesPage),
            "organize" => typeof(OrganizePage),
            _ => typeof(OverviewPage),
        };

        if (ContentFrame.CurrentSourcePageType != page)
            ContentFrame.Navigate(page);
    }

    private async void ChangeFolder_Click(object sender, RoutedEventArgs e)
    {
        var path = await FolderPickerHelper.PickAsync();
        if (path is not null)
            AppState.SetFolder(path);
    }

    private void OpenInExplorer_Click(object sender, RoutedEventArgs e)
    {
        if (Directory.Exists(AppState.CurrentFolder))
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{AppState.CurrentFolder}\"") { UseShellExecute = true });
    }
}
