using System.Runtime.InteropServices;
using Arrumador.Models;

namespace Arrumador.Services;

/// <summary>Resultado de uma execução, guardado para permitir "Desfazer".</summary>
public class OperationLog
{
    public List<(string From, string To)> Moves { get; } = new();
    public int Recycled { get; set; }
    public List<string> Errors { get; } = new();
}

/// <summary>Executa as ações nos arquivos. Exclusões sempre vão para a Lixeira.</summary>
public static class FileOps
{
    public static OperationLog Apply(IEnumerable<PlanItem> items)
    {
        var log = new OperationLog();

        foreach (var item in items)
        {
            try
            {
                if (!File.Exists(item.FullPath))
                {
                    log.Errors.Add($"{item.FileName}: arquivo não existe mais.");
                    continue;
                }

                if (item.Action == RuleAction.Move && item.DestinationFolder is not null)
                {
                    Directory.CreateDirectory(item.DestinationFolder);
                    var target = UniquePath(Path.Combine(item.DestinationFolder, item.FileName));
                    File.Move(item.FullPath, target);
                    log.Moves.Add((item.FullPath, target));
                }
                else if (item.Action == RuleAction.Delete)
                {
                    if (SendToRecycleBin(item.FullPath))
                        log.Recycled++;
                    else
                        log.Errors.Add($"{item.FileName}: não foi possível enviar para a Lixeira.");
                }
            }
            catch (Exception ex)
            {
                log.Errors.Add($"{item.FileName}: {ex.Message}");
            }
        }

        return log;
    }

    /// <summary>Volta os arquivos movidos para o lugar original (a Lixeira é restaurada pelo Windows).</summary>
    public static OperationLog Undo(OperationLog previous)
    {
        var log = new OperationLog();
        foreach (var (from, to) in Enumerable.Reverse(previous.Moves))
        {
            try
            {
                if (!File.Exists(to))
                {
                    log.Errors.Add($"{Path.GetFileName(to)}: não está mais no destino.");
                    continue;
                }
                var target = UniquePath(from);
                File.Move(to, target);
                log.Moves.Add((to, target));
            }
            catch (Exception ex)
            {
                log.Errors.Add($"{Path.GetFileName(to)}: {ex.Message}");
            }
        }
        return log;
    }

    /// <summary>Se já existir um arquivo com esse nome, gera "nome (1).ext", "nome (2).ext"...</summary>
    public static string UniquePath(string path)
    {
        if (!File.Exists(path) && !Directory.Exists(path))
            return path;

        var dir = Path.GetDirectoryName(path)!;
        var name = Path.GetFileNameWithoutExtension(path);
        var ext = Path.GetExtension(path);
        for (var i = 1; ; i++)
        {
            var candidate = Path.Combine(dir, $"{name} ({i}){ext}");
            if (!File.Exists(candidate) && !Directory.Exists(candidate))
                return candidate;
        }
    }

    // ---- Lixeira via Shell (SHFileOperation com FOF_ALLOWUNDO) ----

    private const uint FO_DELETE = 0x0003;
    private const ushort FOF_SILENT = 0x0004;
    private const ushort FOF_NOCONFIRMATION = 0x0010;
    private const ushort FOF_ALLOWUNDO = 0x0040;
    private const ushort FOF_NOERRORUI = 0x0400;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEOPSTRUCT
    {
        public IntPtr hwnd;
        public uint wFunc;
        [MarshalAs(UnmanagedType.LPWStr)] public string pFrom;
        [MarshalAs(UnmanagedType.LPWStr)] public string? pTo;
        public ushort fFlags;
        [MarshalAs(UnmanagedType.Bool)] public bool fAnyOperationsAborted;
        public IntPtr hNameMappings;
        [MarshalAs(UnmanagedType.LPWStr)] public string? lpszProgressTitle;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHFileOperation(ref SHFILEOPSTRUCT lpFileOp);

    public static bool SendToRecycleBin(string path)
    {
        var op = new SHFILEOPSTRUCT
        {
            wFunc = FO_DELETE,
            pFrom = path + '\0' + '\0', // lista terminada com nulo duplo
            fFlags = FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_SILENT | FOF_NOERRORUI,
        };
        var result = SHFileOperation(ref op);
        return result == 0 && !op.fAnyOperationsAborted && !File.Exists(path);
    }
}
