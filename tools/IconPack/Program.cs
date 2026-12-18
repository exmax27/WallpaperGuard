using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace WallpaperGuard.IconPack;

/// <summary>把用户提供的源图打包成 Windows 图标（多尺寸 ICO），不做任何重绘。</summary>
internal static class Program
{
    private const int IconSizesList = 0;

    private static readonly int[] AppSizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
    private static readonly int[] TraySizes = { 16, 20, 24, 32, 40, 48, 64, 256 };

    private static int Main(string[] args)
    {
        var root = args.Length > 0 ? args[0] : ".";
        var assets = Path.Combine(root, "assets");
        var appSrc = Path.Combine(assets, "icon-src.png");
        var traySrc = Path.Combine(assets, "tray-src.png");
        if (!File.Exists(appSrc) || !File.Exists(traySrc))
        {
            Console.Error.WriteLine("missing source png: " + appSrc + " / " + traySrc);
            return 2;
        }

        // 界面/应用图标：用户给的光泽盾牌原图，仅裁掉水印与空白
        using (var app = Load(appSrc))
        {
            ClearRect(app, new Rectangle(780, 930, app.Width - 780, app.Height - 930));
            using var art = Crop(app, 8);
            WriteIco(Path.Combine(assets, "icon.ico"), art, AppSizes);
            using var big = Fit(art, 1024, 1024, 1.0f);
            big.Save(Path.Combine(assets, "icon.png"), ImageFormat.Png);
            Console.WriteLine("app art " + art.Width + "x" + art.Height);
        }

        // 托盘图标：用户给的线性剪影，按状态着色
        // 托盘按"墨迹包围盒"紧裁（不留透明边）：托盘栏里各软件图标都撑满自己的格子，
        // 之前留 8px 透明边 + 正方形画布只能填到宽度的 0.75，所以视觉上偏小偏淡。
        using (var tray = Load(traySrc))
        {
            using var art = Crop(tray, 0);
            WriteTintedIco(Path.Combine(assets, "tray.ico"), art, TraySizes, null);
            WriteTintedIco(Path.Combine(assets, "tray-unknown.ico"), art, TraySizes, null);
            WriteTintedIco(Path.Combine(assets, "tray-running.ico"), art, TraySizes, Tint.Running);
            WriteTintedIco(Path.Combine(assets, "tray-stopped.ico"), art, TraySizes, Tint.Stopped);
            // 托盘帧撑满高度（不留正方形画布的透明边），小尺寸再补一点 alpha，避免抗锯齿把线稿洗淡
            using (var big = ApplyTint(art, null)) big.Save(Path.Combine(assets, "tray.png"), ImageFormat.Png);
            using (var big = ApplyTint(art, Tint.Running)) big.Save(Path.Combine(assets, "tray-running.png"), ImageFormat.Png);
            using (var big = ApplyTint(art, Tint.Stopped)) big.Save(Path.Combine(assets, "tray-stopped.png"), ImageFormat.Png);
            Console.WriteLine("tray art " + art.Width + "x" + art.Height);
        }

        Console.WriteLine("ok " + IconSizesList);
        return 0;
    }

    private static Bitmap Load(string path)
    {
        using var src = new Bitmap(path);
        var bmp = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.CompositingMode = CompositingMode.SourceCopy;
        g.DrawImage(src, new Rectangle(0, 0, src.Width, src.Height));
        return bmp;
    }

