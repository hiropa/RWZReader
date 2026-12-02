using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Collections.Specialized;
using System.IO;
using System.Windows;
using System.Windows.Data;
using Microsoft.Win32;
using RwzReader.App.Services;
using RwzReader.Core;
using RwzReader.Core.Logging;
using RwzReader.Outlook;

namespace RwzReader.App.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private RulesStream? _stream;
    private string? _filePath;
    private string _statusText = "Keine Datei geladen";
    private string _filterText = "";
    private RuleViewModel? _selectedRule;
    private bool _outlookAvailable;
    private bool _hasClientRulesMessage;

    public MainViewModel()
    {
        Rules = [];
        Rules.CollectionChanged += (_, _) => Reindex();
        _rulesView = CollectionViewSource.GetDefaultView(Rules);
        _rulesView.Filter = o => o is RuleViewModel rule && rule.IsVisibleInFilter;

        OpenFileCommand = new RelayCommand(OpenFile);
        SaveFileAsCommand = new RelayCommand(SaveFileAs, () => _stream is not null);
        LoadFromOutlookCommand = new RelayCommand(LoadFromOutlook);
        SaveToOutlookCommand = new RelayCommand(SaveToOutlook, () => _stream is not null);
        MoveUpCommand = new RelayCommand<IList>(selection => MoveSelected(-1, selection), CanOperate);
        MoveDownCommand = new RelayCommand<IList>(selection => MoveSelected(1, selection), CanOperate);
        SortSelectedCommand = new RelayCommand<IList>(SortSelectedByName, selection => CanOperate(selection) && selection is { Count: >= 2 });
        SortAllByNameCommand = new RelayCommand(SortAllByName, () => _stream is not null);
        ToggleEnabledCommand = new RelayCommand(ToggleEnabled, () => SelectedRule is not null);
        RenameCommand = new RelayCommand(Rename, () => SelectedRule is not null);
        DuplicateCommand = new RelayCommand(Duplicate, () => SelectedRule is not null);
        DeleteCommand = new RelayCommand(Delete, () => SelectedRule is not null);
        ToggleThemeCommand = new RelayCommand(ThemeManager.Toggle);
        ExportBackupCommand = new RelayCommand(ExportBackup, () => _stream is not null);
        _outlookAvailable = OutlookGateway.IsComAvailable();
    }

    private readonly ICollectionView _rulesView;

    public ObservableCollection<RuleViewModel> Rules { get; }

    public ICollectionView RulesView => _rulesView;

    public RelayCommand OpenFileCommand { get; }
    public RelayCommand SaveFileAsCommand { get; }
    public RelayCommand LoadFromOutlookCommand { get; }
    public RelayCommand SaveToOutlookCommand { get; }
    public RelayCommand<IList> MoveUpCommand { get; }
    public RelayCommand<IList> MoveDownCommand { get; }
    public RelayCommand<IList> SortSelectedCommand { get; }
    public RelayCommand SortAllByNameCommand { get; }
    public RelayCommand ToggleEnabledCommand { get; }
    public RelayCommand RenameCommand { get; }
    public RelayCommand DuplicateCommand { get; }
    public RelayCommand DeleteCommand { get; }
    public RelayCommand ToggleThemeCommand { get; }
    public RelayCommand ExportBackupCommand { get; }

    public RuleViewModel? SelectedRule
    {
        get => _selectedRule;
        set => SetProperty(ref _selectedRule, value);
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public string FilterText
    {
        get => _filterText;
        set
        {
            if (SetProperty(ref _filterText, value))
            {
                foreach (var rule in Rules)
                {
                    rule.Matches(_filterText);
                }

                _rulesView.Refresh();
            }
        }
    }

    public bool OutlookAvailable
    {
        get => _outlookAvailable;
        private set => SetProperty(ref _outlookAvailable, value);
    }

    public bool HasClientRulesMessage
    {
        get => _hasClientRulesMessage;
        private set => SetProperty(ref _hasClientRulesMessage, value);
    }

    private static bool CanOperate(IList? selection) => selection is { Count: > 0 };

    public IReadOnlyList<RuleViewModel> ToRuleList(IList selection)
    {
        var list = new List<RuleViewModel>();
        foreach (var item in selection)
        {
            if (item is RuleViewModel rule)
            {
                list.Add(rule);
            }
        }

        return list;
    }

    private void OpenFile()
    {
        var dialog = new OpenFileDialog { Filter = "Outlook-Regeln (*.rwz)|*.rwz|Alle Dateien (*.*)|*.*" };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            LoadStream(RulesStream.Load(dialog.FileName), dialog.FileName);
            Log.Info($"Datei geöffnet: {dialog.FileName}");
        }
        catch (Exception exception)
        {
            Log.Error($"Datei konnte nicht geöffnet werden: {dialog.FileName}", exception);
            MessageBox.Show(exception.Message, "Datei öffnen", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    public void LoadStream(RulesStream stream, string? filePath)
    {
        _stream = stream;
        _filePath = filePath;
        Rules.Clear();
        foreach (var rule in stream.Rules)
        {
            Rules.Add(new RuleViewModel(rule, Rules.Count));
        }

        EvaluateProblems();
        StatusText = $"{Rules.Count} Regeln" + (filePath is null ? " (aus Outlook)" : $" – {Path.GetFileName(filePath)}");
        ShowParseWarnings(stream);
    }

    private void ShowParseWarnings(RulesStream stream)
    {
        if (stream.Warnings.Count == 0)
        {
            return;
        }

        MessageBox.Show(
            "Die Datei wurde geladen, aber es gab Auffälligkeiten:\n\n" +
            string.Join("\n", stream.Warnings.Take(10).Select(w => $"• {w.Message}")),
            "Hinweise beim Parsen", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void SaveFileAs()
    {
        if (_stream is null)
        {
            return;
        }

        var dialog = new SaveFileDialog { Filter = "Outlook-Regeln (*.rwz)|*.rwz", FileName = "Regeln.rwz" };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            _stream.Save(dialog.FileName);
            _filePath = dialog.FileName;
            StatusText = $"{Rules.Count} Regeln – {Path.GetFileName(dialog.FileName)}";
            Log.Info($"Datei gespeichert: {dialog.FileName}");
        }
        catch (Exception exception)
        {
            Log.Error($"Datei konnte nicht gespeichert werden: {dialog.FileName}", exception);
            MessageBox.Show(exception.Message, "Speichern", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void LoadFromOutlook()
    {
        try
        {
            using var gateway = OutlookGateway.Connect();
            var bytes = gateway.ReadRulesStream();
            var stream = RulesStream.Parse(bytes);
            OutlookAvailable = true;
            HasClientRulesMessage = gateway.HasClientRulesMessage();
            LoadStream(stream, null);
        }
        catch (OutlookUnavailableException exception)
        {
            OutlookAvailable = false;
            MessageBox.Show(
                "Outlook ist nicht über COM erreichbar:\n\n" + exception.Message +
                "\n\nEs bleibt der RWZ-Dateimodus verfügbar (Regeln in Outlook exportieren und die Datei hier öffnen).",
                "Outlook nicht verfügbar", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception exception)
        {
            Log.Error("Laden aus Outlook fehlgeschlagen", exception);
            MessageBox.Show(exception.Message, "Outlook laden", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void SaveToOutlook()
    {
        if (_stream is null)
        {
            return;
        }

        var confirmation = MessageBox.Show(
            "Soll der aktuelle Regelstand nach Outlook geschrieben werden?\n\n" +
            "Die bisherigen Regeln werden ersetzt. Vor dem Schreiben wird automatisch ein Backup (RWZ-Datei) erstellt.",
            "Nach Outlook schreiben", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
        if (confirmation != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            using var gateway = OutlookGateway.Connect();
            var backupPath = gateway.WriteRulesStream(_stream.ToBytes());
            StatusText = $"Nach Outlook geschrieben. Backup: {backupPath}";
            MessageBox.Show($"Gespeichert.\nBackup: {backupPath}", "Nach Outlook schreiben",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (OutlookUnavailableException exception)
        {
            OutlookAvailable = false;
            MessageBox.Show(exception.Message + "\n\nTipp: Über „Datei → Speichern unter“ exportieren Sie die Regeln " +
                "als RWZ und importieren sie in klassischem Outlook.", "Outlook nicht verfügbar",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception exception)
        {
            Log.Error("Schreiben nach Outlook fehlgeschlagen", exception);
            MessageBox.Show(exception.Message, "Nach Outlook schreiben", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ExportBackup()
    {
        if (_stream is null)
        {
            return;
        }

        var dialog = new SaveFileDialog { Filter = "Outlook-Regeln (*.rwz)|*.rwz", FileName = $"Regeln-Backup-{DateTime.Now:yyyyMMdd-HHmmss}.rwz" };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        File.WriteAllBytes(dialog.FileName, _stream.ToBytes());
        Log.Info($"Manuelles Backup gespeichert: {dialog.FileName}");
        StatusText = $"Backup gespeichert: {dialog.FileName}";
    }

    public void MoveSelected(int delta, IList selected)
    {
        var rules = ToRuleList(selected);
        if (_stream is null || rules.Count == 0)
        {
            return;
        }

        _stream.MoveRules(rules.Select(r => r.Index).ToArray(), delta);
        ReloadFromStream();
    }

    public void SortSelectedByName(IList selection)
    {
        var rules = ToRuleList(selection);
        if (_stream is null || rules.Count < 2)
        {
            return;
        }

        _stream.SortSelected(rules.Select(r => r.Index).ToArray(),
            (a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
        ReloadFromStream();
    }

    public void DropRules(IReadOnlyList<int> sourceIndexes, int targetIndex)
    {
        if (_stream is null || sourceIndexes.Count == 0)
        {
            return;
        }

        _stream.MoveRulesTo(sourceIndexes, targetIndex);
        ReloadFromStream();
    }

    private void SortAllByName()
    {
        if (_stream is null)
        {
            return;
        }

        _stream.SortAll((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
        ReloadFromStream();
    }

    private void ToggleEnabled()
    {
        if (SelectedRule is null)
        {
            return;
        }

        SelectedRule.Enabled = !SelectedRule.Enabled;
        EvaluateProblems();
        StatusText = $"„{SelectedRule.Name}“ {(SelectedRule.Enabled ? "aktiviert" : "deaktiviert")}";
    }

    private void Rename()
    {
        if (SelectedRule is null)
        {
            return;
        }

        var dialog = new InputDialog("Regel umbenennen", "Neuer Name:", SelectedRule.Name) { Owner = Application.Current.MainWindow };
        if (dialog.ShowDialog() != true || string.IsNullOrWhiteSpace(dialog.Answer))
        {
            return;
        }

        try
        {
            _stream!.RenameRule(SelectedRule.Index, dialog.Answer);
            ReloadFromStream();
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "Umbenennen", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Duplicate()
    {
        if (SelectedRule is null || _stream is null)
        {
            return;
        }

        _stream.DuplicateRule(SelectedRule.Index);
        ReloadFromStream();
    }

    private void Delete()
    {
        if (SelectedRule is null || _stream is null)
        {
            return;
        }

        var confirmation = MessageBox.Show(
            $"Regel „{SelectedRule.Name}“ wirklich löschen?", "Löschen",
            MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
        if (confirmation != MessageBoxResult.Yes)
        {
            return;
        }

        _stream.DeleteRules([SelectedRule.Index]);
        ReloadFromStream();
    }

    private void ReloadFromStream()
    {
        if (_stream is null)
        {
            return;
        }

        var selectedName = SelectedRule?.Name;
        Rules.Clear();
        foreach (var rule in _stream.Rules)
        {
            Rules.Add(new RuleViewModel(rule, Rules.Count));
        }

        SelectedRule = selectedName is null ? null : Rules.FirstOrDefault(r => r.Name == selectedName);
        EvaluateProblems();
        StatusText = $"{Rules.Count} Regeln" + (_filePath is null ? " (aus Outlook)" : $" – {Path.GetFileName(_filePath)}");
    }

    public void EvaluateProblems()
    {
        if (_stream is null)
        {
            return;
        }

        var duplicateGroups = Rules.GroupBy(r => r.Name.Trim(), StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);

        foreach (var rule in Rules)
        {
            var problems = new List<string>();
            if (duplicateGroups.TryGetValue(rule.Name.Trim(), out var count))
            {
                problems.Add($"Doppelter Regelname ({count}×)");
            }

            if (rule.HasRunError)
            {
                problems.Add("Regel ist beim letzten Client-Lauf fehlgeschlagen (RunError)");
            }

            if ((rule.Rule.ServerRule != 0) != (rule.Rule.ServerRuleId != 0))
            {
                problems.Add("Serverkennzeichnung inkonsistent (ServerRule ↔ ServerRuleId)");
            }

            if (rule.Rule.Elements.Length == 0)
            {
                problems.Add("Regel ohne Elemente (leer)");
            }

            rule.EvaluateProblems(problems);
        }
    }

    private void Reindex()
    {
        for (int i = 0; i < Rules.Count; i++)
        {
            Rules[i].Index = i;

        }
    }
}
