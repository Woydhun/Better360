using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace Better360
{
    // Pictures as the 360's graphics chip stores them. Pixels in this class are A,R,G,B bytes, top row first.
    public static class Texture
    {
        const int Dxt1 = 18, Dxt3 = 19, Dxt5 = 20, Argb = 6;

        public static byte[] ToArgb(Image image)
        {
            // LockBits converts every bitmap format without the rounding that drawing causes.
            var b = image as Bitmap ?? new Bitmap(image);
            var data = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var p = new byte[b.Width * b.Height * 4];
            Marshal.Copy(data.Scan0, p, 0, p.Length);
            b.UnlockBits(data);
            if (b != image) b.Dispose();
            Flip(p);
            return p;
        }

        public static Bitmap FromArgb(byte[] argb, int width, int height)
        {
            var p = (byte[])argb.Clone();
            Flip(p);
            var b = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            var data = b.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(p, 0, data.Scan0, p.Length);
            b.UnlockBits(data);
            return b;
        }

        static void Flip(byte[] p) { for (int i = 0; i < p.Length; i += 4) Array.Reverse(p, i, 4); }

        static int Up(int n, int to) { return (n + to - 1) / to * to; }

        // 52 bytes of texture header plus the pixel data, stored in plain rows (not tiled).
        public static void Encode(Image image, bool compress, out byte[] header, out byte[] video)
        {
            int w = image.Width, h = image.Height;
            if (w > 8192 || h > 8192) throw new InvalidDataException("The picture is too large.");
            byte[] p = ToArgb(image);
            int pitch = Up(w, compress ? 128 : 64), row = pitch * 4, rows = compress ? Up((h + 3) / 4, 32) : Up(h, 32);
            video = new byte[row * rows];
            if (!compress) for (int y = 0; y < h; y++) Array.Copy(p, y * w * 4, video, y * row, w * 4);
            else
            {
                byte[] target = video;
                System.Threading.Tasks.Parallel.For(0, (h + 3) / 4, by =>
                {
                    var cell = new byte[64];
                    for (int bx = 0; bx < (w + 3) / 4; bx++)
                    {
                        for (int i = 0; i < 16; i++) Array.Copy(p, (Math.Min(h - 1, by * 4 + i / 4) * w + Math.Min(w - 1, bx * 4 + i % 4)) * 4, cell, i * 4, 4);
                        EncodeDxt5(cell, target, by * row + bx * 16);
                    }
                });
            }
            header = new byte[52];
            uint[] words = { 3, 1, 0, 0, 0, 0xFFFF0000, 0xFFFF0000, (uint)(pitch / 32) << 22 | 2, compress ? 0x54u : 0x86u, (uint)((h - 1) << 13 | (w - 1)), compress ? 0xD10u : 0xC14u, 0, 0xA00 };
            for (int i = 0; i < words.Length; i++) Be.Put32(header, i * 4, words[i]);
        }

        public static Bitmap Decode(byte[] header, byte[] video)
        {
            uint a = Be.U32(header, 28), f = Be.U32(header, 32), size = Be.U32(header, 36);
            int w = (int)(size & 0x1FFF) + 1, h = (int)(size >> 13 & 0x1FFF) + 1, pitch = (int)(a >> 22 & 0x1FF) * 32, format = (int)(f & 0x3F), endian = (int)(f >> 6 & 3);
            bool tiled = a >> 31 == 1, dxt = format == Dxt1 || format == Dxt3 || format == Dxt5;
            if (!dxt && format != Argb) throw new InvalidDataException("This picture format is not supported (" + format + ").");
            int unit = format == Dxt1 ? 8 : dxt ? 16 : 4, cell = dxt ? 4 : 1;
            int across = (w + cell - 1) / cell, down = (h + cell - 1) / cell, step = Math.Max(pitch / cell, across);
            if (!dxt) step = Math.Max(step, 64);
            var plain = new byte[across * down * unit];
            for (int y = 0; y < down; y++)
                for (int x = 0; x < across; x++)
                {
                    long from = tiled ? (long)Tiled(x, y, step, unit) * unit : ((long)y * step + x) * unit;
                    if (from + unit <= video.Length) Array.Copy(video, from, plain, (y * across + x) * unit, unit);
                }
            if (!dxt)
            {
                if (endian == 0) for (int i = 0; i < plain.Length; i += 4) Array.Reverse(plain, i, 4);
                return FromArgb(plain, w, h);
            }
            return FromArgb(DecodeDxt(plain, w, h, across * 4, format == Dxt1 ? 1 : format == Dxt3 ? 3 : 5, endian == 1), w, h);
        }

        // Address of a cell in the 32x32 tile pattern of the graphics chip.
        static int Tiled(int x, int y, int width, int unit)
        {
            int aligned = Up(width, 32), log = (unit >> 2) + (unit >> 1 >> (unit >> 2));
            int macro = (x >> 5) + (y >> 5) * (aligned >> 5) << log + 7;
            int micro = (x & 7) + ((y & 6) << 2) << log;
            int offset = macro + ((micro & ~15) << 1) + (micro & 15) + ((y & 8) << 3 + log) + ((y & 1) << 4);
            return ((offset & ~511) << 3) + ((offset & 448) << 2) + (offset & 63) + ((y & 16) << 7) + (((y & 8) >> 2) + (x >> 3) & 3) * 64 >> log;
        }

        public static byte[] DecodeDxt(byte[] data, int w, int h, int pitch, int kind, bool swapped)
        {
            if (swapped) { data = (byte[])data.Clone(); for (int i = 0; i + 1 < data.Length; i += 2) { byte t = data[i]; data[i] = data[i + 1]; data[i + 1] = t; } }
            var p = new byte[w * h * 4];
            int unit = kind == 1 ? 8 : 16;
            var c = new int[4, 4];
            for (int by = 0; by < (h + 3) / 4; by++)
                for (int bx = 0; bx < (w + 3) / 4; bx++)
                {
                    int at = by * (pitch / 4) * unit + bx * unit, color = at + unit - 8;
                    if (color + 8 > data.Length) continue;
                    int c0 = data[color] | data[color + 1] << 8, c1 = data[color + 2] | data[color + 3] << 8;
                    Palette(c0, c1, kind != 1 || c0 > c1, c);
                    uint bits = BitConverter.ToUInt32(data, color + 4);
                    for (int i = 0; i < 16; i++)
                    {
                        int x = bx * 4 + i % 4, y = by * 4 + i / 4;
                        if (x >= w || y >= h) continue;
                        int k = (int)(bits >> i * 2 & 3), o = (y * w + x) * 4, alpha = c[k, 3];
                        if (kind == 3) alpha = (data[at + i / 2] >> i % 2 * 4 & 15) * 17;
                        if (kind == 5) alpha = Alpha(data, at, i);
                        p[o] = (byte)alpha;
                        for (int j = 0; j < 3; j++) p[o + 1 + j] = (byte)c[k, j];
                    }
                }
            return p;
        }

        static int Alpha(byte[] d, int at, int i)
        {
            int a0 = d[at], a1 = d[at + 1];
            ulong bits = 0;
            for (int j = 0; j < 6; j++) bits |= (ulong)d[at + 2 + j] << 8 * j;
            return Step(a0, a1, (int)(bits >> i * 3 & 7));
        }
        static int Step(int a0, int a1, int k)
        {
            if (k == 0) return a0;
            if (k == 1) return a1;
            if (a0 > a1) return ((8 - k) * a0 + (k - 1) * a1) / 7;
            return k == 6 ? 0 : k == 7 ? 255 : ((6 - k) * a0 + (k - 1) * a1) / 5;
        }

        static void Palette(int c0, int c1, bool four, int[,] c)
        {
            for (int i = 0; i < 2; i++)
            {
                int v = i == 0 ? c0 : c1, r = v >> 11, g = v >> 5 & 63, b = v & 31;
                c[i, 0] = r << 3 | r >> 2; c[i, 1] = g << 2 | g >> 4; c[i, 2] = b << 3 | b >> 2;
            }
            for (int j = 0; j < 3; j++)
            {
                c[2, j] = four ? (2 * c[0, j] + c[1, j]) / 3 : (c[0, j] + c[1, j]) / 2;
                c[3, j] = four ? (c[0, j] + 2 * c[1, j]) / 3 : 0;
            }
            c[0, 3] = c[1, 3] = c[2, 3] = 255;
            c[3, 3] = four ? 255 : 0;
        }

        static void EncodeDxt5(byte[] p, byte[] to, int at)
        {
            int lo = 255, hi = 0;
            for (int i = 0; i < 16; i++) { lo = Math.Min(lo, p[i * 4]); hi = Math.Max(hi, p[i * 4]); }
            ulong alpha = 0;
            if (hi > lo)
                for (int i = 0; i < 16; i++)
                {
                    int best = 0, error = 999;
                    for (int k = 0; k < 8; k++) { int e = Math.Abs(Step(hi, lo, k) - p[i * 4]); if (e < error) { error = e; best = k; } }
                    alpha |= (ulong)best << i * 3;
                }

            // The end colors are the extremes along the direction in which the 16 colors differ most.
            double[] mean = new double[3], axis = { 1, 1, 1 };
            for (int i = 0; i < 16; i++) for (int j = 0; j < 3; j++) mean[j] += p[i * 4 + 1 + j] / 16.0;
            var cov = new double[3, 3];
            for (int i = 0; i < 16; i++) for (int a = 0; a < 3; a++) for (int b = 0; b < 3; b++) cov[a, b] += (p[i * 4 + 1 + a] - mean[a]) * (p[i * 4 + 1 + b] - mean[b]);
            for (int round = 0; round < 8; round++)
            {
                var n = new double[3];
                for (int a = 0; a < 3; a++) for (int b = 0; b < 3; b++) n[a] += cov[a, b] * axis[b];
                double m = Math.Max(Math.Abs(n[0]), Math.Max(Math.Abs(n[1]), Math.Abs(n[2])));
                if (m < 1e-6) break;
                for (int a = 0; a < 3; a++) axis[a] = n[a] / m;
            }
            int first = 0, last = 0;
            double min = double.MaxValue, max = double.MinValue;
            for (int i = 0; i < 16; i++)
            {
                double d = 0;
                for (int j = 0; j < 3; j++) d += (p[i * 4 + 1 + j] - mean[j]) * axis[j];
                if (d < min) { min = d; first = i; }
                if (d > max) { max = d; last = i; }
            }
            int c0 = To565(p, last * 4 + 1), c1 = To565(p, first * 4 + 1);
            if (c0 < c1) { int t = c0; c0 = c1; c1 = t; }
            var c = new int[4, 4];
            Palette(c0, c1, true, c);
            uint bits = 0;
            for (int i = 0; i < 16; i++)
            {
                int best = 0, error = int.MaxValue;
                for (int k = 0; k < 4; k++)
                {
                    int e = 0;
                    for (int j = 0; j < 3; j++) { int d = c[k, j] - p[i * 4 + 1 + j]; e += d * d; }
                    if (e < error) { error = e; best = k; }
                }
                bits |= (uint)best << i * 2;
            }
            var block = new byte[16];
            block[0] = (byte)hi; block[1] = (byte)lo;
            for (int j = 0; j < 6; j++) block[2 + j] = (byte)(alpha >> 8 * j);
            BitConverter.GetBytes((ushort)c0).CopyTo(block, 8); BitConverter.GetBytes((ushort)c1).CopyTo(block, 10); BitConverter.GetBytes(bits).CopyTo(block, 12);
            for (int i = 0; i < 16; i += 2) { to[at + i] = block[i + 1]; to[at + i + 1] = block[i]; }
        }

        static int To565(byte[] p, int at) { return (p[at] * 31 + 127) / 255 << 11 | (p[at + 1] * 63 + 127) / 255 << 5 | (p[at + 2] * 31 + 127) / 255; }

        public static Bitmap FromDds(byte[] d)
        {
            int h = BitConverter.ToInt32(d, 12), w = BitConverter.ToInt32(d, 16);
            string four = Encoding.ASCII.GetString(d, 84, 4);
            if (w <= 0 || h <= 0 || w > 8192 || h > 8192) throw new InvalidDataException("The DDS picture is damaged.");
            byte[] data = Be.Part(d, 128, d.Length - 128);
            if (four.StartsWith("DXT")) return FromArgb(DecodeDxt(data, w, h, Up(w, 4), four[3] == '1' ? 1 : four[3] == '5' ? 5 : 3, false), w, h);
            if (BitConverter.ToInt32(d, 88) != 32 || data.Length < w * h * 4) throw new InvalidDataException("This DDS format is not supported.");
            data = Be.Part(data, 0, w * h * 4);
            Flip(data);
            return FromArgb(data, w, h);
        }
    }

    // Aurora's .asset files: icon, banner, cover, slot, background and up to 20 screenshots.
    public class AuroraAsset
    {
        public const int Slots = 25;
        public static readonly string[] Names = new[] { "Icon", "Banner", "Cover", "Slot", "Background" }.Concat(Enumerable.Range(1, 20).Select(i => "Screenshot " + i)).ToArray();
        // Aurora keeps the pictures of one game in four files.
        public static readonly string[] Prefixes = { "GL", "GC", "BK", "SS" };
        public static string PrefixOf(int slot) { return slot < 2 ? "GL" : slot < 4 ? "GC" : slot == 4 ? "BK" : "SS"; }
        public static Size SizeOf(int slot) { return slot == 0 ? new Size(64, 64) : slot == 1 ? new Size(420, 96) : slot == 2 ? new Size(900, 600) : slot == 4 ? new Size(1280, 720) : slot >= 5 ? new Size(1000, 562) : new Size(0, 0); }

        readonly byte[][] headers = new byte[Slots][], videos = new byte[Slots][];

        public AuroraAsset() { }

        public AuroraAsset(byte[] d)
        {
            const int table = 20 + Slots * 64;
            if (d.Length < 2048 || Encoding.ASCII.GetString(d, 0, 4) != "RXEA") throw new InvalidDataException("This is not an Aurora asset file.");
            if (Be.U32(d, 4) != 1) throw new InvalidDataException("This Aurora asset version is not supported.");
            for (int i = 0; i < Slots; i++)
            {
                int e = 20 + i * 64, at = (int)Be.U32(d, e), size = (int)Be.U32(d, e + 4);
                if (size == 0) continue;
                headers[i] = Be.Part(d, e + 12, 52);
                if (at < 0 || size < 0 || 2048L + at + size > d.Length) throw new InvalidDataException("The asset file is damaged.");
                videos[i] = Be.Part(d, 2048 + at, size);
            }
        }

        public bool Has(int slot) { return videos[slot] != null; }
        public bool HasAny(string prefix) { return Enumerable.Range(0, Slots).Any(i => Has(i) && (prefix == null || PrefixOf(i) == prefix)); }
        public Bitmap Get(int slot) { return Has(slot) ? Texture.Decode(headers[slot], videos[slot]) : null; }
        public void Clear(int slot) { headers[slot] = videos[slot] = null; }
        public void Set(int slot, Image image, bool compress)
        {
            Size s = SizeOf(slot);
            if (s.Width == 0 || image.Size == s) { Texture.Encode(image, compress, out headers[slot], out videos[slot]); return; }
            using (var b = new Bitmap(s.Width, s.Height, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(b)) { g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.DrawImage(image, new Rectangle(0, 0, s.Width, s.Height)); }
                Texture.Encode(b, compress, out headers[slot], out videos[slot]);
            }
        }
        public void Take(AuroraAsset other) { for (int i = 0; i < Slots; i++) if (other.Has(i)) { headers[i] = other.headers[i]; videos[i] = other.videos[i]; } }

        // prefix null saves every picture into one file.
        public byte[] Save(string prefix = null)
        {
            var use = Enumerable.Range(0, Slots).Where(i => Has(i) && (prefix == null || PrefixOf(i) == prefix)).ToList();
            var d = new byte[2048 + use.Sum(i => videos[i].Length)];
            Encoding.ASCII.GetBytes("RXEA").CopyTo(d, 0);
            Be.Put32(d, 4, 1);
            Be.Put32(d, 8, (uint)(d.Length - 2048));
            Be.Put32(d, 12, use.Aggregate(0u, (f, i) => f | 1u << i));
            Be.Put32(d, 16, (uint)use.Count(i => i >= 5));
            int at = 0;
            foreach (int i in use)
            {
                Be.Put32(d, 20 + i * 64, (uint)at);
                Be.Put32(d, 24 + i * 64, (uint)videos[i].Length);
                headers[i].CopyTo(d, 32 + i * 64);
                videos[i].CopyTo(d, 2048 + at);
                at += videos[i].Length;
            }
            return d;
        }

        // FreeStyle Dash keeps DDS, PNG or JPG pictures in its own container.
        public static AuroraAsset FromFsd(byte[] d, bool compress)
        {
            if (d.Length < 504 || Encoding.ASCII.GetString(d, 0, 4) != "FSDA" || Be.U32(d, 4) != 1) throw new InvalidDataException("This is not a FreeStyle Dash asset file.");
            var a = new AuroraAsset();
            Action<int, int, int> put = (slot, at, size) => { using (Image i = Picture(Be.Part(d, at, size))) a.Set(slot, i, compress); };
            int shot = 5, single = -1;
            for (int i = 0; i < 10; i++)
            {
                int e = 24 + i * 16, at = (int)Be.U32(d, e + 4), size = (int)Be.U32(d, e + 8);
                if (size <= 0 || at < 0 || (long)at + size > d.Length) continue;
                switch (Be.U32(d, e)) { case 1: put(0, at, size); break; case 2: put(4, at, size); break; case 4: put(1, at, size); break; case 0x80: put(2, at, size); break; case 0x20: single = e; break; }
            }
            for (int i = 0; i < 20; i++)
            {
                int e = 184 + i * 16, at = (int)Be.U32(d, e), size = (int)Be.U32(d, e + 4);
                if (size > 0 && at > 0 && (long)at + size <= d.Length) put(shot++, at, size);
            }
            if (shot == 5 && single > 0) put(5, (int)Be.U32(d, single + 4), (int)Be.U32(d, single + 8));
            return a;
        }

        static Image Picture(byte[] b) { return b.Length > 128 && b[0] == 'D' && b[1] == 'D' && b[2] == 'S' ? Texture.FromDds(b) : Image.FromStream(new MemoryStream(b)); }
    }

    // XZP / XUIZ skin and resource archives.
    public class Xzp
    {
        public class Entry { public string Name { get; set; } public byte[] Data; public string SizeText { get { return Fmt.Size(Data.Length); } } public string Kind { get { return Path.GetExtension(Name).TrimStart('.').ToUpperInvariant(); } } }
        public int Version = 3;
        public List<Entry> Entries = new List<Entry>();

        public static Xzp Load(string path)
        {
            byte[] d = File.ReadAllBytes(path);
            if (d.Length < 22 || Encoding.ASCII.GetString(d, 0, 4) != "XUIZ") throw new InvalidDataException("This is not an XZP archive.");
            var x = new Xzp { Version = (int)Be.U32(d, 4) };
            if (x.Version != 1 && x.Version != 3) throw new InvalidDataException("XZP version " + x.Version + " is not supported.");
            int data = (int)Be.U32(d, 16) + 22, count = Be.U16(d, 20), at = 22;
            for (int i = 0; i < count; i++)
            {
                if (at + 9 > d.Length) throw new InvalidDataException("The archive is damaged.");
                int size = (int)Be.U32(d, at), offset = (int)Be.U32(d, at + 4), length = d[at + 8] * (x.Version == 1 ? 2 : 1);
                if (size < 0 || offset < 0 || at + 9 + length > d.Length || (long)data + offset + size > d.Length) throw new InvalidDataException("The archive is damaged.");
                string name = (x.Version == 1 ? Encoding.BigEndianUnicode : Encoding.UTF8).GetString(d, at + 9, length).Replace('/', '\\').TrimStart('\\');
                x.Entries.Add(new Entry { Name = name, Data = Be.Part(d, data + offset, size) });
                at += 9 + length;
            }
            return x;
        }

        public byte[] Save()
        {
            if (Entries.Count > ushort.MaxValue) throw new InvalidDataException("Too many files for one archive.");
            var table = new MemoryStream();
            var word = new byte[4];
            Action<Stream, uint> put = (s, v) => { Be.Put32(word, 0, v); s.Write(word, 0, 4); };
            long offset = 0;
            Encoding text = Version == 1 ? Encoding.BigEndianUnicode : Encoding.UTF8;
            foreach (Entry e in Entries)
            {
                byte[] name = text.GetBytes(e.Name);
                int length = Version == 1 ? e.Name.Length : name.Length;
                if (length > 255) throw new InvalidDataException("The name is too long: " + e.Name);
                put(table, (uint)e.Data.Length); put(table, (uint)offset);
                table.WriteByte((byte)length); table.Write(name, 0, name.Length);
                offset += e.Data.Length;
            }
            if (22 + table.Length + offset > int.MaxValue) throw new InvalidDataException("The archive is too large.");
            var all = new MemoryStream();
            all.Write(Encoding.ASCII.GetBytes("XUIZ"), 0, 4);
            put(all, (uint)Version); put(all, (uint)(22 + table.Length + offset)); put(all, 0); put(all, (uint)table.Length);
            all.WriteByte((byte)(Entries.Count >> 8)); all.WriteByte((byte)Entries.Count);
            table.WriteTo(all);
            foreach (Entry e in Entries) all.Write(e.Data, 0, e.Data.Length);
            return all.ToArray();
        }

        public static Xzp FromFolder(string folder, int version)
        {
            string root = Path.GetFullPath(folder).TrimEnd('\\');
            return new Xzp { Version = version, Entries = Directory.GetFiles(root, "*", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).Select(f => new Entry { Name = f.Substring(root.Length + 1), Data = File.ReadAllBytes(f) }).ToList() };
        }
    }
}
