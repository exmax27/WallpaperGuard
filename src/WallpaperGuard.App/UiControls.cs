using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using WallpaperGuard.Core;

namespace WallpaperGuard.App;

/// <summary>
/// 全局布局缩放系数。窗体用 AutoScaleMode.None，系统 DPI 不会自动放大，
/// 字体与像素因此共用这一个系数，避免出现“字放大、框不放大”的裁剪。
/// 只在启动、创建任何控件之前设置一次。
/// </summary>
internal static class UiScale
{
    public static float Factor { get; private set; } = 1f;

    /// <summary>当前屏幕 DPI 与据此算出的窗口尺寸。</summary>
    public static DpiPlan Current { get; private set; } =
        new(1f, DpiLayout.LogicalWidth, DpiLayout.LogicalHeight);

    public static int Dpi { get; private set; } = DpiLayout.BaseDpi;

    /// <summary>
    /// 启动时调用一次，必须早于任何窗体与控件的创建。
    /// dpiOverride &gt; 0 时强制使用该 DPI（仅调试用，用来在单台机器上回归其他档位）。
    /// </summary>
    public static DpiPlan Initialize(int dpiOverride)
    {
        Dpi = dpiOverride > 0 ? dpiOverride : DetectSystemDpi();

        var working = Screen.PrimaryScreen?.WorkingArea ?? Rectangle.Empty;
        Current = DpiLayout.Plan(Dpi, working.Width, working.Height);
        Factor = Current.Scale;
        return Current;
    }

    private static int DetectSystemDpi()
    {
        try
        {
            using var graphics = Graphics.FromHwnd(IntPtr.Zero);
            var dpi = (int)Math.Round(graphics.DpiX);
            return dpi > 0 ? dpi : DpiLayout.BaseDpi;
        }
        catch (Exception)
        {
            return DpiLayout.BaseDpi;
        }
    }

    public static void Set(float factor)
    {
        Factor = factor <= 0f ? 1f : factor;
    }

    public static int Px(int value) => DpiLayout.Px(value, Factor);

    public static int Px(float value) => DpiLayout.Px(value, Factor);

    public static float F(float value) => value * Factor;

    public static Size Size(int width, int height) => new(Px(width), Px(height));
}

/// <summary>
/// 主界面的统一视觉常量与控件工厂。颜色和圆角保持克制，避免与系统主题冲突。
/// </summary>
internal static class UiTheme
{
    public static readonly Color Canvas = Color.FromArgb(246, 247, 249);
    public static readonly Color Surface = Color.White;
    public static readonly Color TextPrimary = Color.FromArgb(17, 24, 39);
    public static readonly Color TextMuted = Color.FromArgb(107, 114, 128);
    public static readonly Color Border = Color.FromArgb(229, 231, 235);
    public static readonly Color Accent = Color.FromArgb(37, 99, 235);
    public static readonly Color AccentHover = Color.FromArgb(29, 78, 216);
    public static readonly Color AccentPressed = Color.FromArgb(30, 64, 175);
    public static readonly Color SubtleHover = Color.FromArgb(243, 244, 246);
    public static readonly Color SubtlePressed = Color.FromArgb(229, 231, 235);

    /// <summary>
    /// 字号按磅给，落地成像素字号并乘缩放系数。调用方持有返回的 Font 并随控件释放，
    /// 不要每帧新建（GDI 句柄会泄漏）。
    /// </summary>
    public static Font Font(float size, FontStyle style = FontStyle.Regular) =>
        new("Microsoft YaHei UI", DpiLayout.FontPx(size, UiScale.Factor), style, GraphicsUnit.Pixel);

    public static GraphicsPath RoundedRect(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        if (radius <= 0.5f)
        {
            path.AddRectangle(bounds);
            return path;
        }

        radius = Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2f);
        var diameter = radius * 2f;
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>
    /// 自绘控件的铺底颜色：与父容器一致；父级未设或半透明时退回 fallback。
    /// 半透明色交给双缓冲位图会被当成“没铺底色”，圆角外侧就可能留下黑边。
    /// </summary>
    public static Color BackdropOf(Control control, Color fallback)
    {
        var color = control.Parent?.BackColor ?? fallback;
        return color.A == 255 ? color : fallback;
    }

