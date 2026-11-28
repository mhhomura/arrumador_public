using Arrumador.Services;
using Microsoft.UI.Xaml.Media;

namespace Arrumador.Models;

/// <summary>Arquivo exibido nas listas da visão geral.</summary>
public class FileEntry
{
    public required string FullPath { get; init; }
    public required string Name { get; init; }
    public required string RelativeFolder { get; init; }
    public long Size { get; init; }
    public DateTime Date { get; init; }

    public string SizeText => Format.Bytes(Size);
    public string Details => $"{RelativeFolder} · {Date:dd/MM/yyyy}";
}

/// <summary>Grupo de arquivos com conteúdo idêntico.</summary>
public class DuplicateGroup
{
    public required long Size { get; init; }
    public required List<FileEntry> Files { get; init; }

    public long Waste => Size * (Files.Count - 1);
    public string Title => $"{Files.Count} cópias de {Files[0].Name}";
    public string Details => $"{Format.Bytes(Size)} cada · {Format.Bytes(Waste)} desperdiçados";
    public string FilesText => string.Join(Environment.NewLine, Files.Select(f => Path.Combine(f.RelativeFolder, f.Name)));
}

/// <summary>Totais de uma categoria (calculado em segundo plano).</summary>
public class CategoryStat
{
    public required FileCategory Category { get; init; }
    public long Bytes { get; set; }
    public int Count { get; set; }
}

public class AnalysisResult
{
    public int TotalFiles { get; set; }
    public long TotalBytes { get; set; }
    public int OldFiles { get; set; }
    public long OldBytes { get; set; }
    public List<CategoryStat> Categories { get; set; } = new();
    public List<FileEntry> Largest { get; set; } = new();
    public List<DuplicateGroup> Duplicates { get; set; } = new();
    public long DuplicateWaste => Duplicates.Sum(d => d.Waste);
}

/// <summary>Linha do gráfico de categorias. Criada na thread da interface (tem Brush).</summary>
public class CategoryItem
{
    public required string Name { get; init; }
    public required string Glyph { get; init; }
    public required SolidColorBrush Brush { get; init; }
    public required double Percent { get; init; }
    public required string Details { get; init; }
}
