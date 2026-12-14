using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

internal static class IconGen
{
    private static void Main(string[] args)
    {
        string output = args.Length > 0 ? args[0] : "app.ico";
        int[] sizes = new int[] { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
        List<byte[]> frames = new List<byte[]>();
        List<int> frameSizes = new List<int>();

        foreach (int size in sizes)
        {
            using (Bitmap bmp = Render(size))
            {
                frames.Add(ToIconFrame(bmp));
                frameSizes.Add(size);
            }
        }

        using (FileStream fs = new FileStream(output, FileMode.Create, FileAccess.Write))
        using (BinaryWriter bw = new BinaryWriter(fs))
        {
            bw.Write((ushort)0);
            bw.Write((ushort)1);
            bw.Write((ushort)frames.Count);
            int offset = 6 + 16 * frames.Count;
            for (int i = 0; i < frames.Count; i++)
            {
                int s = frameSizes[i];
                bw.Write((byte)(s >= 256 ? 0 : s));
                bw.Write((byte)(s >= 256 ? 0 : s));
                bw.Write((byte)0);
                bw.Write((byte)0);
                bw.Write((ushort)1);
                bw.Write((ushort)32);
                bw.Write((uint)frames[i].Length);
                bw.Write((uint)offset);
                offset += frames[i].Length;
            }
            foreach (byte[] frame in frames) bw.Write(frame);
        }
        Console.WriteLine("Wrote " + output + " (" + frames.Count + " frames)");
    }

    private static byte[] ToIconFrame(Bitmap bmp)
    {
        int size = bmp.Width;
        int maskStride = ((size + 31) / 32) * 4;
        int xorSize = size * size * 4;
        int andSize = maskStride * size;
        byte[] result = new byte[40 + xorSize + andSize];

        using (MemoryStream ms = new MemoryStream(result))
        using (BinaryWriter bw = new BinaryWriter(ms))
        {
            bw.Write((uint)40);
            bw.Write(size);
            bw.Write(size * 2);
            bw.Write((ushort)1);
            bw.Write((ushort)32);
            bw.Write((uint)0);
            bw.Write((uint)(xorSize + andSize));
            bw.Write(0);
            bw.Write(0);
            bw.Write((uint)0);
            bw.Write((uint)0);
        }

        BitmapData data = bmp.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            int stride = data.Stride;
            byte[] row = new byte[Math.Abs(stride)];
            int xorBase = 40;
            for (int y = 0; y < size; y++)
            {
                int srcY = size - 1 - y;
                Marshal.Copy(IntPtr.Add(data.Scan0, srcY * stride), row, 0, row.Length);
                Buffer.BlockCopy(row, 0, result, xorBase + y * size * 4, size * 4);
            }

            int andBase = xorBase + xorSize;
            for (int y = 0; y < size; y++)
            {
                int srcY = size - 1 - y;
                Marshal.Copy(IntPtr.Add(data.Scan0, srcY * stride), row, 0, row.Length);
                int rowOffset = andBase + y * maskStride;
                for (int x = 0; x < size; x++)
                {
                    byte alpha = row[x * 4 + 3];
                    if (alpha < 128)
                    {
                        result[rowOffset + (x / 8)] |= (byte)(1 << (7 - (x % 8)));
                    }
                }
            }
        }
        finally
        {
            bmp.UnlockBits(data);
        }

        return result;
    }

    private static Bitmap Render(int size)
    {
        Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.Clear(Color.Transparent);

            float margin = Math.Max(0.5f, size * 0.025f);
            float radius = size * 0.22f;
            RectangleF bg = new RectangleF(margin, margin, size - margin * 2f, size - margin * 2f);
            using (GraphicsPath path = RoundRect(bg, radius))
            using (LinearGradientBrush brush = new LinearGradientBrush(bg,
                Color.FromArgb(255, 32, 128, 214), Color.FromArgb(255, 10, 52, 108), 90f))
            {
                g.FillPath(brush, path);
            }

            if (size >= 32)
            {
                RectangleF shine = new RectangleF(bg.X + size * 0.06f, bg.Y + size * 0.04f, bg.Width - size * 0.12f, bg.Height * 0.42f);
                using (GraphicsPath shinePath = RoundRect(shine, radius * 0.7f))
                using (SolidBrush shineBrush = new SolidBrush(Color.FromArgb(28, 255, 255, 255)))
                {
                    g.FillPath(shineBrush, shinePath);
                }
            }

            float penWidth = Math.Max(1.25f, size * 0.058f);
            using (Pen pen = new Pen(Color.White, penWidth))
            {
                pen.LineJoin = LineJoin.Round;
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;

                RectangleF screen = new RectangleF(size * 0.18f, size * 0.21f, size * 0.64f, size * 0.46f);
                using (GraphicsPath screenPath = RoundRect(screen, size * 0.055f))
                {
                    g.DrawPath(pen, screenPath);
                }

                g.DrawLine(pen, size * 0.50f, size * 0.67f, size * 0.50f, size * 0.80f);
                g.DrawLine(pen, size * 0.35f, size * 0.81f, size * 0.65f, size * 0.81f);

                if (size >= 24)
                {
                    float cx = size * 0.50f;
                    float cy = size * 0.44f;
                    float r = size * 0.13f;
                    using (Pen accent = new Pen(Color.FromArgb(235, 255, 255, 255), Math.Max(1.0f, penWidth * 0.72f)))
                    {
                        accent.StartCap = LineCap.Round;
                        accent.EndCap = LineCap.Round;
                        g.DrawArc(accent, cx - r, cy - r, r * 2f, r * 2f, 35f, 255f);
                    }
                    PointF tip = new PointF(cx + r * 0.82f, cy - r * 0.72f);
                    PointF p1 = new PointF(tip.X - size * 0.055f, tip.Y - size * 0.005f);
                    PointF p2 = new PointF(tip.X + size * 0.010f, tip.Y - size * 0.070f);
                    g.FillPolygon(Brushes.White, new PointF[] { tip, p1, p2 });
                }
            }

            float dot = Math.Max(2.0f, size * 0.11f);
            using (SolidBrush accentBrush = new SolidBrush(Color.FromArgb(255, 255, 186, 66)))
            {
                g.FillEllipse(accentBrush, size - margin - dot - size * 0.035f, margin + size * 0.035f, dot, dot);
            }
        }
        return bmp;
    }

    private static GraphicsPath RoundRect(RectangleF rect, float radius)
    {
        float d = radius * 2f;
        GraphicsPath path = new GraphicsPath();
        path.AddArc(rect.X, rect.Y, d, d, 180f, 90f);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270f, 90f);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0f, 90f);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90f, 90f);
        path.CloseFigure();
        return path;
    }
}
