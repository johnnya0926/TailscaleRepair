# Rebuild the embedded, original icon with PowerShell on Windows and System.Drawing.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$references = @('System.Drawing.dll')
if ($PSVersionTable.PSEdition -eq 'Core') {
    $references = @(Get-ChildItem -LiteralPath $PSHOME -File -Filter 'System.Private.Windows.*.dll' | ForEach-Object { $_.FullName })
    $references += [System.Drawing.Bitmap].Assembly.Location
    $references += [System.Drawing.Color].Assembly.Location
}
Add-Type -ReferencedAssemblies $references -TypeDefinition @'
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class RepairIcon {
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr LoadImage(IntPtr instance, string path, uint type, int width, int height, uint flags);
    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr handle);
    const float R = 43;
    static readonly Color teal = Color.FromArgb(0,109,96);
    static readonly Color mint = Color.FromArgb(126,237,201);

    static void Node(Graphics g, Brush fill, float radius, double angle) {
        var x = 64f + R * (float)Math.Cos(angle * Math.PI / 180.0);
        var y = 64f + R * (float)Math.Sin(angle * Math.PI / 180.0);
        g.FillEllipse(fill, x-radius, y-radius, 2*radius, 2*radius);
    }

    static Bitmap Draw(int size) {
        int scale = size < 128 ? 8 : 4;
        int n = size * scale;
        var icon = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (var src = new Bitmap(n, n, PixelFormat.Format32bppPArgb))
        using (var canvas = Graphics.FromImage(src))
        using (var bg = new SolidBrush(teal))
        using (var dot = new SolidBrush(mint))
        using (var line = new Pen(mint, size <= 24 ? 9.5f : 8f))
        using (var check = new Pen(Color.White, size <= 24 ? 14f : 12.5f))
        using (var path = new GraphicsPath())
        using (var dest = Graphics.FromImage(icon))
        using (var attrs = new ImageAttributes()) {
            canvas.SmoothingMode = SmoothingMode.AntiAlias;
            canvas.PixelOffsetMode = PixelOffsetMode.Half;
            canvas.ScaleTransform(n / 128f, n / 128f);
            const float d = 55f;
            float a = size <= 24 ? 0f : 2f, b = 128f - a - d;
            path.AddArc(a, a, d, d, 180, 90);
            path.AddArc(b, a, d, d, 270, 90);
            path.AddArc(b, b, d, d, 0, 90);
            path.AddArc(a, b, d, d, 90, 90);
            path.CloseFigure();
            canvas.FillPath(bg, path);
            line.StartCap = line.EndCap = LineCap.Round;
            float start = 5f, end = 288f;
            canvas.DrawArc(line, 64-R, 64-R, R*2, R*2, start, end-start);
            Node(canvas, dot, size <= 24 ? 7.0f : 7.6f, start);
            Node(canvas, dot, size <= 24 ? 7.0f : 7.6f, end);
            check.StartCap = check.EndCap = LineCap.Round;
            check.LineJoin = LineJoin.Round;
            canvas.DrawLines(check, new PointF[] {
                new PointF(43,63), new PointF(59,79), new PointF(99,39)
            });
            canvas.Flush();
            dest.InterpolationMode = InterpolationMode.HighQualityBicubic;
            dest.PixelOffsetMode = PixelOffsetMode.Half;
            attrs.SetWrapMode(WrapMode.TileFlipXY);
            dest.DrawImage(src, new Rectangle(0,0,size,size), 0,0,n,n,GraphicsUnit.Pixel,attrs);
        }
        return icon;
    }
    static byte[] Encode(Bitmap img) {
        int n = img.Width;
        using (var buffer = new MemoryStream())
        using (var bin = new BinaryWriter(buffer)) {
            if (n == 256) {
                img.Save(buffer, ImageFormat.Png);
                return buffer.ToArray();
            }
            int stride = 4 * ((n+31)/32);
            bin.Write(40); bin.Write(n); bin.Write(n*2);
            bin.Write((short)1); bin.Write((short)32);
            bin.Write(0); bin.Write(n*n*4);
            bin.Write(new byte[16]);
            var mask = new byte[n*stride];
            for (int row = 0; row < n; row++) {
                for (int x=0; x<n; x++) {
                    var px = img.GetPixel(x,n-1-row);
                    bin.Write(px.ToArgb());
                    if (px.A == 0) mask[row*stride + x/8] |= (byte)(128 >> (x%8));
                }
            }
            bin.Write(mask);
            return buffer.ToArray();
        }
    }
    public static void Build(string dir) {
        var path = Path.Combine(dir, "Repair.ico");
        int[] sizes = { 16, 24, 32, 48, 64, 128, 256 };
        var images = new byte[sizes.Length][];
        using (var preview = new Bitmap(704,288))
        using (var g = Graphics.FromImage(preview)) {
            g.Clear(Color.FromArgb(245,248,250));
            int x = 16;
            for (int i=0; i<sizes.Length; i++) {
                int size = sizes[i];
                using (var image = Draw(size)) {
                    images[i] = Encode(image);
                    g.DrawImageUnscaled(image,x,(preview.Height-size)/2);
                }
                x+=size+16;
            }
            preview.Save(Path.Combine(dir,"icon-preview.png"), ImageFormat.Png);
        }
        using (var bin = new BinaryWriter(File.Create(path))) {
            bin.Write((short)0); bin.Write((short)1); bin.Write((short)sizes.Length);
            int offset = 6 + 16*sizes.Length;
            for (int i=0; i<sizes.Length; i++) {
                byte size = (byte)(sizes[i] % 256);
                bin.Write(size); bin.Write(size); bin.Write((short)0);
                bin.Write((short)1); bin.Write((short)32);
                bin.Write(images[i].Length); bin.Write(offset); offset+=images[i].Length;
            }
            foreach (var image in images) bin.Write(image);
        }
        foreach (int size in sizes) {
            var handle = LoadImage(IntPtr.Zero, path, 1, size, size, 0x10);
            if (handle == IntPtr.Zero) throw new InvalidDataException("Could not load " + size);
            try {
                using (var ic = Icon.FromHandle(handle))
                using (var bmp = ic.ToBitmap()) {
                    if (bmp.Width != size || bmp.Height != size || bmp.GetPixel(0,0).A > 12 || bmp.GetPixel(size/2,size/2).A < 240)
                        throw new InvalidDataException("Invalid icon layer " + size);
                }
            } finally { DestroyIcon(handle); }
        }
    }
}
'@
[RepairIcon]::Build($PSScriptRoot)
Get-Item -LiteralPath (Join-Path $PSScriptRoot 'Repair.ico') | Select-Object Name,Length
