using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using X360.Security.Cryptography;
using X360.STFS;

namespace Better360
{
    // Big-endian helpers; the 360 stores nearly everything that way.
    public static class Be
    {
        public static uint U32(byte[] b, int at) { return (uint)(b[at] << 24 | b[at + 1] << 16 | b[at + 2] << 8 | b[at + 3]); }
        public static int U16(byte[] b, int at) { return b[at] << 8 | b[at + 1]; }
        public static ulong U64(byte[] b, int at) { return (ulong)U32(b, at) << 32 | U32(b, at + 4); }
        public static void Put32(byte[] b, int at, uint v) { for (int i = 0; i < 4; i++) b[at + i] = (byte)(v >> (24 - 8 * i)); }
        public static void Put16(byte[] b, int at, int v) { b[at] = (byte)(v >> 8); b[at + 1] = (byte)v; }
        public static void Put64(byte[] b, int at, ulong v) { Put32(b, at, (uint)(v >> 32)); Put32(b, at + 4, (uint)v); }
        public static int Le24(byte[] b, int at) { return b[at] | b[at + 1] << 8 | b[at + 2] << 16; }
        public static void PutLe24(byte[] b, int at, int v) { for (int i = 0; i < 3; i++) b[at + i] = (byte)(v >> (8 * i)); }
        public static string Hex(byte[] b) { return b == null ? "" : BitConverter.ToString(b).Replace("-", ""); }
        public static byte[] Hex(string s)
        {
            if (s.Length % 2 != 0 || !s.All(Uri.IsHexDigit)) throw new FormatException("'" + s + "' is not a hexadecimal value.");
            return Enumerable.Range(0, s.Length / 2).Select(i => Convert.ToByte(s.Substring(i * 2, 2), 16)).ToArray();
        }
        public static byte[] Part(byte[] b, int at, int n) { var r = new byte[n]; Array.Copy(b, at, r, 0, n); return r; }

        public static void ReadFully(Stream s, byte[] into, int count)
        {
            for (int at = 0; at < count; )
            {
                int n = s.Read(into, at, count - at);
                if (n <= 0) throw new EndOfStreamException("The file ends too early. It may be damaged or incomplete.");
                at += n;
            }
        }
        public static byte[] ReadAt(Stream s, long at, int count)
        {
            if (count < 0 || at < 0 || at + count > s.Length) throw new EndOfStreamException("The file ends too early. It may be damaged or incomplete.");
            var b = new byte[count];
            s.Position = at;
            ReadFully(s, b, count);
            return b;
        }
    }

    public static class ContentTypes
    {
        public static readonly Dictionary<uint, string> Names = new Dictionary<uint, string> {
            { 0x1, "Saved game" }, { 0x2, "Downloadable content" }, { 0x3, "Publisher data" }, { 0x1000, "Xbox 360 title" }, { 0x4000, "Installed game" },
            { 0x5000, "Xbox original game" }, { 0x7000, "GOD game" }, { 0x9000, "Avatar item" }, { 0x10000, "Gamer profile" }, { 0x20000, "Gamer picture" },
            { 0x30000, "Theme" }, { 0x40000, "Cache file" }, { 0x50000, "Storage download" }, { 0x60000, "Xbox saved game" }, { 0x70000, "Xbox download" },
            { 0x80000, "Game demo" }, { 0x90000, "Video" }, { 0xA0000, "Game title" }, { 0xB0000, "Title update" }, { 0xC0000, "Game trailer" }, { 0xD0000, "Arcade game" },
            { 0xE0000, "XNA" }, { 0xF0000, "License store" }, { 0x100000, "Movie" }, { 0x200000, "TV" }, { 0x300000, "Music video" }, { 0x400000, "Game video" },
            { 0x500000, "Podcast video" }, { 0x600000, "Viral video" }, { 0x2000, "IPTV pause buffer" }, { 0x3000, "XNA community" }, { 0x6000, "Social title" }, { 0x8000, "System pack" } };
        public static string Name(uint type) { string n; return Names.TryGetValue(type, out n) ? n : "Unknown (" + type.ToString("X8") + ")"; }
    }

    // The first bytes of every CON, LIVE or PIRS package. Edits change only the field itself, so data this app does not know survives.
    public class PkgHeader
    {
        public readonly byte[] Raw;

        public PkgHeader(byte[] raw) { Raw = raw; }

