using Arrumador.Models;

namespace Arrumador.Services;

/// <summary>Avalia as regras e monta a prévia do que será feito.</summary>
public static class RuleEngine
{
    /// <summary>Extensões de downloads em andamento, que nunca devem ser mexidas.</summary>
    private static readonly HashSet<string> InProgressExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".crdownload", ".part", ".partial", ".download", ".tmp" };

    /// <summary>
    /// Data em que o arquivo "chegou" na pasta. Um download novo tem CreationTime recente mesmo que
    /// o LastWriteTime venha antigo do servidor, por isso usamos a mais recente das duas.
    /// </summary>
    public static DateTime EffectiveDate(FileInfo f) =>
        f.CreationTime > f.LastWriteTime ? f.CreationTime : f.LastWriteTime;

    public static bool Matches(Rule rule, FileInfo file)
    {
        if (!rule.Enabled || !rule.HasCriteria)
            return false;

        var exts = rule.ExtensionList;
        if (exts.Count > 0 && !exts.Contains(file.Extension.TrimStart('.').ToLowerInvariant()))
            return false;

        var terms = rule.NameTerms;
        if (terms.Count > 0 && !terms.Any(t => file.Name.Contains(t, StringComparison.OrdinalIgnoreCase)))
            return false;

        if (rule.OlderThanDays > 0 && (DateTime.Now - EffectiveDate(file)).TotalDays < rule.OlderThanDays)
            return false;

        if (rule.MinSizeMB > 0 && file.Length < rule.MinSizeMB * 1024 * 1024)
            return false;

        return true;
    }

    public static string ResolveDestination(Rule rule, string baseFolder)
    {
        var dest = rule.Destination.Trim();
        return Path.GetFullPath(Path.IsPathRooted(dest) ? dest : Path.Combine(baseFolder, dest));
    }

    /// <summary>
    /// Olha apenas os arquivos do primeiro nível da pasta (não entra em subpastas, para não
    /// reorganizar o que já foi organizado). A primeira regra que combinar vence.
    /// </summary>
    public static List<PlanItem> BuildPlan(string folder, IReadOnlyList<Rule> rules)
    {
        var plan = new List<PlanItem>();
        if (!Directory.Exists(folder))
            return plan;

        var options = new EnumerationOptions
        {
            RecurseSubdirectories = false,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.Hidden | FileAttributes.System,
        };

        var normalizedFolder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));

        foreach (var path in Directory.EnumerateFiles(folder, "*", options))
        {
            FileInfo file;
            try
            {
                file = new FileInfo(path);
                _ = file.Length;
            }
            catch
            {
                continue;
            }

            if (InProgressExtensions.Contains(file.Extension))
                continue;

            var rule = rules.FirstOrDefault(r => Matches(r, file));
            if (rule is null)
                continue;

            string? destination = null;
            if (rule.Action == RuleAction.Move)
            {
                try
                {
                    destination = ResolveDestination(rule, folder);
                }
                catch
                {
                    continue; // destino inválido
                }

                // Destino igual à própria pasta: nada a fazer.
                if (string.Equals(Path.TrimEndingDirectorySeparator(destination), normalizedFolder, StringComparison.OrdinalIgnoreCase))
                    continue;
            }

            string? display = null;
            if (destination is not null)
            {
                var rel = Path.GetRelativePath(normalizedFolder, destination);
                display = rel.StartsWith("..") || Path.IsPathRooted(rel) ? destination : rel;
            }

            plan.Add(new PlanItem(file.FullName, file.Name, file.Length, rule.Name, rule.Action, destination, display));
        }

        return plan
            .OrderBy(p => p.Action)
            .ThenBy(p => p.DestinationFolder, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.FileName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
