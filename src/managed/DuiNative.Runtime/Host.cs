using System;
using System.Collections.Generic;
using DuiNative.Contracts;

namespace DuiNative.Runtime;

public sealed class DuiHost : IDuiHost
{
    private readonly List<DuiPageRegistration> _pages = new List<DuiPageRegistration>();
    private readonly Dictionary<string, string> _packs =
        new Dictionary<string, string>(StringComparer.Ordinal);

    public static DuiHost Shared { get; } = new DuiHost();

    public IReadOnlyList<DuiPageRegistration> Pages => _pages;

    public void RegisterPage(DuiPageRegistration registration)
    {
        if (registration == null)
        {
            throw new ArgumentNullException(nameof(registration));
        }

        foreach (var page in _pages)
        {
            if (page.ModId == registration.ModId && page.PageId == registration.PageId)
            {
                throw new InvalidOperationException(
                    "Page " + registration.ModId + "/" + registration.PageId + " is already registered.");
            }
        }

        _pages.Add(registration);
    }

    public void RegisterPack(string modId, string packPath)
    {
        _packs[modId] = packPath;
    }

    public bool TryGetPack(string modId, out string path)
    {
        return _packs.TryGetValue(modId, out path!);
    }

    public bool UnregisterMod(string modId)
    {
        var removed = _pages.RemoveAll(page => page.ModId == modId) != 0;
        return _packs.Remove(modId) || removed;
    }
}

public interface IDuiLayoutEngine
{
    void Calculate(IReadOnlyList<UiNode> roots, float width, float height, float scale);
}

public interface IDuiRenderer
{
    void Render(IReadOnlyList<UiNode> roots, DuiRenderContext context);
}

public sealed class DuiRenderContext
{
    public DuiRenderContext(float width, float height, float deltaTime, float scale)
    {
        Width = width;
        Height = height;
        DeltaTime = deltaTime;
        Scale = scale;
    }

    public float Width { get; }
    public float Height { get; }
    public float DeltaTime { get; }
    public float Scale { get; }
}
