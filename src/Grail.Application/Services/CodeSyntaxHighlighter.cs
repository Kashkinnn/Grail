using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Grail.Application.Services;

public static partial class CodeSyntaxHighlighter
{
    private static readonly HashSet<string> Keywords = new(StringComparer.Ordinal)
    {
        // C# / C++
        "using", "namespace", "public", "private", "protected", "internal", "sealed", "abstract", "static",
        "readonly", "const", "class", "struct", "interface", "enum", "record", "void", "return", "if", "else",
        "for", "foreach", "while", "do", "switch", "case", "break", "continue", "new", "this", "base", "null",
        "true", "false", "var", "in", "out", "ref", "async", "await", "yield", "override", "virtual", "event",
        "nullptr", "pragma", "once", "include", "init", "get", "set",
        // GDScript / Python / Lua / JS / GLSL
        "extends", "class_name", "func", "signal", "pass", "and", "or", "not", "elif", "self", "def", "import",
        "from", "local", "function", "then", "end", "let", "export", "uniform", "varying", "attribute", "shader_type"
    };

    private static readonly HashSet<string> Types = new(StringComparer.Ordinal)
    {
        "int", "float", "double", "bool", "string", "char", "byte", "object", "decimal", "long", "short",
        "Vector2", "Vector3", "Vector4", "Quaternion", "Matrix", "Transform", "GameObject", "MonoBehaviour",
        "Rigidbody2D", "CharacterController", "Collider2D", "LayerMask", "GameTime", "SpriteBatch", "Texture2D",
        "KeyboardState", "Rectangle", "Color", "CharacterBody2D", "CharacterBody3D", "Node", "Node2D", "Node3D",
        "Area2D", "Sprite2D", "Input", "InputEvent", "InputEventMouseMotion", "Array", "PackedScene",
        "AActor", "ACharacter", "UActorComponent", "FVector", "FRotator", "FRotationMatrix", "EAxis",
        "IState", "StateMachine", "Action", "Func", "Task", "IEnumerator", "Queue", "List", "Dictionary",
        "vec2", "vec3", "vec4", "mat4", "sampler2D"
    };

    public static IReadOnlyList<string> HighlightLines(string rawCode)
    {
        if (string.IsNullOrEmpty(rawCode))
            return [string.Empty];

        var normalized = rawCode.Replace("\r\n", "\n").TrimEnd('\n');
        var lines = normalized.Split('\n');
        var output = new List<string>(lines.Length);

        foreach (var line in lines)
        {
            output.Add(HighlightSingleLine(line));
        }

        return output;
    }

    private static string HighlightSingleLine(string line)
    {
        if (string.IsNullOrEmpty(line))
            return string.Empty;

        var trimmed = line.TrimStart();
        if (trimmed.StartsWith("//") || trimmed.StartsWith("# ") || (trimmed.StartsWith('#') && !trimmed.StartsWith("#include") && !trimmed.StartsWith("#pragma")) || trimmed.StartsWith("--"))
        {
            return $"<span class=\"tok-cmt\">{WebUtility.HtmlEncode(line)}</span>";
        }

        if (trimmed.StartsWith('#') || trimmed.StartsWith('@') || trimmed.StartsWith('['))
        {
            // Highlight preprocessor / attributes / GDScript @export annotations
            var m = AttrOrDirectiveRegex().Match(line);
            if (m.Success)
            {
                var prefix = WebUtility.HtmlEncode(line[..m.Index]);
                var attr = $"<span class=\"tok-attr\">{WebUtility.HtmlEncode(m.Value)}</span>";
                var rest = TokenizeCodeSegment(line[(m.Index + m.Length)..]);
                return prefix + attr + rest;
            }
        }

        return TokenizeCodeSegment(line);
    }

    private static string TokenizeCodeSegment(string segment)
    {
        // Split inline comment first
        var cmtIdx = FindInlineCommentIndex(segment);
        if (cmtIdx >= 0)
        {
            var codePart = segment[..cmtIdx];
            var cmtPart = segment[cmtIdx..];
            return TokenizeCodeWithoutComment(codePart) + $"<span class=\"tok-cmt\">{WebUtility.HtmlEncode(cmtPart)}</span>";
        }

        return TokenizeCodeWithoutComment(segment);
    }

    private static int FindInlineCommentIndex(string s)
    {
        bool inStr = false;
        for (int i = 0; i < s.Length - 1; i++)
        {
            if (s[i] == '"' && (i == 0 || s[i - 1] != '\\'))
                inStr = !inStr;
            if (!inStr && s[i] == '/' && s[i + 1] == '/')
                return i;
        }
        return -1;
    }

    private static string TokenizeCodeWithoutComment(string s)
    {
        var sb = new StringBuilder(s.Length + 32);
        int last = 0;

        foreach (Match m in TokenRegex().Matches(s))
        {
            if (m.Index > last)
            {
                sb.Append(WebUtility.HtmlEncode(s[last..m.Index]));
            }

            var val = m.Value;
            if (m.Groups["str"].Success)
            {
                sb.Append($"<span class=\"tok-str\">{WebUtility.HtmlEncode(val)}</span>");
            }
            else if (m.Groups["num"].Success)
            {
                sb.Append($"<span class=\"tok-num\">{WebUtility.HtmlEncode(val)}</span>");
            }
            else if (m.Groups["ident"].Success)
            {
                if (Keywords.Contains(val))
                    sb.Append($"<span class=\"tok-kw\">{WebUtility.HtmlEncode(val)}</span>");
                else if (Types.Contains(val) || (val.Length > 2 && char.IsUpper(val[0]) && val.All(char.IsUpper)))
                    sb.Append($"<span class=\"tok-type\">{WebUtility.HtmlEncode(val)}</span>");
                else if (m.Index + m.Length < s.Length && s[m.Index + m.Length] == '(')
                    sb.Append($"<span class=\"tok-fn\">{WebUtility.HtmlEncode(val)}</span>");
                else
                    sb.Append(WebUtility.HtmlEncode(val));
            }
            else
            {
                sb.Append(WebUtility.HtmlEncode(val));
            }

            last = m.Index + m.Length;
        }

        if (last < s.Length)
        {
            sb.Append(WebUtility.HtmlEncode(s[last..]));
        }

        return sb.ToString();
    }

    [GeneratedRegex(@"^(\s*)(#include|#pragma|@[A-Za-z_]+|\[[A-Za-z0-9_,\(\)\=\s]+\])", RegexOptions.Compiled)]
    private static partial Regex AttrOrDirectiveRegex();

    [GeneratedRegex(@"(?<str>""(?:\\.|[^""\\])*"")|(?<num>\b\d+(?:\.\d+)?f?\b)|(?<ident>\b[A-Za-z_][A-Za-z0-9_]*\b)", RegexOptions.Compiled)]
    private static partial Regex TokenRegex();
}
