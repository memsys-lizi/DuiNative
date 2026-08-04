using System;
using System.Collections.Generic;
using DuiNative.Binary;
using DuiNative.Contracts;
using DuiNative.Runtime;
using Xunit;

namespace DuiNative.Tests;

public sealed class DuiDocumentInstanceTests
{
    [Fact]
    public void IfAndSwitchCasesHaveDeterministicVisibility()
    {
        var root = Node(0, "Page");
        var condition = Node(1, "If", root);
        var switchNode = Node(2, "Switch", root);
        var home = Node(3, "Case", switchNode);
        var fallback = Node(4, "Case", switchNode);
        root.Children = new[] { condition, switchNode };
        switchNode.Children = new[] { home, fallback };
        condition.SetProperty("when", false);
        switchNode.SetProperty("value", "home");
        home.SetProperty("value", "home");
        fallback.SetProperty("default", true);

        Assert.False(condition.IsVisibleInTree());
        Assert.True(home.IsVisibleInTree());
        Assert.False(fallback.IsVisibleInTree());

        condition.SetProperty("when", true);
        switchNode.SetProperty("value", "unknown");
        Assert.True(condition.IsVisibleInTree());
        Assert.False(home.IsVisibleInTree());
        Assert.True(fallback.IsVisibleInTree());

        root.SetProperty("visible", false);
        Assert.False(condition.IsVisibleInTree());
        Assert.False(fallback.IsVisibleInTree());
    }

    [Fact]
    public void OnlyReevaluatesBindingsDependingOnChangedValue()
    {
        using var stream = FixtureData.OpenValid();
        var document = DuibReader.Read(stream);
        var adapter = new FakeAdapter
        {
            ["model.title"] = "测试",
            ["model.count"] = 4L
        };
        using var instance = new DuiDocumentInstance(document, adapter);

        Assert.Equal(2, instance.UpdateBindings());
        Assert.Equal("测试", instance.Nodes[0].GetProperty("title"));
        Assert.Equal(5d, instance.Nodes[1].GetProperty("value"));
        Assert.Equal(0, instance.UpdateBindings());

        adapter["model.count"] = 9L;
        adapter.Notify("model.count");
        Assert.Equal(1, instance.UpdateBindings());
        Assert.Equal(10d, instance.Nodes[1].GetProperty("value"));
        Assert.Equal("测试", instance.Nodes[0].GetProperty("title"));
    }

    private sealed class FakeAdapter : IDuiModelAdapter
    {
        private readonly Dictionary<string, object?> _values =
            new Dictionary<string, object?>(StringComparer.Ordinal);

        public string ModelName => "Fixture";
        public string ModelHash => "test";
        public event Action<string>? DuiValueChanged;

        public object? this[string path]
        {
            set => _values[path] = value;
        }

        public bool TryGetValue(string path, out object? value) =>
            _values.TryGetValue(path, out value);

        public bool TryExecute(string commandPath, object?[] arguments) => false;

        public void Notify(string path) => DuiValueChanged?.Invoke(path);
    }

    private static UiNode Node(int id, string type, UiNode? parent = null)
    {
        var node = new UiNode(new DuiNodeData { Id = id, Type = type });
        node.Parent = parent;
        return node;
    }
}
