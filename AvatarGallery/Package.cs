using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace AvatarGallery
{
    // Builds the Xbox 360 package (LIVE/STFS) that the old Downloader + Patcher produced together.
    public static class Package
    {
        const int Block = 0x1000;
        const int HeaderSize = 0xB000;      // header padded to a block
        const int HeaderLength = 0xAD0E;
        const int BinPrefix = 0x140;        // marketplace signature in front of the asset
        const int ThumbMax = 0x3D00;
        public const int XuidOffset = 0x23C;

        public static byte[] Build(byte[] bin, Guid id, byte[] icon, string name, string game, string xuid, string titleId)
        {
            byte[] assetId = Hex(id.ToString("N"));
            if (bin.Length <= BinPrefix || Encoding.ASCII.GetString(bin, 0, 4) != "YTGR" || Encoding.ASCII.GetString(bin, BinPrefix, 4) != "STRB")
                throw new InvalidDataException("The .bin file is not an avatar item.");
            if (!bin.Skip(0x130).Take(16).SequenceEqual(assetId))
                throw new InvalidDataException("The .bin file name does not match the item inside it.");

            byte[] owner = Hex(xuid), title = Hex(titleId);
            if (owner.Length != 8 || title.Length != 4) throw new ArgumentException("Bad XUID or folder ID.");
            title.CopyTo(assetId, 12);

            byte[] asset = bin.Skip(BinPrefix).ToArray();
            int assetBlocks = Blocks(asset.Length), iconBlocks = Blocks(icon.Length), used = 1 + assetBlocks + iconBlocks;
            // shortcut: one hash table holds 170 blocks (680 KB), add level-1 tables if a bigger item ever shows up
            if (used > 170) throw new InvalidDataException("The item is too large.");

            byte[] p = new byte[HeaderSize + Block * (used + 1)];
            int hashTable = HeaderSize, data = HeaderSize + Block;

            FileEntry(p, data, "asset_v2.bin", asset.Length, 1);
            FileEntry(p, data + 0x40, "icon.png", icon.Length, 1 + assetBlocks);
            asset.CopyTo(p, data + Block);
            icon.CopyTo(p, data + Block * (1 + assetBlocks));

            using (SHA1 sha = SHA1.Create())
            {
                for (int i = 0; i < used; i++)
                {
                    int entry = hashTable + i * 24;
                    sha.ComputeHash(p, data + i * Block, Block).CopyTo(p, entry);
                    bool last = i == 0 || i == assetBlocks || i == used - 1;
                    Big(p, entry + 20, (int)(0x80000000 | (uint)(last ? 0xFFFFFF : i + 1)));
                }

                Encoding.ASCII.GetBytes("LIVE").CopyTo(p, 0);
                for (int i = 0x22C; i < 0x234; i++) p[i] = 0xFF;    // license: anyone
                owner.CopyTo(p, XuidOffset);
                Big(p, 0x340, HeaderLength);
                Big(p, 0x344, 0x9000);                              // content type: avatar item
                Big(p, 0x348, 2);
                Big(p, 0x350, Block * (used + 1));
                title.CopyTo(p, 0x360);
                p[0x379] = 0x24; p[0x37B] = 1; p[0x37C] = 1;        // volume descriptor
                sha.ComputeHash(p, hashTable, Block).CopyTo(p, 0x381);
                Big(p, 0x395, used);
                assetId.CopyTo(p, 0x3E1);
                p[0x3F1] = 3;                                       // skeleton: male and female
                for (int i = 0; i < 9; i++)
                {
                    Text(p, 0x411 + i * 0x100, name, 127);
                    Text(p, 0xD11 + i * 0x100, name, 127);
                }
                Text(p, 0x1611, game, 63);
                Text(p, 0x1691, game, 63);
                p[0x1711] = 0xC0;
                byte[] thumb = Thumbnail(icon);
                Big(p, 0x1712, thumb.Length);
                Big(p, 0x1716, thumb.Length);
                thumb.CopyTo(p, 0x171A);
                thumb.CopyTo(p, 0x571A);
                sha.ComputeHash(p, 0x344, HeaderSize - 0x344).CopyTo(p, 0x32C);
            }
            return p;
        }

        // Reads a finished item, made by any tool. Returns null when the file is something else.
        public static Item Read(string path)
        {
            using (FileStream f = File.OpenRead(path))
            {
                byte[] h = Bytes(f, 0, 0x1711);
                if (h == null || !new[] { "LIVE", "PIRS", "CON " }.Contains(Encoding.ASCII.GetString(h, 0, 4)) || Int(h, 0x344) != 0x9000) return null;
                string file = Path.GetFileName(path), name = Text(h, 0x411, 256), game = Text(h, 0x1691, 128);
                name = name.Substring(name.LastIndexOf('\\') + 1);      // the old downloader put the whole folder path here
                byte[] asset = Entry(f, h, n => n.EndsWith(".bin"));
                return new Item
                {
                    PackagePath = path, Installed = true, Name = name == "" ? file : name, Game = game.Contains('\\') ? game.Substring(0, game.LastIndexOf('\\')) : game,
                    Id = Guid.ParseExact(BitConverter.ToString(h, 0x3E1, 16).Replace("-", ""), "N"),
                    Owner = BitConverter.ToString(h, XuidOffset, 8).Replace("-", ""),
                    AssetSize = asset == null ? 0 : Int(asset, 0x34)
                };
            }
        }

        // The item's own icon.png, or the header thumbnail when an old tool left a stub there.
        public static byte[] Picture(string path)
        {
            using (FileStream f = File.OpenRead(path))
            {
                byte[] h = Bytes(f, 0, 0x1711), entry = Entry(f, h, n => n == "icon.png");
                byte[] icon = entry == null || Int(entry, 0x34) > 0x100000 ? null : Bytes(f, DataOffset(h, entry[0x2F] | entry[0x30] << 8 | entry[0x31] << 16), Int(entry, 0x34));
                return icon != null && icon.Length > 8 && icon[0] == 0x89 ? icon : Bytes(f, 0x171A, 0x4000);
            }
        }

        static byte[] Entry(FileStream f, byte[] h, Func<string, bool> match)
        {
            byte[] table = Bytes(f, DataOffset(h, h[0x37E] | h[0x37F] << 8 | h[0x380] << 16), Block);
            if (table == null) return null;
            return Enumerable.Range(0, Block / 0x40).Select(i => table.Skip(i * 0x40).Take(0x40).ToArray())
                .FirstOrDefault(e => (e[0x28] & 0x3F) > 0 && match(Encoding.ASCII.GetString(e, 0, Math.Min(0x28, e[0x28] & 0x3F))));
        }

        // Blocks sit behind one hash table, or two in packages the console can write to.
        static long DataOffset(byte[] h, int block)
        {
            return ((Int(h, 0x340) + 0xFFFL) & ~0xFFFL) + (long)Block * (block + ((h[0x37B] & 1) == 1 ? 1 : 2));
        }

        static byte[] Bytes(FileStream f, long at, int count)
        {
            if (at < 0 || count < 0 || at + count > f.Length) return null;
            f.Position = at;
            return new BinaryReader(f).ReadBytes(count);
        }

        static int Int(byte[] b, int at) { return b[at] << 24 | b[at + 1] << 16 | b[at + 2] << 8 | b[at + 3]; }

        static string Text(byte[] b, int at, int length) { return Encoding.BigEndianUnicode.GetString(b, at, length).Split('\0')[0].Trim(); }

        static byte[] Thumbnail(byte[] icon)
        {
            using (Image source = Image.FromStream(new MemoryStream(icon)))
            using (Bitmap small = new Bitmap(64, 64, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(small))
            using (MemoryStream png = new MemoryStream())
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(source, new Rectangle(0, 0, 64, 64));
                small.Save(png, ImageFormat.Png);
                if (png.Length > ThumbMax) throw new InvalidDataException("The item picture is too large.");
                return png.ToArray();
            }
        }

        static void FileEntry(byte[] p, int at, string name, int size, int firstBlock)
        {
            Encoding.ASCII.GetBytes(name).CopyTo(p, at);
            p[at + 0x28] = (byte)name.Length;
            Little24(p, at + 0x29, Blocks(size));
            Little24(p, at + 0x2C, Blocks(size));
            Little24(p, at + 0x2F, firstBlock);
            p[at + 0x32] = p[at + 0x33] = 0xFF;
            Big(p, at + 0x34, size);
            DateTime now = DateTime.Now;
            byte[] stamp = BitConverter.GetBytes((now.Year - 1980) << 25 | now.Month << 21 | now.Day << 16 | now.Hour << 11 | now.Minute << 5 | now.Second / 2);
            stamp.CopyTo(p, at + 0x38);
            stamp.CopyTo(p, at + 0x3C);
        }

        static int Blocks(int size) { return (size + Block - 1) / Block; }

        static void Big(byte[] p, int at, int value)
        {
            for (int i = 0; i < 4; i++) p[at + i] = (byte)(value >> (24 - 8 * i));
        }

        static void Little24(byte[] p, int at, int value)
        {
            for (int i = 0; i < 3; i++) p[at + i] = (byte)(value >> (8 * i));
        }

        static void Text(byte[] p, int at, string text, int max)
        {
            Encoding.BigEndianUnicode.GetBytes(text.Length > max ? text.Substring(0, max) : text).CopyTo(p, at);
        }

        public static byte[] Hex(string s)
        {
            return Enumerable.Range(0, s.Length / 2).Select(i => Convert.ToByte(s.Substring(i * 2, 2), 16)).ToArray();
        }
    }
}
