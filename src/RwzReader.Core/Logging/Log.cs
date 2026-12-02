namespace RwzReader.Core.Logging;

public enum LogLevel
{
    Trace,
    Debug,
    Info,
    Warning,
    Error
}

/// <summary>
/// Minimaler Datei-Logger. Loggt niemals Regelnamen, Empfänger oder andere Inhalte –
/// nur Ereignisse, Pfade und Zähler. Fehlschlagendes Logging darf die Anwendung nie zum Absturz bringen.
/// </summary>
public static class Log
{
    private static readonly object Lock = new();

    public static string LogDirectory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "RWZReader", "logs");

    public static LogLevel MinimumLevel { get; set; } = LogLevel.Info;

    public static void Write(LogLevel level, string message)
    {
        if (level < MinimumLevel)
        {
            return;
        }

        try
        {
            lock (Lock)
            {
                Directory.CreateDirectory(LogDirectory);
                var file = Path.Combine(LogDirectory, $"rwzreader-{DateTime.UtcNow:yyyyMMdd}.log");
                File.AppendAllText(file, $"{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss.fff} [{level:u}] {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // Logging darf nie kritisch sein.
        }
    }

    public static void Info(string message) => Write(LogLevel.Info, message);

    public static void Warning(string message) => Write(LogLevel.Warning, message);

    public static void Error(string message, Exception? exception = null)
        => Write(LogLevel.Error, exception is null ? message : $"{message} :: {exception.GetType().Name}: {exception.Message}");
}
