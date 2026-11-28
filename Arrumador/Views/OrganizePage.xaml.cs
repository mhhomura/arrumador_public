using Arrumador.Models;
using Arrumador.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace Arrumador.Views;

public sealed partial class OrganizePage : Page
{
    private List<PlanItem> _plan = new();
    private OperationLog? _lastLog;
    private bool _busy;
    private bool _rebuildPending;

    public OrganizePage()
    {
        InitializeComponent();
        AppState.FolderChanged += (_, _) =>
        {
            _lastLog = null; // desfazer só vale para a pasta em que foi aplicado
            _ = BuildPlanAsync();
        };
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        _ = BuildPlanAsync(); // as regras podem ter mudado
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => _ = BuildPlanAsync();

    private async Task BuildPlanAsync()
    {
        if (_busy)
        {
            _rebuildPending = true; // refaz quando a operação atual terminar
            return;
        }
        _rebuildPending = false;
        SetBusy(true);

        var folder = AppState.CurrentFolder;
        var rules = AppState.Rules.Select(r => r.Clone()).ToList();
        try
        {
            _plan = await Task.Run(() => RuleEngine.BuildPlan(folder, rules));
        }
        catch (Exception ex)
        {
            _plan = new();
            ShowInfo(InfoBarSeverity.Error, "Não foi possível ler a pasta", ex.Message);
        }

        foreach (var item in _plan)
            item.PropertyChanged += (_, _) => UpdateUi();

        PlanList.ItemsSource = _plan;
        SetBusy(false);

        if (_rebuildPending)
            await BuildPlanAsync();
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        Busy.IsActive = busy;
        RefreshButton.IsEnabled = !busy;
        UpdateUi();
    }

    private void UpdateUi()
    {
        var selected = _plan.Where(p => p.Selected).ToList();

        EmptyPanel.Visibility = !_busy && _plan.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        ApplyButton.IsEnabled = !_busy && selected.Count > 0;
        UndoButton.IsEnabled = !_busy && _lastLog is { Moves.Count: > 0 };
        SelectAllBox.IsEnabled = _plan.Count > 0;
        SelectAllBox.IsChecked = selected.Count == 0 ? false : selected.Count == _plan.Count ? true : null;
        CountText.Text = _plan.Count == 0
            ? ""
            : $"{selected.Count} de {_plan.Count} selecionados · {Format.Bytes(selected.Sum(p => p.Size))}";
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        var value = _plan.Any(p => !p.Selected);
        foreach (var item in _plan)
            item.Selected = value;
        UpdateUi();
    }

    private async void Apply_Click(object sender, RoutedEventArgs e)
    {
        var selected = _plan.Where(p => p.Selected).ToList();
        if (selected.Count == 0) return;

        var moves = selected.Count(p => p.Action == RuleAction.Move);
        var deletes = selected.Count(p => p.Action == RuleAction.Delete);

        var parts = new List<string>();
        if (moves > 0) parts.Add($"mover {Format.Count(moves, "arquivo", "arquivos")}");
        if (deletes > 0) parts.Add($"enviar {Format.Count(deletes, "arquivo", "arquivos")} para a Lixeira");

        var confirm = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = "Aplicar regras?",
            Content = $"Isso vai {string.Join(" e ", parts)}.\n\nMovimentações podem ser desfeitas aqui; itens na Lixeira podem ser restaurados pelo Windows.",
            PrimaryButtonText = "Aplicar",
            CloseButtonText = "Cancelar",
            DefaultButton = ContentDialogButton.Primary,
        };
        if (await confirm.ShowAsync() != ContentDialogResult.Primary)
            return;

        SetBusy(true);
        var log = await Task.Run(() => FileOps.Apply(selected));
        _lastLog = log;
        SetBusy(false);

        var summary = new List<string>();
        if (log.Moves.Count > 0) summary.Add($"{Format.Count(log.Moves.Count, "arquivo movido", "arquivos movidos")}");
        if (log.Recycled > 0) summary.Add($"{Format.Count(log.Recycled, "arquivo enviado", "arquivos enviados")} para a Lixeira");

        if (log.Errors.Count == 0)
            ShowInfo(InfoBarSeverity.Success, "Pronto!", string.Join(" · ", summary));
        else
            ShowInfo(InfoBarSeverity.Warning, $"{log.Errors.Count} com problema",
                string.Join(" · ", summary.Append(string.Join("; ", log.Errors.Take(3)))));

        await BuildPlanAsync();
    }

    private async void Undo_Click(object sender, RoutedEventArgs e)
    {
        var log = _lastLog;
        if (log is null) return;
        _lastLog = null;

        SetBusy(true);
        var undo = await Task.Run(() => FileOps.Undo(log));
        SetBusy(false);

        var msg = $"{Format.Count(undo.Moves.Count, "arquivo voltou", "arquivos voltaram")} para o lugar original.";
        if (log.Recycled > 0)
            msg += " Itens enviados para a Lixeira podem ser restaurados por ela.";
        ShowInfo(undo.Errors.Count == 0 ? InfoBarSeverity.Informational : InfoBarSeverity.Warning, "Desfeito", msg);

        await BuildPlanAsync();
    }

    private void ShowInfo(InfoBarSeverity severity, string title, string message)
    {
        Info.Severity = severity;
        Info.Title = title;
        Info.Message = message;
        Info.IsOpen = true;
    }
}
