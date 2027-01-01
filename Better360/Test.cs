using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Better360;
using X360.STFS;

// Test.exe <group> [folder with real packages]; groups: Con (signs with the KV.bin from the settings), Own (signs with a new key), Live, Pirs, Discs, Other, Net, Profile, Drive, Online, Real. Run them side by side, each has its own folder.
// Builds packages, discs and assets, then reads them back with this app's code and with the old tools' code.
static class Test
{
    static int checks;
    static void Check(bool ok, string what) { checks++; if (!ok) throw new Exception("FAILED: " + what); }
    static byte[] Noise(int n, int seed) { var b = new byte[n]; new Random(seed).NextBytes(b); return b; }
    static void Throws(Action a, string what) { bool threw = false; try { a(); } catch (Exception e) { threw = !(e is NullReferenceException || e is IndexOutOfRangeException); } Check(threw, what); }

    static int Main(string[] args)
    {
        string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test-output-" + args[0]);
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        Directory.CreateDirectory(dir);
        try
        {
            switch (args[0])
            {
                case "Con": Packages(dir, 1); break;
                case "Own": Config.FilePath = Path.Combine(dir, "test.ini"); OwnKey.FilePath = Path.Combine(dir, "own-key.bin"); ConsoleIds(); Packages(dir, 1); break;
                case "Live": Packages(dir, 2); break;
                case "Pirs": Packages(dir, 3); break;
                case "Discs": Discs(dir); break;
                case "Other": Licenses(dir); Accounts(dir); Textures(dir); Archives(dir); Themes(); SkinSounds(); Parsers(dir); Names(dir); Gallery(dir); break;
                case "Net": Net(dir); break;
                case "Profile": Profile(dir); break;
                case "Drive": Drive(dir); break;
                case "Online": OnlineServices(dir); break;
                case "Skin": RealSkins(args[1], args[2]); break;
                case "Real": Real(args[1], dir); break;
                default: throw new ArgumentException("No group " + args[0]);
            }
            Console.WriteLine(args[0] + ": all " + checks + " checks passed.");
            return 0;
        }
        catch (Exception e) { Console.WriteLine(args[0] + ": " + e); return 1; }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    static void ConsoleIds()
    {
        Check(OwnKey.ConsoleID == "000000000000" && !File.Exists(OwnKey.FilePath), "filler console ID");
        byte[] first = Config.Keys(1, null).Certificate;
        Check(first.Skip(2).Take(5).All(b => b == 0), "filler in the certificate");
        OwnKey.ConsoleID = "0123 4567 8905";        // 0+1+...+9+0 = 45
        byte[] second = Config.Keys(1, null).Certificate;
        Check(OwnKey.ConsoleID == "012345678905" && Be.Hex(second.Skip(2).Take(5).ToArray()) == (1234567890L << 4 | 5).ToString("X10"), "changed console ID");
        Check(second.Skip(7).SequenceEqual(first.Skip(7)), "the key stays the same");
        foreach (string bad in new[] { "", "12345678901", "012345678906", "01234567890A", "999999999999" }) Throws(() => OwnKey.ConsoleID = bad, "bad console ID " + bad);
        Check(OwnKey.ConsoleID == "012345678905", "a bad console ID changes nothing");
    }

    static void Packages(string dir, int keys)
    {
        bool own = keys == 1 && Config.Get("keyvault") == "";
        Check(own == (keys == 1 && Path.GetFileName(dir) == "test-output-Own"), "group Con needs a KV.bin, chosen in Settings");
        // The sizes cross the first and second table level (170 and 28,900 blocks).
            foreach (int big in new[] { 5000, 170 * 4096, 900 * 4096 + 7, keys != 3 ? 29500 * 4096 : 100 })
            {
                string a = Path.Combine(dir, "a.bin"), b = Path.Combine(dir, "b.txt"), empty = Path.Combine(dir, "empty"), pkg = Path.Combine(dir, "pkg" + keys + big);
                byte[] da = Noise(big, big), db = Encoding.ASCII.GetBytes("hello");
                File.WriteAllBytes(a, da); File.WriteAllBytes(b, db); File.WriteAllBytes(empty, new byte[0]);
                PkgHeader h = PkgHeader.Blank(keys == 1);
                h.SetName("Tëst name", 0); h.TitleID = "4D5307E6"; h.ProfileID = "E000012345678901"; h.SetPicture(0, new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 });
                h.Raw[0x3D9] = 0x77;        // a field this app does not know
                var root = new PkgNode { IsFolder = true, Name = "" };
                root.Add("a.bin", false, a);
                PkgNode f1 = root.Add("one", true, null), f2 = f1.Add("two", true, null);
                f2.Add("b.txt", false, b); f1.Add("c.txt", false, b); root.Add("empty", false, empty);
                Stfs.Write(pkg, h, root, null, Config.Keys(keys, null), Job.None);

                using (var s = new Stfs(pkg))
                {
                    Check(s.Verify(Job.None) == 0, "hash tables");
                    Check(s.Header.HashValid, "header hash");
                    Check(s.Header.SignatureState() == (own ? "Signed with a key made by Better360" : keys == 1 ? "Valid console signature" : "Valid development signature"), "signature " + keys);
                    Check(s.Header.Name() == "Tëst name" && s.Header.TitleID == "4D5307E6" && s.Header.Raw[0x3D9] == 0x77, "header fields");
                    Check(s.Extract(s.Root.Find("a.bin")).SequenceEqual(da), "big file");
                    Check(s.Extract(s.Root.Find(@"one\two\b.txt")).SequenceEqual(db) && s.Extract(s.Root.Find("empty")).Length == 0, "small files");
                }
                // The old engine must agree.
                var x = new STFSPackage(pkg, null);
                Check(x.ParseSuccess, "old engine opens it");
                Check(x.Header.Title_Display == "Tëst name" && x.Header.TitleID == 0x4D5307E6, "old engine header");
                Check(x.VerifyHashTables().All(v => v.IsValid), "old engine hash tables");
                Check(x.VerifyHeader().All(v => v.IsValid || keys != 1 && v.ThisType == ItemType.Signature || own && v.ThisType == ItemType.Certificate), "old engine header hash and signature");   // it knows only Microsoft's LIVE key
                string outFile = Path.Combine(dir, "x");
                Check(x.GetFile("a.bin").Extract(outFile) && File.ReadAllBytes(outFile).SequenceEqual(da), "old engine extracts the big file");
                FolderEntry two = x.GetFolder("one/two");
                Check(two != null && two.GetSubFiles().Single().Extract(outFile) && File.ReadAllBytes(outFile).SequenceEqual(db), "old engine extracts from a folder");
                x.CloseIO();

                // Edit in place: rename, replace, delete, add; unknown fields and dates survive.
                using (var s = new Stfs(pkg))
                {
                    byte[] stamp = s.Root.Find("a.bin").Entry;
                    s.Root.Find("a.bin").Name = "renamed.bin";
                    PkgNode one = s.Root.Find("one");
                    one.Children.Remove(one.Find("two"));
                    one.Add("c.txt", false, a);
                    Stfs.Write(pkg, s.Header, s.Root, s, Config.Keys(keys, null), Job.None);
                    using (var t = new Stfs(pkg))
                    {
                        Check(t.Verify(Job.None) == 0 && t.Header.HashValid && t.Header.Raw[0x3D9] == 0x77, "edited package");
                        Check(t.Extract(t.Root.Find("renamed.bin")).SequenceEqual(da) && t.Extract(t.Root.Find(@"one\c.txt")).SequenceEqual(da) && t.Root.Find(@"one\two") == null, "edited files");
                        Check(t.Root.Find("renamed.bin").Entry.Skip(0x38).SequenceEqual(stamp.Skip(0x38)), "dates");
                    }
                }
                // Damage is found.
                using (var f = new FileStream(pkg, FileMode.Open)) { f.Position = f.Length - 3000; int v = f.ReadByte(); f.Position--; f.WriteByte((byte)~v); }
                using (var s = new Stfs(pkg)) Check(s.Verify(Job.None) > 0, "damage is noticed");
                File.Delete(pkg);
            }

    }