    /// <summary>
    /// 整块矩形铺成父容器的实色，再让调用方画圆角。只清圆角内部时，圆角外侧那一圈
    /// 依赖系统的擦除路径；首次显示或局部无效区偏短时会残留旧像素（表现为按钮四角黑角）。
    /// </summary>
    public static void FillBackdrop(Graphics graphics, Control control, Color fallback)
    {
        using var brush = new SolidBrush(BackdropOf(control, fallback));
        graphics.FillRectangle(brush, 0, 0, control.Width, control.Height);
    }

    public static RoundedButton Button(string text, bool primary = false)
    {
        return new RoundedButton
        {
            Text = text,
            Radius = UiScale.Px(8),
            FillColor = primary ? Accent : Surface,
            HoverColor = primary ? AccentHover : SubtleHover,
            PressedColor = primary ? AccentPressed : SubtlePressed,
            BorderColor = primary ? Accent : Border,
            TextColor = primary ? Color.White : TextPrimary,
            Font = Font(9f, primary ? FontStyle.Bold : FontStyle.Regular),
            AutoSize = true,
            MinimumSize = UiScale.Size(84, 36),
            Margin = new Padding(0, 0, UiScale.Px(10), 0)
        };
    }
}

/// <summary>圆角卡片：自身绘制背景与边框，子控件需显式使用卡片底色。</summary>
internal class RoundedPanel : Panel
{
    public int Radius { get; set; } = 14;
    public Color FillColor { get; set; } = UiTheme.Surface;
    public Color BorderColor { get; set; } = UiTheme.Border;
    public int BorderWidth { get; set; } = 1;

    public RoundedPanel()
    {
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw, true);
        BackColor = UiTheme.Canvas;
        Radius = UiScale.Px(14);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // 圆角外侧也铺成父容器实色；只依赖系统擦除会在首次显示时留下黑角。
        UiTheme.FillBackdrop(e.Graphics, this, UiTheme.Canvas);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        // 不依赖 OnPaintBackground 一定被调用：整块先铺父容器实色，再画圆角。
        UiTheme.FillBackdrop(graphics, this, UiTheme.Canvas);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        using var path = UiTheme.RoundedRect(
            new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f),
            Radius);
        using var brush = new SolidBrush(FillColor);
        graphics.FillPath(brush, path);

        if (BorderWidth > 0 && BorderColor != Color.Transparent)
        {
            using var pen = new Pen(BorderColor, Math.Max(1f, UiScale.F(BorderWidth)));
            graphics.DrawPath(pen, path);
        }

        base.OnPaint(e);
    }
}

/// <summary>自绘圆角按钮：主按钮使用品牌蓝，次按钮为白底细边框。</summary>
internal sealed class RoundedButton : Button
{
    private bool _hover;
    private bool _pressed;

    public int Radius { get; set; } = 8;
    public Color FillColor { get; set; } = UiTheme.Surface;
    public Color HoverColor { get; set; } = UiTheme.SubtleHover;
    public Color PressedColor { get; set; } = UiTheme.SubtlePressed;
    public Color BorderColor { get; set; } = UiTheme.Border;
    public Color TextColor { get; set; } = UiTheme.TextPrimary;

    public RoundedButton()
    {
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        UseVisualStyleBackColor = false;
        BackColor = UiTheme.Canvas;
        Cursor = Cursors.Hand;
        Radius = UiScale.Px(8);
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var text = TextRenderer.MeasureText(Text, Font);
        return new Size(
            Math.Max(UiScale.Px(84), text.Width + UiScale.Px(30)),
            Math.Max(Font.Height + UiScale.Px(12), UiScale.Px(36)));
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // 四个圆角外侧的像素也必须由本控件写入：交给系统擦除时，
        // 首次显示（或无效区偏短）会残留未初始化的黑色，看起来像按钮“黑底”。
        UiTheme.FillBackdrop(e.Graphics, this, UiTheme.Canvas);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        // 圆角外那圈像素必须每个控件自己写成父容器实色：反锯齿会把边缘混到
        // 缓冲区里已有的像素上，未初始化时就是纯黑（用户看到的“按钮黑底”）。
        UiTheme.FillBackdrop(graphics, this, UiTheme.Canvas);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        var fill = !Enabled
            ? Color.FromArgb(229, 231, 235)
            : _pressed
                ? PressedColor
                : _hover
                    ? HoverColor
                    : FillColor;
        var fore = Enabled ? TextColor : Color.FromArgb(156, 163, 175);

        using var path = UiTheme.RoundedRect(
            new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f),
            Radius);
        using var brush = new SolidBrush(fill);
        graphics.FillPath(brush, path);

