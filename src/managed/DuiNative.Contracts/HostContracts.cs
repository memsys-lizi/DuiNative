using System;
using System.Collections.Generic;

namespace DuiNative.Contracts;

public interface IDuiModelAdapter : IDuiChangeSource
{
    string ModelName { get; }
    string ModelHash { get; }
    bool TryGetValue(string path, out object? value);
    bool TryExecute(string commandPath, object?[] arguments);
}

public interface IDuiCommandStateAdapter
{
    bool TryGetCommand(string path, out IDuiCommand? command);
}

public static class DuiAdapterConvert
{
    public static T To<T>(object? value)
    {
        if (value is T typed)
        {
            return typed;
        }

        if (value == null)
        {
            return default!;
        }

        var target = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
        if (target.IsEnum)
        {
            return (T)Enum.Parse(target, Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture)!, true);
        }

        return (T)Convert.ChangeType(value, target, System.Globalization.CultureInfo.InvariantCulture);
    }
}

public interface IDuiPageLifecycle
{
    void OnOpen(DuiPageContext context);
    void OnClose();
    void OnSuspend();
    void OnResume();
}

public sealed class DuiPageContext
{
    public DuiPageContext(string modId, string pageId, IServiceProvider services)
    {
        ModId = modId;
        PageId = pageId;
        Services = services;
    }

    public string ModId { get; }
    public string PageId { get; }
    public IServiceProvider Services { get; }
}

public sealed class DuiPageRegistration
{
    public DuiPageRegistration(
        string modId,
        string pageId,
        string view,
        IDuiModelAdapter model,
        IDuiPageLifecycle? lifecycle = null)
    {
        ModId = modId;
        PageId = pageId;
        View = view;
        Model = model;
        Lifecycle = lifecycle;
    }

    public string ModId { get; }
    public string PageId { get; }
    public string View { get; }
    public IDuiModelAdapter Model { get; }
    public IDuiPageLifecycle? Lifecycle { get; }
}

public interface IDuiRealtimeSource<T>
{
    int Count { get; }
    int Version { get; }
    T GetItem(int index);
}

/// <summary>
/// Generated, allocation-free view of a model list used by For and VirtualList.
/// Item properties are resolved by generated switch statements, not reflection.
/// </summary>
public interface IDuiListSource
{
    int Count { get; }
    int Version { get; }
    event Action? Changed;
    bool TryGetItemValue(int index, string property, out object? value);
}

public interface IDuiHost
{
    void RegisterPage(DuiPageRegistration registration);
    void RegisterPack(string modId, string packPath);
    bool UnregisterMod(string modId);
    IReadOnlyList<DuiPageRegistration> Pages { get; }
}