    static void Licenses(string dir)
    {
        var lic = PkgHeader.Blank(false);
        lic.Unlock(new string[0]); Check(lic.Unlocked && lic.Licenses[0].Flags == 1, "unlock");
        lic.Type = 0x9000; lic.Unlock(new[] { "0009000000000001", "0009000000000002" });
        Check(lic.Licenses[0].ID == "FFFFFFFFFFFFFFFF" && lic.Licenses[2].ID == "0009000000000002" && Be.Hex(Be.Part(lic.Raw, AvatarGallery.Package.XuidOffset, 8)) == "0009000000000001", "avatar unlock");
        Throws(() => PkgHeader.Blank(true).Unlock(new string[0]), "CON has no license");
        Throws(() => new PkgNode { IsFolder = true }.Add("a/b", false, null), "bad names are refused");
        foreach (byte[] junk in new[] { new byte[0], Encoding.ASCII.GetBytes("CON "), Encoding.ASCII.GetBytes("LIVE").Concat(Noise(0x20000, 3)).ToArray() }) Throws(() => new Stfs(new MemoryStream(junk)).Dispose(), "junk package");
        Throws(() => Files.Inside(@"C:\x", @"..\y"), "path escape");
    }

    static void Accounts(string dir)
    {
        foreach (bool dev in new[] { false, true })
        {
            byte[] made = Account.Create("Player One", dev);
            var a = new Account(made);
            Check(a.Gamertag == "Player One" && a.IsDevkit == dev && !a.IsLive, "new account");
            a.Gamertag = "Other"; a.Xuid = "0009000000012345"; a.IsLive = true; a.Tier = 6; a.PassCode = new byte[] { 1, 2, 5, 12 };
            var b = new Account(a.Save());
            Check(b.Gamertag == "Other" && b.Xuid == "0009000000012345" && b.IsLive && b.Tier == 6 && b.PassCode.SequenceEqual(new byte[] { 1, 2, 5, 12 }), "changed account");
            // The old engine must agree.
            var u = new X360.Profile.UserAccount(new X360.IO.DJsIO(a.Save(), true), dev ? X360.Profile.AccountType.Kits : X360.Profile.AccountType.Stock, false);
            Check(u.Success && u.GetGamertag().TrimEnd('\0') == "Other" && u.XUID == 0x0009000000012345 && u.IsLiveEnabled, "old engine reads the account");
        }
        Throws(() => new Account(new byte[404]), "junk account");
    }

    static void Discs(string dir)
    {
        string src = Path.Combine(dir, "game"), iso = Path.Combine(dir, "game.iso"), iso2 = Path.Combine(dir, "game2.iso"), back = Path.Combine(dir, "back");
        Directory.CreateDirectory(Path.Combine(src, "media", "deep")); Directory.CreateDirectory(Path.Combine(src, "nothing")); Directory.CreateDirectory(Path.Combine(src, "many")); Directory.CreateDirectory(Path.Combine(src, "$SystemUpdate"));
        File.WriteAllBytes(Path.Combine(src, "default.xex"), Xex());
        File.WriteAllBytes(Path.Combine(src, "media", "big.bin"), Noise(3000001, 1));
        File.WriteAllBytes(Path.Combine(src, "media", "deep", "x.dat"), Noise(2048, 2));
        File.WriteAllBytes(Path.Combine(src, "media", "zero.dat"), new byte[0]);
        File.WriteAllBytes(Path.Combine(src, "$SystemUpdate", "su"), Noise(10, 2));
        for (int i = 0; i < 300; i++) File.WriteAllBytes(Path.Combine(src, "many", "file number " + i + ".txt"), Noise(i, i));
        Disc.Write(DiscNode.FromFolder(src), null, iso, Job.None);
        using (var d = new Disc(iso)) { d.Extract(d.Root.Children, back, false, Job.None); Same(src, back); GameInfo g = GameInfo.Read(d, ""); Check(g.TitleID == "4D5307E6" && g.MediaID == "11223344" && g.Disc == 2 && g.DiscCount == 3 && g.Region == "Region free", "xex details"); }
        Directory.Delete(back, true);

        using (var d = new Disc(iso)) d.Extract(d.Root.Children, back, true, Job.None);
        Check(!Directory.Exists(Path.Combine(back, "$SystemUpdate")) && Directory.Exists(Path.Combine(back, "media")), "system update is skipped");
        Directory.Delete(back, true);

        // A full image with a video partition in front.
        using (var f = File.Create(iso2)) { f.Position = 0x02080000; using (var i = File.OpenRead(iso)) i.CopyTo(f); }
        using (var d = new Disc(iso2)) { Check(d.Layout == "XGD3" && d.Find("DEFAULT.XEX") != null, "full image"); d.SaveImage(Path.Combine(dir, "part.iso"), Job.None); }
        Check(File.ReadAllBytes(Path.Combine(dir, "part.iso")).SequenceEqual(File.ReadAllBytes(iso)), "game partition copy");

        string god;
        using (var d = new Disc(iso2)) god = GodStream.Create(d, d.Image.Length - d.Start, new GameInfo { Name = "Game", TitleID = "4D5307E6", MediaID = "11223344", Disc = 1, DiscCount = 2 }, dir, Job.None);
        Check(god == Path.Combine(dir, @"4D5307E6\00007000\" + Path.GetFileName(god)) && GodStream.Verify(god, false, null, Job.None) == 0, "game on demand hashes");
        using (var d = new Disc(god)) { d.Extract(d.Root.Children, back, false, Job.None); Same(src, back); d.SaveImage(Path.Combine(dir, "god.iso"), Job.None); }
        Check(File.ReadAllBytes(Path.Combine(dir, "god.iso")).Take((int)new FileInfo(iso).Length).SequenceEqual(File.ReadAllBytes(iso)), "game on demand to image");
        var old = new X360.SVOD.SVODPackage(god, GodStream.DataFolder(god));
        Check(old.IsValid && old.Header.TitleID == 0x4D5307E6, "old engine opens the game on demand");
        old.Close();
        string part = Path.Combine(GodStream.DataFolder(god), "Data0000");
        using (var f = new FileStream(part, FileMode.Open)) { f.Position = 0x5000; f.WriteByte(1); f.WriteByte(2); f.WriteByte(3); }
        Check(GodStream.Verify(god, false, null, Job.None) > 0 && GodStream.Verify(god, true, Config.Keys(2, null), Job.None) > 0 && GodStream.Verify(god, false, null, Job.None) == 0, "game on demand repair");

        var stop = new Job { Stop = true };
        string half = Path.Combine(dir, "half.iso");
        Throws(() => Disc.Rebuild(iso, half, stop), "stop"); Check(!File.Exists(half), "no half-written image stays");
        Throws(() => new Disc(new MemoryStream(Noise(0x20000, 5))).Dispose(), "junk disc");
    }

    static byte[] Xex()
    {
        var x = Noise(70000, 9);
        Array.Clear(x, 0, 0x400);
        Encoding.ASCII.GetBytes("XEX2").CopyTo(x, 0);
        Be.Put32(x, 0x10, 0x100); Be.Put32(x, 0x14, 1); Be.Put32(x, 0x18, 0x40006); Be.Put32(x, 0x1C, 0x80);
        Be.Hex("1122334400000001000000004D5307E600000203").CopyTo(x, 0x80);
        Be.Put32(x, 0x278, 0xFFFFFFFF);
        return x;
    }

    static void Same(string a, string b)
    {
        Func<string, string[]> names = d => Directory.GetFileSystemEntries(d, "*", SearchOption.AllDirectories).Select(f => f.Substring(d.Length)).OrderBy(f => f, StringComparer.Ordinal).ToArray();
        string[] list = names(a), other = names(b);
        Check(list.SequenceEqual(other), "same files, missing " + string.Join(", ", list.Except(other).Take(5)) + " extra " + string.Join(", ", other.Except(list).Take(5)));
        foreach (string f in list) if (File.Exists(a + f)) Check(File.ReadAllBytes(a + f).SequenceEqual(File.ReadAllBytes(b + f)), "same content " + f);
    }

    static double Error(Bitmap a, Bitmap b)
    {
        byte[] x = Texture.ToArgb(a), y = Texture.ToArgb(b);
        Check(x.Length == y.Length, "same size");
        return Math.Sqrt(x.Zip(y, (p, q) => (double)(p - q) * (p - q)).Average());
    }

    static Bitmap Sample(int w, int h)
    {
        var b = new Bitmap(w, h);
        using (var g = Graphics.FromImage(b))
        using (var brush = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0, 0, w, h), Color.Orange, Color.FromArgb(120, 20, 60, 200), 30f)) { g.FillRectangle(brush, 0, 0, w, h); g.FillEllipse(Brushes.White, w / 4, h / 4, w / 3, h / 3); }
        return b;
    }

