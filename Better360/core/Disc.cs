using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using X360.STFS;

namespace Better360
{
    public class DiscNode
    {
        public string Name { get; set; }
        public bool IsFolder { get; set; }
        public long Size { get; set; }
        public uint Sector;
        public DiscNode Parent;
        public List<DiscNode> Children = new List<DiscNode>();
        public string SourceFile;
        internal uint TableSize;
        public string Path { get { return Parent == null || Parent.Parent == null ? Name : Parent.Path + "\\" + Name; } }
        public string SizeText { get { return IsFolder ? "" : Fmt.Size(Size); } }
        public IEnumerable<DiscNode> All { get { return Children.SelectMany(c => new[] { c }.Concat(c.All)); } }

        public static DiscNode FromFolder(string folder)
        {
            var root = new DiscNode { Name = "", IsFolder = true };
            Fill(root, folder);
            return root;
        }
        static void Fill(DiscNode n, string folder)
        {
            foreach (FileSystemInfo e in new DirectoryInfo(folder).GetFileSystemInfos())
            {
                if (e.Name.Length > 255 || e.Name.Any(c => c > 255)) throw new InvalidDataException("'" + e.Name + "' cannot be stored on an Xbox disc.");
                var file = e as FileInfo;
                if (file != null && file.Length > uint.MaxValue) throw new InvalidDataException("'" + e.Name + "' is larger than 4 GB.");
                var c1 = new DiscNode { Name = e.Name, IsFolder = file == null, Size = file == null ? 0 : file.Length, Parent = n, SourceFile = file == null ? null : e.FullName };
                n.Children.Add(c1);
                if (file == null) Fill(c1, e.FullName);
            }
        }
    }

    // Reads the game partition of an Xbox or Xbox 360 image, or of a GOD game package.
    public class Disc : IDisposable
    {
        public const int Sector = 0x800;
        static readonly byte[] Magic = Encoding.ASCII.GetBytes("MICROSOFT*XBOX*MEDIA");
        static readonly KeyValuePair<long, string>[] Layouts = {
            new KeyValuePair<long, string>(0, "Game partition only"), new KeyValuePair<long, string>(0x02080000, "XGD3"), new KeyValuePair<long, string>(0x0FD90000, "XGD2"), new KeyValuePair<long, string>(0x89D80000, "XGD2 (hybrid)"), new KeyValuePair<long, string>(0x18300000, "Xbox original (XGD1)") };

        public readonly Stream Image;
        public readonly long Start;             // sector 0 of the game partition
        public readonly string Layout;
        public readonly DiscNode Root = new DiscNode { Name = "", IsFolder = true };

        public Disc(string path) : this(OpenImage(path)) { }

        static Stream OpenImage(string path)
        {
            var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            byte[] start = new byte[4];
            f.Read(start, 0, 4);
            f.Position = 0;
            if (!PkgHeader.IsPackage(start)) return f;
            f.Dispose();
            return new GodStream(path);
        }

        public Disc(Stream image)
        {
            Image = image;
            try
            {
                var god = image as GodStream;
                byte[] volume = null;
                if (god != null && god.HeaderFirst) { Start = -god.Skipped; Layout = "GOD game"; volume = Be.ReadAt(image, 0, Sector); }
                else
                    foreach (var l in Layouts)
                    {
                        if (l.Key + 0x10800 > image.Length) continue;
                        byte[] v = Be.ReadAt(image, l.Key + 0x10000, Sector);
                        if (!v.Take(20).SequenceEqual(Magic)) continue;
                        volume = v; Start = l.Key; Layout = god != null ? "GOD game" : l.Value;
                        break;
                    }
                if (volume == null) throw new InvalidDataException("This file is not an Xbox game disc. Choose an ISO of an Xbox 360 or original Xbox game, or the main file of a GOD game. If it is packed (.zip, .rar, .7z), unpack it first.");
                ReadFolder(Root, BitConverter.ToUInt32(volume, 20), BitConverter.ToUInt32(volume, 24), new HashSet<uint>());
            }
            catch { image.Dispose(); throw; }
        }

