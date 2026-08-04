using System;
using System.Collections.Generic;
using DuiNative.Binary;
using DuiNative.Contracts;

namespace DuiNative.Runtime;

public sealed class DuiDocumentInstance : IDisposable
{
    private readonly DuiDocument _document;
    private readonly IDuiModelAdapter _model;
    private readonly List<UiNode> _nodes = new List<UiNode>();
    private readonly List<Binding> _bindings = new List<Binding>();
    private readonly Dictionary<string, List<Binding>> _dependencyBindings =
        new Dictionary<string, List<Binding>>(StringComparer.Ordinal);
    private readonly Dictionary<int, RepeatState> _repeaters = new Dictionary<int, RepeatState>();
    private readonly DuiExpressionVm _vm;
    private int _nextDynamicNodeId;

    public DuiDocumentInstance(DuiDocument document, IDuiModelAdapter model)
    {
        _document = document ?? throw new ArgumentNullException(nameof(document));
        _model = model ?? throw new ArgumentNullException(nameof(model));
        LocalState = new DuiLocalStateStore(document.LocalStates);

        var prototypes = CreatePrototypeNodes(document.Nodes);
        foreach (var definition in document.Nodes)
        {
            if (definition.TemplateScope == null)
            {
                _nodes.Add(prototypes[definition.Id]);
            }
        }

        Roots = CreateRoots(document.Roots, prototypes);
        CreateStaticBindings(document, prototypes);
        CreateRepeaters(document, prototypes);
        DuiStyleResolver.Apply(document.Styles, _nodes);
        _nextDynamicNodeId = document.Nodes.Count;

        var maximumProgram = 1;
        foreach (var node in document.Nodes)
        {
            foreach (var property in node.Properties)
            {
                maximumProgram = Math.Max(maximumProgram, property.Value.Program.Length);
            }
        }

        _vm = new DuiExpressionVm(maximumProgram);
        _model.DuiValueChanged += OnValueChanged;
        LocalState.Changed += OnValueChanged;
    }

    public IReadOnlyList<UiNode> Nodes => _nodes;
    public IReadOnlyList<UiNode> Roots { get; }
    public DuiLocalStateStore LocalState { get; }
    public int StructureVersion { get; private set; }
    internal event Action<int>? NodeRemoved;

    internal bool SetVirtualViewport(UiNode node, float scrollY, float viewportHeight)
    {
        if (!_repeaters.TryGetValue(node.Id, out var repeater) || !repeater.IsVirtual) return false;
        var rowHeight = Math.Max(1, DuiValue.ToDouble(node.GetProperty("estimatedRowHeight")));
        var start = Math.Max(0, (int)Math.Floor(scrollY / rowHeight) - 2);
        var count = Math.Max(1, (int)Math.Ceiling(viewportHeight / rowHeight) + 4);
        if (start == repeater.RequestedStart && count == repeater.RequestedCount) return false;
        repeater.RequestedStart = start;
        repeater.RequestedCount = count;
        repeater.SourceBinding.Dirty = true;
        return true;
    }

    public int UpdateBindings()
    {
        var changed = 0;
        for (var index = 0; index < _bindings.Count; index++)
        {
            var binding = _bindings[index];
            if (!binding.Active || !binding.Dirty)
            {
                continue;
            }

            binding.Dirty = false;
            var value = _vm.Evaluate(binding.Value.Program, _model, LocalState, binding.Scope);
            var propertyChanged = binding.Node.SetProperty(binding.Name, value);
            if (propertyChanged)
            {
                changed++;
            }

            if ((binding.Name == "each" || binding.Name == "source") &&
                _repeaters.TryGetValue(binding.Node.Id, out var repeater) &&
                ReconcileRepeater(repeater, value as IDuiListSource))
            {
                changed++;
            }
        }

        return changed;
    }

    public bool Invoke(UiNode node, string eventProperty, params object?[] eventArguments)
    {
        var value = node.GetProperty(eventProperty);
        if (!(value is DuiBoundCommand command))
        {
            return false;
        }

        if (command.Path.EndsWith(".set", StringComparison.Ordinal))
        {
            var name = command.Path.Substring(0, command.Path.Length - ".set".Length);
            return eventArguments.Length == 1 && LocalState.SetByName(name, eventArguments[0]);
        }

        var arguments = command.Arguments.Length == 0 ? eventArguments : command.Arguments;
        return _model.TryExecute(command.Path, arguments);
    }

