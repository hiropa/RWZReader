namespace RwzReader.Core;

public enum ElementGroup
{
    Mandatory,
    Condition,
    Action,
    Exception,
    Unknown
}

public sealed record ElementInfo(uint Identifier, string Label, ElementGroup Group, string? Summary);
