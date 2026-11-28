using System.Security.Cryptography;
using Arrumador.Models;

namespace Arrumador.Services;

/// <summary>Varre a pasta (com subpastas) e calcula categorias, maiores arquivos, antigos e duplicados.</summary>
public static class FolderAnalyzer
{
    public const int OldAfterDays = 90;
    private const long MaxHashBytes = 1L * 1024 * 1024 * 1024; // não compara arquivos acima de 1 GB
    private const FileAttributes CloudOnly = (FileAttributes)0x00400000; // RECALL_ON_DATA_ACCESS (OneDrive)

    public static AnalysisResult Analyze(string folder, IProgress<string>? progress, CancellationToken ct)
    {
        var result = new AnalysisResult();
        if (!Directory.Exists(folder))
            return result;

        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.Hidden | FileAttributes.System,
        };

        var stats = FileCategories.All.ToDictionary(c => c, c => new CategoryStat { Category = c });
        var all = new List<FileEntry>();
        var hashable = new List<(FileEntry Entry, FileAttributes Attr)>();
        var oldLimit = DateTime.Now.AddDays(-OldAfterDays);

        foreach (var path in Directory.EnumerateFiles(folder, "*", options))
        {
            ct.ThrowIfCancellationRequested();

            FileInfo f;
            try
            {
                f = new FileInfo(path);
                _ = f.Length;
            }
            catch
            {
                continue;
            }

            var date = RuleEngine.EffectiveDate(f);
            var rel = Path.GetRelativePath(folder, f.DirectoryName ?? folder);
            var entry = new FileEntry
            {
                FullPath = f.FullName,
                Name = f.Name,
                RelativeFolder = rel == "." ? Path.GetFileName(Path.TrimEndingDirectorySeparator(folder)) : rel,
                Size = f.Length,
                Date = date,
            };
            all.Add(entry);
            hashable.Add((entry, f.Attributes));

            var stat = stats[FileCategories.Of(f.Extension)];
            stat.Count++;
            stat.Bytes += f.Length;

            result.TotalFiles++;
            result.TotalBytes += f.Length;
            if (date < oldLimit)
            {
                result.OldFiles++;
                result.OldBytes += f.Length;
            }

            if (result.TotalFiles % 500 == 0)
                progress?.Report($"Analisando… {result.TotalFiles:N0} arquivos lidos");
        }

        result.Categories = stats.Values.Where(s => s.Count > 0).OrderByDescending(s => s.Bytes).ToList();
        result.Largest = all.OrderByDescending(e => e.Size).Take(10).ToList();

        progress?.Report("Procurando arquivos duplicados…");
        result.Duplicates = FindDuplicates(hashable, ct);
        return result;
    }

    private static List<DuplicateGroup> FindDuplicates(List<(FileEntry Entry, FileAttributes Attr)> files, CancellationToken ct)
    {
        var groups = new List<DuplicateGroup>();

        // 1) Só arquivos com o mesmo tamanho podem ser iguais.
        var sameSize = files
            .Where(f => f.Entry.Size > 0 && f.Entry.Size <= MaxHashBytes)
            .Where(f => (f.Attr & (CloudOnly | FileAttributes.Offline)) == 0) // não baixa arquivos da nuvem
            .GroupBy(f => f.Entry.Size)
            .Where(g => g.Count() > 1);

        // 2) Confirma comparando o hash SHA-256 do conteúdo.
        foreach (var bySize in sameSize)
        {
            ct.ThrowIfCancellationRequested();
            var byHash = new Dictionary<string, List<FileEntry>>();
            foreach (var (entry, _) in bySize)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    using var stream = File.OpenRead(entry.FullPath);
                    var hash = Convert.ToHexString(SHA256.HashData(stream));
                    if (!byHash.TryGetValue(hash, out var list))
                        byHash[hash] = list = new List<FileEntry>();
                    list.Add(entry);
                }
                catch
                {
                    // arquivo em uso ou sem permissão: ignora
                }
            }

            foreach (var list in byHash.Values.Where(l => l.Count > 1))
                groups.Add(new DuplicateGroup { Size = bySize.Key, Files = list.OrderBy(e => e.Date).ToList() });
        }

        return groups.OrderByDescending(g => g.Waste).ToList();
    }
}
