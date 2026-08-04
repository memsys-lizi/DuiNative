using System;
using System.Collections.Generic;
using System.Text.Json;

namespace DuiNative.Binary;

public sealed class DuiDocument
{
    public ushort FormatVersion { get; internal set; }
    public ushort RuntimeApiVersion { get; internal set; }
    public ushort ComponentApiVersion { get; internal set; }
    public string SourceFile { get; internal set; } = string.Empty;
    public string ViewName { get; internal set; } = string.Empty;
    public string SourceHash { get; internal set; } = string.Empty;
    public IReadOnlyList<int> Roots { get; internal set; } = Array.Empty<int>();
    public IReadOnlyList<DuiLocalStateData> LocalStates { get; internal set; } = Array.Empty<DuiLocalStateData>();
    public IReadOnlyList<DuiNodeData> Nodes { get; internal set; } = Array.Empty<DuiNodeData>();
    public IReadOnlyList<DuiStyleRuleData> Styles { get; internal set; } = Array.Empty<DuiStyleRuleData>();
}

public sealed class DuiNodeData
{
    public int Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public int ParentId { get; set; }
    public int[] Children { get; set; } = Array.Empty<int>();
    public DuiPropertyData[] Properties { get; set; } = Array.Empty<DuiPropertyData>();
    public DuiSourceLocation Source { get; set; } = new DuiSourceLocation();
    public string? TemplateScope { get; set; }
}

public sealed class DuiPropertyData
{
    public string Name { get; set; } = string.Empty;
    public DuiPropertyValueData Value { get; set; } = new DuiPropertyValueData();
    public DuiSourceLocation Source { get; set; } = new DuiSourceLocation();
}

public sealed class DuiPropertyValueData
{
    public string Kind { get; set; } = "constant";
    public JsonElement Value { get; set; }
    public string? Expression { get; set; }
    public string[] Dependencies { get; set; } = Array.Empty<string>();
    public DuiInstructionData[] Program { get; set; } = Array.Empty<DuiInstructionData>();
}

public sealed class DuiInstructionData
{
    public string Op { get; set; } = string.Empty;
    public JsonElement Value { get; set; }
    public string? Path { get; set; }
    public string? Operator { get; set; }
    public string? Name { get; set; }
    public int ArgumentCount { get; set; }
}

public sealed class DuiSourceLocation
{
    public string File { get; set; } = string.Empty;
    public int Line { get; set; }
    public int Column { get; set; }
}

public sealed class DuiLocalStateData
{
    public string Name { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public string ValueType { get; set; } = string.Empty;
    public JsonElement InitialValue { get; set; }
    public DuiSourceLocation Source { get; set; } = new DuiSourceLocation();
}

public sealed class DuiStyleRuleData
{
    public string Selector { get; set; } = string.Empty;
    public Dictionary<string, string> Declarations { get; set; } = new Dictionary<string, string>();
    public int SourceLine { get; set; }
}
