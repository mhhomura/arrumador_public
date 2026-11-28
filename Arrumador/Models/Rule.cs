using System.Text.Json.Serialization;

namespace Arrumador.Models;

public enum RuleAction
{
    /// <summary>Move o arquivo para uma pasta de destino.</summary>
    Move,

    /// <summary>Envia o arquivo para a Lixeira do Windows (pode ser restaurado).</summary>
    Delete,
}

/// <summary>
/// Uma regra de organização. Todos os critérios preenchidos precisam ser atendidos.
/// Critérios vazios/zerados são ignorados; uma regra sem nenhum critério não combina com nada.
/// </summary>
public class Rule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Nova regra";
    public bool Enabled { get; set; } = true;

    /// <summary>Extensões separadas por vírgula, ponto e vírgula ou espaço. Ex.: "exe, msi".</summary>
    public string Extensions { get; set; } = "";

    /// <summary>Termos separados por vírgula ou ponto e vírgula. Basta o nome conter um deles.</summary>
    public string NameContains { get; set; } = "";

    /// <summary>Arquivo precisa ter mais de N dias desde que chegou na pasta (0 = ignorar).</summary>
    public int OlderThanDays { get; set; }

    /// <summary>Arquivo precisa ser maior que N MB (0 = ignorar).</summary>
    public double MinSizeMB { get; set; }

    public RuleAction Action { get; set; } = RuleAction.Move;

    /// <summary>Pasta de destino. Caminho relativo é criado dentro da pasta organizada.</summary>
    public string Destination { get; set; } = "";

    [JsonIgnore]
    public IReadOnlyList<string> ExtensionList =>
        Extensions.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                  .Select(e => e.TrimStart('*', '.').ToLowerInvariant())
                  .Where(e => e.Length > 0)
                  .Distinct()
                  .ToList();

    [JsonIgnore]
    public IReadOnlyList<string> NameTerms =>
        NameContains.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Where(t => t.Length > 0)
                    .ToList();

    [JsonIgnore]
    public bool HasCriteria => ExtensionList.Count > 0 || NameTerms.Count > 0 || OlderThanDays > 0 || MinSizeMB > 0;

    [JsonIgnore]
    public string ActionGlyph => Action == RuleAction.Move ? "" : "";

    /// <summary>Texto legível que descreve a regra, mostrado na lista.</summary>
    [JsonIgnore]
    public string Summary
    {
        get
        {
            var parts = new List<string>();
            if (ExtensionList.Count > 0)
                parts.Add("extensão " + string.Join(", ", ExtensionList.Select(e => "." + e)));
            if (NameTerms.Count > 0)
                parts.Add("nome contém " + string.Join(" ou ", NameTerms.Select(t => $"\"{t}\"")));
            if (OlderThanDays > 0)
                parts.Add($"mais de {OlderThanDays} {(OlderThanDays == 1 ? "dia" : "dias")} na pasta");
            if (MinSizeMB > 0)
                parts.Add($"maior que {MinSizeMB:0.##} MB");

            var condition = parts.Count == 0 ? "Sem condições" : "Se " + string.Join(" e ", parts);
            var action = Action == RuleAction.Move
                ? $"mover para “{(string.IsNullOrWhiteSpace(Destination) ? "?" : Destination)}”"
                : "enviar para a Lixeira";
            return $"{condition} → {action}";
        }
    }

    public Rule Clone() => (Rule)MemberwiseClone();
}