    public void Dispose()
    {
        _model.DuiValueChanged -= OnValueChanged;
        LocalState.Changed -= OnValueChanged;
        foreach (var repeater in _repeaters.Values)
        {
            if (repeater.Source != null) repeater.Source.Changed -= repeater.SourceChanged;
        }
    }

    private void OnValueChanged(string path)
    {
        if (_dependencyBindings.TryGetValue(path, out var bindings))
        {
            foreach (var binding in bindings)
            {
                if (binding.Active) binding.Dirty = true;
            }
        }
    }

    private bool ReconcileRepeater(RepeatState repeater, IDuiListSource? source)
    {
        if (source == null)
        {
            if (repeater.Items.Count == 0) return false;
            foreach (var item in repeater.Items) RemoveRepeatItem(item);
            repeater.Items.Clear();
            repeater.ByKey.Clear();
            repeater.Node.Children = Array.Empty<UiNode>();
            if (repeater.Source != null) repeater.Source.Changed -= repeater.SourceChanged;
            repeater.Source = null;
            repeater.SourceVersion = -1;
            repeater.Keys = Array.Empty<object>();
            repeater.AppliedStart = -1;
            repeater.AppliedCount = -1;
            repeater.Node.MarkLayoutDirty();
            StructureVersion++;
            return true;
        }

        if (ReferenceEquals(source, repeater.Source) && source.Version == repeater.SourceVersion &&
            (!repeater.IsVirtual ||
             (repeater.AppliedStart == repeater.RequestedStart && repeater.AppliedCount == repeater.RequestedCount)))
        {
            return false;
        }

        var keyName = DuiValue.ToText(repeater.Node.GetProperty("key"));
        if (keyName.Length == 0)
        {
            throw new InvalidOperationException("DUIR1301: For/VirtualList requires a non-empty key property.");
        }

        var sourceChanged = !ReferenceEquals(source, repeater.Source) || source.Version != repeater.SourceVersion;
        if (sourceChanged)
        {
            var keys = new object[source.Count];
            var uniqueKeys = new HashSet<object>();
            for (var index = 0; index < source.Count; index++)
            {
                if (!source.TryGetItemValue(index, keyName, out var key) || key == null)
                {
                    throw new InvalidOperationException(
                        "DUIR1302: List item " + index + " does not provide key property '" + keyName + "'.");
                }

                if (!uniqueKeys.Add(key))
                {
                    throw new InvalidOperationException("DUIR1303: Duplicate list key '" + key + "'.");
                }

                keys[index] = key;
            }

            repeater.Keys = keys;
        }

        var old = repeater.ByKey;
        var rangeStart = repeater.IsVirtual
            ? Math.Min(repeater.RequestedStart, source.Count)
            : 0;
        var rangeEnd = repeater.IsVirtual
            ? Math.Min(source.Count, rangeStart + repeater.RequestedCount)
            : source.Count;
        var nextByKey = new Dictionary<object, RepeatItem>();
        var nextItems = new List<RepeatItem>(rangeEnd - rangeStart);
        for (var index = rangeStart; index < rangeEnd; index++)
        {
            var key = repeater.Keys[index];
            RepeatItem item;
            if (old.TryGetValue(key, out var existing))
            {
                item = existing;
                item.Scope.Update(source, index);
                foreach (var binding in item.Bindings) binding.Dirty = true;
            }
            else
            {
                item = CreateRepeatItem(repeater, source, index, key);
            }

            nextByKey.Add(key, item);
            nextItems.Add(item);
        }

        if (repeater.IsVirtual)
        {
            var rowHeight = Math.Max(1, DuiValue.ToDouble(repeater.Node.GetProperty("estimatedRowHeight")));
            repeater.Node.SetProperty("__virtual-content-height", source.Count * rowHeight);
            for (var itemIndex = 0; itemIndex < nextItems.Count; itemIndex++)
            {
                foreach (var root in nextItems[itemIndex].Roots)
                {
                    root.SetProperty("__virtual-row-height", rowHeight);
                    root.SetProperty("__virtual-offset-y", itemIndex == 0 ? rangeStart * rowHeight : 0d);
                }
            }
        }

        foreach (var pair in old)
        {
            if (!nextByKey.ContainsKey(pair.Key)) RemoveRepeatItem(pair.Value);
        }

        var children = new List<UiNode>();
        foreach (var item in nextItems)
        {
            foreach (var root in item.Roots)
            {
                root.Parent = repeater.Node;
                children.Add(root);
            }
        }

        repeater.Items.Clear();
        repeater.Items.AddRange(nextItems);
        repeater.ByKey = nextByKey;
        repeater.Node.Children = children.ToArray();
        if (!ReferenceEquals(repeater.Source, source))
        {
            if (repeater.Source != null) repeater.Source.Changed -= repeater.SourceChanged;
            source.Changed += repeater.SourceChanged;
        }
        repeater.Source = source;
        repeater.SourceVersion = source.Version;
        repeater.AppliedStart = repeater.RequestedStart;
        repeater.AppliedCount = repeater.RequestedCount;
        repeater.Node.MarkLayoutDirty();
        StructureVersion++;
        return true;
    }