        if (BorderColor != Color.Transparent)
        {
            using var pen = new Pen(BorderColor, Math.Max(1f, UiScale.F(1f)));
            graphics.DrawPath(pen, path);
        }

        var insetX = UiScale.Px(6);
        TextRenderer.DrawText(
            graphics,
            Text,
            Font,
            new Rectangle(insetX, 0, Math.Max(0, Width - insetX * 2), Height),
            fore,
            TextFormatFlags.HorizontalCenter |
            TextFormatFlags.VerticalCenter |
            TextFormatFlags.EndEllipsis |
            TextFormatFlags.NoPadding);

        if (Focused && ShowFocusCues)
        {
            var inset = UiScale.Px(4);
            ControlPaint.DrawFocusRectangle(
                graphics,
                new Rectangle(inset, inset, Math.Max(0, Width - inset * 2), Math.Max(0, Height - inset * 2)),
                fore,
                fill);
        }
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        _pressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        _pressed = true;
        Invalidate();
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _pressed = false;
        Invalidate();
        base.OnMouseUp(e);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        Invalidate();
        base.OnEnabledChanged(e);
    }
}

/// <summary>状态胶囊：浅色底、圆点与阶段文字，避免大面积高饱和色块。</summary>
internal sealed class StatusPill : Control
{
    private Color _dotColor = UiTheme.TextMuted;
    private Color _fillColor = Color.FromArgb(243, 244, 246);
    private Color _textColor = Color.FromArgb(55, 65, 81);

    public StatusPill()
    {
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw, true);
        Font = UiTheme.Font(9f, FontStyle.Bold);
        BackColor = UiTheme.Surface;
        Height = PreferredHeight;
    }

    private int PreferredHeight => Math.Max(Font.Height + UiScale.Px(10), DpiLayout.RowHeight(34, 9f, UiScale.Factor, 10));

    public void SetStatus(string text, Color dotColor, Color fillColor, Color textColor)
    {
        // 脏检查：状态轮询每 2 秒就可能回调一次，文字与配色都没变时重设 Text 会触发重排与重绘。
        if (string.Equals(Text, text, StringComparison.Ordinal) &&
            _dotColor == dotColor &&
            _fillColor == fillColor &&
            _textColor == textColor)
        {
            return;
        }

        Text = text;
        _dotColor = dotColor;
        _fillColor = fillColor;
        _textColor = textColor;
        AccessibleName = "状态：" + text;
        Height = PreferredHeight;
        Width = GetPreferredSize(Size.Empty).Width;
        Invalidate();
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var text = TextRenderer.MeasureText(Text, Font);
        var dot = UiScale.Px(7);
        return new Size(
            Math.Max(UiScale.Px(72), text.Width + dot + UiScale.Px(38)),
            PreferredHeight);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        UiTheme.FillBackdrop(e.Graphics, this, UiTheme.Surface);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        UiTheme.FillBackdrop(graphics, this, UiTheme.Surface);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        using var path = UiTheme.RoundedRect(
            new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f),
            Height / 2f);
        using var brush = new SolidBrush(_fillColor);
        graphics.FillPath(brush, path);

        var dot = UiScale.Px(7);
        using var dotBrush = new SolidBrush(_dotColor);
        graphics.FillEllipse(dotBrush, UiScale.Px(13), Height / 2f - dot / 2f, dot, dot);

        var textLeft = UiScale.Px(27);
        TextRenderer.DrawText(
            graphics,
            Text,
            Font,
            new Rectangle(textLeft, 0, Math.Max(0, Width - textLeft - UiScale.Px(10)), Height),
            _textColor,
            TextFormatFlags.Left |
            TextFormatFlags.VerticalCenter |
            TextFormatFlags.EndEllipsis |
            TextFormatFlags.NoPadding);
    }
}

/// <summary>卡片徽标可用的单线条字形。</summary>
internal enum Glyph
{
    Shield = 0,
    Folder = 1,
    Clock = 2,
    Document = 3
}

