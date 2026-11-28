namespace Arrumador.Services;

public record FileCategory(string Name, string Glyph, byte R, byte G, byte B);

/// <summary>Agrupa extensões em categorias para a visão geral.</summary>
public static class FileCategories
{
    public static readonly FileCategory Installers = new("Instaladores", "", 0xE8, 0x6A, 0x33);
    public static readonly FileCategory Documents = new("Documentos", "", 0x3B, 0x82, 0xF6);
    public static readonly FileCategory Spreadsheets = new("Planilhas", "", 0x16, 0xA3, 0x4A);
    public static readonly FileCategory Presentations = new("Apresentações", "", 0xEA, 0x58, 0x0C);
    public static readonly FileCategory Images = new("Imagens", "", 0xDB, 0x27, 0x77);
    public static readonly FileCategory Videos = new("Vídeos", "", 0x93, 0x33, 0xEA);
    public static readonly FileCategory Audio = new("Áudio", "", 0x06, 0xB6, 0xD4);
    public static readonly FileCategory Archives = new("Compactados", "", 0xCA, 0x8A, 0x04);
    public static readonly FileCategory Code = new("Código", "", 0x64, 0x74, 0x8B);
    public static readonly FileCategory Other = new("Outros", "", 0x9C, 0xA3, 0xAF);

    public static IReadOnlyList<FileCategory> All { get; } = new[]
    {
        Installers, Documents, Spreadsheets, Presentations, Images, Videos, Audio, Archives, Code, Other,
    };

    private static readonly Dictionary<string, FileCategory> ByExtension = Build();

    private static Dictionary<string, FileCategory> Build()
    {
        var map = new Dictionary<string, FileCategory>(StringComparer.OrdinalIgnoreCase);
        void Add(FileCategory c, string exts)
        {
            foreach (var e in exts.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                map[e] = c;
        }

        Add(Installers, "exe msi msix msixbundle appx appxbundle");
        Add(Documents, "pdf doc docx odt rtf txt md epub");
        Add(Spreadsheets, "xls xlsx xlsm csv ods");
        Add(Presentations, "ppt pptx odp key");
        Add(Images, "jpg jpeg png gif bmp webp svg heic heif tif tiff ico raw psd avif");
        Add(Videos, "mp4 mkv avi mov wmv webm flv m4v mpg mpeg");
        Add(Audio, "mp3 wav flac aac ogg m4a wma opus");
        Add(Archives, "zip rar 7z tar gz tgz bz2 xz iso");
        Add(Code, "cs js ts jsx tsx py json xml html htm css java cpp c h sql sh ps1 bat cmd yml yaml");
        return map;
    }

    public static FileCategory Of(string extension)
    {
        var ext = extension.TrimStart('.');
        return ByExtension.TryGetValue(ext, out var c) ? c : Other;
    }
}