    private static void ClearRect(Bitmap bmp, Rectangle rect)
    {
        var r = Rectangle.Intersect(rect, new Rectangle(0, 0, bmp.Width, bmp.Height));
        if (r.Width <= 0 || r.Height <= 0) return;
        var full = new Rectangle(0, 0, bmp.Width, bmp.Height);
        var data = bmp.LockBits(full, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        try
        {
            var buf = new byte[data.Stride * bmp.Height];
            Marshal.Copy(data.Scan0, buf, 0, buf.Length);
            for (var y = r.Top; y < r.Bottom; y++)
            {
                var row = y * data.Stride;
                Array.Clear(buf, row + r.Left * 4, r.Width * 4);
            }
            Marshal.Copy(buf, 0, data.Scan0, buf.Length);
        }
        finally { bmp.UnlockBits(data); }
    }

    private static Rectangle AlphaBounds(Bitmap bmp, int threshold)
    {
        var full = new Rectangle(0, 0, bmp.Width, bmp.Height);
        var data = bmp.LockBits(full, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var buf = new byte[data.Stride * bmp.Height];
            Marshal.Copy(data.Scan0, buf, 0, buf.Length);
            int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            for (var y = 0; y < bmp.Height; y++)
            {
                var row = y * data.Stride;
                for (var x = 0; x < bmp.Width; x++)
                {
                    if (buf[row + x * 4 + 3] <= threshold) continue;
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
            if (maxX < 0) return full;
            return Rectangle.FromLTRB(minX, minY, maxX + 1, maxY + 1);
        }
        finally { bmp.UnlockBits(data); }
    }

    private static Bitmap Crop(Bitmap bmp, int pad)
    {
        var b = AlphaBounds(bmp, 8);
        b.Inflate(pad, pad);
        b = Rectangle.Intersect(b, new Rectangle(0, 0, bmp.Width, bmp.Height));
        var outBmp = new Bitmap(b.Width, b.Height, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(outBmp);
        g.CompositingMode = CompositingMode.SourceCopy;
        g.DrawImage(bmp, new Rectangle(0, 0, b.Width, b.Height), b, GraphicsUnit.Pixel);
        return outBmp;
    }

    /// <summary>等比缩放到隔离的正方形画布，四周留透明边，避免变形。</summary>
    /// <param name="alphaGain">放大不透明度：小尺寸下双三次插值会把细描边混淡，补一点 alpha 让线稿保持清晰。</param>
    private static Bitmap Fit(Image art, int size, int box, float fill, double alphaGain = 1.0)
    {
        var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.SmoothingMode = SmoothingMode.HighQuality;
        g.CompositingQuality = CompositingQuality.HighQuality;
        var target = box * fill;
        var scale = Math.Min(target / art.Width, target / art.Height);
        var w = (int)Math.Round(art.Width * scale);
        var h = (int)Math.Round(art.Height * scale);
        g.Clear(Color.Transparent);
        g.DrawImage(art, new Rectangle((size - w) / 2, (size - h) / 2, w, h));
        if (alphaGain != 1.0) BoostAlpha(bmp, alphaGain);
        return bmp;
    }

    /// <summary>按比例抬升 alpha（保留 RGB），用于补偿缩小后描边被插值稀释。</summary>
    private static void BoostAlpha(Bitmap bmp, double gain)
    {
        var full = new Rectangle(0, 0, bmp.Width, bmp.Height);
        var data = bmp.LockBits(full, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        try
        {
            var buf = new byte[data.Stride * bmp.Height];
            Marshal.Copy(data.Scan0, buf, 0, buf.Length);
            for (var i = 3; i < buf.Length; i += 4)
            {
                var a = (int)Math.Round(buf[i] * gain);
                buf[i] = (byte)(a > 255 ? 255 : a);
            }
            Marshal.Copy(buf, 0, data.Scan0, buf.Length);
        }
        finally { bmp.UnlockBits(data); }
    }

    private readonly record struct Tint(Color Top, Color Bottom)
    {
        public static readonly Tint Running = new(Color.FromArgb(96, 232, 138), Color.FromArgb(7, 193, 96));
        public static readonly Tint Stopped = new(Color.FromArgb(148, 155, 165), Color.FromArgb(148, 155, 165));
    }

    private static Bitmap ApplyTint(Image art, Tint? tint)
    {
        var bmp = new Bitmap(art.Width, art.Height, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.CompositingMode = CompositingMode.SourceCopy;
        g.DrawImage(art, new Rectangle(0, 0, art.Width, art.Height));
        if (tint is null) return bmp;

        var t = tint.Value;
        var full = new Rectangle(0, 0, bmp.Width, bmp.Height);
        var data = bmp.LockBits(full, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        try
        {
            var buf = new byte[data.Stride * bmp.Height];
            Marshal.Copy(data.Scan0, buf, 0, buf.Length);
            for (var y = 0; y < bmp.Height; y++)
            {
                var row = y * data.Stride;
                var f = bmp.Height <= 1 ? 0 : (float)y / (bmp.Height - 1);
                var r = (byte)Math.Round(t.Top.R + (t.Bottom.R - t.Top.R) * f);
                var gg = (byte)Math.Round(t.Top.G + (t.Bottom.G - t.Top.G) * f);
                var b = (byte)Math.Round(t.Top.B + (t.Bottom.B - t.Top.B) * f);
                for (var x = 0; x < bmp.Width; x++)
                {
                    var i = row + x * 4;
                    buf[i] = b;
                    buf[i + 1] = gg;
                    buf[i + 2] = r;
                }
            }
            Marshal.Copy(buf, 0, data.Scan0, buf.Length);
        }
        finally { bmp.UnlockBits(data); }
        return bmp;
    }

    private static void WriteTintedIco(string path, Image art, int[] sizes, Tint? tint)
    {
        using var tinted = ApplyTint(art, tint);
        // 托盘帧整格撑满 + 小尺寸补 alpha：托盘栏里各软件图标都填满自己的格子，
        // 线性剪影缩小后描边会被双三次插值稀释，16-24px 需要补一点不透明度才不发灰。
        WriteIco(path, tinted, sizes, 1.0f, size => size <= 24 ? 1.35 : size <= 48 ? 1.15 : 1.0);
    }

    private static void WriteIco(string path, Image art, int[] sizes, float fill = 0.96f, Func<int, double>? gainForSize = null)
    {
        var frames = new List<(int Size, byte[] Data)>();
        foreach (var size in sizes)
        {
            using var frame = Fit(art, size, size, fill, gainForSize?.Invoke(size) ?? 1.0);
            frames.Add((size, BmpFrame(frame)));
        }

        using var fs = File.Create(path);
        using var w = new BinaryWriter(fs);
        w.Write((ushort)0);
        w.Write((ushort)1);
        w.Write((ushort)frames.Count);
        var offset = 6 + 16 * frames.Count;
        foreach (var f in frames)
        {
            w.Write((byte)(f.Size >= 256 ? 0 : f.Size));
            w.Write((byte)(f.Size >= 256 ? 0 : f.Size));
            w.Write((byte)0);
            w.Write((byte)0);
            w.Write((ushort)1);
            w.Write((ushort)32);
            w.Write((uint)f.Data.Length);
            w.Write((uint)offset);
            offset += f.Data.Length;
        }
        foreach (var f in frames) w.Write(f.Data);
    }

    private static byte[] BmpFrame(Bitmap bmp)
    {
        var w = bmp.Width;
        var h = bmp.Height;
        var full = new Rectangle(0, 0, w, h);
        var data = bmp.LockBits(full, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var pixels = new byte[data.Stride * h];
        try { Marshal.Copy(data.Scan0, pixels, 0, pixels.Length); }
        finally { bmp.UnlockBits(data); }

        var stride = (w * 4 + 3) / 4 * 4;
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms);
        bw.Write(40u);
        bw.Write(w);
        bw.Write(h * 2);
        bw.Write((ushort)1);
        bw.Write((ushort)32);
        bw.Write(0u);
        bw.Write((uint)(stride * h * 2));
        bw.Write(0);
        bw.Write(0);
        bw.Write(0u);
        bw.Write(0u);
        for (var y = h - 1; y >= 0; y--)
        {
            var row = y * data.Stride;
            for (var x = 0; x < w; x++)
            {
                var i = row + x * 4;
                bw.Write(pixels[i]);
                bw.Write(pixels[i + 1]);
                bw.Write(pixels[i + 2]);
                bw.Write(pixels[i + 3]);
            }
        }
        var maskRow = (w + 31) / 32 * 4;
        bw.Write(new byte[maskRow * h]);
        bw.Flush();
        return ms.ToArray();
    }
}