    private RepeatItem CreateRepeatItem(RepeatState repeater, IDuiListSource source, int index, object key)
    {
        var scope = new RepeatItemScope(repeater.ScopeName, source, index);
        var nodes = new List<UiNode>();
        var bindings = new List<Binding>();
        var roots = new UiNode[repeater.TemplateRootIds.Length];
        for (var rootIndex = 0; rootIndex < roots.Length; rootIndex++)
        {
            roots[rootIndex] = CloneTemplate(
                repeater.TemplateRootIds[rootIndex],
                repeater.Node,
                scope,
                nodes,
                bindings);
        }

        DuiStyleResolver.Apply(_document.Styles, nodes);
        _nodes.AddRange(nodes);
        return new RepeatItem(key, scope, roots, nodes, bindings);
    }

    private UiNode CloneTemplate(
        int definitionId,
        UiNode parent,
        RepeatItemScope scope,
        List<UiNode> nodes,
        List<Binding> bindings)
    {
        var definition = _document.Nodes[definitionId];
        var node = new UiNode(definition, _nextDynamicNodeId++) { Parent = parent };
        nodes.Add(node);
        foreach (var property in definition.Properties)
        {
            if (property.Value.Kind == "constant")
            {
                node.SetProperty(property.Name, DuiValue.FromJson(property.Value.Value));
            }
            else
            {
                var binding = AddBinding(node, property.Name, property.Value, scope);
                bindings.Add(binding);
            }
        }

        var children = new UiNode[definition.Children.Length];
        for (var index = 0; index < children.Length; index++)
        {
            children[index] = CloneTemplate(definition.Children[index], node, scope, nodes, bindings);
        }

        node.Children = children;
        return node;
    }

    private void RemoveRepeatItem(RepeatItem item)
    {
        foreach (var binding in item.Bindings)
        {
            binding.Active = false;
            _bindings.Remove(binding);
            foreach (var dependency in binding.Value.Dependencies)
            {
                if (_dependencyBindings.TryGetValue(dependency, out var values)) values.Remove(binding);
            }
        }

        foreach (var node in item.Nodes)
        {
            _nodes.Remove(node);
            NodeRemoved?.Invoke(node.Id);
        }
    }

    private void CreateStaticBindings(DuiDocument document, IReadOnlyList<UiNode> prototypes)
    {
        foreach (var definition in document.Nodes)
        {
            if (definition.TemplateScope != null) continue;
            foreach (var property in definition.Properties)
            {
                if (property.Value.Kind == "constant")
                {
                    prototypes[definition.Id].SetProperty(property.Name, DuiValue.FromJson(property.Value.Value));
                }
                else
                {
                    AddBinding(prototypes[definition.Id], property.Name, property.Value, null);
                }
            }
        }
    }

    private Binding AddBinding(
        UiNode node,
        string name,
        DuiPropertyValueData value,
        IDuiExpressionScope? scope)
    {
        var binding = new Binding(node, name, value, scope);
        _bindings.Add(binding);
        foreach (var dependency in value.Dependencies)
        {
            if (scope != null && scope.Owns(dependency)) continue;
            if (!_dependencyBindings.TryGetValue(dependency, out var bindings))
            {
                bindings = new List<Binding>();
                _dependencyBindings.Add(dependency, bindings);
            }

            bindings.Add(binding);
        }

        return binding;
    }

    private void CreateRepeaters(DuiDocument document, IReadOnlyList<UiNode> prototypes)
    {
        foreach (var definition in document.Nodes)
        {
            if (definition.TemplateScope != null ||
                (definition.Type != "For" && definition.Type != "VirtualList")) continue;
            var templateRoots = new List<int>();
            string? scopeName = null;
            foreach (var childId in definition.Children)
            {
                var child = document.Nodes[childId];
                if (child.TemplateScope == null) continue;
                templateRoots.Add(childId);
                scopeName ??= child.TemplateScope;
            }

            if (scopeName != null)
            {
                var sourceProperty = definition.Type == "For" ? "each" : "source";
                var sourceBinding = _bindings.Find(binding =>
                    binding.Node.Id == definition.Id && binding.Name == sourceProperty);
                if (sourceBinding == null) continue;
                _repeaters.Add(
                    definition.Id,
                    new RepeatState(
                        prototypes[definition.Id],
                        scopeName,
                        templateRoots.ToArray(),
                        sourceBinding,
                        definition.Type == "VirtualList"));
            }
        }
    }

