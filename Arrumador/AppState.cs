using System.Collections.ObjectModel;
using System.Diagnostics;
using Arrumador.Models;
using Arrumador.Services;

namespace Arrumador;

/// <summary>Estado compartilhado entre as telas: pasta atual e lista de regras.</summary>
public static class AppState
{
    public static string CurrentFolder { get; private set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");

    public static event EventHandler? FolderChanged;

    /// <summary>Regras em ordem de prioridade: a primeira que combinar com o arquivo é aplicada.</summary>
    public static ObservableCollection<Rule> Rules { get; } = new();

    public static void Initialize()
    {
        var saved = RuleStore.Load();
        foreach (var rule in saved ?? RuleStore.Defaults())
            Rules.Add(rule);

        if (saved is null)
            SaveRules();
    }

    public static void SetFolder(string path)
    {
        if (string.Equals(path, CurrentFolder, StringComparison.OrdinalIgnoreCase))
            return;
        CurrentFolder = path;
        FolderChanged?.Invoke(null, EventArgs.Empty);
    }

    public static void SaveRules()
    {
        try
        {
            RuleStore.Save(Rules);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Falha ao salvar regras: {ex}");
        }
    }
}
