using System.Diagnostics;
using Arrumador.Models;
using Arrumador.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;

namespace Arrumador.Views;

public sealed partial class OverviewPage : Page
{
    private CancellationTokenSource? _cts;
    private bool _analyzedOnce;

    public OverviewPage()
    {
        InitializeComponent();
        AppState.FolderChanged += (_, _) => _ = RunAnalysisAsync();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (!_analyzedOnce)
        {
            _analyzedOnce = true;
            _ = RunAnalysisAsync();
        }
    }

    private void Analyze_Click(object sender, RoutedEventArgs e) => _ = RunAnalysisAsync();

    private async Task RunAnalysisAsync()
    {
        _cts?.Cancel();
        var cts = new CancellationTokenSource();
        _cts = cts;

        var folder = AppState.CurrentFolder;
        Busy.IsActive = true;
        AnalyzeButton.IsEnabled = false;
        ResultsPanel.Visibility = Visibility.Collapsed;
        SubtitleText.Text = "Analisando…";

        try
        {
            // Progress<T> criado aqui devolve as atualizações na thread da interface.
            var progress = new Progress<string>(msg => { if (_cts == cts) SubtitleText.Text = msg; });
            var result = await Task.Run(() => FolderAnalyzer.Analyze(folder, progress, cts.Token), cts.Token);
            if (cts.IsCancellationRequested)
                return;
            Show(result);
        }
        catch (OperationCanceledException)
        {
            // outra análise começou
        }
        catch (Exception ex)
        {
            if (_cts == cts)
                SubtitleText.Text = $"Não foi possível analisar a pasta: {ex.Message}";
        }
        finally
        {
            if (_cts == cts)
            {
                Busy.IsActive = false;
                AnalyzeButton.IsEnabled = true;
            }
        }
    }

    private void Show(AnalysisResult r)
    {
        SubtitleText.Text = r.TotalFiles == 0
            ? "Essa pasta está vazia."
            : $"Analisado agora, incluindo subpastas · {DateTime.Now:HH:mm}";

        TotalFilesText.Text = r.TotalFiles.ToString("N0");
        TotalSizeText.Text = Format.Bytes(r.TotalBytes);
        OldLabel.Text = $"Parados há mais de {FolderAnalyzer.OldAfterDays} dias";
        OldText.Text = Format.Count(r.OldFiles, "arquivo", "arquivos");
        OldSizeText.Text = Format.Bytes(r.OldBytes);
        DupText.Text = Format.Count(r.Duplicates.Count, "grupo", "grupos");
        DupSizeText.Text = $"{Format.Bytes(r.DuplicateWaste)} podem ser liberados";

        var total = Math.Max(1, r.TotalBytes);
        CategoryList.ItemsSource = r.Categories.Select(c => new CategoryItem
        {
            Name = c.Category.Name,
            Glyph = c.Category.Glyph,
            Brush = new SolidColorBrush(ColorHelper.FromArgb(255, c.Category.R, c.Category.G, c.Category.B)),
            Percent = c.Bytes * 100.0 / total,
            Details = $"{Format.Count(c.Count, "arquivo", "arquivos")} · {Format.Bytes(c.Bytes)} · {c.Bytes * 100.0 / total:0}%",
        }).ToList();

        LargestList.ItemsSource = r.Largest;
        DupList.ItemsSource = r.Duplicates.Take(15).ToList();
        NoDupText.Visibility = r.Duplicates.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        ResultsPanel.Visibility = r.TotalFiles == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private void ShowInFolder_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is FileEntry file && File.Exists(file.FullPath))
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{file.FullPath}\"") { UseShellExecute = true });
    }
}
