namespace RwzReader.Core;

public enum ParseWarningKind
{
    TruncatedRule,
    TrailerUnexpected,
    CountMismatch,
    ClassDescriptorUnexpected,
    ElementDecodeIncomplete,
    UnsupportedGeneration
}

public sealed record ParseWarning(ParseWarningKind Kind, int Offset, string Message)
{
    public override string ToString() => $"[{Kind}] @0x{Offset:X}: {Message}";
}