        public static bool IsPackage(byte[] b) { string m = b.Length < 4 ? "" : Encoding.ASCII.GetString(b, 0, 4); return m == "CON " || m == "LIVE" || m == "PIRS"; }

        public static PkgHeader Read(Stream s)
        {
            byte[] start = Be.ReadAt(s, 0, 0x344);
            if (!IsPackage(start)) throw new InvalidDataException("This is not a CON, LIVE or PIRS package.");
            int size = (int)((Be.U32(start, 0x340) + 0xFFF) & ~0xFFF);
            if (size < 0x2000 || size > 0x100000) throw new InvalidDataException("The package header is damaged.");
            return new PkgHeader(Be.ReadAt(s, 0, size));
        }

        public static PkgHeader Read(string path) { using (var f = File.OpenRead(path)) return Read(f); }

        public static PkgHeader Blank(bool con)
        {
            var h = new PkgHeader(new byte[con ? 0xA000 : 0xB000]);
            Encoding.ASCII.GetBytes(con ? "CON " : "LIVE").CopyTo(h.Raw, 0);
            Be.Put32(h.Raw, 0x340, con ? 0x971Au : 0xAD0Eu);
            Be.Put32(h.Raw, 0x348, 2);
            h.ClearLicenses();
            h.Raw[0x1711] = 0xC0;
            h.Type = con ? 1u : 2u;
            return h;
        }

        uint Get(int at) { return Be.U32(Raw, at); }
        string GetText(int at, int chars) { string s = Encoding.BigEndianUnicode.GetString(Raw, at, chars * 2); int end = s.IndexOf('\0'); return end < 0 ? s : s.Substring(0, end); }
        void SetText(int at, int chars, string s)
        {
            Array.Clear(Raw, at, chars * 2);
            byte[] b = Encoding.BigEndianUnicode.GetBytes(s.Length > chars - 1 ? s.Substring(0, chars - 1) : s);
            b.CopyTo(Raw, at);
        }
        string GetHex(int at, int bytes) { return Be.Hex(Be.Part(Raw, at, bytes)); }
        void SetHex(int at, int bytes, string s)
        {
            byte[] b = Be.Hex(s);
            if (b.Length != bytes) throw new FormatException("Expected " + bytes * 2 + " hexadecimal characters, got " + s.Length + ".");
            b.CopyTo(Raw, at);
        }

        public string Magic { get { return Encoding.ASCII.GetString(Raw, 0, 4).Trim(); } }
        public int Size { get { return Raw.Length; } }
        public uint Type { get { return Get(0x344); } set { Be.Put32(Raw, 0x344, value); } }
        public long ContentSize { get { return (long)Be.U64(Raw, 0x34C); } set { Be.Put64(Raw, 0x34C, (ulong)value); } }
        public string MediaID { get { return GetHex(0x354, 4); } set { SetHex(0x354, 4, value); } }
        public uint Version { get { return Get(0x358); } set { Be.Put32(Raw, 0x358, value); } }
        public string TitleID { get { return GetHex(0x360, 4); } set { SetHex(0x360, 4, value); } }
        public int Disc { get { return Raw[0x366]; } set { Raw[0x366] = (byte)value; } }
        public int DiscCount { get { return Raw[0x367]; } set { Raw[0x367] = (byte)value; } }
        public string ConsoleID { get { return GetHex(0x36C, 5); } set { SetHex(0x36C, 5, value); } }
        public string ProfileID { get { return GetHex(0x371, 8); } set { SetHex(0x371, 8, value); } }
        public string DeviceID { get { return GetHex(0x3FD, 20); } set { SetHex(0x3FD, 20, value); } }
        public string SeriesID { get { return GetHex(0x3B1, 16); } set { SetHex(0x3B1, 16, value); } }
        public string SeasonID { get { return GetHex(0x3C1, 16); } set { SetHex(0x3C1, 16, value); } }
        public int Season { get { return Be.U16(Raw, 0x3D1); } set { Be.Put16(Raw, 0x3D1, value); } }
        public int Episode { get { return Be.U16(Raw, 0x3D3); } set { Be.Put16(Raw, 0x3D3, value); } }
        public string Publisher { get { return GetText(0x1611, 64); } set { SetText(0x1611, 64, value); } }
        public string Game { get { return GetText(0x1691, 64); } set { SetText(0x1691, 64, value); } }
        public int Transfer { get { return Raw[0x1711] >> 6; } set { Raw[0x1711] = (byte)(Raw[0x1711] & 0x3F | value << 6); } }
        public bool IsSvod { get { return Get(0x3A9) == 1 || Type == 0x7000 || Type == 0x5000 || Type == 0x4000; } }
        public uint DataFiles { get { return Get(0x39D); } }
        public string ContentID { get { return GetHex(0x32C, 20); } }