/// <summary>卡片右上角的浅色徽标：用单线条字形做视觉锚点，不引入额外位图。</summary>
internal sealed class GlyphBadge : Control
{
    private Glyph _glyph = Glyph.Shield;

    public GlyphBadge()
    {
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor, true);
        BackColor = UiTheme.Surface;
        Size = UiScale.Size(34, 34);
        Tint = UiTheme.Accent;
    }

    public Glyph Glyph
    {
        get => _glyph;
        set
        {
            _glyph = value;
            Invalidate();
        }
    }

    public Color Tint { get; set; }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        UiTheme.FillBackdrop(e.Graphics, this, UiTheme.Surface);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        UiTheme.FillBackdrop(graphics, this, UiTheme.Surface);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        using (var path = UiTheme.RoundedRect(
                   new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f),
                   UiScale.F(10f)))
        using (var brush = new SolidBrush(Color.FromArgb(22, Tint)))
        {
            graphics.FillPath(brush, path);
        }

        var span = Math.Min(Width, Height) - UiScale.F(16f);
        if (span <= 4f)
            return;

        var ox = (Width - span) / 2f;
        var oy = (Height - span) / 2f;
        PointF P(float x, float y) => new(ox + x * span, oy + y * span);

        using var pen = new Pen(Color.FromArgb(235, Tint), Math.Max(1f, UiScale.F(1.6f)))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };

        using var shape = new GraphicsPath();
        switch (_glyph)
        {
            case Glyph.Folder:
                shape.AddPolygon(new[]
                {
                    P(0.06f, 0.85f), P(0.06f, 0.17f), P(0.4f, 0.17f),
                    P(0.52f, 0.36f), P(0.94f, 0.36f), P(0.94f, 0.85f)
                });
                shape.CloseFigure();
                graphics.DrawPath(pen, shape);
                break;

            case Glyph.Clock:
                shape.AddEllipse(new RectangleF(ox, oy, span, span));
                graphics.DrawPath(pen, shape);
                graphics.DrawLine(pen, P(0.5f, 0.25f), P(0.5f, 0.53f));
                graphics.DrawLine(pen, P(0.5f, 0.53f), P(0.71f, 0.64f));
                break;

            case Glyph.Document:
                shape.AddPolygon(new[]
                {
                    P(0.22f, 0.06f), P(0.62f, 0.06f), P(0.84f, 0.28f),
                    P(0.84f, 0.94f), P(0.22f, 0.94f)
                });
                shape.CloseFigure();
                graphics.DrawPath(pen, shape);
                using (var thin = new Pen(Color.FromArgb(150, Tint), Math.Max(1f, UiScale.F(1.3f))))
                {
                    graphics.DrawLine(thin, P(0.36f, 0.52f), P(0.7f, 0.52f));
                    graphics.DrawLine(thin, P(0.36f, 0.7f), P(0.62f, 0.7f));
                }
                break;

            default:
                shape.AddLine(P(0.5f, 0.04f), P(0.94f, 0.22f));
                shape.AddLine(P(0.94f, 0.22f), P(0.94f, 0.54f));
                shape.AddBezier(P(0.94f, 0.54f), P(0.88f, 0.8f), P(0.72f, 0.94f), P(0.5f, 0.98f));
                shape.AddBezier(P(0.5f, 0.98f), P(0.28f, 0.94f), P(0.12f, 0.8f), P(0.06f, 0.54f));
                shape.AddLine(P(0.06f, 0.54f), P(0.06f, 0.22f));
                shape.CloseFigure();
                graphics.DrawPath(pen, shape);
                break;
        }
    }
}

/// <summary>数据位置行：小标题在上、完整路径在下，右侧跟一个“打开”按钮（可选再加一个次级按钮）。</summary>
internal sealed class PathRow : Control
{
    private readonly RoundedButton _open;
    private readonly RoundedButton? _action;
    private readonly ToolTip _tip;
    private readonly bool _last;
    private readonly Font _captionFont;
    private readonly Font _valueFont;

    /// <param name="actionText">次级按钮文案（放在“打开”左侧）；null 表示只有“打开”。</param>
    public PathRow(string caption, string value, bool last, string? actionText = null)
    {
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor, true);

