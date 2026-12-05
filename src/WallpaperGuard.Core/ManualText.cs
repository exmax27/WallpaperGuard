using System.Text.RegularExpressions;

namespace WallpaperGuard.Core;

/// <summary>使用说明里一行文字的语义类型，界面据此挑字体、颜色与缩进。</summary>
public enum ManualLineKind
{
    /// <summary>空行（段落间距）。</summary>
    Blank,

    /// <summary>一级标题（Markdown 的 #）。</summary>
    Title,

    /// <summary>二级标题（##）：每节的开头。</summary>
    Heading,

    /// <summary>三级标题（###）。</summary>
    SubHeading,

    /// <summary>无序列表项（已换成 • 前缀）。</summary>
    Bullet,

    /// <summary>有序列表项（保留 1. 2. 编号）。</summary>
    Numbered,

    /// <summary>代码块内部的一行（等宽字体）。</summary>
    Code,

    /// <summary>引用块。</summary>
    Quote,

    /// <summary>普通段落。</summary>
    Normal
}

/// <summary>渲染后的一行：类型 + 已去掉 Markdown 标记的纯文本。</summary>
public sealed record ManualLine(ManualLineKind Kind, string Text);

/// <summary>使用说明的一节，对应一个 ## 标题（文首 # 标题也开一节）。</summary>
public sealed record ManualSection(string Title, IReadOnlyList<ManualLine> Lines);

/// <summary>
/// 把 使用说明.md 渲染成逐行可显示的文本。
/// </summary>
/// <remarks>
/// 故意只做「够用」的 Markdown 子集：标题、列表、代码块、引用、表格行、行内强调与链接。
/// 不引第三方 Markdown 库（项目坚持零依赖），也不做 HTML / 图片 / 嵌套列表——
/// 说明书本身按这个子集撰写，改说明书的人只要照着现有写法写就不会渲染错位。
/// </remarks>
public static class ManualText
{
    /// <summary>内嵌资源的逻辑名（写在 WallpaperGuard.App.csproj 里）。</summary>
    public const string ResourceName = "WallpaperGuard.App.manual.md";

    /// <summary>安装目录里的同名文件：内嵌资源读不到时回退用它。</summary>
    public const string FileName = "使用说明.md";

    /// <summary>解析不到任何标题时的兜底标题。</summary>
    public const string FallbackTitle = "使用说明";

    /// <summary>章节列表上方的搜索框水印。</summary>
    public const string SearchPlaceholder = "搜索关键字";

    private static readonly Regex LinkPattern = new(@"\[([^\]]+)\]\(([^)]+)\)", RegexOptions.Compiled);

    /// <summary>
    /// 按标题切节并逐行分类。文首（第一个 # 之前）的内容归到「使用说明」这一节，
    /// 只有空行的节直接被丢掉，避免目录里出现空条目。
    /// </summary>
    public static IReadOnlyList<ManualSection> Parse(string markdown)
    {
        var sections = new List<ManualSection>();
        var lines = new List<ManualLine>();
        var documentTitle = FallbackTitle;
        // null 表示「还没进入任何一节」：此时累到的行是文首引言，跟着第一个 ## 走，
        // 否则引言会单独成一节（目录里出现一个只有两句话的条目）。
        string? sectionTitle = null;
        var inCode = false;

        void Flush()
        {
            while (lines.Count > 0 && (lines[0].Kind == ManualLineKind.Blank || lines[^1].Kind == ManualLineKind.Blank))
            {
                if (lines[0].Kind == ManualLineKind.Blank)
                    lines.RemoveAt(0);
                else
                    lines.RemoveAt(lines.Count - 1);
            }

            if (lines.Count > 0)
                sections.Add(new ManualSection(sectionTitle ?? documentTitle, lines.ToArray()));

            lines = new List<ManualLine>();
        }

        var normalized = (markdown ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n');
        foreach (var raw in normalized.Split('\n'))
        {
            var line = raw.TrimEnd();

            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                // 围栏行（含 ```json 这种语言标签）不显示，代码块内部原样保留。
                inCode = !inCode;
                continue;
            }

            if (inCode)
            {
                lines.Add(new ManualLine(ManualLineKind.Code, line));
                continue;
            }

            var trimmed = line.Trim();
            if (trimmed.Length == 0)
            {
                lines.Add(new ManualLine(ManualLineKind.Blank, string.Empty));
                continue;
            }

            if (trimmed.StartsWith("# ", StringComparison.Ordinal))
            {
                // 文首的 # 是文档标题：不切节，让随后的引言跟第一节合并。
                if (sectionTitle != null)
                {
                    Flush();
                    sectionTitle = null;
                }

                documentTitle = Inline(trimmed[2..]).Trim();
                continue;
            }

            if (trimmed.StartsWith("## ", StringComparison.Ordinal))
            {
                if (sectionTitle != null)
                    Flush();

                sectionTitle = Inline(trimmed[3..]).Trim();
                continue;
            }

            if (trimmed.StartsWith("### ", StringComparison.Ordinal))
            {
                lines.Add(new ManualLine(ManualLineKind.SubHeading, Inline(trimmed[4..])));
                continue;
            }

            if (trimmed.StartsWith(">", StringComparison.Ordinal))
            {
                lines.Add(new ManualLine(ManualLineKind.Quote, Inline(trimmed.TrimStart('>').Trim())));
                continue;
            }

            if (trimmed.StartsWith("- ", StringComparison.Ordinal) || trimmed.StartsWith("* ", StringComparison.Ordinal))
            {
                lines.Add(new ManualLine(ManualLineKind.Bullet, "• " + Inline(trimmed[2..])));
                continue;
            }

            if (IsNumbered(trimmed))
            {
                lines.Add(new ManualLine(ManualLineKind.Numbered, Inline(trimmed)));
                continue;
            }

            if (trimmed.StartsWith("|", StringComparison.Ordinal))
            {
                if (IsTableDivider(trimmed))
                    continue;

                lines.Add(new ManualLine(ManualLineKind.Normal, TableRow(trimmed)));
                continue;
            }

            if (trimmed is "---" or "***" or "___")
                continue;

            lines.Add(new ManualLine(ManualLineKind.Normal, Inline(trimmed)));
        }

        Flush();
        return sections;
    }