        public string Name(int language = 0) { return GetText(0x411 + language * 0x100, 128); }
        public void SetName(string s, int language) { SetText(0x411 + language * 0x100, 128, s); }
        public string Description(int language = 0) { return GetText(0xD11 + language * 0x100, 128); }
        public void SetDescription(string s, int language) { SetText(0xD11 + language * 0x100, 128, s); }
        public string BestName { get { return Enumerable.Range(0, 9).Select(i => Name(i)).FirstOrDefault(n => n != "") ?? ""; } }

        // Picture 0 belongs to the package, picture 1 to the game.
        public byte[] Picture(int which)
        {
            int at = which == 0 ? 0x171A : 0x571A, size = (int)Get(which == 0 ? 0x1712 : 0x1716);
            return size <= 8 || size > 0x4000 || at + size > Raw.Length ? null : Be.Part(Raw, at, size);
        }
        public void SetPicture(int which, byte[] png)
        {
            // Bigger metadata blocks (version 2) keep extra titles behind 0x3D00.
            int at = which == 0 ? 0x171A : 0x571A, max = Get(0x348) == 2 ? 0x3D00 : 0x4000;
            if (png.Length > max) throw new InvalidDataException("The picture is too large: " + png.Length.ToString("N0") + " bytes, the limit is " + max.ToString("N0") + ".");
            Array.Clear(Raw, at, max);
            png.CopyTo(Raw, at);
            Be.Put32(Raw, which == 0 ? 0x1712 : 0x1716, (uint)png.Length);
        }

        public class License { public string ID { get; set; } public uint Bits { get; set; } public uint Flags { get; set; } }
        public List<License> Licenses
        {
            get { return Enumerable.Range(0, 16).Select(i => 0x22C + i * 16).Select(a => new License { ID = GetHex(a, 8), Bits = Get(a + 8), Flags = Get(a + 12) }).ToList(); }
        }
        public void SetLicense(int i, string id, uint bits, uint flags) { SetHex(0x22C + i * 16, 8, id); Be.Put32(Raw, 0x22C + i * 16 + 8, bits); Be.Put32(Raw, 0x22C + i * 16 + 12, flags); }
        public void ClearLicenses() { Array.Clear(Raw, 0x22C, 0x100); SetLicense(0, "FFFFFFFFFFFFFFFF", 0, 0); }
        public bool Unlocked { get { License l = Licenses[0]; return l.ID == "FFFFFFFFFFFFFFFF" && (Type == 0x9000 || l.Flags != 0 || l.Bits != 0); } }

        // Avatar items also need the profiles that may wear them; everything else is unlocked for the whole console.
        public void Unlock(IEnumerable<string> xuids)
        {
            if (Magic == "CON") throw new InvalidDataException("Only LIVE and PIRS packages have a license to unlock.");
            ClearLicenses();
            if (Type != 0x9000) { SetLicense(0, "FFFFFFFFFFFFFFFF", 0, 1); return; }
            int at = 1;
            foreach (string x in xuids.Take(15)) SetLicense(at++, x, 0, 0);
        }

        public void NullIds()
        {
            ConsoleID = new string('0', 10); ProfileID = new string('0', 16); DeviceID = new string('0', 40);
        }

        public byte[] HeaderHash() { using (var sha = SHA1.Create()) return sha.ComputeHash(Raw, 0x344, Raw.Length - 0x344); }
        public bool HashValid { get { return Be.Hex(HeaderHash()) == ContentID; } }

        // Without keys only the hash is updated. That is what your Xbox needs when signature checks are patched out.
        public void Seal(RSAParams keys)
        {
            HeaderHash().CopyTo(Raw, 0x32C);
            if (keys == null) return;
            byte[] digest;
            using (var sha = SHA1.Create()) digest = sha.ComputeHash(Raw, 0x22C, 0x118);
            Array.Clear(Raw, 4, 0x228);
            if (keys.Type == PackageMagic.CON)
            {
                keys.Certificate.CopyTo(Raw, 4);
                ScrambleMethods.StockScramble(RSAQuick.SignatureGenerate(keys.RSAKeys, digest), true).CopyTo(Raw, 0x1AC);
            }
            else ScrambleMethods.DevScramble(RSAQuick.SignatureGenerate(keys.RSAKeys, digest)).CopyTo(Raw, 4);
            Be.Put32(Raw, 0, (uint)keys.Type);
        }

