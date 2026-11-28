using System.Text.Json;
using System.Text.Json.Serialization;
using Arrumador.Models;

namespace Arrumador.Services;

/// <summary>Salva e carrega as regras em JSON na pasta local do app.</summary>
public static class RuleStore
{
    private static string FilePath
    {
        get
        {
            string dir;
            try
            {
                // App empacotado (MSIX): %LOCALAPPDATA%\Packages\<app>\LocalState
                dir = Windows.Storage.ApplicationData.Current.LocalFolder.Path;
            }
            catch
            {
                dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Arrumador");
            }
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "rules.json");
        }
    }

    /// <summary>Retorna null quando ainda não há regras salvas (primeira execução).</summary>
    public static List<Rule>? Load()
    {
        try
        {
            var path = FilePath;
            if (!File.Exists(path))
                return null;
            return JsonSerializer.Deserialize(File.ReadAllText(path), RuleJsonContext.Default.ListRule);
        }
        catch
        {
            return null;
        }
    }

    public static void Save(IEnumerable<Rule> rules)
    {
        var json = JsonSerializer.Serialize(rules.ToList(), RuleJsonContext.Default.ListRule);
        File.WriteAllText(FilePath, json);
    }

    /// <summary>Regras de exemplo criadas na primeira execução.</summary>
    public static List<Rule> Defaults() => new()
    {
        new Rule
        {
            Name = "Instaladores antigos → Lixeira",
            Extensions = "exe, msi",
            OlderThanDays = 30,
            Action = RuleAction.Delete,
            Enabled = false,
        },
        new Rule { Name = "Instaladores", Extensions = "exe, msi, msix, msixbundle, appx", Destination = "Instaladores" },
        new Rule { Name = "PDFs", Extensions = "pdf", Destination = "PDFs" },
        new Rule { Name = "Documentos", Extensions = "doc, docx, odt, rtf, txt, xls, xlsx, csv, ppt, pptx", Destination = "Documentos" },
        new Rule { Name = "Imagens", Extensions = "jpg, jpeg, png, gif, webp, heic, bmp, svg", Destination = "Imagens" },
        new Rule { Name = "Vídeos", Extensions = "mp4, mkv, mov, avi, webm", Destination = "Vídeos" },
        new Rule { Name = "Compactados", Extensions = "zip, rar, 7z, tar, gz", Destination = "Compactados" },
    };
}

[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(List<Rule>))]
internal partial class RuleJsonContext : JsonSerializerContext
{
}