        _caption = caption;
        ValueText = value;
        _last = last;
        BackColor = UiTheme.Surface;
        AccessibleName = caption;
        _tip = new ToolTip { AutoPopDelay = 12000, InitialDelay = 400, ReshowDelay = 200 };
        _hint = value;
        _tip.SetToolTip(this, value);

        // 字体随控件持有并释放；每帧新建会泄漏 GDI 句柄。
        _captionFont = UiTheme.Font(8.5f);
        _valueFont = UiTheme.Font(9.5f);

        _open = UiTheme.Button("打开");
        _open.AutoSize = false;
        _open.Size = UiScale.Size(62, 28);
        _open.Font = UiTheme.Font(8.5f);
        _open.Margin = new Padding(0);
        _open.TabIndex = 0;
        _open.Click += (_, _) => OpenRequested?.Invoke();
        Controls.Add(_open);

        if (!string.IsNullOrEmpty(actionText))
        {
            // 次级按钮与“打开”同尺寸同字号，靠左一格；行高与布局都不变。
            _action = UiTheme.Button(actionText);
            _action.AutoSize = false;
            _action.Size = UiScale.Size(62, 28);
            _action.Font = UiTheme.Font(8.5f);
            _action.Margin = new Padding(0);
            _action.TabIndex = 1;
            _action.Click += (_, _) => ActionRequested?.Invoke();
            Controls.Add(_action);
        }
    }

    private string _caption = string.Empty;
    private string _hint = string.Empty;

    public string Caption
    {
        get => _caption;
        set
        {
            if (string.Equals(_caption, value, StringComparison.Ordinal))
                return;

            _caption = value;
            AccessibleName = value;
            Invalidate();
        }
    }

    public string ValueText { get; }

    public event Action? OpenRequested;

    /// <summary>次级按钮被点击（只有传了 actionText 才会触发）。</summary>
    public event Action? ActionRequested;

    /// <summary>更新悬停提示（路径或容量明细），由外部状态刷新驱动。</summary>
    public void SetHint(string text)
    {
        // 备份根路径不变时提示文案也不会变，别每 2 秒重设一次（ToolTip 会重算布局）。
        if (string.Equals(_hint, text, StringComparison.Ordinal))
            return;

        _hint = text;
        _tip.SetToolTip(this, text);
    }

    private int BlockHeight => Math.Max(_captionFont.Height + _valueFont.Height, UiScale.Px(36));

    /// <summary>按钮占用的总宽度（含本行与按钮之间的空隙）：文字区与分隔线都要让开它。</summary>
    private int TrailingWidth =>
        _open.Width + (_action == null ? 0 : _action.Width + UiScale.Px(8));

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        var y = Math.Max(0, (ClientSize.Height - _open.Height) / 2);
        _open.Location = new Point(Math.Max(0, ClientSize.Width - _open.Width), y);

        if (_action != null)
        {
            _action.Location = new Point(
                Math.Max(0, ClientSize.Width - _open.Width - UiScale.Px(8) - _action.Width),
                y);
        }
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // 行底色用实色铺满：父卡片是白底，不能靠系统擦除（会残留黑边）。
        UiTheme.FillBackdrop(e.Graphics, this, UiTheme.Surface);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        UiTheme.FillBackdrop(graphics, this, UiTheme.Surface);
        var gap = UiScale.Px(16);
        var trailing = TrailingWidth;
        var textWidth = Math.Max(UiScale.Px(20), ClientSize.Width - trailing - gap);
        var block = BlockHeight;
        var top = Math.Max(0, (ClientSize.Height - block) / 2);

        TextRenderer.DrawText(
            graphics,
            Caption,
            _captionFont,
            new Rectangle(0, top, textWidth, _captionFont.Height),
            UiTheme.TextMuted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

        TextRenderer.DrawText(
            graphics,
            ValueText,
            _valueFont,
            new Rectangle(0, top + _captionFont.Height, textWidth, _valueFont.Height),
            UiTheme.TextPrimary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.PathEllipsis | TextFormatFlags.NoPadding);

        if (!_last)
        {
            using var pen = new Pen(UiTheme.Border);
            graphics.DrawLine(pen, 0, ClientSize.Height - 1, ClientSize.Width - trailing - gap, ClientSize.Height - 1);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tip.Dispose();
            _captionFont.Dispose();
            _valueFont.Dispose();
        }

        base.Dispose(disposing);
    }
}