        public string SignatureState()
        {
            byte[] digest;
            using (var sha = SHA1.Create()) digest = sha.ComputeHash(Raw, 0x22C, 0x118);
            var key = new RSAParameters();
            if (Magic == "CON")
            {
                key.Exponent = Be.Part(Raw, 0x28, 4);
                key.Modulus = ScrambleMethods.StockScramble(Be.Part(Raw, 0x2C, 128), false);
                try { return RSAQuick.SignatureVerify(key, digest, ScrambleMethods.StockScramble(Be.Part(Raw, 0x1AC, 128), true)) ? Raw.Skip(0xAC).Take(256).All(b => b == 0) ? "Signed with a key made by Better360" : "Valid console signature" : "Not valid"; }
                catch (Exception) { return "Not valid"; }
            }
            byte[] signature = ScrambleMethods.DevScramble(Be.Part(Raw, 4, 256));
            foreach (bool dev in new[] { false, true })
            {
                RSAParameters live = StrongKey(Magic == "LIVE", dev);
                try { if (RSAQuick.SignatureVerify(live, digest, signature)) return dev ? "Valid development signature" : "Valid Microsoft signature"; }
                catch (Exception) { }
            }
            return "Not valid";
        }

        static RSAParameters StrongKey(bool live, bool dev)
        {
            if (dev) { var k = new RSAParams(live ? StrongSigned.LIVE : StrongSigned.PIRS).RSAKeys; return new RSAParameters { Exponent = k.Exponent, Modulus = k.Modulus }; }
            return new RSAParameters { Exponent = live ? new byte[] { 0, 1, 0, 1 } : new byte[] { 0, 0, 0, 3 }, Modulus = live ? X360.Properties.Resources.XK1 : X360.Properties.Resources.XK2 };
        }

        public void WriteTo(string path)
        {
            using (var f = new FileStream(path, FileMode.Open, FileAccess.Write)) f.Write(Raw, 0, Raw.Length);
        }

        // Where your Xbox expects the file.
        public string InstallPath(string file)
        {
            bool owned = Type == 1 || Type == 0x10000 || Type == 0x60000;
            return @"Content\" + (owned && ProfileID != "0000000000000000" ? ProfileID : "0000000000000000") + "\\" + TitleID + "\\" + Type.ToString("X8") + "\\" + file;
        }
    }

    // One file or folder in a package. Content comes from the package it was read from, or from a file on disk.
    public class PkgNode
    {
        public string Name { get; set; }
        public bool IsFolder { get; set; }
        public PkgNode Parent;
        public List<PkgNode> Children = new List<PkgNode>();
        public long Size { get; set; }
        public string SourceFile;               // set for a file that was added from disk
        internal int StartBlock, Blocks;
        internal bool Consecutive;
        internal byte[] Entry;                  // original directory entry, keeps dates

