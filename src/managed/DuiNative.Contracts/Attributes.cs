using System;

namespace DuiNative.Contracts;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class DuiModelAttribute : Attribute
{
    public DuiModelAttribute(string? name = null)
    {
        Name = name;
    }

    public string? Name { get; }
}

[AttributeUsage(AttributeTargets.Property, Inherited = false)]
public sealed class DuiValueAttribute : Attribute
{
    public DuiValueAttribute(string? name = null)
    {
        Name = name;
    }

    public string? Name { get; }
}

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property, Inherited = false)]
public sealed class DuiCommandAttribute : Attribute
{
    public DuiCommandAttribute(string? name = null)
    {
        Name = name;
    }

    public string? Name { get; }
}
