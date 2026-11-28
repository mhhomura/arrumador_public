using System.ComponentModel;
using Arrumador.Services;

namespace Arrumador.Models;

/// <summary>Uma ação planejada (prévia) para um arquivo: mover ou enviar para a Lixeira.</summary>
public class PlanItem : INotifyPropertyChanged
{
    public PlanItem(string fullPath, string fileName, long size, string ruleName, RuleAction action, string? destinationFolder, string? destinationDisplay = null)
    {
        FullPath = fullPath;
        FileName = fileName;
        Size = size;
        RuleName = ruleName;
        Action = action;
        DestinationFolder = destinationFolder;
        DestinationDisplay = destinationDisplay ?? destinationFolder;
    }

    public string FullPath { get; }
    public string FileName { get; }
    public long Size { get; }
    public string RuleName { get; }
    public RuleAction Action { get; }
    public string? DestinationFolder { get; }

    /// <summary>Destino para exibir: relativo quando fica dentro da pasta organizada.</summary>
    public string? DestinationDisplay { get; }

    public string SizeText => Format.Bytes(Size);
    public string RuleText => $"Regra: {RuleName}";
    public string ActionGlyph => Action == RuleAction.Move ? "" : "";

    public string ActionText => Action == RuleAction.Move
        ? $"→ {DestinationDisplay}"
        : "→ Lixeira";

    private bool _selected = true;

    public bool Selected
    {
        get => _selected;
        set
        {
            if (_selected == value) return;
            _selected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Selected)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