        public string Path { get { return Parent == null || Parent.Parent == null ? Name : Parent.Path + "\\" + Name; } }
        public string SizeText { get { return IsFolder ? "" : Fmt.Size(Size); } }
        public string State { get { return SourceFile == null ? "" : "New"; } }
        public IEnumerable<PkgNode> All { get { return Children.SelectMany(c => new[] { c }.Concat(c.All)); } }
        public PkgNode Find(string path)
        {
            PkgNode n = this;
            foreach (string part in path.Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries))
            {
                n = n.Children.FirstOrDefault(c => c.Name.Equals(part, StringComparison.OrdinalIgnoreCase));
                if (n == null) return null;
            }
            return n;
        }
        public static void CheckName(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length > 40 || name.Any(c => c < 32 || c > 126 || "\"*/:<>?\\|".IndexOf(c) >= 0))
                throw new InvalidDataException("'" + name + "' cannot be used as a name on the Xbox. Use 1 to 40 plain characters, without \" * / : < > ? \\ |");
        }
        public PkgNode Add(string name, bool folder, string source)
        {
            CheckName(name);
            PkgNode old = Children.FirstOrDefault(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (old != null && (folder != old.IsFolder)) throw new InvalidDataException("'" + name + "' already exists.");
            if (old != null && folder) return old;
            if (old != null) Children.Remove(old);
            var n = new PkgNode { Name = name, IsFolder = folder, Parent = this, SourceFile = source, Size = source == null ? 0 : new FileInfo(source).Length };
            if (n.Size > uint.MaxValue) throw new InvalidDataException("'" + name + "' is larger than 4 GB.");
            Children.Add(n);
            return n;
        }
        public void AddFromDisk(string path)
        {
            if (!Directory.Exists(path)) { Add(System.IO.Path.GetFileName(path), false, path); return; }
            PkgNode folder = Add(System.IO.Path.GetFileName(path.TrimEnd('\\')), true, null);
            foreach (string e in Directory.GetFileSystemEntries(path)) folder.AddFromDisk(e);
        }
    }

    // Reads STFS, the file system inside CON, LIVE and PIRS packages.
    public class Stfs : IDisposable
    {
        public const int Block = 0x1000, PerTable = 0xAA, PerLevel1 = 0x70E4;
        public readonly PkgHeader Header;
        public readonly PkgNode Root = new PkgNode { Name = "", IsFolder = true };
        readonly Stream file;
        readonly int tables, rootActive;        // tables: 1 for read-only packages, 2 when your Xbox can write to it
        readonly int total;
        readonly Dictionary<long, byte[]> cache = new Dictionary<long, byte[]>();

        public Stfs(string path) : this(File.OpenRead(path)) { }

        public Stfs(Stream s)
        {
            file = s;
            try
            {
                Header = PkgHeader.Read(s);
                byte[] h = Header.Raw;
                if (h[0x379] != 0x24 || Header.IsSvod) throw new InvalidDataException("This package keeps its data in separate files (a GOD game or an installed game). Open it with the Discs tool.");
                tables = (h[0x37B] & 1) == 1 ? 1 : 2;
                rootActive = h[0x37B] >> 1 & 1;
                total = (int)Be.U32(h, 0x395);
                int block = Be.Le24(h, 0x37E), count = h[0x37C] | h[0x37D] << 8;
                var entries = new List<PkgNode>();
                var parents = new List<int>();
                for (int i = 0; i < count && block != 0xFFFFFF; i++)
                {
                    byte[] t = ReadBlock(block);
                    for (int e = 0; e < Block; e += 0x40)
                    {
                        int length = t[e + 0x28] & 0x3F;
                        var n = length == 0 ? null : new PkgNode
                        {
                            Name = Encoding.ASCII.GetString(t, e, Math.Min(length, 40)), IsFolder = (t[e + 0x28] & 0x80) != 0, Consecutive = (t[e + 0x28] & 0x40) != 0,
                            Blocks = Be.Le24(t, e + 0x29), StartBlock = Be.Le24(t, e + 0x2F), Size = Be.U32(t, e + 0x34), Entry = Be.Part(t, e, 0x40)
                        };
                        entries.Add(n);
                        parents.Add(Be.U16(t, e + 0x32));
                    }
                    block = Next(block);
                }
                for (int i = 0; i < entries.Count; i++)
                {
                    if (entries[i] == null) continue;
                    PkgNode parent = parents[i] == 0xFFFF ? Root : parents[i] < entries.Count && parents[i] != i ? entries[parents[i]] : null;
                    if (parent == null || !parent.IsFolder) parent = Root;
                    for (PkgNode up = parent; up != null; up = up.Parent) if (up == entries[i]) { parent = Root; break; }
                    entries[i].Parent = parent;
                    parent.Children.Add(entries[i]);
                }
            }
            catch { s.Dispose(); throw; }
        }

        // Blocks in file order: L0 table, 0xAA data blocks, L1 table, L0 table, 0xAA data blocks ...
        public static long Shifted(int block, int tables)
        {
            long n = block + (long)tables * (block / PerTable + 1);
            if (block >= PerTable) n += tables * (block / PerLevel1 + 1);
            if (block >= PerLevel1) n += tables;
            return n;
        }
        public static long TableAt(int block, int level, int tables)
        {
            if (level == 0) return Shifted(block / PerTable * PerTable, tables) - tables;
            if (level == 1) return block < PerLevel1 ? Shifted(PerTable, tables) - 2 * tables : Shifted(block / PerLevel1 * PerLevel1, tables) - 2 * tables;
            return Shifted(PerLevel1, tables) - 3 * tables;
        }

        int TopLevel { get { return total > PerLevel1 ? 2 : total > PerTable ? 1 : 0; } }

        byte[] Table(int block, int level)
        {
            long at = TableAt(block, level, tables);
            byte[] t;
            if (cache.TryGetValue(at, out t)) return t;
            int active = 0;
            if (tables == 2) active = level == TopLevel ? rootActive : Table(block, level + 1)[EntryAt(block, level + 1) + 20] >> 6 & 1;
            return cache[at] = Be.ReadAt(file, Header.Size + (at + active) * Block, Block);
        }

        static int EntryAt(int block, int level) { return 24 * (level == 0 ? block % PerTable : level == 1 ? block / PerTable % PerTable : block / PerLevel1); }
        int Next(int block) { byte[] t = Table(block, 0); return (int)(Be.U32(t, EntryAt(block, 0) + 20) & 0xFFFFFF); }
        byte[] ReadBlock(int block)
        {
            long at = Header.Size + Shifted(block, tables) * Block;
            if (at >= file.Length) throw new EndOfStreamException("The package is damaged: block " + block + " lies behind the end of the file.");
            var b = new byte[Block];
            file.Position = at;
            Be.ReadFully(file, b, (int)Math.Min(Block, file.Length - at));
            return b;
        }

        public void Extract(PkgNode n, Stream to)
        {
            if (n.SourceFile != null) { using (var f = File.OpenRead(n.SourceFile)) f.CopyTo(to); return; }
            long left = n.Size;
            for (int block = n.StartBlock; left > 0; )
            {
                byte[] b = ReadBlock(block);
                int count = (int)Math.Min(left, Block);
                to.Write(b, 0, count);
                left -= count;
                if (left == 0) break;
                int next = Next(block);
                if (next == 0xFFFFFF || next == 0 || next == block)
                {
                    if (!n.Consecutive) throw new InvalidDataException("'" + n.Name + "' is damaged: its block list ends too early.");
                    next = block + 1;
                }
                block = next;
            }
        }
        public byte[] Extract(PkgNode n) { var m = new MemoryStream(); Extract(n, m); return m.ToArray(); }

        // Returns the number of blocks and tables whose hash is wrong.
        public int Verify(Job job)
        {
            int bad = 0;
            using (var sha = SHA1.Create())
            {
                Func<byte[], byte[], int, bool> same = (data, table, at) => { byte[] h = sha.ComputeHash(data); for (int i = 0; i < 20; i++) if (h[i] != table[at + i]) return false; return true; };
                if (total == 0) return 0;
                if (!same(Table(0, TopLevel), Header.Raw, 0x381)) bad++;
                for (int level = TopLevel - 1; level >= 0; level--)
                    for (long b = 0; b < total; b += level == 0 ? PerTable : PerLevel1)
                        if (!same(Table((int)b, level), Table((int)b, level + 1), EntryAt((int)b, level + 1))) bad++;
                for (int b = 0; b < total; b++)
                {
                    if (b % 1024 == 0) job.Report("Checking block " + b.ToString("N0") + " of " + total.ToString("N0"), (double)b / total);
                    byte[] t = Table(b, 0);
                    if ((t[EntryAt(b, 0) + 20] & 0x80) == 0) continue;      // free
                    if (!same(ReadBlock(b), t, EntryAt(b, 0))) bad++;
                }
            }
            return bad;
        }

        public void Dispose() { file.Dispose(); }

        // Writes a complete package: fresh tables, original header fields. Source may be null when every file comes from disk.
        public static void Write(string path, PkgHeader header, PkgNode root, Stfs source, RSAParams keys, Job job)
        {
            byte[] h = (byte[])header.Raw.Clone();
            bool con = keys != null ? keys.Type == PackageMagic.CON : header.Magic == "CON";
            int tables = con ? 2 : 1;
            var nodes = new List<PkgNode>();
            Action<PkgNode> folders = null;
            folders = n => { foreach (PkgNode c in n.Children.Where(c => c.IsFolder)) { nodes.Add(c); folders(c); } };
            folders(root);
            nodes.AddRange(root.All.Where(n => !n.IsFolder));
            foreach (PkgNode n in nodes) PkgNode.CheckName(n.Name);
            int dirBlocks = Math.Max(1, (nodes.Count + 63) / 64);
            if (dirBlocks > 1023) throw new InvalidDataException("Too many files for one package.");

            long blocks = dirBlocks + nodes.Sum(n => (n.Size + Block - 1) / Block);
            if (blocks > 0xFD00 * 16L) throw new InvalidDataException("Too much data for one package. The limit is 4 GB.");
            int count = (int)blocks;

            var l0 = new byte[(count + PerTable - 1) / PerTable][];
            for (int i = 0; i < l0.Length; i++) l0[i] = new byte[Block];

            string temp = path + ".b360tmp";
            try
            {
                using (var sha = SHA1.Create())
                using (var f = new FileStream(temp, FileMode.Create, FileAccess.ReadWrite))
                {
                    int next = dirBlocks;
                    var directory = new byte[dirBlocks * Block];
                    Action<int, byte[], bool> put = (block, data, last) =>
                    {
                        f.Position = h.Length + Shifted(block, tables) * Block;
                        f.Write(data, 0, Block);
                        byte[] t = l0[block / PerTable];
                        sha.ComputeHash(data, 0, Block).CopyTo(t, block % PerTable * 24);
                        Be.Put32(t, block % PerTable * 24 + 20, 0x80000000 | (last ? 0xFFFFFF : (uint)block + 1));
                    };
                    for (int i = 0; i < nodes.Count; i++)
                    {
                        PkgNode n = nodes[i];
                        int at = i * 0x40, need = (int)((n.Size + Block - 1) / Block);
                        if (n.Entry != null) Array.Copy(n.Entry, 0x38, directory, at + 0x38, 8);
                        else { uint now = FatTime(DateTime.Now); Be.Put32(directory, at + 0x38, now); Be.Put32(directory, at + 0x3C, now); }
                        Encoding.ASCII.GetBytes(n.Name).CopyTo(directory, at);
                        directory[at + 0x28] = (byte)(n.Name.Length | (n.IsFolder ? 0x80 : 0x40));
                        Be.Put16(directory, at + 0x32, n.Parent == root ? 0xFFFF : nodes.IndexOf(n.Parent));
                        if (n.IsFolder) continue;
                        Be.PutLe24(directory, at + 0x29, need); Be.PutLe24(directory, at + 0x2C, need); Be.PutLe24(directory, at + 0x2F, need == 0 ? 0 : next);
                        Be.Put32(directory, at + 0x34, (uint)n.Size);
                        job.Report("Writing " + n.Name, (double)next / count);
                        int left = need;
                        var sink = new BlockSink(b => { put(next++, b, --left == 0); if (next % 256 == 0) job.Report(null, (double)next / count); });
                        if (n.SourceFile != null) using (var s = File.OpenRead(n.SourceFile)) s.CopyTo(sink, 0x10000);
                        else source.Extract(n, sink);
                        sink.Finish();
                        if (left != 0) throw new IOException("'" + n.Name + "' changed while it was being read.");
                    }
                    for (int i = 0; i < dirBlocks; i++) put(i, Be.Part(directory, i * Block, Block), i == dirBlocks - 1);

                    Func<int, int, byte[], byte[]> table = (block, level, t) =>
                    {
                        f.Position = h.Length + TableAt(block, level, tables) * Block;
                        f.Write(t, 0, Block);
                        if (tables == 2) f.Write(t, 0, Block);
                        return sha.ComputeHash(t);
                    };
                    for (int i = 0; i < l0.Length; i++) Be.Put32(l0[i], 0xFF0, (uint)Math.Min(PerTable, count - i * PerTable));
                    byte[] top = null;
                    if (l0.Length == 1) top = table(0, 0, l0[0]);
                    else
                    {
                        var l1 = new byte[(l0.Length + PerTable - 1) / PerTable][];
                        for (int i = 0; i < l1.Length; i++) { l1[i] = new byte[Block]; Be.Put32(l1[i], 0xFF0, (uint)Math.Min(PerLevel1, count - i * PerLevel1)); }
                        for (int i = 0; i < l0.Length; i++) { table(i * PerTable, 0, l0[i]).CopyTo(l1[i / PerTable], i % PerTable * 24); if (tables == 2) l1[i / PerTable][i % PerTable * 24 + 20] = 0x80; }
                        if (l1.Length == 1) top = table(0, 1, l1[0]);
                        else
                        {
                            var l2 = new byte[Block];
                            Be.Put32(l2, 0xFF0, (uint)count);
                            for (int i = 0; i < l1.Length; i++) { table(i * PerLevel1, 1, l1[i]).CopyTo(l2, i * 24); if (tables == 2) l2[i * 24 + 20] = 0x80; }
                            top = table(0, 2, l2);
                        }
                    }
                    Array.Clear(h, 0x379, 0x24);
                    h[0x379] = 0x24; h[0x37B] = (byte)(tables == 1 ? 1 : 0);
                    h[0x37C] = (byte)dirBlocks; h[0x37D] = (byte)(dirBlocks >> 8);
                    top.CopyTo(h, 0x381);
                    Be.Put32(h, 0x395, (uint)count);
                    var done = new PkgHeader(h) { ContentSize = f.Length - h.Length };
                    done.Seal(keys);
                    f.Position = 0;
                    f.Write(h, 0, h.Length);
                }
                if (source != null) source.Dispose();
                Files.Replace(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        public static uint FatTime(DateTime t) { return (uint)((t.Year - 1980) << 25 | t.Month << 21 | t.Day << 16 | t.Hour << 11 | t.Minute << 5 | t.Second / 2); }

        // Cuts a stream into full blocks.
        class BlockSink : Stream
        {
            readonly Action<byte[]> full;
            byte[] b = new byte[Block];
            int used;
            public BlockSink(Action<byte[]> full) { this.full = full; }
            public override void Write(byte[] data, int at, int n)
            {
                while (n > 0)
                {
                    int take = Math.Min(n, Block - used);
                    Array.Copy(data, at, b, used, take);
                    used += take; at += take; n -= take;
                    if (used == Block) { full(b); b = new byte[Block]; used = 0; }
                }
            }
            public void Finish() { if (used > 0) full(b); }
            public override bool CanRead { get { return false; } }
            public override bool CanSeek { get { return false; } }
            public override bool CanWrite { get { return true; } }
            public override long Length { get { throw new NotSupportedException(); } }
            public override long Position { get { throw new NotSupportedException(); } set { throw new NotSupportedException(); } }
            public override void Flush() { }
            public override int Read(byte[] x, int y, int z) { throw new NotSupportedException(); }
            public override long Seek(long x, SeekOrigin y) { throw new NotSupportedException(); }
            public override void SetLength(long x) { throw new NotSupportedException(); }
        }
    }

    public static class Files
    {
        // Same-volume swap, so a crash never leaves a half-written target.
        public static void Replace(string temp, string path)
        {
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
        public static string Clean(string name)
        {
            string s = new string(name.Select(c => c < 32 || "\"*/:<>?\\|".IndexOf(c) >= 0 ? ' ' : c).ToArray());
            while (s.Contains("  ")) s = s.Replace("  ", " ");
            return s.Trim(' ', '.');
        }
        // FATX allows 42 characters and only plain ones.
        public static string Fatx(string name)
        {
            string s = new string(name.Where(c => c > 32 && c < 127 && (char.IsLetterOrDigit(c) || "-_.".IndexOf(c) >= 0)).ToArray());
            return s.Length > 42 ? s.Substring(0, 42) : s;
        }
        public static string Unused(string path)
        {
            string p = path;
            for (int i = 2; File.Exists(p) || Directory.Exists(p); i++) p = Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + " (" + i + ")" + Path.GetExtension(path));
            return p;
        }
        public static void NeedSpace(string path, long bytes)
        {
            string root = Path.GetPathRoot(Path.GetFullPath(path));
            if (root.StartsWith("\\\\")) return;          // network share
            long free = new DriveInfo(root).AvailableFreeSpace;
            if (free < bytes) throw new IOException("Not enough space on " + root + ". Needed: " + Fmt.Size(bytes) + ", free: " + Fmt.Size(free) + ".");
        }
        // Keeps names from inside packages and discs from pointing outside the chosen folder.
        public static string Inside(string folder, string relative)
        {
            string root = Path.GetFullPath(folder).TrimEnd('\\') + "\\", full = Path.GetFullPath(Path.Combine(root, relative));
            if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("'" + relative + "' points outside the chosen folder.");
            return full;
        }
    }

    public static class Fmt
    {
        public static string Size(long n)
        {
            return n >= 1L << 30 ? (n / (double)(1L << 30)).ToString("0.00") + " GB" : n >= 1 << 20 ? (n / (double)(1 << 20)).ToString("0.0") + " MB" : n >= 1024 ? (n / 1024.0).ToString("0") + " KB" : n + " bytes";
        }
        public static string Count(int n, string one) { return n.ToString("N0") + " " + one + (n == 1 ? "" : "s"); }
    }

    // Progress and cancelling for work that runs in the background.
    public class Job
    {
        public volatile bool Stop;
        public Action<string, double> OnReport;
        public static readonly Job None = new Job();
        public void Report(string text, double part) { if (Stop) throw new OperationCanceledException(); if (OnReport != null) OnReport(text, part); }
    }
}