    static void Textures(string dir)
    {
        var asset = new AuroraAsset();
        foreach (int slot in new[] { 0, 1, 2, 4, 5, 6 })
            foreach (bool compress in new[] { true, false })
                using (Bitmap b = Sample(AuroraAsset.SizeOf(slot).Width, AuroraAsset.SizeOf(slot).Height))
                {
                    asset.Set(slot, b, compress);
                    using (Bitmap c = asset.Get(slot)) Check(Error(b, c) < (compress ? 9 : 0.01), "picture " + slot + " " + compress);
                }
        var all = new AuroraAsset(asset.Save());
        Check(Enumerable.Range(0, 25).All(i => all.Has(i) == asset.Has(i)), "asset file");
        var shots = new AuroraAsset(asset.Save("SS"));
        Check(shots.Has(5) && shots.Has(6) && !shots.Has(0), "one kind only");
        Throws(() => new AuroraAsset(Noise(9000, 1)), "junk asset");
        // Known header from the original converter.
        byte[] h, v;
        using (Bitmap b = Sample(420, 96)) Texture.Encode(b, true, out h, out v);
        Check(Be.Hex(h) == "0000000300000001000000000000000000000000FFFF0000FFFF00000400000200000054000BE1A300000D100000000000000A00" && v.Length == 65536, "texture header");
    }

    static void Archives(string dir)
    {
        foreach (int version in new[] { 1, 3 })
        {
            var x = new Xzp { Version = version };
            x.Entries.Add(new Xzp.Entry { Name = @"skin\main.xur", Data = Noise(500, 1) });
            x.Entries.Add(new Xzp.Entry { Name = "a.png", Data = new byte[0] });
            string f = Path.Combine(dir, "t.xzp");
            File.WriteAllBytes(f, x.Save());
            Xzp y = Xzp.Load(f);
            Check(y.Version == version && y.Entries.Count == 2 && y.Entries[0].Name == @"skin\main.xur" && y.Entries[0].Data.SequenceEqual(x.Entries[0].Data), "archive version " + version);
        }
    }

    // A small layout file with every way a colour can be stored: text, a figure with line and fade, and an animation.
    static byte[] Layout(uint text, uint line, uint stop, uint moving)
    {
        string[] words = { "XuiCanvas", "XuiText", "label", "XuiFigure", "box", "start" };
        var s = new List<byte>(); var d = new List<byte>();
        Action<List<byte>, uint, int> put = (to, v, n) => { while (n-- > 0) to.Add((byte)(v >> n * 8)); };
        foreach (string w in words) { put(s, (uint)w.Length, 2); s.AddRange(Encoding.BigEndianUnicode.GetBytes(w)); }
        put(d, 1, 2); put(d, 6, 1); put(d, 2, 4);                                      // canvas, two children and an animation
        put(d, 2, 2); put(d, 1, 1); put(d, 2, 2); put(d, 1, 1); put(d, 1, 1); put(d, 3, 2); put(d, 1, 1); put(d, 2, 1); put(d, text, 4);
        put(d, 4, 2); put(d, 1, 1); put(d, 3, 2); put(d, 1, 1); put(d, 1, 1); put(d, 5, 2); put(d, 1 << 3 | 1, 1); put(d, 3, 1);
        put(d, 2, 2); put(d, 1 << 3 | 1, 1); put(d, 3, 1); put(d, 0x3F800000, 4); put(d, line, 4);      // line
        put(d, 1, 2); put(d, 1, 1); put(d, 8, 1);                                      // fill with a fade of two colours
        put(d, 4, 2); put(d, 1 << 3 | 1, 1); put(d, 12, 1); put(d, 2, 1); put(d, stop, 4); put(d, stop, 4); put(d, 2, 1); put(d, 0, 4); put(d, 0x3F800000, 4);
        put(d, 1, 4); put(d, 6, 2); put(d, 7, 4); put(d, 0, 1); put(d, 0, 2);            // one named frame
        put(d, 1, 4); put(d, 5, 2); put(d, 1, 4); put(d, 2, 1); put(d, 0, 1); put(d, 1, 1); put(d, 1, 1); put(d, 1, 4); put(d, 0, 4); put(d, 50, 4); put(d, moving, 4);   // box: fill colour
        var f = new List<byte>(Encoding.ASCII.GetBytes("XUIB"));
        put(f, 5, 4); put(f, 0, 4); put(f, 12, 2); put(f, (uint)(44 + s.Count + d.Count), 4); put(f, 2, 2);
        f.AddRange(Encoding.ASCII.GetBytes("STRN")); put(f, 44, 4); put(f, (uint)s.Count, 4);
        f.AddRange(Encoding.ASCII.GetBytes("DATA")); put(f, (uint)(44 + s.Count), 4); put(f, (uint)d.Count, 4);
        return f.Concat(s).Concat(d).ToArray();
    }

    static byte[] Png(uint left, uint right)
    {
        using (var b = new Bitmap(8, 4)) { for (int x = 0; x < 8; x++) for (int y = 0; y < 4; y++) b.SetPixel(x, y, Color.FromArgb((int)(x < 4 ? left : right))); var m = new MemoryStream(); b.Save(m, System.Drawing.Imaging.ImageFormat.Png); return m.ToArray(); }
    }

