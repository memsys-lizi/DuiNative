using System;
using System.Collections.Generic;
using System.Text.Json;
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
    public void CollapsedSectionHidesChildrenButKeepsHeaderVisible()
    {
        var section = Node(0, "Section");
        var child = Node(1, "Text", section);
        section.Children = new[] { child };
        section.SetProperty("collapsible", true);

        Assert.True(section.IsVisibleInTree());
        Assert.True(child.IsVisibleInTree());

        section.SetProperty("open", false);
        Assert.True(section.IsVisibleInTree());
        Assert.False(child.IsVisibleInTree());
        Assert.True(section.LayoutDirty);

        section.SetProperty("open", true);
        Assert.True(child.IsVisibleInTree());
    }

    [Fact]
    public void RealtimeBuffersStayBoundedAndKeepNewestValues()
    {
        var plot = new DuiPlotBuffer(3);
        plot.Add(10);
        plot.Add(20);
        plot.Add(30);
        plot.Add(40);
        Assert.Equal(3, plot.Count);
        Assert.True(plot.TryGetPoint(0, out _, out var oldestPoint));
        Assert.True(plot.TryGetPoint(2, out _, out var newestPoint));
        Assert.Equal(20, oldestPoint);
        Assert.Equal(40, newestPoint);

        var multiPlot = new DuiMultiPlotBuffer(2);
        var frameSeries = multiPlot.AddSeries("frame", "帧耗时", "#63E6C2");
        var budgetSeries = multiPlot.AddSeries("budget", "预算", "#FFBE50");
        multiPlot.Add(frameSeries, 1, 12);
        multiPlot.Add(frameSeries, 2, 14);
        multiPlot.Add(frameSeries, 3, 16);
        multiPlot.Add(budgetSeries, 1, 16.667f);
        Assert.Equal(2, multiPlot.SeriesCount);
        Assert.Equal(2, multiPlot.GetPointCount(frameSeries));
        Assert.True(multiPlot.TryGetSeries(budgetSeries, out var budget));
        Assert.Equal("预算", budget.Label);
        Assert.True(multiPlot.TryGetPoint(frameSeries, 0, out var oldestX, out var oldestY));
        Assert.Equal(2, oldestX);
        Assert.Equal(14, oldestY);

        var log = new DuiLogBuffer(2);
        log.Add("第一条");
        log.Add("第二条", DuiLogLevel.Warning);
        log.Add("第三条", DuiLogLevel.Error);
        Assert.Equal(2, log.Count);
        Assert.True(log.TryGetEntry(0, out var oldestLog));
        Assert.True(log.TryGetEntry(1, out var newestLog));
        Assert.Equal("第二条", oldestLog.Message);
        Assert.Equal(DuiLogLevel.Error, newestLog.Level);

        var tree = new DuiTreeBuffer();
        tree.Add(new DuiTreeItem(1, 0, "根", true, true));
        tree.Add(new DuiTreeItem(2, 1, "子项"));
        Assert.Equal(2, tree.Count);
        Assert.True(tree.TryGetItem(1, out var treeItem));
        Assert.Equal(1, treeItem.Depth);

        var keys = new DuiKeyBuffer(
            new DuiKeyDefinition(1, "A"),
            new DuiKeyDefinition(2, "D"));
        Assert.True(keys.SetDown(1, true));
        Assert.False(keys.SetDown(1, true));
        Assert.True(keys.SetDown(1, false));
        Assert.True(keys.TryGetKey(0, out var keyState));
        Assert.False(keyState.IsDown);
        Assert.Equal(1, keyState.PressCount);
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

    [Fact]
    public void ForReconcilesItemsByStableKeyAndReusesNodes()
    {
        var source = new FakeListSource(
            Item(1, "一"),
            Item(2, "二"));
        var adapter = new FakeAdapter { ["model.items"] = source };
        using var instance = new DuiDocumentInstance(RepeatDocument(), adapter);

        Assert.True(instance.UpdateBindings() > 0);
        var repeater = instance.Roots[0];
        Assert.Equal(2, repeater.Children.Count);
        Assert.Equal("一", repeater.Children[0].Children[0].GetProperty("value"));
        Assert.Equal("二", repeater.Children[1].Children[0].GetProperty("value"));
        var firstId = repeater.Children[0].Id;
        var secondId = repeater.Children[1].Id;

        source.Reset(Item(2, "第二项"), Item(1, "第一项"));
        Assert.True(instance.UpdateBindings() > 0);
        Assert.Equal(secondId, repeater.Children[0].Id);
        Assert.Equal(firstId, repeater.Children[1].Id);
        Assert.Equal("第二项", repeater.Children[0].Children[0].GetProperty("value"));
        Assert.Equal("第一项", repeater.Children[1].Children[0].GetProperty("value"));

        source.Reset(Item(2, "重复 A"), Item(2, "重复 B"));
        var duplicate = Assert.Throws<InvalidOperationException>(() => instance.UpdateBindings());
        Assert.StartsWith("DUIR1303", duplicate.Message);
        Assert.Equal(2, repeater.Children.Count);
        Assert.Equal(secondId, repeater.Children[0].Id);
        Assert.Equal(firstId, repeater.Children[1].Id);

        source.Reset(Item(2, "仅剩一项"));
        Assert.True(instance.UpdateBindings() > 0);
        Assert.Single(repeater.Children);
        Assert.Equal(secondId, repeater.Children[0].Id);
        Assert.Equal(3, instance.Nodes.Count);
    }

    [Fact]
    public void VirtualListOnlyInstantiatesViewportRowsWithOverscan()
    {
        var items = new Dictionary<string, object?>[100];
        for (var index = 0; index < items.Length; index++) items[index] = Item(index, "项目 " + index);
        var source = new FakeListSource(items);
        var adapter = new FakeAdapter { ["model.items"] = source };
        using var instance = new DuiDocumentInstance(RepeatDocument(true), adapter);

        Assert.True(instance.UpdateBindings() > 0);
        var list = instance.Roots[0];
        Assert.Equal(16, list.Children.Count);
        Assert.Equal(33, instance.Nodes.Count);
        Assert.Equal(2000d, list.GetProperty("__virtual-content-height"));
        var itemTenId = list.Children[10].Id;

        Assert.True(instance.SetVirtualViewport(list, 240, 100));
        Assert.True(instance.UpdateBindings() > 0);
        Assert.Equal(9, list.Children.Count);
        Assert.Equal("项目 10", list.Children[0].Children[0].GetProperty("value"));
        Assert.Equal(itemTenId, list.Children[0].Id);
        Assert.Equal(19, instance.Nodes.Count);

        Assert.True(instance.SetVirtualViewport(list, 1000, 100));
        Assert.True(instance.UpdateBindings() > 0);
        Assert.Equal("项目 48", list.Children[0].Children[0].GetProperty("value"));
        Assert.Equal(19, instance.Nodes.Count);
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

    private static DuiDocument RepeatDocument(bool virtualList = false)
    {
        return new DuiDocument
        {
            FormatVersion = 1,
            RuntimeApiVersion = 1,
            ComponentApiVersion = 1,
            Roots = new[] { 0 },
            Nodes = new[]
            {
                new DuiNodeData
                {
                    Id = 0,
                    Type = virtualList ? "VirtualList" : "For",
                    ParentId = -1,
                    Children = new[] { 1 },
                    Properties = virtualList
                        ? new[]
                        {
                            Constant("key", "id"),
                            Constant("estimatedRowHeight", 20),
                            Binding("source", "model.items", "model.items")
                        }
                        : new[]
                        {
                            Constant("key", "id"),
                            Binding("each", "model.items", "model.items")
                        }
                },
                new DuiNodeData
                {
                    Id = 1,
                    Type = "Row",
                    ParentId = 0,
                    Children = new[] { 2 },
                    TemplateScope = "item"
                },
                new DuiNodeData
                {
                    Id = 2,
                    Type = "Text",
                    ParentId = 1,
                    TemplateScope = "item",
                    Properties = new[] { Binding("value", "item.name") }
                }
            }
        };
    }

    private static DuiPropertyData Constant(string name, object value) => new DuiPropertyData
    {
        Name = name,
        Value = new DuiPropertyValueData
        {
            Kind = "constant",
            Value = JsonSerializer.SerializeToElement(value)
        }
    };

    private static DuiPropertyData Binding(string name, string path, params string[] dependencies) =>
        new DuiPropertyData
        {
            Name = name,
            Value = new DuiPropertyValueData
            {
                Kind = "binding",
                Expression = path,
                Dependencies = dependencies,
                Program = new[] { new DuiInstructionData { Op = "read", Path = path } }
            }
        };

    private static Dictionary<string, object?> Item(int id, string name) =>
        new Dictionary<string, object?> { ["id"] = id, ["name"] = name };

    private sealed class FakeListSource : IDuiListSource
    {
        private readonly List<Dictionary<string, object?>> _items = new List<Dictionary<string, object?>>();

        public FakeListSource(params Dictionary<string, object?>[] items) => Reset(items);

        public int Count => _items.Count;
        public int Version { get; private set; }
        public event Action? Changed;

        public bool TryGetItemValue(int index, string property, out object? value) =>
            _items[index].TryGetValue(property, out value);

        public void Reset(params Dictionary<string, object?>[] items)
        {
            _items.Clear();
            _items.AddRange(items);
            Version++;
            Changed?.Invoke();
        }
    }
}
