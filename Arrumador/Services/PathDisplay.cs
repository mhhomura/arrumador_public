namespace Arrumador.Services;

/// <summary>Mostra caminhos de forma amigável, sem expor o nome do usuário (C:\Users\fulano\...).</summary>
public static class PathDisplay
{
    private static readonly (Environment.SpecialFolder Folder, string Name)[] KnownFolders =
    {
        (Environment.SpecialFolder.Desktop, "Área de Trabalho"),
        (Environment.SpecialFolder.MyDocuments, "Documentos"),
        (Environment.SpecialFolder.MyPictures, "Imagens"),
        (Environment.SpecialFolder.MyVideos, "Vídeos"),
        (Environment.SpecialFolder.MyMusic, "Músicas"),
    };

    public static string Friendly(string path)
    {
        try
        {
            var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

            var roots = KnownFolders
                .Select(k => (Path: Environment.GetFolderPath(k.Folder), k.Name))
                .Append((Path: Path.Combine(home, "Downloads"), Name: "Downloads"))
                .Append((Path: home, Name: "Pasta pessoal"))
                .Where(r => !string.IsNullOrEmpty(r.Path))
                .OrderByDescending(r => r.Path.Length); // a mais específica primeiro

            foreach (var (root, name) in roots)
            {
                var r = Path.TrimEndingDirectorySeparator(root);
                if (full.Equals(r, StringComparison.OrdinalIgnoreCase))
                    return name;
                if (full.StartsWith(r + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    return name + " › " + full[(r.Length + 1)..].Replace(Path.DirectorySeparatorChar.ToString(), " › ");
            }
            return full.Replace(Path.DirectorySeparatorChar.ToString(), " › ").TrimEnd(' ', '›');
        }
        catch
        {
            return path;
        }
    }
}