    static void Themes()
    {
        byte[] old = Layout(0xFFCDD6F4, 0xEB89B4FA, 0x40112233, 0xFF89B4FA);
        Check(string.Join(" ", Xur.Colours(old).Select(c => c.Kind + c.Argb.ToString("X8"))) == "TFFCDD6F4 KEB89B4FA P40112233 P40112233 LFF89B4FA", "colours of a layout file");
        Xur.Node top = new Xur(old).Root;
        Check(top.Children.Count == 2 && (uint)top.Children[0].Props["XuiText.1"] == 0xFFCDD6F4 && (float)((Dictionary<string, object>)top.Children[1].Props["XuiFigure.0"])["XuiFigureStroke.0"] == 1f, "settings of the elements");
        Check(top.Lines.Single().Target == top.Children[1] && top.Lines[0].Paths[0].SequenceEqual(new[] { "XuiFigure.1", "XuiFigureFill.1" }) && (uint)top.Lines[0].Keys.Single().Value[0] == 0xFF89B4FA, "animation of an element");
        for (int n = 0; n < old.Length; n++) Throws(() => Xur.Colours(old.Take(n).ToArray()), "layout file cut at " + n);
        for (int n = 0; n < old.Length; n++) { var bad = (byte[])old.Clone(); bad[n] ^= 0xFF; try { Xur.Colours(bad); } catch (InvalidDataException) { } }       // must not hang or crash
        checks++;

        var x = new Xzp();
        x.Entries.Add(new Xzp.Entry { Name = "a.xur", Data = old });
        x.Entries.Add(new Xzp.Entry { Name = "broken.xur", Data = new byte[50] });
        x.Entries.Add(new Xzp.Entry { Name = @"Images\icon.png", Data = Png(0x8089B4FA, 0xFF00FF00) });
        x.Entries.Add(new Xzp.Entry { Name = @"Images\background.png", Data = Png(0xFF000000, 0xFF000000) });
        x.Entries.Add(new Xzp.Entry { Name = "skin.meta", Data = Encoding.UTF8.GetBytes("{ \"skinname\": \"Old\", \"author\": \"A\" }") });
        byte[] before = x.Save();
        var s = new Skin(x);
        Check(s.Unread == 1 && s.Name == "Old" && s.Colours.Count == 3 && s.Colours.Single(c => c.Was == 0x89B4FA).Count == 2, "skin is read");
        s.Colours.Single(c => c.Was == 0x89B4FA).Now = 0xD20F39;
        s.NewBackground = Png(0xFF0000FF, 0xFF0000FF);
        Xzp made = s.Make("New", true, null);
        Check(made.Entries[0].Data.SequenceEqual(Layout(0xFFCDD6F4, 0xEBD20F39, 0x40112233, 0xFFD20F39)), "only the chosen colour changes");
        Check(made.Entries[1].Data.SequenceEqual(x.Entries[1].Data), "an unreadable layout file stays as it was");
        using (var b = new Bitmap(new MemoryStream(made.Entries[2].Data))) Check((uint)b.GetPixel(0, 0).ToArgb() == 0x80D20F39 && (uint)b.GetPixel(7, 0).ToArgb() == 0xFF00FF00, "icon colours");
        using (var b = new Bitmap(new MemoryStream(made.Entries[3].Data))) Check(b.Width == 8 && b.Height == 4 && (uint)b.GetPixel(3, 2).ToArgb() == 0xFF0000FF, "background");
        Check(Encoding.UTF8.GetString(made.Entries[4].Data) == "{ \"skinname\": \"New\", \"author\": \"A\" }", "theme name");
        Check(x.Save().SequenceEqual(before), "the first skin is not changed");
        Check(s.Make("Old", false, null).Entries[2].Data.SequenceEqual(x.Entries[2].Data), "icons can stay");
        s.OneColour(0x00AA00);
        Check(s.Colours.Single(c => c.Was == 0x89B4FA).Now == 0x00AA00 && !s.Colours.Single(c => c.Was == 0xCDD6F4).Changed, "one colour for everything");
    }

