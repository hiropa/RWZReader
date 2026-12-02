using RwzReader.App.Services;
using RwzReader.Core;

namespace RwzReader.App.ViewModels;

public sealed class RuleViewModel : ObservableObject
{
    private bool _isVisibleInFilter = true;
    private bool _hasProblems;
    private string _problemText = "";

    public Rule Rule { get; }

    public RuleViewModel(Rule rule, int index)
    {
        Rule = rule;
        Index = index;
        RefreshDecoding();
    }

    public int Index { get; internal set; }

    public string Name => Rule.Name;

    public bool Enabled
    {
        get => Rule.Enabled;
        set
        {
            Rule.Enabled = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(StatusText));
        }
    }

    public string StatusText => Rule.Enabled ? "Aktiv" : "Inaktiv";

    public bool IsServerRule => Rule.ServerRule != 0;

    public string TypeText => Rule.ServerRule != 0 ? "Server" : "Client";

    public bool HasRunError => Rule.RunError != 0;

    public int ElementCount => Rule.Elements.Length >= 2 ? BitConverter.ToUInt16(Rule.Elements, 0) : 0;

    public string ConditionSummary { get; private set; } = "";

    public string ActionSummary { get; private set; } = "";

    public string DetailText { get; private set; } = "";

    public string HexPreview { get; private set; } = "";

    public bool IsVisibleInFilter
    {
        get => _isVisibleInFilter;
        private set => SetProperty(ref _isVisibleInFilter, value);
    }

    public bool HasProblems
    {
        get => _hasProblems;
        private set => SetProperty(ref _hasProblems, value);
    }

    public string ProblemText
    {
        get => _problemText;
        private set => SetProperty(ref _problemText, value);
    }

    public IReadOnlyList<string> ProblemLines { get; private set; } = [];

    public void RefreshDecoding()
    {
        var result = ElementDecoder.Decode(Rule.Elements, Rule.VersionStamp);
        ConditionSummary = string.Join("; ", result.Elements
            .Where(e => e.Group is ElementGroup.Condition or ElementGroup.Mandatory)
            .Select(e => e.Summary is null ? e.Label : $"{e.Label} ({e.Summary})"));
        ActionSummary = string.Join("; ", result.Elements
            .Where(e => e.Group == ElementGroup.Action)
            .Select(e => e.Summary is null ? e.Label : $"{e.Label} ({e.Summary})"));
        DetailText = $"Elemente: {ElementCount} (dekodiert: {result.Elements.Count}/{(result.Complete ? "vollständig" : "unvollständig")})\n" +
            $"Version: 0x{Rule.VersionStamp:X8}  Serverregel: {(IsServerRule ? "ja" : "nein")}  " +
            $"Flags: 0x{Rule.Flags:X}  ServerRuleId: {Rule.ServerRuleId}\n" +
            (result.Elements.Count > 0
                ? string.Join("\n", result.Elements.Select(e =>
                    e.Summary is null ? $"• {e.Label}" : $"• {e.Label}: {e.Summary}"))
                : "• keine Elemente");
        HexPreview = Convert.ToHexString(Rule.Elements.AsSpan(0, Math.Min(Rule.Elements.Length, 256)));
        OnPropertyChanged(nameof(ConditionSummary));
        OnPropertyChanged(nameof(ActionSummary));
        OnPropertyChanged(nameof(DetailText));
        OnPropertyChanged(nameof(HexPreview));
        OnPropertyChanged(nameof(ElementCount));
        OnPropertyChanged(nameof(TypeText));
        OnPropertyChanged(nameof(IsServerRule));
        OnPropertyChanged(nameof(HasRunError));
    }

    public void EvaluateProblems(IReadOnlyList<string> problems)
    {
        HasProblems = problems.Count > 0;
        ProblemText = string.Join("\n", problems);
        ProblemLines = problems;
        OnPropertyChanged(nameof(ProblemLines));
    }

    public bool Matches(string? filter)
    {
        if (string.IsNullOrWhiteSpace(filter))
        {
            IsVisibleInFilter = true;
            return true;
        }

        IsVisibleInFilter = Name.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
            ConditionSummary.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
            ActionSummary.Contains(filter, StringComparison.OrdinalIgnoreCase);
        return IsVisibleInFilter;
    }
}
