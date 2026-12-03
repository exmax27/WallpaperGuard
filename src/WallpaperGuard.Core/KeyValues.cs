using System.Text;

namespace WallpaperGuard.Core;

public sealed class KvNode
{
    public string? Value { get; set; }
    public Dictionary<string, KvNode> Children { get; } = new(StringComparer.OrdinalIgnoreCase);

    public KvNode? Child(string key) => Children.TryGetValue(key, out var node) ? node : null;
}

public static class KeyValues
{
    public static KvNode Parse(string text)
    {
        var tokens = Tokenize(text);
        var index = 0;
        var root = new KvNode();
        ParseBlock(tokens, ref index, root, expectClose: false);
        return root;
    }

    private static void ParseBlock(List<string> tokens, ref int index, KvNode node, bool expectClose)
    {
        while (index < tokens.Count)
        {
            var key = tokens[index++];
            if (key == "}")
            {
                if (!expectClose)
                    throw new FormatException("意外的右花括号。");
                return;
            }

            if (key == "{")
                throw new FormatException("意外的左花括号。");

            if (index >= tokens.Count)
                throw new FormatException($"键 {key} 缺少值。");

            if (tokens[index] == "{")
            {
                index++;
                var child = new KvNode();
                node.Children[key] = child;
                ParseBlock(tokens, ref index, child, expectClose: true);
            }
            else
            {
                node.Children[key] = new KvNode { Value = tokens[index++] };
            }
        }

        if (expectClose)
            throw new FormatException("缺少右花括号。");
    }

    private static List<string> Tokenize(string text)
    {
        var tokens = new List<string>();
        var index = 0;

        if (text.Length > 0 && text[0] == '\uFEFF')
            index = 1;

        while (index < text.Length)
        {
            var c = text[index];

            if (char.IsWhiteSpace(c))
            {
                index++;
                continue;
            }

            if (c == '/' && index + 1 < text.Length && text[index + 1] == '/')
            {
                index += 2;
                while (index < text.Length && text[index] != '\n')
                    index++;
                continue;
            }

            if (c == '{' || c == '}')
            {
                tokens.Add(c.ToString());
                index++;
                continue;
            }

            if (c == '"')
            {
                index++;
                var value = new StringBuilder();
                while (index < text.Length)
                {
                    c = text[index++];
                    if (c == '\\' && index < text.Length)
                    {
                        var escaped = text[index++];
                        value.Append(escaped switch
                        {
                            'n' => '\n',
                            't' => '\t',
                            'r' => '\r',
                            '"' => '"',
                            '\\' => '\\',
                            _ => escaped
                        });
                    }
                    else if (c == '"')
                    {
                        break;
                    }
                    else
                    {
                        value.Append(c);
                    }
                }

                tokens.Add(value.ToString());
                continue;
            }

            var bare = new StringBuilder();
            while (index < text.Length)
            {
                c = text[index];
                if (char.IsWhiteSpace(c) || c == '{' || c == '}' || c == '"')
                    break;
                bare.Append(c);
                index++;
            }
            tokens.Add(bare.ToString());
        }

        return tokens;
    }
}
