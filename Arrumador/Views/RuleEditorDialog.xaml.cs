using Arrumador.Models;
using Arrumador.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Arrumador.Views;

public sealed partial class RuleEditorDialog : ContentDialog
{
    /// <summary>Cópia editada da regra (só é válida quando o usuário clica em Salvar).</summary>
    public Rule Result { get; private set; }

    public RuleEditorDialog(Rule rule, bool isNew)
    {
        InitializeComponent();
        Result = rule.Clone();
        Title = isNew ? "Nova regra" : "Editar regra";

        NameBox.Text = isNew ? "" : rule.Name;
        ExtBox.Text = rule.Extensions;
        NameContainsBox.Text = rule.NameContains;
        DaysBox.Value = rule.OlderThanDays > 0 ? rule.OlderThanDays : double.NaN;
        SizeBox.Value = rule.MinSizeMB > 0 ? rule.MinSizeMB : double.NaN;
        DestBox.Text = rule.Destination;
        ActionRadios.SelectedIndex = rule.Action == RuleAction.Move ? 0 : 1;
        UpdateDestinationVisibility();
    }

    private void ActionRadios_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        UpdateDestinationVisibility();

    private void UpdateDestinationVisibility()
    {
        if (DestPanel is not null)
            DestPanel.Visibility = ActionRadios.SelectedIndex == 1 ? Visibility.Collapsed : Visibility.Visible;
    }

    private async void Browse_Click(object sender, RoutedEventArgs e)
    {
        var path = await FolderPickerHelper.PickAsync();
        if (path is not null)
            DestBox.Text = path;
    }

    private void OnPrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        var rule = Result.Clone();
        rule.Name = string.IsNullOrWhiteSpace(NameBox.Text) ? "Regra sem nome" : NameBox.Text.Trim();
        rule.Extensions = ExtBox.Text.Trim();
        rule.NameContains = NameContainsBox.Text.Trim();
        rule.OlderThanDays = double.IsNaN(DaysBox.Value) ? 0 : (int)Math.Max(0, DaysBox.Value);
        rule.MinSizeMB = double.IsNaN(SizeBox.Value) ? 0 : Math.Max(0, SizeBox.Value);
        rule.Action = ActionRadios.SelectedIndex == 1 ? RuleAction.Delete : RuleAction.Move;
        rule.Destination = rule.Action == RuleAction.Move ? DestBox.Text.Trim() : "";

        var error = Validate(rule);
        if (error is not null)
        {
            ErrorBar.Message = error;
            ErrorBar.IsOpen = true;
            args.Cancel = true;
            return;
        }

        Result = rule;
    }

    private static string? Validate(Rule rule)
    {
        if (!rule.HasCriteria)
            return "Preencha pelo menos uma condição (extensão, nome, idade ou tamanho).";

        if (rule.Action == RuleAction.Move)
        {
            if (string.IsNullOrWhiteSpace(rule.Destination))
                return "Informe a pasta de destino.";
            if (rule.Destination.IndexOfAny(Path.GetInvalidPathChars()) >= 0 ||
                rule.Destination.IndexOfAny(new[] { '*', '?', '"', '<', '>', '|' }) >= 0)
                return "A pasta de destino tem caracteres inválidos.";
        }

        return null;
    }
}
