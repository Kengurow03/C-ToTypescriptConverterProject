using System.Text;
using System.Text.RegularExpressions;

namespace Core.Conversion;

public class Converter
{
    /// <summary>
    /// Converts a C# class definition (with optional single nested class at the end)
    /// into TypeScript interfaces under the given assumptions.
    /// </summary>
    public string Convert(string input, Options opts)
    {
        // Normalize and split (assumption: no empty lines present)
        var lines = (input ?? string.Empty)
            .Replace("\r", string.Empty)
            .Split('\n')
            .Select(l => l.Trim())
            .Where(l => l.Length > 0)
            .ToArray();
        string? parentName = null;
        string? nestedName = null;
        var parentProps = new List<(string Type, string Name, bool Nullable)>();
        var nestedProps = new List<(string Type, string Name, bool Nullable)>();
        var inNested = false;
        var classRegex = new Regex(@"^public\s+class\s+(\w+)$");
        var propRegex = new Regex(@"^public\s+([\w<>?]+)\s+(\w+)\s*\{");
        foreach (var raw in lines)
        {
            var line = raw;
            // class header
            var cm = classRegex.Match(line);
            if (cm.Success)
            {
                if (parentName is null)
                {
                    parentName = cm.Groups[1].Value;
                }
                else
                {
                    nestedName = cm.Groups[1].Value;
                    inNested = true;
                }
                continue;
            }

            // closing brace
            if (line == "}")
            {
                if (inNested)
                {
                    inNested = false;
                }
                continue;
            }

            // property
            var pm = propRegex.Match(line);
            if (pm.Success)
            {
                var type = pm.Groups[1].Value; // e.g., string, int, long?, List<Address>, List<long>, Address
                var name = pm.Groups[2].Value;
                var isNullable = type.EndsWith("?");
                type = type.TrimEnd('?');

                if (!inNested)
                {
                    parentProps.Add((type, name, isNullable));
                }
                else
                {
                    nestedProps.Add((type, name, isNullable));
                }
            }
        }

        if (string.IsNullOrWhiteSpace(parentName))
        {
            throw new ArgumentException("No parent class found in input.", nameof(input));
        }

        var sb = new StringBuilder();
        this.EmitInterface(sb, parentName!, parentProps, nestedName, opts);
        if (!string.IsNullOrWhiteSpace(nestedName))
        {
            this.EmitInterface(sb, nestedName!, nestedProps, null, opts);
        }
        return sb.ToString();
    }

    private void EmitInterface(
        StringBuilder sb,
        string ifaceName,
        List<(string Type, string Name, bool Nullable)> props,
        string? nestedRef,
        Options opts)
    {
        sb.AppendLine($"export interface {ifaceName} {{");
        foreach (var p in props)
        {
            var tsName = opts.CamelCase ? ToCamel(p.Name) : p.Name;
            var (baseType, isArray) = MapType(p.Type, nestedRef);
            var optional = (opts.Nullable && p.Nullable) ? "?" : string.Empty;
            sb.AppendLine($"  {tsName}{optional}: {baseType}{(isArray ? "[]" : string.Empty)};");
        }
        sb.AppendLine("}");
    }

    /// <summary>
    /// Maps C# type tokens (per assumptions) to TS types and flags arrays for List&lt;T&gt;.
    /// </summary>
    private (string ts, bool isArray) MapType(string csType, string? nestedRef)
    {
        bool isList = false;
        // Handle List<T>
        var listMatch = Regex.Match(csType, @"^List<(?<t>\w+)>$");
        if (listMatch.Success)
        {
            isList = true;
            csType = listMatch.Groups["t"].Value; // unwrap inner type
        }

        string ts = csType switch
        {
            "string" => "string",
            "int" => "number",
            "long" => "number",
            _ => (nestedRef != null && csType == nestedRef) ? nestedRef : "unknown"
        };

        return (ts, isList);
    }

    private string ToCamel(string s)
    {
        if (string.IsNullOrEmpty(s) || char.IsLower(s[0]))
        {
            return s;
        }
        if (s.Length == 1)
        {
            return s.ToLowerInvariant();
        }
        return char.ToLowerInvariant(s[0]) + s[1..];
    }
}