        void ReadFolder(DiscNode folder, uint sector, uint size, HashSet<uint> seen)
        {
            if (size == 0) return;
            if (size > 0x4000000 || !seen.Add(sector)) throw new InvalidDataException("The disc's file table is damaged.");
            byte[] t = Be.ReadAt(Image, Start + (long)sector * Sector, (int)size);
            var visited = new HashSet<int>();
            var open = new Stack<int>();
            open.Push(0);
            while (open.Count > 0)
            {
                int at = open.Pop();
                if (at + 14 > t.Length || !visited.Add(at)) continue;
                int left = BitConverter.ToUInt16(t, at), right = BitConverter.ToUInt16(t, at + 2), length = t[at + 13];
                if (left == 0xFFFF && right == 0xFFFF && length == 0xFF) continue;      // padding: an empty folder
                if (left != 0 && left != 0xFFFF) open.Push(left * 4);
                if (right != 0 && right != 0xFFFF) open.Push(right * 4);
                if (at + 14 + length > t.Length || length == 0) continue;
                var n = new DiscNode { Name = Encoding.GetEncoding(1252).GetString(t, at + 14, length), IsFolder = (t[at + 12] & 0x10) != 0, Sector = BitConverter.ToUInt32(t, at + 4), Size = BitConverter.ToUInt32(t, at + 8), Parent = folder };
                folder.Children.Add(n);
                if (n.IsFolder) { uint bytes = (uint)n.Size; n.Size = 0; ReadFolder(n, n.Sector, bytes, seen); }
            }
            folder.Children = folder.Children.OrderBy(c => !c.IsFolder).ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public DiscNode Find(string name) { return Root.Children.FirstOrDefault(c => !c.IsFolder && c.Name.Equals(name, StringComparison.OrdinalIgnoreCase)); }

        public byte[] Read(DiscNode n, int max = int.MaxValue) { return Be.ReadAt(Image, Start + (long)n.Sector * Sector, (int)Math.Min(n.Size, max)); }

        public void Copy(DiscNode n, Stream to, Action<long> progress)
        {
            if (n.SourceFile != null) { using (var f = File.OpenRead(n.SourceFile)) Pump(f, to, f.Length, progress); return; }
            if (n.Size == 0) return;
            Image.Position = Start + (long)n.Sector * Sector;
            Pump(Image, to, n.Size, progress);
        }

        internal static void Pump(Stream from, Stream to, long count, Action<long> progress)
        {
            var b = new byte[1 << 20];
            while (count > 0)
            {
                int n = (int)Math.Min(count, b.Length);
                Be.ReadFully(from, b, n);
                to.Write(b, 0, n);
                count -= n;
                progress(n);
            }
        }

        public void Extract(IEnumerable<DiscNode> nodes, string folder, bool skipSystemUpdate, Job job)
        {
            var files = nodes.SelectMany(n => new[] { n }.Concat(n.All)).Distinct().Where(n => !skipSystemUpdate || !(n.Path + "\\").StartsWith("$SystemUpdate\\", StringComparison.OrdinalIgnoreCase)).ToList();
            long total = Math.Max(1, files.Sum(n => n.Size)), done = 0;
            Files.NeedSpace(folder, total);
            foreach (DiscNode n in files)
            {
                string path = Files.Inside(folder, n.Path);
                if (n.IsFolder) { Directory.CreateDirectory(path); continue; }
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                job.Report("Unpacking " + n.Path, (double)done / total);
                bool complete = false;
                try
                {
                    using (var f = File.Create(path)) Copy(n, f, c => { done += c; job.Report(null, (double)done / total); });
                    complete = true;
                }
                finally { if (!complete) File.Delete(path); }
            }
        }

        // Replaces a file in the image with one of the same size.
        public static void Inject(string image, DiscNode n, long start, string file)
        {
            if (new FileInfo(file).Length != n.Size) throw new InvalidDataException("The new file must be exactly " + n.Size.ToString("N0") + " bytes, like the old one.");
            using (var from = File.OpenRead(file))
            using (var to = new FileStream(image, FileMode.Open, FileAccess.Write)) { to.Position = start + (long)n.Sector * Sector; from.CopyTo(to); }
        }

        public void Dispose() { Image.Dispose(); }

        // ---- writing ----

        // Lays out the files again without any padding and writes a fresh image. source is null when the files come from a folder.
        public static void Write(DiscNode root, Disc source, string path, Job job)
        {
            uint next = 0x21 + 0xF;        // the first 48 sectors: system area, volume descriptor, room
            Action<DiscNode> tables = null, files = null;
            Func<long, uint> sectors = n => (uint)((n + Sector - 1) / Sector);
            var places = new Dictionary<DiscNode, uint>();
            tables = n =>
            {
                n.TableSize = (uint)TableBytes(n, places, false).Length;
                places[n] = n.Children.Count == 0 ? 0 : next;
                next += sectors(n.TableSize);
                foreach (DiscNode c in n.Children.Where(c => c.IsFolder)) tables(c);
            };
            files = n =>
            {
                foreach (DiscNode c in n.Children.Where(c => !c.IsFolder)) { places[c] = c.Size == 0 ? 0 : next; next += sectors(c.Size); }
                foreach (DiscNode c in n.Children.Where(c => c.IsFolder)) files(c);
            };
            tables(root);
            files(root);
            long length = ((long)next + 31) / 32 * 32 * Sector, done = 0;   // whole 64 KB
            Files.NeedSpace(path, length);
            bool complete = false;
            try
            {
                using (var f = new FileStream(path, FileMode.Create, FileAccess.ReadWrite))
                {
                    f.SetLength(length);
                    var v = new byte[Sector];
                    Magic.CopyTo(v, 0);
                    BitConverter.GetBytes(places[root]).CopyTo(v, 20);
                    BitConverter.GetBytes(root.TableSize).CopyTo(v, 24);
                    BitConverter.GetBytes(DateTime.UtcNow.ToFileTimeUtc()).CopyTo(v, 28);
                    Magic.CopyTo(v, 0x7EC);
                    f.Position = 0x10000;
                    f.Write(v, 0, v.Length);
                    IsoStub(f, length);
                    foreach (DiscNode n in new[] { root }.Concat(root.All))
                    {
                        if (places[n] == 0) continue;
                        f.Position = (long)places[n] * Sector;
                        if (n.IsFolder) { byte[] t = TableBytes(n, places, true); f.Write(t, 0, t.Length); continue; }
                        job.Report("Writing " + n.Path, (double)done / length);
                        if (n.SourceFile != null) using (var s = File.OpenRead(n.SourceFile)) Pump(s, f, n.Size, c => { done += c; job.Report(null, (double)done / length); });
                        else source.Copy(n, f, c => { done += c; job.Report(null, (double)done / length); });
                    }
                }
                complete = true;
            }
            finally { if (!complete) File.Delete(path); }
        }

        // A small ISO 9660 descriptor, so ordinary burning programs accept the image.
        static void IsoStub(Stream f, long length)
        {
            var d = new byte[Sector];
            d[0] = 1; Encoding.ASCII.GetBytes("CD001").CopyTo(d, 1); d[6] = 1;
            for (int i = 8; i < 72; i++) d[i] = 32;
            uint sectors = (uint)(length / Sector);
            BitConverter.GetBytes(sectors).CopyTo(d, 80);
            Be.Put32(d, 84, sectors);
            d[120] = 1; d[123] = 1; d[124] = 1; d[127] = 1; d[129] = 8; d[130] = 8;
            for (int i = 190; i < 813; i++) d[i] = 32;
            for (int at = 813; at < 881; at += 17) for (int i = 0; i < 16; i++) d[at + i] = 48;
            d[881] = 1;
            f.Position = 0x8000;
            f.Write(d, 0, d.Length);
            var end = new byte[] { 255, 67, 68, 48, 48, 49, 1 };
            f.Write(end, 0, end.Length);
        }

        // Your Xbox searches a folder as a binary tree, so the entries are written as a balanced one.
        static byte[] TableBytes(DiscNode folder, Dictionary<DiscNode, uint> places, bool real)
        {
            DiscNode[] sorted = folder.Children.OrderBy(c => c.Name.ToUpperInvariant(), StringComparer.Ordinal).ToArray();
            if (sorted.Length == 0) return new byte[0];
            for (int i = 1; i < sorted.Length; i++) if (sorted[i].Name.Equals(sorted[i - 1].Name, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Two files are named '" + sorted[i].Name + "'.");
            var order = new List<DiscNode>();
            var kids = new Dictionary<DiscNode, DiscNode[]>();
            Func<int, int, DiscNode> tree = null;
            tree = (lo, hi) =>
            {
                if (lo > hi) return null;
                int mid = (lo + hi) / 2;
                DiscNode n = sorted[mid];
                order.Add(n);
                kids[n] = new[] { tree(lo, mid - 1), tree(mid + 1, hi) };
                return n;
            };
            tree(0, sorted.Length - 1);
            var offsets = new Dictionary<DiscNode, int>();
            int at = 0;
            foreach (DiscNode n in order)
            {
                int size = (14 + n.Name.Length + 3) / 4 * 4;
                if (at / Sector != (at + size - 1) / Sector) at = (at / Sector + 1) * Sector;       // an entry may not cross a sector
                offsets[n] = at;
                at += size;
            }
            if (at > 0xFFFF * 4) throw new InvalidDataException("The folder '" + folder.Name + "' holds too many files.");
            var t = Enumerable.Repeat((byte)0xFF, (at + Sector - 1) / Sector * Sector).ToArray();
            foreach (DiscNode n in order)
            {
                int o = offsets[n];
                for (int i = 0; i < 2; i++) BitConverter.GetBytes((ushort)(kids[n][i] == null ? 0 : offsets[kids[n][i]] / 4)).CopyTo(t, o + i * 2);
                BitConverter.GetBytes(real ? places[n] : 0).CopyTo(t, o + 4);
                BitConverter.GetBytes((uint)(n.IsFolder ? n.TableSize : n.Size)).CopyTo(t, o + 8);
                t[o + 12] = (byte)(n.IsFolder ? 0x10 : 0x20);
                t[o + 13] = (byte)n.Name.Length;
                Encoding.GetEncoding(1252).GetBytes(n.Name).CopyTo(t, o + 14);
            }
            return t;
        }

        public static void Rebuild(string from, string to, Job job) { using (var d = new Disc(from)) Write(d.Root, d, to, job); }

        // Copies the game partition; the result works in every tool. A game on demand becomes a normal image this way.
        public void SaveImage(string path, Job job)
        {
            var god = Image as GodStream;
            long lead = god != null && god.HeaderFirst ? god.Skipped : 0, from = lead > 0 ? 0 : Start, count = Image.Length - from, done = 0;
            Files.NeedSpace(path, lead + count);
            bool complete = false;
            try
            {
                using (var f = File.Create(path))
                {
                    f.Position = lead;
                    Image.Position = from;
                    Pump(Image, f, count, c => { done += c; job.Report("Writing " + Path.GetFileName(path), (double)done / count); });
                    if (lead > 0)
                    {
                        byte[] v = Be.ReadAt(Image, 0, Sector);
                        f.Position = 0x10000;
                        f.Write(v, 0, v.Length);
                    }
                }
                complete = true;
            }
            finally { if (!complete) File.Delete(path); }
        }

        // Bytes from the start of the game partition to the end of the last file.
        public long UsedLength { get { return Math.Max(0x10800, new[] { Root }.Concat(Root.All).Where(n => !n.IsFolder && n.Size > 0).Select(n => ((long)n.Sector * Sector + n.Size + Sector - 1) / Sector * Sector).DefaultIfEmpty(0).Max()); } }
    }

    // The data files of a GOD game package as one stream, without the hash blocks between the data.
    public class GodStream : Stream
    {
        const int Block = 0x1000, Data = 0xCC, Subs = 0xCB, PerFile = Data * Subs;     // 204 data blocks behind each table, 203 tables per file
        public readonly PkgHeader Header;
        public readonly bool HeaderFirst;       // Microsoft's own layout: the volume descriptor comes first and the sectors in front of the data are left out
        public readonly long Skipped;
        readonly FileStream[] files;
        readonly long length;
        long position;

        public static string DataFolder(string path) { return path + ".data"; }

        public GodStream(string path)
        {
            Header = PkgHeader.Read(path);
            if (!Header.IsSvod) throw new InvalidDataException("This package holds no disc. Open it with the Package editor.");
            string folder = DataFolder(path);
            if (!Directory.Exists(folder)) throw new InvalidDataException("The data folder is missing:\n" + folder);
            string[] names = Directory.GetFiles(folder, "Data*").OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToArray();
            for (int i = 0; i < names.Length; i++) if (!Path.GetFileName(names[i]).Equals("Data" + i.ToString("0000"), StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Data" + i.ToString("0000") + " is missing from " + folder);
            if (names.Length == 0) throw new InvalidDataException("The data folder is empty:\n" + folder);
            files = names.Select(f => new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.Read)).ToArray();
            long last = files[files.Length - 1].Length / Block - 1;
            length = ((files.Length - 1) * (long)PerFile + Math.Max(0, last - (last + Data) / (Data + 1))) * Block;
            HeaderFirst = length > 20 && Encoding.ASCII.GetString(Be.ReadAt(this, 0, 20)) == "MICROSOFT*XBOX*MEDIA";
            Skipped = HeaderFirst ? (long)Be.Le24(Header.Raw, 0x395) * Block : 0;
        }

        public override int Read(byte[] into, int at, int count)
        {
            int done = 0;
            while (count > 0 && position < length)
            {
                long block = position / Block;
                int inner = (int)(position % Block), take = (int)Math.Min(Math.Min(count, Block - inner), length - position), inFile = (int)(block % PerFile);
                FileStream f = files[block / PerFile];
                f.Position = (long)(inFile + 2 + inFile / Data) * Block + inner;
                int n = f.Read(into, at, take);
                if (n <= 0) break;
                position += n; at += n; count -= n; done += n;
            }
            return done;
        }

        public override long Length { get { return length; } }
        public override long Position { get { return position; } set { position = value; } }
        public override bool CanRead { get { return true; } }
        public override bool CanSeek { get { return true; } }
        public override bool CanWrite { get { return false; } }
        public override void Flush() { }
        public override long Seek(long to, SeekOrigin from) { return position = from == SeekOrigin.Begin ? to : from == SeekOrigin.Current ? position + to : length + to; }
        public override void SetLength(long x) { throw new NotSupportedException(); }
        public override void Write(byte[] x, int y, int z) { throw new NotSupportedException(); }
        protected override void Dispose(bool on) { if (on && files != null) foreach (var f in files) f.Dispose(); base.Dispose(on); }

        // Checks all hash tables. Returns the number of wrong ones; with fix they are written again, together with the header.
        public static int Verify(string path, bool fix, RSAParams keys, Job job)
        {
            PkgHeader h = PkgHeader.Read(path);
            string[] names = Directory.GetFiles(DataFolder(path), "Data*").OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToArray();
            int bad = 0;
            byte[] after = null;        // hash of the master table of the next file
            using (var sha = SHA1.Create())
            {
                for (int i = names.Length - 1; i >= 0; i--)
                {
                    using (var f = new FileStream(names[i], FileMode.Open, fix ? FileAccess.ReadWrite : FileAccess.Read))
                    {
                        var master = new byte[Block];
                        byte[] oldMaster = Be.ReadAt(f, 0, Block);
                        for (int s = 0; s < Subs && Block + (long)s * (Data + 1) * Block < f.Length; s++)
                        {
                            job.Report("Checking " + Path.GetFileName(names[i]), (names.Length - 1 - i + (double)s / Subs) / names.Length);
                            long at = Block + (long)s * (Data + 1) * Block;
                            var table = new byte[Block];
                            byte[] all = Be.ReadAt(f, at, (int)Math.Min((Data + 1) * Block, f.Length - at));
                            for (int d = 1; d * Block < all.Length; d++) sha.ComputeHash(all, d * Block, Block).CopyTo(table, (d - 1) * 20);
                            if (!table.SequenceEqual(all.Take(Block))) { bad++; if (fix) { f.Position = at; f.Write(table, 0, Block); } }
                            sha.ComputeHash(table).CopyTo(master, s * 20);
                        }
                        if (after != null) after.CopyTo(master, Subs * 20);
                        if (!master.SequenceEqual(oldMaster)) { bad++; if (fix) { f.Position = 0; f.Write(master, 0, Block); } }
                        after = sha.ComputeHash(master);
                    }
                }
            }
            if (!after.SequenceEqual(Be.Part(h.Raw, 0x37D, 20))) bad++;
            if (!h.HashValid) bad++;
            if (fix) { after.CopyTo(h.Raw, 0x37D); h.Seal(keys); h.WriteTo(path); }
            return bad;
        }

        // Writes a GOD game package. count: bytes of the game partition to keep.
        public static string Create(Disc disc, long count, GameInfo info, string folder, Job job)
        {
            uint type = info.IsOriginalXbox ? 0x5000u : 0x7000u;
            string name;
            using (var sha = SHA1.Create())
            {
                var id = new MemoryStream();
                var w = new BinaryWriter(id);
                w.Write(info.TitleID); w.Write(info.MediaID); w.Write((byte)info.Disc); w.Write((byte)info.DiscCount);
                name = Be.Hex(sha.ComputeHash(id.ToArray())).Substring(0, 20);
            }
            string target = Path.Combine(folder, info.TitleID, type.ToString("X8"), name), data = DataFolder(target);
            if (Directory.Exists(data)) throw new IOException("This game was already converted:\n" + data);
            long blocks = (count + Block - 1) / Block;
            int parts = (int)((blocks + PerFile - 1) / PerFile);
            Files.NeedSpace(folder, blocks * Block + parts * (Subs + 1L) * Block);
            Directory.CreateDirectory(data);
            bool complete = false;
            try
            {
                var masters = new byte[parts][];
                long size = 0, done = 0;
                using (var sha = SHA1.Create())
                {
                    disc.Image.Position = disc.Start;
                    for (int p = 0; p < parts; p++)
                        using (var f = File.Create(Path.Combine(data, "Data" + p.ToString("0000"))))
                        {
                            masters[p] = new byte[Block];
                            f.Write(masters[p], 0, Block);
                            for (int s = 0; s < Subs && done < blocks; s++)
                            {
                                job.Report("Writing part " + (p + 1) + " of " + parts, (double)done / blocks);
                                int n = (int)Math.Min(Data, blocks - done);
                                var all = new byte[(n + 1) * Block];
                                long left = Math.Min((long)n * Block, disc.Image.Length - disc.Image.Position);
                                for (int at = Block; left > 0; ) { int got = disc.Image.Read(all, at, (int)left); if (got <= 0) throw new EndOfStreamException("The image ends too early."); at += got; left -= got; }
                                for (int d = 0; d < n; d++) sha.ComputeHash(all, (d + 1) * Block, Block).CopyTo(all, d * 20);
                                sha.ComputeHash(all, 0, Block).CopyTo(masters[p], s * 20);
                                f.Write(all, 0, all.Length);
                                done += n;
                            }
                            size += f.Length;
                        }
                    byte[] after = null;
                    for (int p = parts - 1; p >= 0; p--)
                    {
                        if (after != null) after.CopyTo(masters[p], Subs * 20);
                        using (var f = File.OpenWrite(Path.Combine(data, "Data" + p.ToString("0000")))) f.Write(masters[p], 0, Block);
                        after = sha.ComputeHash(masters[p]);
                    }
                    PkgHeader h = PkgHeader.Blank(false);
                    h.Raw[0x1711] = 0;                                                      // games are not tied to a transfer rule
                    new byte[] { 0x24, 5, 5, 0x11 }.CopyTo(h.Raw, 0x379);                  // volume descriptor for data in separate files
                    Be.Put32(h.Raw, 0x3A9, 1);
                    h.TitleID = info.TitleID; h.MediaID = info.MediaID;
                    h.SetName(info.Name, 0); h.Game = info.Name;
                    h.Raw[0x364] = info.Platform; h.Raw[0x365] = info.ExecutableType; h.Disc = info.Disc; h.DiscCount = info.DiscCount;
                    if (info.Picture != null && info.Picture.Length <= 0x3D00) { h.SetPicture(0, info.Picture); h.SetPicture(1, info.Picture); }
                    after.CopyTo(h.Raw, 0x37D);
                    h.Raw[0x391] = 0;
                    h.Raw[0x392] = (byte)(blocks >> 16); h.Raw[0x393] = (byte)(blocks >> 8); h.Raw[0x394] = (byte)blocks;
                    h.Raw[0x395] = h.Raw[0x396] = 0;
                    BitConverter.GetBytes(parts).CopyTo(h.Raw, 0x3A0);
                    Be.Put32(h.Raw, 0x3A4, (uint)(size / 256));
                    h.Type = type;
                    h.Raw[0x35B] = h.Raw[0x35F] = 0;
                    h.Seal(null);
                    File.WriteAllBytes(target, h.Raw);
                }
                complete = true;
                return target;
            }
            finally { if (!complete) Directory.Delete(data, true); }
        }
    }

    // What a game says about itself in default.xex or default.xbe.
    public class GameInfo
    {
        public string Name = "", TitleID = "00000000", MediaID = "00000000", Region = "", Version = "", BaseVersion = "", OriginalName = "";
        public int Disc = 1, DiscCount = 1;
        public byte Platform, ExecutableType;
        public bool IsOriginalXbox;
        public byte[] Picture;

        public static GameInfo Read(Disc disc, string xexTool)
        {
            DiscNode xex = disc.Find("default.xex"), xbe = disc.Find("default.xbe");
            if (xex == null && xbe == null) throw new InvalidDataException("There is no default.xex or default.xbe on this disc.");
            return Read(disc.Read(xex ?? xbe), xexTool);
        }

        public static GameInfo Read(byte[] exe, string xexTool)
        {
            string magic = exe.Length < 0x200 ? "" : Encoding.ASCII.GetString(exe, 0, 4);
            if (magic == "XBEH") return Xbe(exe);
            if (magic != "XEX2") throw new InvalidDataException("This is not an Xbox 360 or Xbox program (.xex or .xbe).");
            var g = new GameInfo();
            int count = (int)Be.U32(exe, 0x14), security = (int)Be.U32(exe, 0x10);
            for (int i = 0; i < count && 0x20 + i * 8 <= exe.Length; i++)
            {
                uint key = Be.U32(exe, 0x18 + i * 8); int at = (int)Be.U32(exe, 0x1C + i * 8);
                if (key == 0x40006 && at > 0 && at + 20 <= exe.Length)
                {
                    g.MediaID = Be.Hex(Be.Part(exe, at, 4)); g.Version = Ver(Be.U32(exe, at + 4)); g.BaseVersion = Ver(Be.U32(exe, at + 8)); g.TitleID = Be.Hex(Be.Part(exe, at + 12, 4));
                    g.Platform = exe[at + 16]; g.ExecutableType = exe[at + 17]; g.Disc = Math.Max(1, (int)exe[at + 18]); g.DiscCount = Math.Max(1, (int)exe[at + 19]);
                }
                if (key == 0x183FF && at > 0 && at + 8 < exe.Length)
                    g.OriginalName = Encoding.ASCII.GetString(exe, at + 4, (int)Math.Min(Math.Max(4, Be.U32(exe, at)) - 4, (uint)(exe.Length - at - 4))).TrimEnd('\0');
            }
            if (security > 0 && security + 0x17C <= exe.Length) g.Region = RegionName(Be.U32(exe, security + 0x178));
            if (g.TitleID != "00000000" && File.Exists(xexTool)) g.ReadTitle(exe, xexTool);
            return g;
        }

        static string Ver(uint v) { return (v >> 28) + "." + (v >> 24 & 15) + "." + (v >> 8 & 0xFFFF) + "." + (v & 0xFF); }

        static string RegionName(uint r)
        {
            if (r == 0xFFFFFFFF) return "Region free";
            var list = new List<string>();
            if ((r & 0xFF) != 0) list.Add("NTSC/U");
            if ((r & 0x100) != 0) list.Add("NTSC/J (Japan)");
            if ((r & 0x200) != 0) list.Add("NTSC/J (China)");
            if ((r & 0xFC00) != 0) list.Add("NTSC/J (other)");
            if ((r & 0x10000) != 0) list.Add("PAL (Australia)");
            if ((r & 0xFE0000) != 0) list.Add("PAL (Europe)");
            return list.Count == 0 ? r.ToString("X8") : string.Join(", ", list);
        }

        // Name and picture sit in a resource of the compressed program. XexTool unpacks it.
        void ReadTitle(byte[] exe, string xexTool)
        {
            string temp = Path.Combine(Path.GetTempPath(), "Better360-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            try
            {
                File.WriteAllBytes(Path.Combine(temp, "default.xex"), exe);
                using (Process p = Process.Start(new ProcessStartInfo(xexTool, "-d . default.xex") { WorkingDirectory = temp, UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true }))
                    if (!p.WaitForExit(60000)) p.Kill();
                string res = Path.Combine(temp, TitleID);
                if (!File.Exists(res)) return;
                var x = new Xdbf(File.ReadAllBytes(res));
                Name = x.Title ?? "";
                Picture = x.Get(2, 0x8000);
            }
            catch (System.ComponentModel.Win32Exception) { }
            finally { try { Directory.Delete(temp, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        }

        static GameInfo Xbe(byte[] b)
        {
            uint start = BitConverter.ToUInt32(b, 0x104);
            int cert = (int)(BitConverter.ToUInt32(b, 0x118) - start);
            if (cert < 0 || cert + 0xB0 > b.Length) throw new InvalidDataException("default.xbe is damaged.");
            var g = new GameInfo { IsOriginalXbox = true, TitleID = BitConverter.ToUInt32(b, cert + 8).ToString("X8"), Name = Encoding.Unicode.GetString(b, cert + 12, 80).Split('\0')[0].Trim() };
            uint region = BitConverter.ToUInt32(b, cert + 0xA0);
            g.Region = string.Join(", ", new[] { (region & 1) != 0 ? "NTSC/U" : null, (region & 2) != 0 ? "NTSC/J" : null, (region & 4) != 0 ? "PAL" : null }.Where(s => s != null));
            g.Disc = Math.Max(1, (int)BitConverter.ToUInt32(b, cert + 0xA8));
            int count = (int)BitConverter.ToUInt32(b, 0x11C), headers = (int)(BitConverter.ToUInt32(b, 0x120) - start);
            foreach (string wanted in new[] { "$$XSIMAGE", "$$XTIMAGE" })
                for (int i = 0; i < count && g.Picture == null; i++)
                {
                    int h = headers + i * 0x38;
                    if (h < 0 || h + 0x38 > b.Length) break;
                    int name = (int)(BitConverter.ToUInt32(b, h + 0x14) - start), raw = (int)BitConverter.ToUInt32(b, h + 0xC), size = (int)BitConverter.ToUInt32(b, h + 0x10);
                    if (name < 0 || name + wanted.Length > b.Length || Encoding.ASCII.GetString(b, name, wanted.Length) != wanted || raw < 0 || size < 0 || (long)raw + size > b.Length) continue;
                    g.Picture = Xpr(Be.Part(b, raw, size));
                }
            return g;
        }

        // XPR0 texture; only the DXT1 kind that game icons use.
        static byte[] Xpr(byte[] x)
        {
            if (x.Length < 0x20 || Encoding.ASCII.GetString(x, 0, 4) != "XPR0" || x[0x19] != 0x0C) return null;
            int at = (int)BitConverter.ToUInt32(x, 8), side = 1 << (x[0x1A] >> 4);
            if (side < 4 || side > 512 || at + side * side / 2 > x.Length) return null;
            using (Bitmap full = Texture.FromArgb(Texture.DecodeDxt(Be.Part(x, at, side * side / 2), side, side, side, 1, false), side, side))
            using (var small = new Bitmap(full, 64, 64))
            {
                var m = new MemoryStream();
                small.Save(m, ImageFormat.Png);
                return m.ToArray();
            }
        }
    }

    // The game database inside a program: names, pictures, achievements.
    public class Xdbf
    {
        readonly byte[] d;
        readonly int data, count;
        public Xdbf(byte[] file)
        {
            d = file;
            if (d.Length < 24 || Encoding.ASCII.GetString(d, 0, 4) != "XDBF") throw new InvalidDataException("No game database found.");
            count = (int)Be.U32(d, 12);
            data = 24 + (int)Be.U32(d, 8) * 18 + (int)Be.U32(d, 16) * 8;
        }
        public byte[] Get(int space, ulong id)
        {
            for (int i = 0; i < count; i++)
            {
                int e = 24 + i * 18;
                if (Be.U16(d, e) == space && Be.U64(d, e + 2) == id) return Be.Part(d, data + (int)Be.U32(d, e + 10), (int)Be.U32(d, e + 14));
            }
            return null;
        }
        public string Title
        {
            get
            {
                for (ulong language = 1; language < 13; language++)
                {
                    byte[] s = Get(3, language);
                    if (s == null || s.Length < 14) continue;
                    for (int at = 14, i = 0; i < Be.U16(s, 12) && at + 4 <= s.Length; i++)
                    {
                        int id = Be.U16(s, at), length = Be.U16(s, at + 2);
                        if (id == 0x8000) return Encoding.UTF8.GetString(s, at + 4, length);
                        at += 4 + length;
                    }
                }
                return null;
            }
        }
    }
}
