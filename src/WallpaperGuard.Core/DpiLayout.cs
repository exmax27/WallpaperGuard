namespace WallpaperGuard.Core;

/// <summary>
/// 主界面的 DPI 规划：字号与布局共用同一个缩放系数，屏幕放不下时整体等比收缩而不是裁剪。
/// 纯函数，不依赖 UI，便于自检直接断言数值。
/// </summary>
public static class DpiLayout
{
    public const int BaseDpi = 96;

    /// <summary>96 DPI 下的窗口客户区设计尺寸。</summary>
    public const int LogicalWidth = 900;
    public const int LogicalHeight = 680;

    /// <summary>96 DPI 下允许用户缩到的最小客户区尺寸。</summary>
    public const int MinLogicalWidth = 820;
    public const int MinLogicalHeight = 640;

    /// <summary>96 DPI 下窗口左右边框合计宽度。</summary>
    public const int FrameWidth = 18;

    /// <summary>96 DPI 下标题栏加边框合计高度。</summary>
    public const int FrameHeight = 46;

    /// <summary>屏幕极小时的下限，避免缩到无法阅读。</summary>
    public const float MinScale = 0.75f;

    public static float DpiFactor(int dpi) => dpi <= 0 ? 1f : dpi / (float)BaseDpi;

    public static int Px(int value, float scale) => Px((float)value, scale);

    public static int Px(float value, float scale) =>
        (int)Math.Round(value * scale, MidpointRounding.AwayFromZero);

    /// <summary>磅转像素并乘缩放；绘制统一用像素字号，字号才不会与固定像素布局脱钩。</summary>
    public static int FontPx(float points, float scale) =>
        Math.Max(1, (int)Math.Round(points * BaseDpi / 72f * scale, MidpointRounding.AwayFromZero));

    /// <summary>
    /// 文本行盒高与字号的比值：微软雅黑 UI 实测 1.35（TextRenderer 与 Font.Height 在此字体上一致）。
    /// 行高按它推算，就不会出现“字号放大后文字比容器还高”的裁剪。
    /// </summary>
    public const float LineBoxRatio = 1.35f;

    public static int LineBox(float points, float scale) =>
        Math.Max(
            1,
            (int)Math.Round(points * BaseDpi / 72f * scale * LineBoxRatio, MidpointRounding.AwayFromZero));

    /// <summary>行高：取设计最小值与“文字行盒 + 留白”的较大者。</summary>
    public static int RowHeight(int designHeight, float points, float scale, int padding) =>
        Math.Max(Px(designHeight, scale), LineBox(points, scale) + Px(padding, scale));

    /// <summary>按 DPI 与工作区推算缩放系数和客户区尺寸；工作区未知（0）时只按 DPI 放大。</summary>
    public static DpiPlan Plan(int dpi, int workingWidth, int workingHeight)
    {
        var desired = DpiFactor(dpi);
        var scale = desired;

        if (workingWidth > 0 && workingHeight > 0)
        {
            var widthLimit = (workingWidth - Px(FrameWidth, desired)) / (float)LogicalWidth;
            var heightLimit = (workingHeight - Px(FrameHeight, desired)) / (float)LogicalHeight;
            scale = Math.Min(desired, Math.Min(widthLimit, heightLimit));
        }

        if (scale < MinScale)
            scale = MinScale;
        if (scale > desired)
            scale = desired;

        return new DpiPlan(scale, Px(LogicalWidth, scale), Px(LogicalHeight, scale));
    }
}

/// <summary>DPI 规划结果：缩放系数与按系数换算出的客户区尺寸。</summary>
public readonly record struct DpiPlan(float Scale, int Width, int Height)
{
    public int Px(int value) => DpiLayout.Px(value, Scale);
}
