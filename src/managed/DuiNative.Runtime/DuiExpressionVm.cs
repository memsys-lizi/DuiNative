using System;
using System.Globalization;
using DuiNative.Binary;
using DuiNative.Contracts;

namespace DuiNative.Runtime;

internal interface IDuiExpressionScope
{
    bool Owns(string path);
    bool TryGetValue(string path, out object? value);
}

public sealed class DuiBoundCommand
{
    internal DuiBoundCommand(string path, object?[] arguments, IDuiCommand? command = null)
    {
        Path = path;
        Arguments = arguments;
        Command = command;
    }

    public string Path { get; }
    public object?[] Arguments { get; }
    public IDuiCommand? Command { get; }
}

public sealed class DuiExpressionVm
{
    private readonly object?[] _stack;

    public DuiExpressionVm(int maximumInstructionCount)
    {
        if (maximumInstructionCount < 1)
        {
            maximumInstructionCount = 1;
        }

        _stack = new object?[maximumInstructionCount + 4];
    }

    public object? Evaluate(
        DuiInstructionData[] program,
        IDuiModelAdapter model,
        DuiLocalStateStore localState) => Evaluate(program, model, localState, null);

    internal object? Evaluate(
        DuiInstructionData[] program,
        IDuiModelAdapter model,
        DuiLocalStateStore localState,
        IDuiExpressionScope? scope)
    {
        var top = 0;
        foreach (var instruction in program)
        {
            switch (instruction.Op)
            {
                case "constant":
                    _stack[top++] = DuiValue.FromJson(instruction.Value);
                    break;
                case "read":
                    _stack[top++] = Read(instruction.Path, model, localState, scope);
                    break;
                case "unary":
                    _stack[top - 1] = Unary(instruction.Operator, _stack[top - 1]);
                    break;
                case "binary":
                {
                    var right = _stack[--top];
                    var left = _stack[top - 1];
                    _stack[top - 1] = Binary(instruction.Operator, left, right);
                    break;
                }
                case "conditional":
                {
                    var whenFalse = _stack[--top];
                    var whenTrue = _stack[--top];
                    var condition = _stack[top - 1];
                    _stack[top - 1] = DuiValue.ToBoolean(condition) ? whenTrue : whenFalse;
                    break;
                }
                case "call":
                    top = Call(instruction, _stack, top, model);
                    break;
                default:
                    throw new InvalidOperationException("Unknown DUI expression instruction " + instruction.Op + ".");
            }
        }

        if (top != 1)
        {
            throw new InvalidOperationException("DUI expression did not leave exactly one value.");
        }

        var result = _stack[0];
        _stack[0] = null;
        return result;
    }

    private static object? Read(
        string? path,
        IDuiModelAdapter model,
        DuiLocalStateStore localState,
        IDuiExpressionScope? scope)
    {
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        if (scope != null && scope.TryGetValue(path!, out var scoped))
        {
            return scoped;
        }

        if (localState.TryGetPath(path!, out var local))
        {
            return local;
        }

        if (path!.EndsWith(".set", StringComparison.Ordinal))
        {
            return new DuiBoundCommand(path, Array.Empty<object?>());
        }

        if (model.TryGetValue(path!, out var value))
        {
            return value;
        }

        if (path!.StartsWith("command.", StringComparison.Ordinal))
        {
            IDuiCommand? command = null;
            (model as IDuiCommandStateAdapter)?.TryGetCommand(path, out command);
            return new DuiBoundCommand(path, Array.Empty<object?>(), command);
        }

        return null;
    }

    private static object? Unary(string? operation, object? value)
    {
        switch (operation)
        {
            case "!":
                return !DuiValue.ToBoolean(value);
            case "-":
                return -DuiValue.ToDouble(value);
            case "+":
                return DuiValue.ToDouble(value);
            default:
                throw new InvalidOperationException("Unsupported unary operation " + operation + ".");
        }
    }

