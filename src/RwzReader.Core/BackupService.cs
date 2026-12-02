namespace RwzReader.Core;

/// <summary>
/// Erzeugt vor jedem Schreibzugriff auf Outlook ein RWZ-Backup mit Zeitstempel.
/// </summary>
public static class BackupService
{
    public static string DefaultBackupDirectory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "RWZReader", "Backups");

    public static string CreateBackup(ReadOnlySpan<byte> streamBytes, string? directory = null)
    {
        var targetDirectory = directory ?? DefaultBackupDirectory;
        Directory.CreateDirectory(targetDirectory);

        string fileName = $"Regeln-Backup-{DateTime.Now:yyyyMMdd-HHmmss}.rwz";
        string path = Path.Combine(targetDirectory, fileName);

        int attempt = 1;
        while (File.Exists(path))
        {
            path = Path.Combine(targetDirectory, $"Regeln-Backup-{DateTime.Now:yyyyMMdd-HHmmss}-{attempt++}.rwz");
        }

        File.WriteAllBytes(path, streamBytes.ToArray());
        Logging.Log.Info($"Backup geschrieben: {path} ({streamBytes.Length} Byte)");
        return path;
    }
}
