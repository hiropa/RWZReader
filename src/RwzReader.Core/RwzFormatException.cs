namespace RwzReader.Core;

public class RwzFormatException : Exception
{
    public RwzFormatException(string message) : base(message)
    {
    }

    public RwzFormatException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

public sealed class RwzUnsupportedGenerationException : RwzFormatException
{
    public RwzUnsupportedGenerationException(string message) : base(message)
    {
    }
}
