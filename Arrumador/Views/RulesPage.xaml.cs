using Arrumador.Models;
using Arrumador.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Arrumador.Views;

public sealed partial class RulesPage : Page
{
    public RulesPage()
    {
        InitializeComponent();
        RulesList.ItemsSource = AppState.Rules;
        AppState.Rules.CollectionChanged += (_, _) => UpdateEmpty();
        UpdateEmpty();
    }

    private void UpdateEmpty() =>
        EmptyPanel.Visibility = AppState.Rules.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

    private async void New_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new RuleEditorDialog(new Rule(), isNew: true) { XamlRoot = XamlRoot };
        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
        {
            AppState.Rules.Add(dialog.Result);
            AppState.SaveRules();
        }
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not Rule rule)
            return;

        var dialog = new RuleEditorDialog(rule, isNew: false) { XamlRoot = XamlRoot };
        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
        {
            var index = AppState.Rules.IndexOf(rule);
            if (index >= 0)
                AppState.Rules[index] = dialog.Result; // substitui para a lista atualizar
            AppState.SaveRules();
        }
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not Rule rule)
            return;

        var confirm = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = "Excluir regra?",
            Content = $"A regra “{rule.Name}” será removida. Seus arquivos não são afetados.",
            PrimaryButtonText = "Excluir",
            CloseButtonText = "Cancelar",
            DefaultButton = ContentDialogButton.Close,
        };
        if (await confirm.ShowAsync() == ContentDialogResult.Primary)
        {
            AppState.Rules.Remove(rule);
            AppState.SaveRules();
        }
    }

    private void Toggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (sender is ToggleSwitch toggle && toggle.DataContext is Rule rule && rule.Enabled != toggle.IsOn)
        {
            rule.Enabled = toggle.IsOn;
            AppState.SaveRules();
        }
    }

    private void RulesList_DragItemsCompleted(ListViewBase sender, DragItemsCompletedEventArgs args) =>
        AppState.SaveRules();

    private async void Restore_Click(object sender, RoutedEventArgs e)
    {
        var missing = RuleStore.Defaults()
            .Where(d => !AppState.Rules.Any(r => string.Equals(r.Name, d.Name, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        if (missing.Count == 0)
        {
            await new ContentDialog
            {
                XamlRoot = XamlRoot,
                Title = "Modelos já adicionados",
                Content = "Todas as regras modelo já estão na sua lista.",
                CloseButtonText = "OK",
            }.ShowAsync();
            return;
        }

        foreach (var rule in missing)
            AppState.Rules.Add(rule);
        AppState.SaveRules();
    }
}