    private static object? Binary(string? operation, object? left, object? right)
    {
        switch (operation)
        {
            case "+":
                return left is string || right is string
                    ? DuiValue.ToText(left) + DuiValue.ToText(right)
                    : DuiValue.ToDouble(left) + DuiValue.ToDouble(right);
            case "-": return DuiValue.ToDouble(left) - DuiValue.ToDouble(right);
            case "*": return DuiValue.ToDouble(left) * DuiValue.ToDouble(right);
            case "/": return DuiValue.ToDouble(left) / DuiValue.ToDouble(right);
            case "%": return DuiValue.ToDouble(left) % DuiValue.ToDouble(right);
            case ">": return Compare(left, right) > 0;
            case ">=": return Compare(left, right) >= 0;
            case "<": return Compare(left, right) < 0;
            case "<=": return Compare(left, right) <= 0;
            case "==":
            case "===":
                return Equals(left, right);
            case "!=":
            case "!==":
                return !Equals(left, right);
            case "&&": return DuiValue.ToBoolean(left) && DuiValue.ToBoolean(right);
            case "||": return DuiValue.ToBoolean(left) || DuiValue.ToBoolean(right);
            case "??": return left ?? right;
            default:
                throw new InvalidOperationException("Unsupported binary operation " + operation + ".");
        }
    }

    private static int Compare(object? left, object? right)
    {
        if (left is string || right is string)
        {
            return string.Compare(DuiValue.ToText(left), DuiValue.ToText(right), StringComparison.Ordinal);
        }

        return DuiValue.ToDouble(left).CompareTo(DuiValue.ToDouble(right));
    }

    private static int Call(DuiInstructionData instruction, object?[] stack, int top, IDuiModelAdapter model)
    {
        var count = instruction.ArgumentCount;
        if (count > top)
        {
            throw new InvalidOperationException("DUI call stack underflow.");
        }

        var start = top - count;
        object? result;
        switch (instruction.Name)
        {
            case "format.number":
            {
                var digits = count > 1 ? Convert.ToInt32(stack[start + 1], CultureInfo.InvariantCulture) : 0;
                result = DuiValue.ToDouble(stack[start]).ToString("F" + digits, CultureInfo.InvariantCulture);
                break;
            }
            case "format.percent":
                result = Math.Round(DuiValue.ToDouble(stack[start]) * 100).ToString(CultureInfo.InvariantCulture) + "%";
                break;
            case "format.duration":
                result = FormatDuration(DuiValue.ToDouble(stack[start]));
                break;
            case "math.clamp":
                result = Math.Min(
                    DuiValue.ToDouble(stack[start + 2]),
                    Math.Max(DuiValue.ToDouble(stack[start + 1]), DuiValue.ToDouble(stack[start])));
                break;
            case "i18n.text":
            case "asset.image":
            case "asset.font":
                result = DuiValue.ToText(stack[start]);
                break;
            default:
                if (instruction.Name != null &&
                    instruction.Name.StartsWith("command.", StringComparison.Ordinal) &&
                    instruction.Name.EndsWith(".with", StringComparison.Ordinal))
                {
                    var path = instruction.Name.Substring(0, instruction.Name.Length - ".with".Length);
                    var arguments = new object?[count];
                    Array.Copy(stack, start, arguments, 0, count);
                    IDuiCommand? command = null;
                    (model as IDuiCommandStateAdapter)?.TryGetCommand(path, out command);
                    result = new DuiBoundCommand(path, arguments, command);
                    break;
                }

                throw new InvalidOperationException("Unsupported DUI function " + instruction.Name + ".");
        }

        Array.Clear(stack, start, count);
        stack[start] = result;
        return start + 1;
    }

    private static string FormatDuration(double seconds)
    {
        var span = TimeSpan.FromSeconds(seconds);
        return span.TotalHours >= 1
            ? span.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture)
            : span.ToString(@"mm\:ss", CultureInfo.InvariantCulture);
    }
}