    /// <summary>整篇按顺序拼成一份（章节标题作为 Heading 插在每节前面），给「全部内容」用。</summary>
    public static IReadOnlyList<ManualLine> Flatten(IReadOnlyList<ManualSection> sections)
    {
        var all = new List<ManualLine>();
        for (var i = 0; i < sections.Count; i++)
        {
            if (i > 0)
                all.Add(new ManualLine(ManualLineKind.Blank, string.Empty));

            all.Add(new ManualLine(ManualLineKind.Title, sections[i].Title));
            all.Add(new ManualLine(ManualLineKind.Blank, string.Empty));
            all.AddRange(sections[i].Lines);
        }

        return all;
    }

    /// <summary>章节是否命中关键字（标题或正文，忽略大小写）。空关键字一律命中。</summary>
    public static bool Matches(ManualSection section, string keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
            return true;

        if (section.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            return true;

        foreach (var line in section.Lines)
        {
            if (line.Text.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    /// <summary>去掉行内标记：**粗体**、`代码`、~~删除线~~、[文字](链接) → 文字（链接）。</summary>
    public static string Inline(string text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        var value = LinkPattern.Replace(text, "$1（$2）");
        value = value.Replace("**", string.Empty, StringComparison.Ordinal);
        value = value.Replace("~~", string.Empty, StringComparison.Ordinal);
        value = value.Replace("`", string.Empty, StringComparison.Ordinal);
        return value.Trim();
    }

    /// <summary>表格行：`| a | b |` → `a ｜ b`（去掉首尾竖线，避免在正文里当成竖排符号）。</summary>
    private static string TableRow(string trimmed)
    {
        var cells = trimmed.Split('|', StringSplitOptions.RemoveEmptyEntries);
        var cleaned = new List<string>(cells.Length);
        foreach (var cell in cells)
        {
            var value = Inline(cell);
            if (value.Length > 0)
                cleaned.Add(value);
        }

        return string.Join(" ｜ ", cleaned);
    }

    /// <summary>`|---|` / `|:--:|` 这类分隔行整行丢掉。</summary>
    private static bool IsTableDivider(string trimmed)
    {
        var body = trimmed.Replace("|", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal)
            .Replace(":", string.Empty, StringComparison.Ordinal)
            .Replace(" ", string.Empty, StringComparison.Ordinal);
        return body.Length == 0;
    }

    /// <summary>`1. ` / `12) ` 这种有序列表项。</summary>
    private static bool IsNumbered(string trimmed)
    {
        var i = 0;
        while (i < trimmed.Length && char.IsDigit(trimmed[i]))
            i++;

        if (i == 0 || i >= trimmed.Length - 1)
            return false;

        return (trimmed[i] == '.' || trimmed[i] == ')') && trimmed[i + 1] == ' ';
    }
}
