namespace RwzReader.Outlook;

/// <summary>
/// Outlook COM automation is not available (e.g. New Outlook for Windows, Outlook not installed,
/// or COM activation refused). The app should fall back to pure RWZ file mode.
/// </summary>
public sealed class OutlookUnavailableException : Exception
{
    public OutlookUnavailableException(string message) : base(message)
    {
    }

    public OutlookUnavailableException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
