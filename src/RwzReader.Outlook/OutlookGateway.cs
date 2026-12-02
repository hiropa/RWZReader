using System.Runtime.InteropServices;
using RwzReader.Core;
using RwzReader.Core.Logging;

namespace RwzReader.Outlook;

/// <summary>
/// Liest und schreibt den RWZ-Regelstrom (PidTagRwRulesStream, 0x68020102) der versteckten
/// Nachricht IPM.RuleOrganizer im Posteingang des Standardspeichers – exakt wie das Original.
/// Späte Bindung über dynamic: keine PIA-Referenz, funktioniert mit x86- und x64-Outlook.
/// </summary>
public sealed class OutlookGateway : IDisposable
{
    private const string RuleOrganizerMessageClass = "IPM.RuleOrganizer";
    private const string ClientRulesMessageClass = "IPM.RuleOrganizer.ClientRules";
    private const string RwRulesStreamProperty = "http://schemas.microsoft.com/mapi/proptag/0x68020102";

    private object? _application;
    private object? _session;

    public static bool IsComAvailable()
    {
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        return Type.GetTypeFromProgID("Outlook.Application", throwOnError: false) is not null;
    }

    /// <summary>
    /// Verbindet mit einer laufenden Outlook-Instanz oder startet Outlook.
    /// </summary>
    /// <exception cref="OutlookUnavailableException">COM nicht verfügbar (z. B. New Outlook).</exception>
    public static OutlookGateway Connect(bool startIfNotRunning = true)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new OutlookUnavailableException("Outlook-COM-Automatisierung ist nur unter Windows verfügbar.");
        }

        var progId = Type.GetTypeFromProgID("Outlook.Application", throwOnError: false);
        if (progId is null)
        {
            throw new OutlookUnavailableException(
                "\"Outlook.Application\" ist nicht registriert. Vermutlich ist das neue Outlook for Windows aktiv, " +
                "das keine COM-Automatisierung unterstützt. Bitte klassisches Outlook verwenden oder den " +
                "RWZ-Dateimodus nutzen.");
        }

        object? application;
        try
        {
            application = Activator.CreateInstance(progId);
        }
        catch (Exception exception)
        {
            throw new OutlookUnavailableException(
                "Outlook konnte nicht über COM erreicht werden (möglicherweise ist das neue Outlook " +
                "for Windows aktiv). Der RWZ-Dateimodus bleibt verfügbar.", exception);
        }

        if (application is null)
        {
            throw new OutlookUnavailableException("Outlook-COM-Objekt konnte nicht erstellt werden.");
        }

        return new OutlookGateway(application);
    }

    private OutlookGateway(object application)
    {
        _application = application;
        _session = ((dynamic)application).Session;
    }

    public string DisplayName
    {
        get
        {
            try
            {
                var currentUser = _session!.GetType().InvokeMember("CurrentUser",
                    System.Reflection.BindingFlags.GetProperty, null, _session, null);
                return currentUser?.ToString() ?? "Outlook";
            }
            catch
            {
                return "Outlook";
            }
        }
    }

    /// <summary>Prüft, ob zusätzlich eine ClientRules-Nachricht existiert (Outlook 2019+/Microsoft 365).</summary>
    public bool HasClientRulesMessage()
    {
        try
        {
            var inbox = GetDefaultInbox();
            _ = inbox.GetStorage(ClientRulesMessageClass, 1);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public byte[] ReadRulesStream()
    {
        var inbox = GetDefaultInbox();
        dynamic storage = inbox.GetStorage(RuleOrganizerMessageClass, 1);
        dynamic propertyAccessor = storage.PropertyAccessor;
        var bytes = (byte[])propertyAccessor.GetProperty(RwRulesStreamProperty);
        Log.Info($"Regelstrom aus Outlook gelesen ({bytes.Length} Byte)");
        return bytes;
    }

    /// <summary>
    /// Schreibt den Regelstrom zurück nach Outlook. Erzeugt vorher zwingend ein Backup.
    /// </summary>
    /// <returns>Pfad der erzeugten Backup-Datei.</returns>
    public string WriteRulesStream(byte[] streamBytes, string? backupDirectory = null)
    {
        ArgumentNullException.ThrowIfNull(streamBytes);

        byte[] current;
        try
        {
            current = ReadRulesStream();
        }
        catch (Exception exception)
        {
            Log.Error("Backup-Vorablesen vor Schreibzugriff fehlgeschlagen", exception);
            throw new InvalidOperationException(
                "Vor dem Schreiben konnte der aktuelle Regelstand nicht gelesen werden; " +
                "es wurde nichts geändert.", exception);
        }

        string backupPath = BackupService.CreateBackup(current, backupDirectory);

        var inbox = GetDefaultInbox();
        dynamic storage = inbox.GetStorage(RuleOrganizerMessageClass, 1);
        dynamic propertyAccessor = storage.PropertyAccessor;
        propertyAccessor.SetProperty(RwRulesStreamProperty, streamBytes);
        storage.Save();
        Log.Info($"Regelstrom nach Outlook geschrieben ({streamBytes.Length} Byte); Backup: {backupPath}");
        return backupPath;
    }

    private dynamic GetDefaultInbox()
    {
        if (_session is null)
        {
            throw new OutlookUnavailableException("Keine aktive Outlook-Verbindung.");
        }

        const int olFolderInbox = 6;
        return _session.GetType().InvokeMember("GetDefaultFolder",
            System.Reflection.BindingFlags.InvokeMethod, null, _session, [olFolderInbox])!;
    }

    public void Dispose()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        if (_session is not null && Marshal.IsComObject(_session))
        {
            Marshal.ReleaseComObject(_session);
            _session = null;
        }

        if (_application is not null && Marshal.IsComObject(_application))
        {
            Marshal.ReleaseComObject(_application);
            _application = null;
        }
    }
}