    // Sounds are put into layout files of the same shape as the ones of Aurora, with and without the table of totals.
    static void SkinSounds()
    {
        foreach (bool totals in new[] { false, true })
        {
            var x = new Xzp();
            x.Entries.Add(new Xzp.Entry { Name = "Aurora_Loading.xur", Data = Screen("XuiScene", totals) });
            x.Entries.Add(new Xzp.Entry { Name = "Aurora_Main.xur", Data = Screen("XuiScene", totals) });
            x.Entries.Add(new Xzp.Entry { Name = "Aurora_Skin.xur", Data = Screen("XuiVisual", totals) });
            var s = new Skin(x);
            Check(s.Sounds.Count == 4 && s.Sounds.All(a => a.CanAdd && a.Files.Count == 0), "a skin without sounds");
            Check(s.Make("", true, null).Save().SequenceEqual(x.Save()), "nothing chosen, nothing changed");
            for (int i = 0; i < 4; i++) s.Sounds[i].New = new[] { (byte)i };
            Xzp made = s.Make("", true, null);
            Func<string, string> heard = n => string.Join(" ", new Xur(made.Entries.Single(e => e.Name == n).Data).Sounds.Select(a => a.Role + "=" + a.File));
            Check(heard("Aurora_Loading.xur") == @"=Sounds\Better360_start.wav" && heard("Aurora_Main.xur") == @"music=Sounds\Better360_music.wav", "start and music");
            Check(heard("Aurora_Skin.xur") == @"move=Sounds\Better360_move.wav press=Sounds\Better360_press.wav", "buttons");
            byte[] button = made.Entries[2].Data;
            Check(Be.U32(button, 14) == button.Length && (!totals || Enumerable.Range(0, 10).Select(i => Be.U32(button, 20 + i * 4)).SequenceEqual(new uint[] { 4, 7, 3, 5, 1, 1, 5, 1, 2, 2 })), "totals in the head");
            Check(made.Entries.Count == 7 && made.Entries[6].Data[0] == 3, "sound files");

            // What was made is a normal skin again: its sounds can be changed and taken away.
            var again = new Skin(made);
            Check(again.Sounds.Count == 4 && again.Sounds.All(a => a.Files.Count == 1), "sounds are found again");
            again.Sounds[1].Silent = true; again.Sounds[2].New = new byte[] { 9 };
            Xzp other = again.Make("", true, null);
            Check(other.Entries.Count == 6 && other.Entries.Single(e => e.Name.Contains("_move")).Data[0] == 9 && !new Skin(other).Sounds[1].Files.Any() && new Skin(other).Sounds[3].Files.Count == 1, "sounds are replaced and removed");
        }
        // One second of a tone becomes a plain WAV file, and a long sound is cut.
        var wav = new MemoryStream(); var w = new BinaryWriter(wav);
        w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + 44100 * 2); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(44100); w.Write(88200); w.Write((short)2); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(44100 * 2);
        for (int i = 0; i < 44100; i++) w.Write((short)(8000 * Math.Sin(i * 0.06)));
        string file = Path.Combine(Path.GetTempPath(), "better360-test-" + Process.GetCurrentProcess().Id + ".wav");
        File.WriteAllBytes(file, wav.ToArray());
        try
        {
            bool cut;
            byte[] all = Audio.ToWav(file, 5, out cut);
            Check(!cut && Encoding.ASCII.GetString(all, 0, 4) == "RIFF" && BitConverter.ToInt16(all, 20) == 1 && Math.Abs(BitConverter.ToInt32(all, 40) / (double)BitConverter.ToInt32(all, 28) - 1) < 0.05, "sound is read");
            byte[] half = Audio.ToWav(file, 0.5, out cut);
            Check(cut && Math.Abs(BitConverter.ToInt32(half, 40) / (double)BitConverter.ToInt32(half, 28) - 0.5) < 0.01 && Math.Abs((int)BitConverter.ToInt16(half, half.Length - 2)) < 5, "long sound is cut and fades out");
            File.WriteAllText(file, "this is not a sound");
            Throws(() => Audio.ToWav(file, 5, out cut), "no sound");
        }
        finally { File.Delete(file); }
    }

    // A canvas with one scene or button, which has the frames of a button and one text inside.
    static byte[] Screen(string kind, bool totals)
    {
        string[] words = { "XuiCanvas", kind, "name", "XuiText", "label", "Focus", "Press" };
        var s = new List<byte>(); var d = new List<byte>(); var f = new List<byte>(Encoding.ASCII.GetBytes("XUIB"));
        Action<List<byte>, uint, int> put = (to, v, n) => { while (n-- > 0) to.Add((byte)(v >> n * 8)); };
        foreach (string w in words) { put(s, (uint)w.Length, 2); s.AddRange(Encoding.BigEndianUnicode.GetBytes(w)); }
        put(d, 1, 2); put(d, 2, 1); put(d, 1, 4);
        put(d, 2, 2); put(d, 7, 1); put(d, 1, 2); put(d, 4, 1); put(d, 1, 4); put(d, 3, 2); for (int i = kind == "XuiScene" ? 2 : 1; i > 0; i--) put(d, 0, 1);
        put(d, 1, 4); put(d, 4, 2); put(d, 1, 1); put(d, 4, 2); put(d, 4, 1); put(d, 1, 4); put(d, 5, 2); put(d, 2 << 3 | 1, 1); put(d, 7, 1); put(d, 5, 2); put(d, 0xFFCDD6F4, 4); put(d, 0x800F0F0F, 4);
        put(d, 2, 4); put(d, 6, 2); put(d, 6, 4); put(d, 0, 1); put(d, 0, 2); put(d, 7, 2); put(d, 30, 4); put(d, 0, 1); put(d, 0, 2); put(d, 0, 4);
        int head = totals ? 60 : 20;
        put(f, 5, 4); put(f, totals ? 1u : 0u, 4); put(f, 12, 2); put(f, (uint)(head + 24 + s.Count + d.Count), 4); put(f, 2, 2);
        if (totals) foreach (uint n in new uint[] { 3, 5, 2, 0, 0, 0, 0, 0, 2, 2 }) put(f, n, 4);
        f.AddRange(Encoding.ASCII.GetBytes("STRN")); put(f, (uint)head + 24, 4); put(f, (uint)s.Count, 4);
        f.AddRange(Encoding.ASCII.GetBytes("DATA")); put(f, (uint)(head + 24 + s.Count), 4); put(f, (uint)d.Count, 4);
        return f.Concat(s).Concat(d).ToArray();
    }

    // Two skins that differ only in colours: recolouring the layouts of the first must give exactly the second.
    static void RealSkins(string first, string second)
    {
        Xzp a = Xzp.Load(first), b = Xzp.Load(second);
        Check(new Skin(a).Unread == 0, "all layout files are read");
        foreach (Xzp.Entry e in a.Entries.Where(e => e.Kind == "XUR"))
        {
            List<Xur.Spot> here = Xur.Colours(e.Data), there = Xur.Colours(b.Entries.Single(o => o.Name == e.Name).Data);
            var copy = (byte[])e.Data.Clone();
            for (int i = 0; i < here.Count; i++) { Check(here[i].At == there[i].At && here[i].Kind == there[i].Kind, e.Name); Be.Put32(copy, here[i].At, there[i].Argb); }
            Check(copy.SequenceEqual(b.Entries.Single(o => o.Name == e.Name).Data), e.Name + " is exact");
        }
    }

    static void Parsers(string dir)
    {
        var l = Ftp.Parse("drwxrwxrwx 1 root root 0 Jan 01 2005 Hdd1\r\n-rwxrwxrwx   1 root  root    123456 Jan 01 10:00 my file.bin\r\n01-01-05 10:00AM <DIR> Flash\r\n");
        Check(l.Count == 3 && l[0].Name == "Flash" && l[1].Name == "Hdd1" && l[2].Name == "my file.bin" && l[2].Size == 123456 && !l[2].IsFolder, "FTP list");
        var u = Online.ParseUpdates("{\"Type\":1,\"MediaIDS\":[{\"MediaID\":\"AA\",\"Updates\":[{\"TitleUpdateID\":\"5\",\"Version\":\"3\",\"Size\":\"9\",\"UploadDate\":\"2015-01-16 00:00:00\",\"Name\":\"N\"}]},{\"MediaID\":\"BB\",\"Updates\":[{\"TitleUpdateID\":\"6\",\"Version\":\"1\"}]}]}", "BB");
        Check(u.Count == 2 && u[0].ID == "6" && u[0].Match != "" && u[1].Date == "2015-01-16", "title updates");
        Config.FilePath = Path.Combine(dir, "c.ini");
        Config.Set("a", "x=y"); Config.SetSecret("p", "geheim");
        Check(Config.Get("a") == "x=y" && Config.Secret("p", "") == "geheim" && !File.ReadAllText(Config.FilePath).Contains("geheim"), "settings");
    }

    static void Names(string dir)
    {
        PkgHeader h = PkgHeader.Blank(false);
        h.Type = 0xD0000; h.TitleID = "58410A57"; h.Game = "Big: Game"; h.SetName("Add/On", 0);
        Check(Organizer.Fill("{Type}\\{Game}\\{TitleID}\\{TypeID}\\{File}", h, "abc") == @"Arcade game\Big Game\58410A57\000D0000\abc", "folder pattern");
        Check(h.InstallPath("abc") == @"Content\0000000000000000\58410A57\000D0000\abc", "install path");
        h.Type = 1; h.ProfileID = "E000000000000001";
        Check(h.InstallPath("s") == @"Content\E000000000000001\58410A57\00000001\s", "save path");
        h.Type = 0x9000; "000002081842C251CA441FCA444D07D9".ToCharArray();
        Be.Hex("0000004018421251CA441FCA444D07D9").CopyTo(h.Raw, 0x3E1);
        Check(Organizer.Fill("{Gender}\\{AvatarType}\\{File}", h, "x") == @"Male\Hats\x", "avatar pattern");
    }

    static void Gallery(string dir)
    {
        string root = Path.Combine(dir, "avatars", "items"), item = Path.Combine(root, "A game", "A shirt"), odd = Path.Combine(root, "A game", "Black", "White shoes");
        Directory.CreateDirectory(item); Directory.CreateDirectory(odd);
        foreach (string d in new[] { item, odd }) File.WriteAllBytes(Path.Combine(d, Guid.NewGuid() + ".bin"), new byte[1]);
        foreach (string chosen in new[] { root, Path.Combine(dir, "avatars"), Path.Combine(root, "A game"), item }) Check(AvatarGallery.Library.FindRoot(chosen) == root, "items folder from " + chosen);
        string none = Path.Combine(dir, "none"); Directory.CreateDirectory(none);
        Check(AvatarGallery.Library.FindRoot(none) == none, "folder without items");
    }

    static void Real(string folder, string dir)
    {
        int n = 0;
        foreach (string f in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
        {
            byte[] start = new byte[4];
            using (var s = File.OpenRead(f)) if (s.Read(start, 0, 4) < 4 || !PkgHeader.IsPackage(start)) continue;
            string copy = Path.Combine(dir, "real");
            using (var s = new Stfs(f))
            {
                Check(s.Verify(Job.None) == 0 && s.Header.HashValid, "hashes of " + f);
                Stfs.Write(copy, s.Header, s.Root, s, Config.Keys(2, null), Job.None);
                using (var a = new Stfs(f)) using (var b = new Stfs(copy))
                    foreach (PkgNode p in a.Root.All.Where(p => !p.IsFolder)) Check(a.Extract(p).SequenceEqual(b.Extract(b.Root.Find(p.Path))), "content of " + f);
            }
            if (++n == 200) break;
        }
        Console.WriteLine(n + " real packages rewritten and compared");
    }

    // ---- network ----

    // Answers like the FTP server of a console: basic commands, one transfer at a time, relative names only.
    class FakeConsole
    {
        public readonly string Root; public readonly int Port;
        readonly System.Net.Sockets.TcpListener listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        public FakeConsole(string root)
        {
            Root = root; listener.Start(); Port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
            new System.Threading.Thread(() => { try { while (true) { var c = listener.AcceptTcpClient(); new System.Threading.Thread(() => { try { Serve(c); } catch (IOException) { } }) { IsBackground = true }.Start(); } } catch (System.Net.Sockets.SocketException) { } }) { IsBackground = true }.Start();
        }
        public void Stop() { listener.Stop(); }
        void Serve(System.Net.Sockets.TcpClient c)
        {
            var s = c.GetStream();
            var r = new StreamReader(s, Encoding.GetEncoding(1252));
            Action<string> say = t => { byte[] b = Encoding.GetEncoding(1252).GetBytes(t + "\r\n"); s.Write(b, 0, b.Length); };
            string at = "/", from = null, line; System.Net.Sockets.TcpListener data = null;
            Func<string, string> full = n => Path.Combine(Root, ((n.StartsWith("/") ? n : at.TrimEnd('/') + "/" + n)).Trim('/').Replace('/', '\\'));
            say("220-Welcome\r\n220 Fake console");
            while ((line = r.ReadLine()) != null)
            {
                string cmd = line.Split(' ')[0].ToUpperInvariant(), arg = line.Length > cmd.Length ? line.Substring(cmd.Length + 1) : "";
                switch (cmd)
                {
                    case "USER": say("331 Password"); break;
                    case "PASS": say(arg == "xbox" ? "230 In" : "530 No"); break;
                    case "TYPE": say("200 Ok"); break;
                    case "CWD": if (Directory.Exists(full(arg))) { at = arg.StartsWith("/") ? arg : at.TrimEnd('/') + "/" + arg; say("250 Ok"); } else say("550 No such folder"); break;
                    case "MKD": if (Directory.Exists(Path.GetDirectoryName(full(arg)))) { Directory.CreateDirectory(full(arg)); say("257 Made"); } else say("550 No"); break;
                    case "PASV": data = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0); data.Start(); int p = ((System.Net.IPEndPoint)data.LocalEndpoint).Port; say("227 Entering Passive Mode (10,0,0,1," + p / 256 + "," + p % 256 + ")"); break;
                    case "LIST": case "RETR": case "STOR":
                        if (cmd == "RETR" && !File.Exists(full(arg))) { say("550 No such file"); break; }
                        say("150 Open");
                        using (var d = data.AcceptTcpClient()) using (var ds = d.GetStream())
                        {
                            if (cmd == "LIST") { byte[] b = Encoding.GetEncoding(1252).GetBytes(string.Concat(new DirectoryInfo(full("")).GetFileSystemInfos().Select(f => (f is DirectoryInfo ? "d" : "-") + "rwxrwxrwx 1 root root " + (f is FileInfo ? ((FileInfo)f).Length : 0) + " Jan 01 2010 " + f.Name + "\r\n"))); ds.Write(b, 0, b.Length); }
                            else if (cmd == "RETR") using (var f = File.OpenRead(full(arg))) f.CopyTo(ds);
                            else using (var f = File.Create(full(arg))) ds.CopyTo(f);
                        }
                        data.Stop(); say("226 Done"); break;
                    case "DELE": File.Delete(full(arg)); say("250 Ok"); break;
                    case "RMD": if (Directory.GetFileSystemEntries(full(arg)).Length == 0) { Directory.Delete(full(arg)); say("250 Ok"); } else say("550 Not empty"); break;
                    case "RNFR": from = full(arg); say("350 Go on"); break;
                    case "RNTO": File.Move(from, full(arg)); say("250 Ok"); break;
                    case "QUIT": say("221 Bye"); return;
                    default: say("502 Unknown"); break;
                }
            }
        }
    }

    static void Net(string dir)
    {
        Config.FilePath = Path.Combine(dir, "c.ini");
        string root = Path.Combine(dir, "xbox");
        Directory.CreateDirectory(Path.Combine(root, "Hdd1"));
        var console = new FakeConsole(root);
        Throws(() => Ftp.Connect(), "no address yet");
        Config.Set("ftp.host", "127.0.0.1"); Config.Set("ftp.port", console.Port.ToString());
        Throws(() => new Ftp("127.0.0.1", console.Port, "xbox", "wrong").Dispose(), "wrong password");

        string iso = Path.Combine(dir, "g.iso"), src = Path.Combine(dir, "src"), god;
        Directory.CreateDirectory(src); File.WriteAllBytes(Path.Combine(src, "a.bin"), Noise(900000, 1));
        Disc.Write(DiscNode.FromFolder(src), null, iso, Job.None);
        using (var d = new Disc(iso)) god = GodStream.Create(d, d.Image.Length, new GameInfo { Name = "G", TitleID = "4D5307E6", MediaID = "11223344", Disc = 2, DiscCount = 2 }, dir, Job.None);
        PkgHeader h = PkgHeader.Blank(false); h.Type = 0xB0000; h.TitleID = "4D5307E6";
        var files = new PkgNode { Name = "", IsFolder = true }; files.Add("a.bin", false, Path.Combine(src, "a.bin"));
        string tu = Path.Combine(dir, "TU_12345"), tuNew = Path.Combine(dir, "tu00000001_00000000");
        Stfs.Write(tu, h, files, null, Config.Keys(2, null), Job.None); File.Copy(tu, tuNew);

        var items = new[] { god, tu, tuNew }.Select(LibItem.Read).ToList();
        int sent = 0, skipped = 0;
        using (Ftp f = Ftp.Connect()) Uploader.Send(f, items, "/Hdd1", false, Job.None, ref sent, ref skipped);
        string placed = Path.Combine(root, @"Hdd1\Content\0000000000000000\4D5307E6\00007000", Path.GetFileName(god));
        Check(sent == 3 && File.ReadAllBytes(placed).SequenceEqual(File.ReadAllBytes(god)) && GodStream.Verify(placed, false, null, Job.None) == 0, "uploaded game");
        Check(File.Exists(Path.Combine(root, @"Hdd1\Cache\TU_12345")) && File.Exists(Path.Combine(root, @"Hdd1\Content\0000000000000000\4D5307E6\000B0000\tu00000001_00000000")), "title update folders");
        // A broken upload is sent again, complete files are not.
        string part = Path.Combine(placed + ".data", "Data0000");
        File.WriteAllBytes(part, new byte[100]);
        sent = skipped = 0;
        using (Ftp f = Ftp.Connect()) Uploader.Send(f, items, "/Hdd1", false, Job.None, ref sent, ref skipped);
        Check(sent == 1 && skipped == 2 && GodStream.Verify(placed, false, null, Job.None) == 0, "broken upload is repaired");

        using (Ftp f = Ftp.Connect())
        {
            Check(f.List("/Hdd1").Select(i => i.Name).SequenceEqual(new[] { "Cache", "Content" }), "list");
            f.Rename("/Hdd1/Cache", "TU_12345", "TU_9"); Check(f.Download("/Hdd1/Cache", "TU_9").SequenceEqual(File.ReadAllBytes(tu)), "rename and download");
            Throws(() => f.Download("/Hdd1/Cache", "none"), "missing file");
            f.Delete("/Hdd1", f.List("/Hdd1").First(i => i.Name == "Content")); Check(!Directory.Exists(Path.Combine(root, @"Hdd1\Content")), "delete a folder");
        }
        string ini = Uploader.DiskSwapper(new[] { items[0] });
        Check(ini.Contains("[4d5307e6]") && ini.Contains("disk2 = Hdd:\\Content\\0000000000000000\\4d5307e6\\00007000\\" + Path.GetFileName(god)), "DiskSwapper entry");
        File.WriteAllText(Path.Combine(root, @"Hdd1\multi.ini"), ";Old\r\n[aaaaaaaa]\r\ndisk1 = x\r\n\r\n;G\r\n[4d5307e6]\r\ndisk1 = old\r\n");
        Uploader.AddToMultiIni(ini); Uploader.AddToMultiIni(ini);
        string merged = File.ReadAllText(Path.Combine(root, @"Hdd1\multi.ini"));
        Check(merged.Contains("[aaaaaaaa]") && !merged.Contains("= old") && merged.Split('[').Length == 3, "multi.ini keeps other games and has no doubles");
        console.Stop();
        using (Ftp f = new Ftp("127.0.0.1", new FakeConsole(root).Port, "xbox", "xbox")) Throws(() => f.Send("CWD a\r\nDELE b"), "line breaks are refused");
        string junk = Path.Combine(dir, "junk.db"); File.WriteAllBytes(junk, Noise(5000, 1));
        Throws(() => AuroraDb.Read(junk), "junk database");
    }

    static void OnlineServices(string dir)
    {
        Check(Online.SearchTitles("Halo 3").Any(t => t.Key == "4D5307E6"), "title search");
        var updates = Online.TitleUpdates("4D5307E6", "1B3DCDA5");
        Check(updates.Count > 0 && updates[0].MediaID == "1B3DCDA5" && updates[0].Match != "", "title updates");
        string file = Online.DownloadUpdate(updates[0], dir);
        using (var s = new Stfs(file)) Check(s.Header.Type == 0xB0000 && s.Header.TitleID == "4D5307E6" && s.Verify(Job.None) == 0 && s.Header.HashValid, "downloaded update");
        Console.WriteLine("  update " + Path.GetFileName(file) + ": " + PkgHeader.Read(file).SignatureState());
        var covers = Online.Covers("4D5307E6");
        using (var i = Image.FromStream(new MemoryStream(Online.Get(covers[0].Url)))) Check(i.Width > 300, "cover");
        var art = Online.StoreArt("4D5307E6", "en-US");
        Check(art.Any(a => a.Slot == 4) && art.Any(a => a.Slot == 5), "store art");
        Console.WriteLine("  " + covers.Count + " covers, " + art.Count + " store pictures");
    }

    // ---- profile ----

    // A minimal GPD: header, tables for 512 entries, then the data.
    static byte[] Gpd(params object[][] entries)     // space, id, data
    {
        var data = new MemoryStream();
        var b = new byte[24 + 512 * 18 + 512 * 8];
        Encoding.ASCII.GetBytes("XDBF").CopyTo(b, 0);
        Be.Put32(b, 4, 0x10000); Be.Put32(b, 8, 512); Be.Put32(b, 12, (uint)entries.Length); Be.Put32(b, 16, 512); Be.Put32(b, 20, 1);
        int at = 24;
        foreach (object[] e in entries.OrderBy(e => (int)e[0]).ThenBy(e => (long)e[1]))
        {
            var d = (byte[])e[2];
            Be.Put16(b, at, (int)e[0]); Be.Put64(b, at + 2, (ulong)(long)e[1]); Be.Put32(b, at + 10, (uint)data.Length); Be.Put32(b, at + 14, (uint)d.Length);
            data.Write(d, 0, d.Length); at += 18;
        }
        Be.Put32(b, 24 + 512 * 18, (uint)data.Length); Be.Put32(b, 28 + 512 * 18, (uint)(0xFFFFFFFF - data.Length));
        return b.Concat(data.ToArray()).ToArray();
    }
    static byte[] Uni(string s) { return Encoding.BigEndianUnicode.GetBytes(s + "\0"); }
    static byte[] Goal(int id, uint worth, string name) { var h = new byte[28]; Be.Put32(h, 0, 28); Be.Put32(h, 4, (uint)id); Be.Put32(h, 8, 1); Be.Put32(h, 12, worth); return h.Concat(Uni(name)).Concat(Uni("Done " + name)).Concat(Uni("Do " + name)).ToArray(); }
    static byte[] Played(uint title, uint count, uint worth, string name) { var h = new byte[40]; Be.Put32(h, 0, title); Be.Put32(h, 4, count); Be.Put32(h, 12, worth); return h.Concat(Uni(name)).ToArray(); }
    static byte[] Setting32(uint id, uint value) { var h = new byte[24]; Be.Put32(h, 0, id); h[8] = 1; Be.Put32(h, 16, value); return h; }

    static void Profile(string dir)
    {
        string dash = Path.Combine(dir, "FFFE07D1.gpd"), game = Path.Combine(dir, "4D5307E6.gpd"), other = Path.Combine(dir, "58410A57.gpd");
        var sync = new Func<int, object[][]>(ns => new[] { new object[] { ns, 0x100000000, new byte[0] }, new object[] { ns, 0x200000000, new byte[24] } });
        File.WriteAllBytes(dash, Gpd(new[] { new object[] { 3, 0x10040006L, Setting32(0x10040006, 0) }, new object[] { 3, 0x10040012L, Setting32(0x10040012, 1) }, new object[] { 3, 0x10040013L, Setting32(0x10040013, 0) }, new object[] { 4, 0x4D5307E6L, Played(0x4D5307E6, 2, 30, "Halo 3") } }.Concat(sync(3)).Concat(sync(4)).ToArray()));
        File.WriteAllBytes(game, Gpd(new[] { new object[] { 1, 1L, Goal(1, 10, "First") }, new object[] { 1, 2L, Goal(2, 20, "Second") }, new object[] { 5, 0x8000L, Uni("Halo 3") } }.Concat(sync(1)).ToArray()));
        File.WriteAllBytes(other, Gpd(new[] { new object[] { 1, 1L, Goal(1, 5, "Only") }, new object[] { 5, 0x8000L, Uni("Arcade") } }.Concat(sync(1)).ToArray()));

        var d = new X360.Profile.DashGPD(dash); var g = new X360.Profile.GameGPD(game, 0x4D5307E6);
        Check(d.IsValid && d.TitlesPlayed.Length == 1 && d.TitlesPlayed[0].Title.TrimEnd('\0') == "Halo 3", "game list");
        Check(g.IsValid && g.Achievements.Length == 2 && g.Achievements[0].Title.TrimEnd('\0') == "First", "achievements");
        g.Achievements[0].LockType = X360.Profile.FlagType.UnlockedOffline; Check(g.Achievements[0].Update(), "unlock offline");
        g.Achievements[1].LockType = X360.Profile.FlagType.UnlockedOnline; g.Achievements[1].UnlockTime = new DateTime(2012, 5, 31, 20, 15, 0); Check(g.Achievements[1].Update(), "unlock online");
        Check(d.UpdateTitle(g), "update the game list");
        Check(d.AddSetting(1076625425, "My motto", true, X360.Profile.SyncType.Server), "new motto");
        var o = new X360.Profile.GameGPD(other, 0x58410A57);
        Check(d.AddGameViaGPD(o), "add a game");
        o.Close(); g.Close(); d.Close();

        d = new X360.Profile.DashGPD(dash); g = new X360.Profile.GameGPD(game, 0x4D5307E6);
        Check(g.Achievements[0].Unlocked && g.Achievements[1].LockType == X360.Profile.FlagType.UnlockedOnline && g.Achievements[1].UnlockTime == new DateTime(2012, 5, 31, 20, 15, 0), "achievements are saved");
        var h = d.TitlesPlayed.First(t => t.TitleID == 0x4D5307E6);
        Check(h.EarnedCount == 2 && h.EarnedWorth == 30, "counts are saved, " + h.EarnedCount + " " + h.EarnedWorth);
        Check(d.TitlesPlayed.Length == 2 && d.TitlesPlayed.Any(t => t.TitleID == 0x58410A57 && t.PossibleWorth == 5), "added game is saved");
        Check(d.UserSettings.Any(s => s.ID == 1076625425 && ((string)s.Data).TrimEnd('\0') == "My motto"), "motto is saved");
        Check((uint)d.GetSetting(X360.Profile.GPDIDs.GCardCredit).Data == 30, "gamerscore is saved");
        g.Close(); d.Close();
    }

    // ---- drive ----

    static void Drive(string dir)
    {
        // A 64 MB memory unit: the storage partition starts at 0x7FF000.
        string image = Path.Combine(dir, "mu.bin"), file = Path.Combine(dir, "f.bin"), file2 = Path.Combine(dir, "f2.bin"), back = Path.Combine(dir, "back.bin");
        const int size = 64 << 20, start = 0x7FF000, cluster = 0x4000;
        var b = new byte[size];
        foreach (int at in new[] { 0, start })
        {
            int length = at == 0 ? start : size - start, clusters = length / cluster, fat = (clusters * 2 + 0xFFF) & ~0xFFF;
            Encoding.ASCII.GetBytes("XTAF").CopyTo(b, at);
            Be.Put32(b, at + 4, 0x12345678); Be.Put32(b, at + 8, 0x20); Be.Put32(b, at + 12, 1);
            Be.Put16(b, at + 0x1000, 0xFFF8); Be.Put16(b, at + 0x1002, 0xFFFF);
            for (int i = 0; i < cluster; i++) b[at + 0x1000 + fat + i] = 0xFF;
        }
        // One folder in the top folder, in cluster 2.
        const int fatStart = start + 0x1000, top = fatStart + 0x2000;
        Be.Put16(b, fatStart + 4, 0xFFFF);
        b[top] = 7; b[top + 1] = 0x10; Encoding.ASCII.GetBytes("Content").CopyTo(b, top + 2); Be.Put32(b, top + 44, 2); Be.Put32(b, top + 48, 0);
        for (int i = 0; i < cluster; i++) b[top + cluster + i] = 0xFF;
        File.WriteAllBytes(image, b);
        File.WriteAllBytes(file, Noise(100000, 4)); File.WriteAllBytes(file2, Noise(50000, 5));

        Func<X360.FATX.FATXDrive, X360.FATX.FATXFolderEntry> content = x => x.Partitions.First(p => p.PartitionName == "Content").Folders.Single();
        var d = new X360.FATX.FATXDrive(image);
        Check(d.Success && d.Partitions.Length == 2 && d.Partitions[0].Folders.Length == 0, "open the image, also an empty partition");
        var c = content(d);
        Check(c.AddFile("save.bin", file, X360.AddType.Replace) && c.AddFile("second", file2, X360.AddType.Replace) && c.AddFolder("inner"), "add");
        Check(c.Read().Folders.Single().AddFile("deep", file, X360.AddType.Replace), "add in a folder");
        for (int i = 0; i < 40; i++) Check(c.AddFile("many" + i, file2, X360.AddType.Replace), "add many");
        d.Close();
        d = new X360.FATX.FATXDrive(image); c = content(d);
        var r = c.Read();
        Check(r.Files.Length == 42 && r.Folders.Length == 1 && r.Files[0].Extract(back) && File.ReadAllBytes(back).SequenceEqual(File.ReadAllBytes(file)), "read back");
        Check(r.Folders[0].Read().Files.Single().Extract(back) && File.ReadAllBytes(back).SequenceEqual(File.ReadAllBytes(file)), "read back from a folder");
        Check(r.Files[0].Replace(file2) && r.Files[1].Delete(), "replace and delete");
        r.Files[2].Name = "renamed"; Check(r.Files[2].WriteEntry(), "rename");
        d.Close();
        d = new X360.FATX.FATXDrive(image); r = content(d).Read();
        Check(r.Files.Length == 41 && r.Files.Any(f => f.Name == "renamed") && r.Files.All(f => f.Name != "second"), "changes are saved");
        foreach (var f in r.Files) Check(f.Extract(back) && File.ReadAllBytes(back).SequenceEqual(File.ReadAllBytes(file2)), "content of " + f.Name);
        string folderOut = Path.Combine(dir, "out"); Directory.CreateDirectory(folderOut);
        Check(content(d).Extract(folderOut, true) && Directory.GetFiles(folderOut, "*", SearchOption.AllDirectories).Length == 42, "copy a whole folder");
        string copy = Path.Combine(dir, "copy.img");
        d.CopyImage(copy, false, x => { });
        d.Close();
        Check(File.ReadAllBytes(copy).SequenceEqual(File.ReadAllBytes(image)), "the image is complete");
        d = new X360.FATX.FATXDrive(image);
        Check(content(d).Read().Files[0].Delete(), "delete");
        Throws(() => d.CopyImage(file, true, x => { }), "a file that is no image is refused");
        d.CopyImage(copy, true, x => { });
        Check(content(d).Read().Files.Length == 41, "the restored drive is read again");
        d.Close();
        Check(File.ReadAllBytes(copy).SequenceEqual(File.ReadAllBytes(image)), "the drive is as before");
    }
}
