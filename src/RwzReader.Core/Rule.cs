namespace RwzReader.Core;

public sealed class Rule
{
    public const int MaxNameLength = 255;

    public Rule()
    {
    }

    public Rule(string name)
    {
        Name = name;
    }

    public uint VersionStamp { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool Enabled { get; set; } = true;

    public uint RunError { get; set; }

    public uint ServerRule { get; set; }

    public uint Flags { get; set; }

    public uint ServerRuleId { get; set; }

    /// <summary>Opaque element list: NumberOfElements (u16) followed by the elements. Never modified except for the class descriptor.</summary>
    public byte[] Elements { get; set; } = [];

    /// <summary>Class descriptor bytes removed from the element list at parse time (first rule with elements only).</summary>
    public byte[]? DescriptorBytes { get; set; }

    public int Index { get; internal set; }

    public Rule Clone()
    {
        return new Rule
        {
            VersionStamp = VersionStamp,
            Name = Name,
            Enabled = Enabled,
            RunError = 0,
            ServerRule = 0,
            Flags = 0,
            ServerRuleId = 0,
            Elements = (byte[])Elements.Clone()
        };
    }
}
