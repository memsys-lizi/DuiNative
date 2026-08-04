using System;
using System.Collections.Generic;
using DuiNative.Binary;
using DuiNative.Contracts;

namespace DuiNative.Runtime;

public sealed class DuiDocumentInstance : IDisposable
{
    private readonly DuiDocument _document;
    private readonly IDuiModelAdapter _model;
    private readonly Binding[] _bindings;
    private readonly Dictionary<string, List<int>> _dependencyBindings =
        new Dictionary<string, List<int>>(StringComparer.Ordinal);
    private readonly DuiExpressionVm _vm;
    private readonly bool[] _dirtyBindings;

    public DuiDocumentInstance(DuiDocument document, IDuiModelAdapter model)
    {
        _document = document ?? throw new ArgumentNullException(nameof(document));
        _model = model ?? throw new ArgumentNullException(nameof(model));
        LocalState = new DuiLocalStateStore(document.LocalStates);
        Nodes = CreateNodes(document.Nodes);
        Roots = CreateRoots(document.Roots, Nodes);
        _bindings = CreateBindings(document, Nodes);
        DuiStyleResolver.Apply(document.Styles, Nodes);
        _dirtyBindings = new bool[_bindings.Length];
        for (var index = 0; index < _dirtyBindings.Length; index++)
        {
            _dirtyBindings[index] = true;
        }
        var maximumProgram = 1;
        foreach (var binding in _bindings)
        {
            maximumProgram = Math.Max(maximumProgram, binding.Value.Program.Length);
        }

        _vm = new DuiExpressionVm(maximumProgram);
        IndexDependencies();
        _model.DuiValueChanged += OnValueChanged;
        LocalState.Changed += OnValueChanged;
    }

    public IReadOnlyList<UiNode> Nodes { get; }
    public IReadOnlyList<UiNode> Roots { get; }
    public DuiLocalStateStore LocalState { get; }

    public int UpdateBindings()
    {
        var changed = 0;
        for (var index = 0; index < _bindings.Length; index++)
        {
            if (!_dirtyBindings[index])
            {
                continue;
            }

            _dirtyBindings[index] = false;
            var binding = _bindings[index];
            var value = _vm.Evaluate(binding.Value.Program, _model, LocalState);
            if (binding.Node.SetProperty(binding.Name, value))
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
    }

    private void OnValueChanged(string path)
    {
        if (_dependencyBindings.TryGetValue(path, out var indices))
        {
            foreach (var index in indices)
            {
                _dirtyBindings[index] = true;
            }
        }
    }

    private void IndexDependencies()
    {
        for (var index = 0; index < _bindings.Length; index++)
        {
            foreach (var dependency in _bindings[index].Value.Dependencies)
            {
                if (!_dependencyBindings.TryGetValue(dependency, out var indices))
                {
                    indices = new List<int>();
                    _dependencyBindings.Add(dependency, indices);
                }

                indices.Add(index);
            }
        }
    }

    private static UiNode[] CreateNodes(IReadOnlyList<DuiNodeData> definitions)
    {
        var nodes = new UiNode[definitions.Count];
        for (var index = 0; index < nodes.Length; index++)
        {
            nodes[index] = new UiNode(definitions[index]);
        }

        for (var index = 0; index < nodes.Length; index++)
        {
            var definition = definitions[index];
            var children = new UiNode[definition.Children.Length];
            for (var childIndex = 0; childIndex < children.Length; childIndex++)
            {
                var child = nodes[definition.Children[childIndex]];
                child.Parent = nodes[index];
                children[childIndex] = child;
            }

            nodes[index].Children = children;
        }

        return nodes;
    }

    private static UiNode[] CreateRoots(IReadOnlyList<int> rootIds, IReadOnlyList<UiNode> nodes)
    {
        var roots = new UiNode[rootIds.Count];
        for (var index = 0; index < roots.Length; index++)
        {
            roots[index] = nodes[rootIds[index]];
        }

        return roots;
    }

    private static Binding[] CreateBindings(DuiDocument document, IReadOnlyList<UiNode> nodes)
    {
        var bindings = new List<Binding>();
        foreach (var definition in document.Nodes)
        {
            foreach (var property in definition.Properties)
            {
                if (property.Value.Kind == "constant")
                {
                    nodes[definition.Id].SetProperty(property.Name, DuiValue.FromJson(property.Value.Value));
                }
                else
                {
                    bindings.Add(new Binding(nodes[definition.Id], property.Name, property.Value));
                }
            }
        }

        return bindings.ToArray();
    }

    private sealed class Binding
    {
        public Binding(UiNode node, string name, DuiPropertyValueData value)
        {
            Node = node;
            Name = name;
            Value = value;
        }

        public UiNode Node { get; }
        public string Name { get; }
        public DuiPropertyValueData Value { get; }
    }
}
