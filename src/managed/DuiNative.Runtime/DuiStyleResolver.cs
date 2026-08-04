using System;
using System.Collections.Generic;
using System.Globalization;
using DuiNative.Binary;

namespace DuiNative.Runtime;

internal static class DuiStyleResolver
{
    public static void Apply(IReadOnlyList<DuiStyleRuleData> rules, IReadOnlyList<UiNode> nodes)
    {
        foreach (var node in nodes)
        {
            var matches = new List<Match>();
            var computed = new Dictionary<string, object>(StringComparer.Ordinal);
            for (var order = 0; order < rules.Count; order++)
            {
                foreach (var selector in rules[order].Selector.Split(','))
                {
                    if (Matches(node, selector.Trim(), out var specificity, out var state))
                    {
                        matches.Add(new Match(rules[order], specificity, order, state));
                    }
                }
            }

            matches.Sort((left, right) =>
            {
                var result = left.Specificity.CompareTo(right.Specificity);
                return result != 0 ? result : left.Order.CompareTo(right.Order);
            });
            foreach (var match in matches)
            {
                foreach (var declaration in match.Rule.Declarations)
                {
                    var name = match.State == null ? declaration.Key : "@" + match.State + ":" + declaration.Key;
                    ApplyDeclaration(computed, name, declaration.Value);
                }
            }
            foreach (var declaration in computed)
            {
                if (!node.HasProperty(declaration.Key)) node.SetProperty(declaration.Key, declaration.Value);
            }
        }
    }

    private static void ApplyDeclaration(Dictionary<string, object> computed, string name, string text)
    {
        if (name == "border")
        {
            var pieces = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (pieces.Length > 0) computed["border-width"] = ParseValue(pieces[0]);
            if (pieces.Length > 2) computed["border-color"] = string.Join(" ", pieces, 2, pieces.Length - 2);
            return;
        }

        computed[name] = ParseValue(text);
    }

    private static object ParseValue(string text)
    {
        var value = text.Trim();
        if (value.EndsWith("px", StringComparison.OrdinalIgnoreCase) &&
            float.TryParse(value.Substring(0, value.Length - 2), NumberStyles.Float, CultureInfo.InvariantCulture, out var pixels))
        {
            return pixels;
        }
        if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            return number;
        }
        return value;
    }

    private static bool Matches(UiNode node, string selector, out int specificity, out string? state)
    {
        specificity = 0;
        state = null;
        if (selector.Length == 0 || selector.IndexOfAny(new[] { ' ', '>', '+', '~', '[', '*' }) >= 0)
        {
            return false;
        }

        var pseudoIndex = selector.IndexOf(':');
        if (pseudoIndex >= 0)
        {
            state = selector.Substring(pseudoIndex + 1);
            if (state != "hover" && state != "active" && state != "focus") return false;
            selector = selector.Substring(0, pseudoIndex);
            specificity += 10;
        }

        var idIndex = selector.IndexOf('#');
        if (idIndex >= 0)
        {
            var id = selector.Substring(idIndex + 1);
            selector = selector.Substring(0, idIndex);
            if (!string.Equals(node.GetProperty("id") as string, id, StringComparison.Ordinal)) return false;
            specificity += 100;
        }

        var classIndex = selector.IndexOf('.');
        if (classIndex >= 0)
        {
            var className = selector.Substring(classIndex + 1);
            selector = selector.Substring(0, classIndex);
            var classes = (node.GetProperty("class") as string ?? string.Empty)
                .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (Array.IndexOf(classes, className) < 0) return false;
            specificity += 10;
        }

        if (selector.Length > 0)
        {
            if (!string.Equals(node.Type, selector, StringComparison.Ordinal)) return false;
            specificity += 1;
        }
        return true;
    }

    private sealed class Match
    {
        public Match(DuiStyleRuleData rule, int specificity, int order, string? state)
        {
            Rule = rule;
            Specificity = specificity;
            Order = order;
            State = state;
        }
        public DuiStyleRuleData Rule { get; }
        public int Specificity { get; }
        public int Order { get; }
        public string? State { get; }
    }
}
