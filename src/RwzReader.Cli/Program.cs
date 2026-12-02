using RwzReader.Core;
using RwzReader.Core.Logging;
using RwzReader.Outlook;

if (args.Length == 0 || args[0] is "-h" or "--help")
{
    PrintUsage();
    return args.Length == 0 ? 1 : 0;
}

try
{
    return args[0].ToLowerInvariant() switch
    {
        "list" => RunList(args),
        "sort" => RunSort(args),
        "export" => RunExport(args),
        "import" => RunImport(args),
        _ => UnknownCommand(args[0]),
    };
}
catch (Exception exception)
{
    Log.Error($"Befehl {args[0]} fehlgeschlagen", exception);
    Console.Error.WriteLine($"Fehler: {exception.Message}");
    return 2;
}

static int UnknownCommand(string command)
{
    Console.Error.WriteLine($"Unbekannter Befehl: {command}");
    PrintUsage();
    return 1;
}

static void PrintUsage()
{
    Console.WriteLine("""
        rwzreader – Outlook-Regeln (RWZ) verwalten

        Befehle:
          rwzreader list   <datei.rwz>                Regeln auflisten
          rwzreader sort   <datei.rwz> [-o out.rwz] [--by name|enabled|type] [--range a-b]
          rwzreader export [-o backup.rwz]            Regeln aus Outlook exportieren
          rwzreader import <datei.rwz> [--yes]        Regeln nach Outlook schreiben (mit Backup + Bestätigung)
        """);
}

static int RunList(string[] args)
{
    if (args.Length < 2)
    {
        Console.Error.WriteLine("Verwendung: rwzreader list <datei.rwz>");
        return 1;
    }

    var stream = RulesStream.Load(args[1]);
    foreach (var warning in stream.Warnings)
    {
        Console.Error.WriteLine($"Warnung: {warning}");
    }

    Console.WriteLine($"{"Nr",-4} {"Status",-9} {"Elemente",-9} Name");
    for (int i = 0; i < stream.Rules.Count; i++)
    {
        var rule = stream.Rules[i];
        var elements = ElementDecoder.Decode(rule.Elements, rule.VersionStamp);
        var condition = elements.Elements.FirstOrDefault(e => e.Group == ElementGroup.Condition);
        var action = elements.Elements.FirstOrDefault(e => e.Group == ElementGroup.Action);
        var summary = condition is null ? "" : $"{condition.Label}" + (action is null ? "" : $" → {action.Label}");
        Console.WriteLine($"{i + 1,-4} {(rule.Enabled ? "aktiv" : "inaktiv"),-9} {rule.Elements.Length,-9} {rule.Name}" +
            (summary.Length > 0 ? $"  [{summary}]" : ""));
    }

    return 0;
}

static int RunSort(string[] args)
{
    string? input = null;
    string? output = null;
    string key = "name";
    (int From, int To)? range = null;

    for (int i = 1; i < args.Length; i++)
    {
        switch (args[i])
        {
            case "-o" or "--output" when i + 1 < args.Length:
                output = args[++i];
                break;
            case "--by" when i + 1 < args.Length:
                key = args[++i].ToLowerInvariant();
                break;
            case "--range" when i + 1 < args.Length:
                var parts = args[++i].Split('-');
                range = (int.Parse(parts[0]), int.Parse(parts[^1]));
                break;
            default:
                if (input is null)
                {
                    input = args[i];
                }
                else
                {
                    Console.Error.WriteLine($"Unbekanntes Argument: {args[i]}");
                    return 1;
                }

                break;
        }
    }

    if (input is null)
    {
        Console.Error.WriteLine("Verwendung: rwzreader sort <datei.rwz> [-o out.rwz] [--by name|enabled|type] [--range a-b]");
        return 1;
    }

    var stream = RulesStream.Load(input);
    Comparison<Rule> comparison = key switch
    {
        "enabled" => (a, b) => b.Enabled.CompareTo(a.Enabled).ThenBy(a.Name, b.Name),
        "type" => CompareByType,
        _ => (a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase),
    };

    if (range is { } r)
    {
        var indexes = Enumerable.Range(r.From - 1, r.To - r.From + 1)
            .Where(i => i >= 0 && i < stream.Rules.Count)
            .ToList();
        stream.SortSelected(indexes, comparison);
    }
    else
    {
        stream.SortAll(comparison);
    }

    output ??= Path.Combine(
        Path.GetDirectoryName(Path.GetFullPath(input))!,
        Path.GetFileNameWithoutExtension(input) + "_sortiert.rwz");
    stream.Save(output);
    Log.Info($"Sortiert ({key}): {input} -> {output}");
    Console.WriteLine($"Gespeichert: {output}");
    return 0;
}

static int CompareByType(Rule a, Rule b)
{
    var result = a.Enabled.CompareTo(b.Enabled);
    if (result != 0)
    {
        return result;
    }

    var aIsServer = a.ServerRule != 0;
    var bIsServer = b.ServerRule != 0;
    result = aIsServer.CompareTo(bIsServer);
    return result != 0 ? result : string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
}

static int RunExport(string[] args)
{
    string? output = null;
    for (int i = 1; i < args.Length; i++)
    {
        if (args[i] is "-o" or "--output" && i + 1 < args.Length)
        {
            output = args[++i];
        }
        else
        {
            Console.Error.WriteLine($"Unbekanntes Argument: {args[i]}");
            return 1;
        }
    }

    using var gateway = OutlookGateway.Connect();
    var bytes = gateway.ReadRulesStream();
    output ??= Path.Combine(Environment.CurrentDirectory,
        $"Regeln-Export-{DateTime.Now:yyyyMMdd-HHmmss}.rwz");
    File.WriteAllBytes(output, bytes);
    Console.WriteLine($"Gespeichert: {output}");
    return 0;
}

static int RunImport(string[] args)
{
    string? input = null;
    bool confirmed = false;

    for (int i = 1; i < args.Length; i++)
    {
        switch (args[i])
        {
            case "--yes" or "-y":
                confirmed = true;
                break;
            default:
                if (input is null)
                {
                    input = args[i];
                }
                else
                {
                    Console.Error.WriteLine($"Unbekanntes Argument: {args[i]}");
                    return 1;
                }

                break;
        }
    }

    if (input is null)
    {
        Console.Error.WriteLine("Verwendung: rwzreader import <datei.rwz> [--yes]");
        return 1;
    }

    if (!confirmed)
    {
        Console.Error.WriteLine("Achtung: Das Schreiben ersetzt den Regelstand in Outlook. Es wird vorher automatisch " +
            "ein Backup erstellt. Ausführen mit: rwzreader import <datei.rwz> --yes");
        return 1;
    }

    using var gateway = OutlookGateway.Connect();
    var bytes = File.ReadAllBytes(input);
    RulesStream.Parse(bytes);
    string backupPath = gateway.WriteRulesStream(bytes);
    Console.WriteLine($"Geschrieben. Backup: {backupPath}");
    return 0;
}

internal static class ComparisonExtensions
{
    public static int ThenBy(this int primary, string a, string b)
        => primary != 0 ? primary : string.Compare(a, b, StringComparison.CurrentCultureIgnoreCase);
}
