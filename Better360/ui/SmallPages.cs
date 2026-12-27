using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using X360.Profile;

namespace Better360
{
    public class UpdatesPage : Page
    {
        public UpdatesPage() { Title = "Game updates"; Glyph = "\uE896"; About = "Find the newest update for a game and put it on your Xbox"; }

        TextBox search, media;
        ListView titles, updates;
        TextBlock info;
        class Title2 { public string ID { get; set; } public string Name { get; set; } }

        protected override UIElement Build()
        {
            search = Ui.Box("Game or title ID", "Halo 3, or 4D5307E6", 300);
            media = Ui.Mono("Media ID", 8, 110);
            search.KeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Enter) Find(); };
            info = Ui.Text("", 13, false, true);
            titles = Ui.Table("Games", "Game|Name|230", "Game ID|ID|80");
            titles.SelectionChanged += (s, e) => { var t = titles.SelectedItem as Title2; if (t != null) List(t.ID); };
            updates = Ui.Table("Title updates", "Version|Version|64", "Media ID|MediaID|84", "Match|Match|90", "Name|Name|220", "Size|SizeText|80", "Uploaded|Date|96").OnOpen<Online.TitleUpdate>(u => Download());
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(340) }); grid.ColumnDefinitions.Add(new ColumnDefinition());
            var right = new Border { BorderBrush = Ui.Line, BorderThickness = new Thickness(1, 0, 0, 0), Child = updates };
            Grid.SetColumn(right, 1);
            grid.Children.Add(titles); grid.Children.Add(right);
            return Ui.Frame(Ui.StepBar(false, Ui.Step("1", "Find your game", "Type its name and click Search. Or choose your game file, then the right update is marked."), Ui.Under(Ui.Row(Ui.Labeled("Name of the game, or its Game ID", search), Ui.Labeled("Media ID (optional)", media), Ui.Button("Search", Find, true), Ui.Button("Find by my game file", () => { string f = Ui.OpenFile("Choose an ISO, default.xex, GOD game or arcade game"); if (f != null) Open(new[] { f }); }, false, "The safest way: shows which update fits your game"), Ui.Button("Find by DVD", FromDvd))), Ui.Under(info), Ui.Step("2", "Click the game on the left, then an update on the right", "Take the highest version with the same Media ID as your game.")), grid,
                Ui.Bar(Ui.Step("3", "Put the update on your Xbox", "Updates come from xboxunity.net. Only the name or Game ID is sent there.", Ui.Button("Save to this PC", Download), Ui.Button("Put on my Xbox", Install, true)), true)).OnDrop(Open);
        }

        public override void Open(string[] files)
        {
            object keep = View;
            string f = files[0];
            LibItem i = null; GameInfo g = null;
            Run("Reading " + Path.GetFileName(f), job =>
            {
                i = LibItem.Read(f);
                if (i == null) using (var d = new Disc(f)) g = GameInfo.Read(d, "");
                else if (i.Header == null && i.Type == "Program") g = GameInfo.Read(File.ReadAllBytes(f), Config.Tool("xextool.exe"));
            }, () => Show(g, i));
        }
        void Show(GameInfo g, LibItem i)
        {
            info.Text = (g != null ? g.Name : i.Name) + "  ·  Game ID " + (g != null ? g.TitleID : i.TitleID) + "  ·  Media ID " + (g != null ? g.MediaID : i.MediaID) + (g != null && g.Version != "" ? "  ·  Version " + g.Version + ", base " + g.BaseVersion : "") + (g != null && g.Region != "" ? "  ·  " + g.Region : "") + (g != null && g.OriginalName != "" ? "  ·  " + g.OriginalName : "");
            Search(g != null ? g.TitleID : i.TitleID, g != null ? g.MediaID : i.MediaID);
        }

        void FromDvd()
        {
            // Windows cannot read the game partition of a disc, but abgx360 can.
            DriveInfo drive = DriveInfo.GetDrives().FirstOrDefault(d => d.DriveType == DriveType.CDRom);
            if (drive == null) { Say("This PC has no DVD drive.", true); return; }
            if (Config.Missing("abgx360.exe") != null) { Say(Config.Missing("abgx360.exe"), true); return; }
            var text = new StringBuilder();
            Run("Reading the disc in " + drive.Name, job => DiscPage.RunTool(Config.Tool("abgx360.exe"), "-vrsgidwo --noverify --noupdate --dvd " + drive.Name[0], job, t => { lock (text) text.AppendLine(t); }), () =>
            {
                var t = System.Text.RegularExpressions.Regex.Match(text.ToString(), @"Title ID:\W+(\w{8})"); var m = System.Text.RegularExpressions.Regex.Match(text.ToString(), @"XEX Media ID:[^\r\n]*?(\w{8})\s*$", System.Text.RegularExpressions.RegexOptions.Multiline);
                if (!t.Success) { Say("No Xbox 360 game was found on the disc.", true); return; }
                Search(t.Groups[1].Value, m.Groups[1].Value);
            });
        }

        public void Search(string titleId, string mediaId)
        {
            object keep = View;
            search.Text = titleId; media.Text = mediaId ?? "";
            titles.ItemsSource = null;
            List(titleId);
        }

        void Find()
        {
            string t = search.Text.Trim();
            if (t == "") { Say("Enter the name of a game first.", true); return; }
            if (Ui.HexProblem(t, 8) == null) { titles.ItemsSource = null; List(t); return; }
            List<Title2> found = null;
            Run("Searching", job => found = Online.SearchTitles(t).Select(p => new Title2 { ID = p.Key, Name = p.Value }).ToList(), () => { titles.ItemsSource = found; updates.ItemsSource = null; Say(found.Count == 0 ? "No game found." : Fmt.Count(found.Count, "game") + " found. Click one to see its updates."); });
        }

        void List(string titleId)
        {
            List<Online.TitleUpdate> found = null;
            string m = media.Text;
            Run("Looking for updates", job => found = Online.TitleUpdates(titleId, m), () => { updates.ItemsSource = found; if (found.Count > 0 && found[0].Match != "") updates.SelectedIndex = 0; Say(found.Count == 0 ? "No updates found for " + titleId + "." : Fmt.Count(found.Count, "update") + " found" + (m != "" && found[0].Match == "" ? ", but none for media ID " + m + "." : ".")); });
        }

        Online.TitleUpdate Picked() { var u = updates.SelectedItem as Online.TitleUpdate; if (u == null) Say("Click an update first.", true); return u; }
        void Download()
        {
            Online.TitleUpdate u = Picked();
            string to = u == null ? null : Ui.Folder("Save the title update to"), file = null;
            if (to != null) Run("Downloading", job => file = Online.DownloadUpdate(u, to), () => Say("Saved " + file));
        }
        void Install()
        {
            Online.TitleUpdate u = Picked();
            if (u == null) return;
            if (Config.Get("ftp.host") == "") { Shell.Show(Shell.Settings); Say("Enter your Xbox's IP address first.", true); return; }
            string file = null;
            Run("Downloading", job => file = Online.DownloadUpdate(u, PackagePage.Temp()), () => LibraryPage.Upload(new List<LibItem> { LibItem.Read(file) }, Config.Get("ftp.device", "Hdd1"), true));
        }
    }

    public class AuroraPage : Page
    {
        public AuroraPage() { Title = "Game covers (Aurora)"; Glyph = "\uE8B9"; About = "Pictures for your games in the Aurora menu"; }

        AuroraAsset asset = new AuroraAsset();
        AuroraDb.Title game;            // set when the pictures came from your Xbox
        WrapPanel slots;
        CheckBox compress;
        TextBlock what;
        TextBox find;
        ListBox found;
        ListView console;
        bool changed;
        public override string Unsaved { get { return changed ? "The Aurora artwork has unsaved changes." : null; } }

        class ArtRow { public Online.Art Art; public string Label { get; set; } public System.Windows.Media.Imaging.BitmapSource Picture { get; set; } }

        protected override UIElement Build()
        {
            slots = new WrapPanel();
            compress = Ui.Check("Smaller files (recommended)", Config.On("aurora.compress", true), on => Config.Set("aurora.compress", on ? "1" : "0"));
            what = Ui.Text("No game chosen yet.", 13, false, true);
            find = Ui.Box("Game ID or name", "Game ID or name", 190);
            find.KeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Enter) Covers(); };
            found = new ListBox { Background = System.Windows.Media.Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = System.Windows.Media.Brushes.White, HorizontalContentAlignment = HorizontalAlignment.Stretch };
            found.ItemTemplate = (DataTemplate)System.Windows.Markup.XamlReader.Parse("<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><StackPanel Margin='4,6'><Image Source='{Binding Picture}' MaxHeight='150' HorizontalAlignment='Left'/><TextBlock Text='{Binding Label}' TextWrapping='Wrap' Margin='0,4,0,0' Foreground='#EEF1F4'/></StackPanel></DataTemplate>");
            ScrollViewer.SetHorizontalScrollBarVisibility(found, ScrollBarVisibility.Disabled);
            found.MouseDoubleClick += (s, e) => Use();
            System.Windows.Automation.AutomationProperties.SetName(found, "Pictures found online");
            console = Ui.Table("Games on your Xbox", "Game|Name|190", "Game ID|TitleID|76", "Disc|Disc|40").OnOpen<AuroraDb.Title>(FromConsole);
            var tabs = new TabControl { Width = 350 };
            tabs.Items.Add(new TabItem { Header = "My games", Content = Ui.Frame(new StackPanel { Margin = new Thickness(18, 12, 10, 0), Children = { Ui.Row(Ui.Button("Load my games", LoadGames)) } }, console, new Border { Padding = new Thickness(18, 10, 10, 2), Child = Ui.Row(Ui.Button("Show its pictures", () => { if (console.SelectedItem != null) FromConsole((AuroraDb.Title)console.SelectedItem); })) }) });
            tabs.Items.Add(new TabItem { Header = "Find pictures", Content = Ui.Frame(new StackPanel { Margin = new Thickness(18, 12, 10, 0), Children = { find, Ui.Row(Ui.Button("Find covers", Covers), Ui.Button("Find other pictures", Store)) } }, found, new Border { Padding = new Thickness(18, 10, 10, 2), Child = Ui.Row(Ui.Button("Use picture", Use, true)) }) });
            find.Margin = new Thickness(0, 0, 0, 10); find.Width = double.NaN;
            var side = new Border { BorderBrush = Ui.Line, BorderThickness = new Thickness(1, 0, 0, 0), Child = tabs };
            Draw();
            return Ui.Frame(Ui.StepBar(false, Ui.Step("1", "Choose a game", "On the right, click Load my games and double-click a game. Or start empty, or open a file.", Ui.Button("Start empty", () => { if (Leave()) { asset = new AuroraAsset(); game = null; changed = false; what.Text = "Empty"; Draw(); } }), Ui.Button("Open", () => { string[] f = Ui.OpenFiles("Open Aurora or FreeStyle Dash assets", "Asset files|*.asset;*.assets|All files|*.*"); if (f.Length > 0) Open(f); })), Ui.Step("2", "Choose the pictures", "Find them on the right, click Choose, or drag your own pictures onto the boxes."), Ui.Under(what)), Ui.Scroll(slots),
                Ui.Bar(Ui.Step("3", "Send or save them", "Restart Aurora afterwards.", compress, Ui.Button("Save as one file", SaveOne), Ui.Button("Save to folder", Save), Ui.Button("Send to my Xbox", ToConsole, true)), true), side).OnDrop(Open);
        }

        bool Leave() { return !changed || Ui.Confirm("Unsaved changes", Unsaved + " Continue anyway?", "Discard changes"); }

        public override void Open(string[] files)
        {
            object keep = View;
            bool small = compress.IsChecked == true;
            foreach (string f in files)
            {
                byte[] d = File.ReadAllBytes(f);
                string magic = d.Length < 4 ? "" : Encoding.ASCII.GetString(d, 0, 4);
                if (magic == "RXEA") { asset.Take(new AuroraAsset(d)); if (find.Text == "" && System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileNameWithoutExtension(f), "^[A-Z]{2}[0-9A-Fa-f]{8}$")) find.Text = Path.GetFileNameWithoutExtension(f).Substring(2).ToUpperInvariant(); }
                else if (magic == "FSDA") { asset.Take(AuroraAsset.FromFsd(d, small)); changed = true; }
                else using (var i = System.Drawing.Image.FromStream(new MemoryStream(d))) { asset.Set(Guess(i.Width, i.Height), i, small); changed = true; }
            }
            what.Text = files.Length == 1 ? files[0] : files.Length + " files";
            Draw();
        }

        // A dropped picture goes to the slot with the same shape.
        int Guess(int w, int h)
        {
            double ratio = (double)w / h;
            if (ratio > 3) return 1;
            if (Math.Abs(ratio - 1) < 0.05) return 0;
            if (ratio < 1.6) return 2;
            if (!asset.Has(4)) return 4;
            return FreeShot();
        }
        int FreeShot() { int s = Enumerable.Range(5, 20).FirstOrDefault(i => !asset.Has(i)); if (s == 0) throw new InvalidOperationException("All 20 screenshots are used. Remove one first."); return s; }

        void Draw()
        {
            slots.Children.Clear();
            foreach (int slot in new[] { 2, 0, 1, 4 }.Concat(Enumerable.Range(5, 20).Where(i => asset.Has(i)))) slots.Children.Add(Slot(slot));
            if (asset.Has(3)) slots.Children.Add(Slot(3));
            Button add = Ui.Button("Add screenshots", () => { foreach (string f in Ui.OpenFiles("Add screenshots", "Pictures|*.png;*.jpg;*.jpeg;*.bmp")) Set(FreeShot(), f); });
            add.VerticalAlignment = VerticalAlignment.Top;
            slots.Children.Add(add);
        }

        UIElement Slot(int slot)
        {
            System.Drawing.Size size = AuroraAsset.SizeOf(slot);
            Image image;
            using (System.Drawing.Bitmap b = asset.Get(slot)) image = new Image { Source = Ui.Picture(b) };
            Func<string> file = () => Ui.OpenFile("Choose the " + AuroraAsset.Names[slot].ToLowerInvariant(), "Pictures|*.png;*.jpg;*.jpeg;*.bmp");
            var card = Ui.Card(AuroraAsset.Names[slot] + (size.Width > 0 ? "  ·  " + size.Width + "x" + size.Height : ""), Ui.PictureFrame(image, 300, slot == 1 ? 80 : slot == 0 ? 100 : 180), Ui.Row(Ui.Button("Choose", () => { string f = file(); if (f != null) Set(slot, f); }), Ui.Button("Save", () =>
            {
                if (!asset.Has(slot)) return;
                string f = Ui.SaveFile("Save the picture", AuroraAsset.Names[slot] + ".png", "PNG picture|*.png");
                if (f != null) using (var b = asset.Get(slot)) b.Save(f, System.Drawing.Imaging.ImageFormat.Png);
            }), Ui.Button("Remove", () => { asset.Clear(slot); changed = true; Draw(); })));
            card.Margin = new Thickness(0, 0, 12, 12);
            card.OnDrop(f => { if (f.Length == 1 && new[] { ".png", ".jpg", ".jpeg", ".bmp" }.Contains(Path.GetExtension(f[0]).ToLowerInvariant())) Set(slot, f[0]); else Open(f); });
            return card;
        }

        void Set(int slot, string file) { using (var i = System.Drawing.Image.FromStream(new MemoryStream(File.ReadAllBytes(file)))) asset.Set(slot, i, compress.IsChecked == true); changed = true; Draw(); }

        string TitleId() { string t = game != null ? game.TitleID : Ui.HexProblem(find.Text, 8) == null ? find.Text : null; return t ?? Ui.Ask("Game ID", "Game ID of the game", "", s => Ui.HexProblem(s, 8)); }

        void Save()
        {
            if (!asset.HasAny(null)) { Say("There are no pictures yet.", true); return; }
            string id = TitleId(), to = id == null ? null : Ui.Folder("Save the .asset files to");
            if (to == null) return;
            foreach (string p in AuroraAsset.Prefixes.Where(p => asset.HasAny(p))) File.WriteAllBytes(Path.Combine(to, p + id.ToUpperInvariant() + ".asset"), asset.Save(p));
            changed = false;
            Say("Saved to " + to);
        }
        void SaveOne() { string f = asset.HasAny(null) ? Ui.SaveFile("Save all pictures in one file", "artwork.asset", "Asset files|*.asset") : null; if (f != null) { File.WriteAllBytes(f, asset.Save()); changed = false; Say("Saved " + f); } }

        void Covers() { string t = find.Text.Trim(); if (t == "") Say("Enter a title ID or a name first.", true); else Look(() => Online.Covers(t)); }
        void Store() { string t = find.Text.Trim(); if (Ui.HexProblem(t, 8) != null) Say("The Xbox store needs the title ID, 8 characters.", true); else Look(() => Online.StoreArt(t, Config.Get("locale", "en-US"))); }

        void Look(Func<List<Online.Art>> get)
        {
            var list = new List<ArtRow>();
            Run("Searching pictures", job =>
            {
                List<Online.Art> all = get().Take(30).ToList();
                for (int i = 0; i < all.Count; i++)
                {
                    job.Report("Loading picture " + (i + 1) + " of " + all.Count, (double)i / all.Count);
                    try { var p = Ui.Picture(Online.Get(all[i].Url.Replace("/boxart/", "/boxartsm/"))); if (p != null) list.Add(new ArtRow { Art = all[i], Label = all[i].Label, Picture = p }); }
                    catch (System.Net.WebException) { }
                }
            }, () => { found.ItemsSource = list; Say(list.Count == 0 ? "No pictures found." : Fmt.Count(list.Count, "picture") + " found. Double-click one to use it."); });
        }

        void Use()
        {
            var r = found.SelectedItem as ArtRow;
            if (r == null) { Say("Click a picture first.", true); return; }
            int slot = r.Art.Slot == 5 ? FreeShot() : r.Art.Slot;
            bool small = compress.IsChecked == true;
            AuroraAsset a = asset;
            Run("Loading the picture", job => { using (var i = System.Drawing.Image.FromStream(new MemoryStream(Online.Get(r.Art.Url)))) a.Set(slot, i, small); }, () => { changed = true; Draw(); });
        }

        const string Data = "/Game/Data/GameData/";
        void LoadGames()
        {
            List<AuroraDb.Title> list = null;
            Run("Reading Aurora's game list", job =>
            {
                string temp = Path.Combine(PackagePage.Temp(), "content.db");
                using (Ftp ftp = Ftp.Connect())
                {
                    if (!ftp.Exists("/Game/Data/Databases/")) throw new IOException("Aurora did not answer. Start Aurora on your Xbox, with its FTP server on.");
                    File.WriteAllBytes(temp, ftp.Download("/Game/Data/Databases/", "content.db"));
                }
                list = AuroraDb.Read(temp);
            }, () => { console.ItemsSource = list; Say(Fmt.Count(list.Count, "game") + " found."); });
        }

        void FromConsole(AuroraDb.Title t)
        {
            if (!Leave()) return;
            var a = new AuroraAsset();
            Run("Loading artwork of " + t.Name, job =>
            {
                using (Ftp ftp = Ftp.Connect())
                    foreach (FtpItem i in ftp.List(Data + t.Folder + "/").Where(i => i.Name.EndsWith(".asset", StringComparison.OrdinalIgnoreCase))) a.Take(new AuroraAsset(ftp.Download(Data + t.Folder + "/", i.Name)));
            }, () => { asset = a; game = t; changed = false; find.Text = t.TitleID; what.Text = t.Name + ", from your Xbox"; Draw(); });
        }

        void ToConsole()
        {
            var t = console.SelectedItem as AuroraDb.Title ?? game;
            if (t == null || !asset.HasAny(null)) { Say(t == null ? "Click Load my games, then click a game." : "There are no pictures yet.", true); return; }
            if (!Ui.Confirm("Send the artwork?", "This replaces the pictures of " + t.Name + " on your Xbox.", "Send")) return;
            AuroraAsset a = asset;
            Run("Sending artwork", job =>
            {
                using (Ftp ftp = Ftp.Connect())
                    foreach (string p in AuroraAsset.Prefixes.Where(p => a.HasAny(p))) { ftp.Enter(Data + t.Folder + "/"); ftp.Upload(p + t.TitleID + ".asset", new MemoryStream(a.Save(p)), null); }
            }, () => { changed = false; Say("Sent. Restart Aurora to see the new pictures."); });
        }
    }

    public class XzpPage : Page
    {
        public XzpPage() { Title = "Skins (XZP)"; Glyph = "\uE790"; About = "Open, change or make skin files for Xbox menus"; }

        Xzp archive;
        string path;
        bool changed;
        ListView list;
        TextBlock what;
        Image preview;
        ComboBox version;
        public override string Unsaved { get { return changed ? "The XZP archive has unsaved changes." : null; } }

        protected override UIElement Build()
        {
            list = Ui.Table("Files in the archive", "Name|Name|430", "Kind|Kind|70", "Size|SizeText|90").OnOpen<Xzp.Entry>(Look);
            preview = new Image { Stretch = System.Windows.Media.Stretch.Uniform };
            list.SelectionChanged += (s, e) => { var x = list.SelectedItem as Xzp.Entry; preview.Source = x == null ? null : Ui.Picture(x.Data); };
            what = Ui.Text("Open an XZP file, or make one from a folder.", 13, false, true);
            version = Ui.Combo("Version", new[] { "Version 1", "Version 3" }, 1, () => { int v = version.SelectedIndex == 0 ? 1 : 3; if (archive != null && archive.Version != v) { archive.Version = v; Touch(); } }, 120);
            var side = new Border { Width = 320, BorderBrush = Ui.Line, BorderThickness = new Thickness(1, 0, 0, 0), Padding = new Thickness(16), Child = preview };
            return Ui.Frame(Ui.StepBar(false, Ui.Step("1", "Open a skin, or make one", "A skin is an .xzp file. You can also drag it here.", Ui.Button("Make from folder", Build2), Ui.Button("Open", () => { string f = Ui.OpenFile("Open an archive", "XZP archives|*.xzp;*.xuiz|All files|*.*"); if (f != null) Open(new[] { f }); }, true)), Ui.Under(what)), list,
                Ui.StepBar(true, Ui.Step("2", "Change it, or unpack its files", "Click a file in the list first. Click a picture to see it."), Ui.Under(Ui.Row(Ui.Button("Unpack everything", () => Extract(archive == null ? new List<Xzp.Entry>() : archive.Entries), true), Ui.Button("Unpack selected", () => Extract(list.SelectedItems.Cast<Xzp.Entry>().ToList())), Ui.Button("Add files", () => Add(Ui.OpenFiles("Add files"))), Ui.Button("Add folder", () => { string f = Ui.Folder("Add a folder"); if (f != null) Add(new[] { f }); }), Ui.Button("Rename", Rename), Ui.Button("Duplicate", Copy), Ui.Button("Delete", Delete))), Ui.Step("3", "Save the skin", "Only needed when you changed something.", version, Ui.Button("Save as a new file", () => Save(true)), Ui.Button("Save", () => Save(false), true))), side)
                .OnDrop(f => { if (f.Length == 1 && File.Exists(f[0]) && new[] { ".xzp", ".xuiz" }.Contains(Path.GetExtension(f[0]).ToLowerInvariant())) Open(f); else Add(f); });
        }

        bool Leave() { return !changed || Ui.Confirm("Unsaved changes", Unsaved + " Continue anyway?", "Discard changes"); }
        public override void Open(string[] f) { object keep = View; if (!Leave()) return; archive = Xzp.Load(f[0]); path = f[0]; changed = false; Fill(); }
        void Build2() { string f = Leave() ? Ui.Folder("Choose the folder with the files") : null; if (f == null) return; archive = Xzp.FromFolder(f, version.SelectedIndex == 0 ? 1 : 3); path = null; changed = true; Fill(); }
        void Touch() { changed = true; Fill(); }
        void Fill()
        {
            version.SelectedIndex = archive.Version == 1 ? 0 : 1;
            list.ItemsSource = archive.Entries.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
            what.Text = (path ?? "New archive") + "  ·  " + Fmt.Count(archive.Entries.Count, "file") + ", " + Fmt.Size(archive.Entries.Sum(e => (long)e.Data.Length)) + (changed ? "  ·  unsaved changes" : "");
        }

        void Save(bool ask)
        {
            if (archive == null) return;
            string to = ask || path == null ? Ui.SaveFile("Save the archive", path == null ? "skin.xzp" : Path.GetFileName(path), "XZP archives|*.xzp") : path;
            if (to == null) return;
            File.WriteAllBytes(to + ".tmp", archive.Save());
            Files.Replace(to + ".tmp", to);
            path = to; changed = false; Fill();
            Say("Saved " + to);
        }
        void Extract(List<Xzp.Entry> which)
        {
            if (which.Count == 0) { Say("Click the files you want first.", true); return; }
            string to = Ui.Folder("Unpack to");
            if (to != null) Run("Unpacking", job => { foreach (Xzp.Entry e in which) { string f = Files.Inside(to, e.Name); Directory.CreateDirectory(Path.GetDirectoryName(f)); File.WriteAllBytes(f, e.Data); } });
        }
        void Add(string[] files)
        {
            if (files.Length == 0) return;
            if (archive == null) { archive = new Xzp { Version = version.SelectedIndex == 0 ? 1 : 3 }; path = null; }
            foreach (string f in files)
                foreach (Xzp.Entry e in Directory.Exists(f) ? Xzp.FromFolder(f, 3).Entries.Select(x => { x.Name = Path.GetFileName(f.TrimEnd('\\')) + "\\" + x.Name; return x; }).ToList() : new List<Xzp.Entry> { new Xzp.Entry { Name = Path.GetFileName(f), Data = File.ReadAllBytes(f) } })
                { archive.Entries.RemoveAll(o => o.Name.Equals(e.Name, StringComparison.OrdinalIgnoreCase)); archive.Entries.Add(e); }
            Touch();
        }
        string NewName(string title, Xzp.Entry e) { return Ui.Ask(title, "Name, with folders", e.Name, n => n.Trim() == "" || n.Length > 255 ? "Enter a name of 1 to 255 characters." : archive.Entries.Any(o => o != e && o.Name.Equals(n, StringComparison.OrdinalIgnoreCase)) ? "This name is already used." : null); }
        void Rename() { var e = list.SelectedItem as Xzp.Entry; string n = e == null ? null : NewName("Rename", e); if (n != null) { e.Name = n; Touch(); } }
        void Copy() { var e = list.SelectedItem as Xzp.Entry; string n = e == null ? null : NewName("Duplicate", e); if (n != null && n != e.Name) { archive.Entries.Add(new Xzp.Entry { Name = n, Data = e.Data }); Touch(); } }
        void Delete() { foreach (Xzp.Entry e in list.SelectedItems) archive.Entries.Remove(e); if (list.SelectedItems.Count > 0) Touch(); }

        // Opens a copy in the program Windows uses for this kind of file. Programs and scripts are not started.
        void Look(Xzp.Entry e)
        {
            if (!new[] { ".png", ".jpg", ".jpeg", ".bmp", ".txt", ".xml", ".wav", ".wma", ".ini", ".gif", ".xui" }.Contains(Path.GetExtension(e.Name).ToLowerInvariant())) { Say("Unpack this file to open it.", true); return; }
            string f = Path.Combine(PackagePage.Temp(), Path.GetFileName(e.Name));
            File.WriteAllBytes(f, e.Data);
            Process.Start(f);
        }
    }

    public class ConsolePage : Page
    {
        public ConsolePage() { Title = "Files on my Xbox"; Glyph = "\uE7FC"; About = "Copy, rename and delete files on your Xbox over the home network"; }

        TextBox where;
        ListView list;
        string folder = "/";

        protected override UIElement Build()
        {
            where = Ui.Box("Folder on your Xbox", "", double.NaN, "/");
            where.KeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Enter) Go(where.Text); };
            list = Ui.Table("Files on your Xbox", "Name|Name|460", "Size|SizeText|110").OnOpen<FtpItem>(i => { if (i.IsFolder) Go(folder.TrimEnd('/') + "/" + i.Name); });
            Button places = null;
            places = Ui.Button("Go to  ▾", () => Ui.Menu(places, "All devices", (Action)(() => Go("/")), "Content", (Action)(() => Go("/Hdd1/Content/0000000000000000")), "Title update cache", (Action)(() => Go("/Hdd1/Cache")), "USB content", (Action)(() => Go("/Usb0/Content/0000000000000000")), "Aurora artwork", (Action)(() => Go("/Game/Data/GameData"))));
            return Ui.Frame(Ui.StepBar(false, Ui.Step("1", "Connect to your Xbox", "It must be on and show Aurora, FreeStyle Dash or XeXMenu.", Ui.Button("Connect", () => Go(where.Text), true)), Ui.Step("2", "Open a folder", "Double-click a folder in the list, or use Go to."), Ui.Under(new Border { Margin = new Thickness(0, 0, 0, 10), Child = Ui.Wide(where, Ui.Button("↑ Up", () => Go(folder.TrimEnd('/').Contains("/") ? folder.TrimEnd('/').Substring(0, folder.TrimEnd('/').LastIndexOf('/')) + "/" : "/")), places) })), list,
                Ui.StepBar(true, Ui.Step("3", "Copy or change files", "You can also drag files from Windows into the list."), Ui.Under(Ui.Row(Ui.Button("Copy to my Xbox", () => Upload(Ui.OpenFiles("Copy to your Xbox")), true), Ui.Button("Copy to this PC", Download), Ui.Button("New folder", () => { string n = Ui.Ask("New folder", "Name", "", Name1); if (n != null) Do("Making the folder", f => { f.Enter(folder); f.Make(folder.TrimEnd('/') + "/" + n); }); }), Ui.Button("Rename", () => { var i = list.SelectedItem as FtpItem; string n = i == null ? null : Ui.Ask("Rename", "New name", i.Name, Name1); if (n != null) Do("Renaming", f => f.Rename(folder, i.Name, n)); }), Ui.Button("Delete", Delete), Ui.Button("Show Xbox drives in Windows", MapDrives, false, "Makes your Xbox's drives appear in Windows Explorer. Needs the Samba server of FreeStyle Dash."))))).OnDrop(Upload);
        }

        static string Name1(string n) { return n == "" || n.Length > 42 || n.Any(c => c < 32 || c > 126 || "\"*/:<>?\\|".IndexOf(c) >= 0) ? "Use 1 to 42 plain characters." : null; }

        public override KeyValuePair<string, Action> Place
        {
            get
            {
                if (list.ItemsSource == null) return new KeyValuePair<string, Action>("start", () => { list.ItemsSource = null; folder = "/"; where.Text = "/"; });
                string at = folder;
                return new KeyValuePair<string, Action>(at, () => Go(at));
            }
        }

        void Go(string to)
        {
            if (Config.Get("ftp.host") == "") { Shell.Show(Shell.Settings); Say("Enter your Xbox's IP address first.", true); return; }
            if (!to.StartsWith("/")) to = "/" + to;
            List<FtpItem> items = null;
            Run("Reading " + to, job => { using (Ftp f = Ftp.Connect()) items = f.List(to); }, () => { folder = to; where.Text = to; list.ItemsSource = items; Shell.Moved(); Say(Fmt.Count(items.Count, "entry").Replace("entrys", "entries") + " in " + to); });
        }
        void Do(string what, Action<Ftp> work) { Run(what, job => { using (Ftp f = Ftp.Connect()) work(f); }, () => Go(folder)); }

        void Upload(string[] files)
        {
            if (files.Length == 0) return;
            if (list.ItemsSource == null || folder == "/") { Say("Connect and open a folder on your Xbox first.", true); return; }
            var all = new List<KeyValuePair<string, string>>();
            foreach (string f in files)
                if (Directory.Exists(f)) { string root = Path.GetDirectoryName(f.TrimEnd('\\')); foreach (string x in Directory.GetFiles(f, "*", SearchOption.AllDirectories)) all.Add(new KeyValuePair<string, string>(x, folder.TrimEnd('/') + "/" + Path.GetDirectoryName(x).Substring(root.TrimEnd('\\').Length + 1).Replace('\\', '/'))); }
                else all.Add(new KeyValuePair<string, string>(f, folder));
            var same = list.Items.Cast<FtpItem>().Select(i => i.Name).Intersect(files.Select(Path.GetFileName), StringComparer.OrdinalIgnoreCase).ToList();
            if (same.Count > 0 && !Ui.Confirm("Overwrite?", "Already on your Xbox:\n" + string.Join("\n", same.Take(10)), "Overwrite")) return;
            long total = Math.Max(1, all.Sum(a => new FileInfo(a.Key).Length)), done = 0;
            Run("Copying", job =>
            {
                using (Ftp ftp = Ftp.Connect())
                    foreach (var g in all.GroupBy(a => a.Value))
                    {
                        ftp.Make(g.Key);
                        foreach (var a in g) { ftp.Enter(g.Key); using (var s = File.OpenRead(a.Key)) ftp.Upload(Path.GetFileName(a.Key), s, n => { done += n; job.Report("Copying " + Path.GetFileName(a.Key) + "  ·  " + Fmt.Size(done) + " of " + Fmt.Size(total), (double)done / total); }); }
                    }
            }, () => Go(folder));
        }

        void Download()
        {
            var items = list.SelectedItems.Cast<FtpItem>().ToList();
            string to = items.Count == 0 ? null : Ui.Folder("Copy to");
            if (items.Count == 0) Say("Click the files you want first.", true);
            if (to == null) return;
            string from = folder;
            Run("Copying", job =>
            {
                using (Ftp ftp = Ftp.Connect())
                {
                    Action<string, FtpItem, string> get = null;
                    get = (at, i, local) =>
                    {
                        string target = Files.Inside(local, i.Name);
                        if (i.IsFolder) { Directory.CreateDirectory(target); string inner = at.TrimEnd('/') + "/" + i.Name; foreach (FtpItem x in ftp.List(inner)) get(inner, x, target); return; }
                        long done = 0;
                        bool ok = false;
                        try { using (var f = File.Create(target)) ftp.Download(at, i.Name, f, n => { done += n; job.Report("Copying " + i.Name + "  ·  " + Fmt.Size(done), i.Size == 0 ? 0 : (double)done / i.Size); }); ok = true; }
                        finally { if (!ok) File.Delete(target); }
                    };
                    foreach (FtpItem i in items) get(from, i, to);
                }
            }, () => Say("Copied to " + to));
        }

        void Delete()
        {
            var items = list.SelectedItems.Cast<FtpItem>().ToList();
            if (items.Count == 0) { Say("Click the files you want to delete first.", true); return; }
            if (!Ui.Confirm("Delete from your Xbox?", string.Join("\n", items.Take(10).Select(i => folder.TrimEnd('/') + "/" + i.Name)) + (items.Count > 10 ? "\n…and " + (items.Count - 10) + " more" : "") + "\n\nFolders are deleted with everything in them. This cannot be undone.", "Delete")) return;
            Do("Deleting", f => { foreach (FtpItem i in items) f.Delete(folder, i); });
        }

        void MapDrives()
        {
            string host = Config.Get("ftp.host");
            if (host == "") { Say("Enter your Xbox's IP address in Settings first.", true); return; }
            var made = new List<string>();
            Run("Mapping drives", job =>
            {
                List<FtpItem> devices;
                using (Ftp f = Ftp.Connect()) devices = f.List("/");
                var used = DriveInfo.GetDrives().Select(d => d.Name[0]).ToList();
                foreach (FtpItem d in devices.Where(d => d.IsFolder && System.Text.RegularExpressions.Regex.IsMatch(d.Name, @"^\w+:?$")))
                {
                    char letter = "ZYXWVUTSRQPONMLKJIHG".FirstOrDefault(c => !used.Contains(c));
                    if (letter == 0) break;
                    var output = new StringBuilder();
                    DiscPage.RunTool(Path.Combine(Environment.SystemDirectory, "net.exe"), "use " + letter + ": \\\\" + host + "\\" + d.Name.TrimEnd(':') + " /persistent:no", job, t => { lock (output) output.AppendLine(t); });
                    if (Directory.Exists(letter + ":\\")) { used.Add(letter); made.Add(d.Name + " is now " + letter + ":"); }
                }
                if (made.Count == 0) throw new IOException("Windows could not map the drives. Turn on the Samba server in FreeStyle Dash. Newer Windows versions also need the optional feature \"SMB 1.0 Client\", which is switched off for security reasons.");
            }, () => Say(string.Join(", ", made)));
        }
    }

    public class ExtrasPage : Page
    {
        public ExtrasPage() { Title = "More tools"; Glyph = "\uE74C"; About = "Look into game data (GPD) and get music from your Xbox"; }

        TabControl tabs;
        StackPanel gpdView, musicView;

        public override KeyValuePair<string, Action> Place { get { int tab = Math.Max(0, tabs.SelectedIndex); return new KeyValuePair<string, Action>(tab.ToString(), () => tabs.SelectedIndex = tab); } }

        protected override UIElement Build()
        {
            gpdView = Ui.Stack(Ui.Text("No file open.", 13, false, true));
            musicView = Ui.Stack(Ui.Text("Finished songs are listed here.", 13, false, true));
            tabs = new TabControl();
            tabs.Items.Add(new TabItem { Header = "Game data viewer (GPD)", Content = Ui.Frame(Ui.StepBar(false, Ui.Step("1", "Open a .gpd file", "A profile has one for every game. You can also drag it here.", Ui.Button("Open a .gpd file", () => { string f = Ui.OpenFile("Open a GPD file", "GPD files|*.gpd|All files|*.*"); if (f != null) Open(new[] { f }); }, true)), Ui.Step("2", "Look at what is in it", "Nothing is changed. Click a picture to save it.")), Ui.Scroll(gpdView)) });
            tabs.Items.Add(new TabItem { Header = "Music from my Xbox", Content = Ui.Frame(Ui.StepBar(false, Ui.Step("1", "Copy the songs from your Xbox to this PC", "With Files on my Xbox, or from the Xbox drive.", Ui.Button("Files on my Xbox", () => Shell.Show(Shell.Console))), Ui.Step("2", "Choose the songs, then a folder", "They become normal WMA files that every PC can play.", Ui.Button("Choose songs", () => Music(Ui.OpenFiles("Choose songs from your Xbox")), true))), Ui.Scroll(musicView)) });
            Ui.OnTab(tabs);
            return tabs.OnDrop(Open);
        }

        public override void Open(string[] files)
        {
            object keep = View;
            var b = new byte[4];
            using (var f = File.OpenRead(files[0])) f.Read(b, 0, 4);
            if (Encoding.ASCII.GetString(b) == "FMIM") { tabs.SelectedIndex = 1; Music(files); }
            else ShowGpd(Path.GetFileName(files[0]), File.ReadAllBytes(files[0]));
        }

        class Line { public string Kind { get; set; } public string ID { get; set; } public string Value { get; set; } }

        public void ShowGpd(string name, byte[] data)
        {
            object keep = View;
            tabs.SelectedIndex = 0;
            string temp = Path.Combine(PackagePage.Temp(), Path.GetFileName(name));
            File.WriteAllBytes(temp, data);
            uint id;
            uint.TryParse(Path.GetFileNameWithoutExtension(name), System.Globalization.NumberStyles.HexNumber, null, out id);
            GPD g = id == 0xFFFE07D1 ? (GPD)new DashGPD(temp) : new GameGPD(temp, id);
            if (!g.IsValid) throw new InvalidDataException("This is not a valid GPD file.");
            var lines = new List<Line>();
            foreach (StringEntry s in g.Strings) lines.Add(new Line { Kind = "Text", ID = s.ID.ToString("X"), Value = s.Data.TrimEnd('\0') });
            if (g is GameGPD) foreach (AchievementEntry a in ((GameGPD)g).Achievements) lines.Add(new Line { Kind = "Achievement", ID = a.AchievementID.ToString(), Value = a.Title.TrimEnd('\0') + ", " + a.Worth + " G, " + a.LockType });
            if (g is DashGPD) foreach (TitlePlayedEntry t in ((DashGPD)g).TitlesPlayed) lines.Add(new Line { Kind = "Game", ID = t.TitleID.ToString("X8"), Value = t.Title.TrimEnd('\0') + ", " + t.EarnedWorth + " of " + t.PossibleWorth + " G" });
            foreach (Setting s in g.UserSettings) lines.Add(new Line { Kind = "Setting", ID = Enum.IsDefined(typeof(GPDIDs), s.ID) ? ((GPDIDs)s.ID).ToString() : s.ID.ToString("X"), Value = s.Data is byte[] ? Be.Hex((byte[])s.Data) : Convert.ToString(s.Data) });
            foreach (SyncEntry s in g.SyncRecords) lines.Add(new Line { Kind = "Sync", ID = s.NS.ToString(), Value = "Next " + s.Next + ", last " + s.Last + ", server " + s.ServerSync });
            gpdView.Children.Clear();
            gpdView.Children.Add(Ui.Text(name + "  ·  " + Fmt.Count(lines.Count, "entry").Replace("entrys", "entries") + ", " + Fmt.Count(g.Images.Length, "picture"), 17, true));
            var pictures = new WrapPanel { Margin = new Thickness(0, 12, 0, 12) };
            foreach (ImageEntry i in g.Images.Take(300))
            {
                System.Drawing.Image picture = i.ImageOutput;
                if (picture == null) continue;
                var im = new Image { Source = Ui.Picture(picture), Width = 64, Height = 64, Margin = new Thickness(0, 0, 8, 8), ToolTip = "Picture " + i.ID + ". Click to save.", Cursor = System.Windows.Input.Cursors.Hand };
                long number = i.ID;
                im.MouseLeftButtonUp += (s, e) => { string f = Ui.SaveFile("Save the picture", number + ".png", "PNG picture|*.png"); if (f != null) picture.Save(f, System.Drawing.Imaging.ImageFormat.Png); };
                pictures.Children.Add(im);
            }
            gpdView.Children.Add(pictures);
            ListView table = Ui.Table("Entries", "Kind|Kind|110", "ID|ID|250", "Value|Value|640");
            table.ItemsSource = lines;
            table.MaxHeight = 520;
            gpdView.Children.Add(table);
            g.Close();
            Say("Opened " + name);
        }

        void Music(string[] files)
        {
            string to = files.Length == 0 ? null : Ui.Folder("Save the WMA files to");
            if (to == null) return;
            var made = new List<string>();
            Run("Unpacking music", job =>
            {
                foreach (string f in files)
                {
                    job.Report("Unpacking " + Path.GetFileName(f), (double)made.Count / files.Length);
                    var m = new X360.Media.MusicFile(f);
                    Func<string, string> clean = t => Files.Clean((t ?? "").Trim('\0'));
                    string name = clean(m.Artist) + " - " + clean(m.Song), target = Files.Unused(Path.Combine(to, (name == " - " ? Path.GetFileNameWithoutExtension(f) : name) + ".wma"));
                    // The song is an ordinary WMA file behind a header of 0xD08 bytes.
                    using (var from = File.OpenRead(f)) using (var o = File.Create(target)) { from.Position = 0xD08; from.CopyTo(o); }
                    made.Add(Path.GetFileName(target));
                }
            }, () => { foreach (string n in made) musicView.Children.Add(Ui.Text("✓ " + n)); Say(Fmt.Count(made.Count, "song") + " saved to " + to); });
        }
    }

    public class SettingsPage : Page
    {
        public SettingsPage() { Title = "Settings"; Glyph = "\uE713"; About = "Tell Better360 about your Xbox. You do this only once."; }

        const string Verb = @"Software\Classes\Directory\shell\Better360";

        protected override UIElement Build()
        {
            TextBox host = Ui.Box("IP address", "192.168.1.20", 170, Config.Get("ftp.host")), port = Ui.Box("Port", "", 70, Config.Int("ftp.port", 21).ToString()), user = Ui.Box("User name", "", 150, Config.Get("ftp.user", "xbox")), device = Ui.Box("Device for uploads", "", 150, Config.Get("ftp.device", "Hdd1"));
            var password = new PasswordBox { Width = 150, Password = Config.Secret("ftp.password", "xbox") };
            Func<bool> save = () =>
            {
                int p;
                if (!int.TryParse(port.Text, out p) || p < 1 || p > 65535) { Say("Enter the port as a number, usually 21.", true); return false; }
                if (host.Text.Any(c => !(char.IsLetterOrDigit(c) || c == '.' || c == '-'))) { Say("Enter only the address, such as 192.168.1.20.", true); return false; }
                Config.Set("ftp.host", host.Text.Trim()); Config.Set("ftp.port", p.ToString()); Config.Set("ftp.user", user.Text); Config.SetSecret("ftp.password", password.Password); Config.Set("ftp.device", device.Text.Trim('/', ' '));
                return true;
            };
            string devices = "";
            var console = Ui.Card(null, Ui.Step("1", "Tell Better360 where your Xbox is", "Turn on your Xbox and enter the IP address that Aurora or FreeStyle Dash shows."), Ui.Row(Ui.Labeled("IP address", host), Ui.Labeled("Port", port)), Ui.Row(Ui.Labeled("User name", user), Ui.Labeled("Password", password)), Ui.Labeled("Send files to (Hdd1 = hard drive, Usb0 = USB stick)", device), Ui.Text("Usually you only enter the IP address. Leave everything else as it is.", 12, false, true),
                Ui.Row(Ui.Button("Save and test", () => { if (save()) Run("Connecting", job => { using (Ftp f = Ftp.Connect()) devices = string.Join(", ", f.List("/").Select(i => i.Name)); }, () => Say("It works. Drives found: " + devices)); }, true), Ui.Button("Only save", () => { if (save()) Say("Saved."); })));

            var xuids = new TextBox { Text = string.Join("\n", Config.Xuids), Height = 120, FontFamily = new System.Windows.Media.FontFamily("Consolas"), CharacterCasing = CharacterCasing.Upper };
            xuids.SetResourceReference(FrameworkElement.StyleProperty, "Area");
            var ids = Ui.Card(null, Ui.Step("2", "Enter your profile IDs (XUID)", "Only needed for avatar items. One per line, up to 15 profiles."), xuids, Ui.Row(Ui.Button("Save", () =>
            {
                string[] list = xuids.Text.Split(new[] { '\r', '\n', ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
                string bad = list.FirstOrDefault(x => Ui.HexProblem(x, 16) != null);
                if (bad != null || list.Length > 15) { Say(bad != null ? "'" + bad + "' is not an XUID. It has 16 characters, 0-9 and A-F." : "Only 15 XUIDs fit into an item.", true); return; }
                Config.Set("xuids", string.Join(",", list)); Say("Saved.");
            }, true), Ui.Button("Take from a profile", () =>
            {
                string f = Ui.OpenFile("Choose a gamer profile");
                if (f == null) return;
                using (var s = new Stfs(f))
                {
                    PkgNode a = s.Root.Find("Account");
                    if (a == null) throw new InvalidDataException("This is not a gamer profile.");
                    var account = new Account(s.Extract(a));
                    // Offline profiles are known by the ID in the file name.
                    string id = account.IsLive ? account.Xuid : Ui.HexProblem(Path.GetFileName(f), 16) == null ? Path.GetFileName(f).ToUpperInvariant() : s.Header.ProfileID;
                    if (!xuids.Text.Contains(id)) xuids.Text = (xuids.Text.Trim() + "\n" + id).Trim();
                    Say(account.Gamertag + ": " + id + ". Click Save to keep it.");
                }
            })));

            TextBox consoleId = Ui.Box("Console ID", "", 170, OwnKey.ConsoleID), vault = Ui.Box("Key vault", "Not used", double.NaN, Config.Get("keyvault"));
            vault.IsReadOnly = true;
            TextBlock state = Ui.Text("", 13, false, true);
            Action check = () => { if (vault.Text == "") { state.Text = "✓ Better360 signs with its own key and the Console ID above."; return; } try { new X360.STFS.RSAParams(vault.Text); state.Text = "✓ This KV.bin works and is used now. It has its own Console ID, so the one above is not used."; } catch (Exception e) { state.Text = "This key vault cannot be used: " + e.Message; } };
            check();
            var keys = Ui.Card(null, Ui.Step("3", "Enter your Console ID", "Only needed for changed saves and profiles. On your Xbox, open Settings, System, Console Settings, System Info."),
                Ui.Labeled("Console ID (12 digits)", consoleId), Ui.Row(Ui.Button("Save", () =>
                {
                    try { OwnKey.ConsoleID = consoleId.Text; } catch (FormatException e) { Say(e.Message, true); return; }
                    consoleId.Text = OwnKey.ConsoleID; Say("Saved.");
                }, true), Ui.Button("Take from a save", () =>
                {
                    string f = Ui.OpenFile("Choose a save that was made on your Xbox");
                    if (f == null) return;
                    PkgHeader h = PkgHeader.Read(f);
                    if (h.Magic != "CON") throw new InvalidDataException("This is not a save or profile.");
                    consoleId.Text = OwnKey.FromBytes(Be.Part(h.Raw, 6, 5));
                    Say("Compare the number with your Xbox, then click Save.");
                })),
                Ui.Labeled("Or use the KV.bin of your own Xbox (for experts)", Ui.Wide(vault, Ui.Button("Browse", () => { string f = Ui.OpenFile("Choose a key vault", "Key vaults|*.bin|All files|*.*"); if (f != null) { vault.Text = f; Config.Set("keyvault", f); check(); } }), Ui.Button("Use Better360's key", () => { vault.Text = ""; Config.Set("keyvault", ""); check(); }))), state);

            var windows = Ui.Card(null, Ui.Step("5", "Windows menu", "You can skip this."), Ui.Check("Add \"Open with Better360\" to the right-click menu of folders", HasVerb(), SetVerb));
            var programs = Ui.Card(null, Ui.Step("4", "Helper programs", "You can skip this. A ✓ means it is there. They are made by other people, and you use them at your own risk."),
                Program("abgx360.exe", "Checks ISO files."), Program("ImgBurn.exe", "Burns discs."), Program("xextool.exe", "Finds the real names and pictures of games. Without it, the name of the ISO file is used."));
            var left = new StackPanel { Width = 520, Margin = new Thickness(0, 0, 14, 0), Children = { console, keys } };
            var right = new StackPanel { Width = 520, Children = { ids, programs, windows } };
            return Ui.Scroll(new WrapPanel { Children = { left, right } });
        }

        static FrameworkElement Program(string exe, string about)
        {
            TextBlock name = Ui.Text("");
            Action show = () => name.Text = (File.Exists(Config.Tool(exe)) ? "✓ " : "") + exe;
            show();
            return Ui.Wide(new StackPanel { Children = { name, Ui.Text(about, 12, false, true) } }, Ui.Button(File.Exists(Config.Tool(exe)) ? "Replace" : "Add", () =>
            {
                string f = Ui.OpenFile("Choose " + exe, "Programs|*.exe");
                if (f == null || Path.GetFullPath(f).Equals(Config.Tool(exe), StringComparison.OrdinalIgnoreCase)) return;
                if (!Path.GetFileName(f).StartsWith(Path.GetFileNameWithoutExtension(exe), StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("This is not " + exe + ".");
                Directory.CreateDirectory(Path.GetDirectoryName(Config.Tool(exe)));
                File.Copy(f, Config.Tool(exe), true);
                show();
                Say(exe + " was added.");
            }));
        }

        static bool HasVerb() { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(Verb)) return k != null; }
        static void SetVerb(bool on)
        {
            if (!on) { Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(Verb, false); return; }
            string exe = System.Reflection.Assembly.GetExecutingAssembly().Location;
            using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Verb)) { k.SetValue("", "Open with Better360"); k.SetValue("Icon", exe); }
            using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Verb + "\\command")) k.SetValue("", "\"" + exe + "\" \"%1\"");
        }
    }
}
