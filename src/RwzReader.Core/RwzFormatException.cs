namespace RwzReader.Core;

public sealed class RwzFormatException : Exception
{
    public RwzFormatException(string message) : base(message)
    {
    }

    public RwzFormatException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