    private static UiNode[] CreatePrototypeNodes(IReadOnlyList<DuiNodeData> definitions)
    {
        var nodes = new UiNode[definitions.Count];
        for (var index = 0; index < nodes.Length; index++) nodes[index] = new UiNode(definitions[index]);

        for (var index = 0; index < nodes.Length; index++)
        {
            var definition = definitions[index];
            var children = new List<UiNode>();
            foreach (var childId in definition.Children)
            {
                var childDefinition = definitions[childId];
                if (definition.TemplateScope == null && childDefinition.TemplateScope != null) continue;
                var child = nodes[childId];
                child.Parent = nodes[index];
                children.Add(child);
            }

            nodes[index].Children = children.ToArray();
        }

        return nodes;
    }

    private static UiNode[] CreateRoots(IReadOnlyList<int> rootIds, IReadOnlyList<UiNode> nodes)
    {
        var roots = new UiNode[rootIds.Count];
        for (var index = 0; index < roots.Length; index++) roots[index] = nodes[rootIds[index]];
        return roots;
    }

    private sealed class Binding
    {
        public Binding(UiNode node, string name, DuiPropertyValueData value, IDuiExpressionScope? scope)
        {
            Node = node;
            Name = name;
            Value = value;
            Scope = scope;
        }

        public UiNode Node { get; }
        public string Name { get; }
        public DuiPropertyValueData Value { get; }
        public IDuiExpressionScope? Scope { get; }
        public bool Dirty { get; set; } = true;
        public bool Active { get; set; } = true;
    }

    private sealed class RepeatState
    {
        public RepeatState(
            UiNode node,
            string scopeName,
            int[] templateRootIds,
            Binding sourceBinding,
            bool isVirtual)
        {
            Node = node;
            ScopeName = scopeName;
            TemplateRootIds = templateRootIds;
            SourceBinding = sourceBinding;
            SourceChanged = () => SourceBinding.Dirty = true;
            IsVirtual = isVirtual;
        }

        public UiNode Node { get; }
        public string ScopeName { get; }
        public int[] TemplateRootIds { get; }
        public Binding SourceBinding { get; }
        public Action SourceChanged { get; }
        public bool IsVirtual { get; }
        public IDuiListSource? Source { get; set; }
        public int SourceVersion { get; set; } = -1;
        public object[] Keys { get; set; } = Array.Empty<object>();
        public int RequestedStart { get; set; }
        public int RequestedCount { get; set; } = 16;
        public int AppliedStart { get; set; } = -1;
        public int AppliedCount { get; set; } = -1;
        public List<RepeatItem> Items { get; } = new List<RepeatItem>();
        public Dictionary<object, RepeatItem> ByKey { get; set; } = new Dictionary<object, RepeatItem>();
    }

    private sealed class RepeatItem
    {
        public RepeatItem(
            object key,
            RepeatItemScope scope,
            UiNode[] roots,
            List<UiNode> nodes,
            List<Binding> bindings)
        {
            Key = key;
            Scope = scope;
            Roots = roots;
            Nodes = nodes;
            Bindings = bindings;
        }

        public object Key { get; }
        public RepeatItemScope Scope { get; }
        public UiNode[] Roots { get; }
        public List<UiNode> Nodes { get; }
        public List<Binding> Bindings { get; }
    }

    private sealed class RepeatItemScope : IDuiExpressionScope
    {
        private readonly string _name;
        private IDuiListSource _source;
        private int _index;

        public RepeatItemScope(string name, IDuiListSource source, int index)
        {
            _name = name;
            _source = source;
            _index = index;
        }

        public void Update(IDuiListSource source, int index)
        {
            _source = source;
            _index = index;
        }

        public bool Owns(string path) =>
            path.StartsWith(_name + ".", StringComparison.Ordinal);

        public bool TryGetValue(string path, out object? value)
        {
            if (!Owns(path))
            {
                value = null;
                return false;
            }

            return _source.TryGetItemValue(_index, path.Substring(_name.Length + 1), out value);
        }
    }
}
