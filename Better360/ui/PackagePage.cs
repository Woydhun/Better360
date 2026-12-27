using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using X360.STFS;

namespace Better360
{
    public class PackagePage : Page
    {
        public PackagePage() { Title = "Save and DLC editor"; Glyph = "\uE7B8"; About = "Look into one Xbox file, change it and save it so that your Xbox accepts it"; }

        UIElement view;             // the opened package; kept while the start screen is shown
        TabControl tabs;
        Stfs source;                // null for a new package
        PkgHeader header;
        PkgNode root, folder;
        string path;
        bool changed, filling;
        Action load, store;         // header fields to and from the text boxes

        ContentControl body;
        TextBlock name, where, hashState;
        ListView files;
        Image preview;
        SignForm sign;
        CheckBox backup;
        ComboBox language;

        public override string Unsaved { get { return changed ? "The package " + (path == null ? "you are making" : Path.GetFileName(path)) + " has unsaved changes." : null; } }

        protected override UIElement Build()
        {
            body = new ContentControl { Focusable = false, Content = Empty() };
            return body.OnDrop(Dropped);
        }

        UIElement Empty()
        {
            return new StackPanel
            {
                MaxWidth = 760, VerticalAlignment = VerticalAlignment.Center, Children = {
                    Ui.Card(null, Ui.Step("1", "Open a file", "A save, DLC, arcade game, update, theme, avatar item, picture pack or nxeart file. You can also drag it here.", Ui.Button("Make a new one", New), Ui.Button("Open a file", Ask, true))),
                    Ui.Card(null, Ui.Step("2", "Change what you want", "The files inside, the name and picture, or the lock.")),
                    Ui.Card(null, Ui.Step("3", "Save", "Better360 signs the file, so your Xbox accepts it.")) }
            };
        }

        void Ask() { string f = Ui.OpenFile("Open a package"); if (f != null) Open(new[] { f }); }
        bool Leave() { return !changed || Ui.Confirm("Unsaved changes", Unsaved + "\n\nOpen another one anyway?", "Discard changes"); }
        void Dropped(string[] f) { if (root != null && !(f.Length == 1 && File.Exists(f[0]) && IsPackage(f[0]))) AddFiles(f); else Shell.OpenFiles(f); }
        static bool IsPackage(string f) { var b = new byte[4]; using (var s = File.OpenRead(f)) s.Read(b, 0, 4); return PkgHeader.IsPackage(b); }

        public override KeyValuePair<string, Action> Place
        {
            get
            {
                if (root == null || body.Content != view) return new KeyValuePair<string, Action>("start", () => { body.Content = Empty(); });
                PkgNode mine = root;
                string file = path, at = folder.Path;
                int tab = Math.Max(0, tabs.SelectedIndex);
                return new KeyValuePair<string, Action>((file ?? "new" + mine.GetHashCode()) + "|" + tab + "|" + (tab == 0 ? at : ""), () =>
                {
                    if (root != null && (root == mine || file != null && file == path)) body.Content = view; else if (file != null) Open(new[] { file }); else { body.Content = Empty(); return; }
                    if (root == null) return;
                    tabs.SelectedIndex = tab;
                    ShowFolder(root.Find(at) ?? root);
                });
            }
        }

        public override void Open(string[] f)
        {
            object keep = View;
            if (!Leave()) return;
            var s = new Stfs(f[0]);
            Close();
            source = s; header = s.Header; root = folder = s.Root; path = f[0];
            Fill();
            Say("Opened " + path);
        }

        void New()
        {
            if (!Leave()) return;
            var types = ContentTypes.Names.Where(t => t.Key != 0x7000 && t.Key != 0x5000 && t.Key != 0x4000 && t.Key != 0x6000).OrderBy(t => t.Value).ToList();
            ComboBox type = Ui.Combo("Type", types.Select(t => t.Value).ToList(), types.FindIndex(t => t.Key == 2)), kind = Ui.Combo("Package kind", new[] { "LIVE, like a download", "PIRS, like a system package", "CON, like a save (needs your key vault)" });
            TextBox id = Ui.Mono("Game ID", 8, 120), title = Ui.Box("Name");
            id.Text = "FFFE07D1";
            if (!Ui.Dialog("New package", Ui.Stack(Ui.Labeled("Type", type), Ui.Labeled("Package kind", kind), Ui.Labeled("Name", title), Ui.Labeled("Game ID", id)), "Create", () => Ui.HexProblem(id.Text, 8))) return;
            Close();
            header = PkgHeader.Blank(kind.SelectedIndex == 2);
            if (kind.SelectedIndex == 1) Encoding.ASCII.GetBytes("PIRS").CopyTo(header.Raw, 0);
            header.Type = types[type.SelectedIndex].Key; header.TitleID = id.Text; header.SetName(title.Text, 0);
            root = folder = new PkgNode { Name = "", IsFolder = true };
            if (header.Type == 0x30000) Theme();
            changed = true;
            Fill();
        }

        void Close() { if (source != null) source.Dispose(); source = null; root = null; path = null; changed = false; load = store = null; }
        void Touch() { if (!filling) { changed = true; ShowName(); } }
        void ShowName() { name.Text = header.BestName == "" ? "Unnamed package" : header.BestName; where.Text = (path ?? "Not saved yet") + (changed ? "  •  unsaved changes" : ""); }

        void Fill()
        {
            name = Ui.Text("", 17, true); where = Ui.Text("", 12, false, true);
            var titles = new StackPanel();
            titles.Children.Add(name); titles.Children.Add(where);
            tabs = new TabControl();
            Action<string, UIElement> tab = (t, v) => tabs.Items.Add(new TabItem { Header = t, Content = v });
            load = store = null;
            tab("Files inside", FilesTab());
            tab("Name and picture", DetailsTab());
            tab("Lock and signing", SecurityTab());
            titles.VerticalAlignment = VerticalAlignment.Center;
            body.Content = view = Ui.Frame(Ui.StepBar(false, Ui.Step("1", titles, Ui.Button("New", New), Ui.Button("Open another file", Ask)), Ui.Step("2", "Change what you want", "Everything is on the three tabs below. You can skip the tabs you do not need.")), tabs,
                Ui.Bar(Ui.Step("3", "Save when you are finished", "Nothing is changed on your PC before you save.", Ui.Button("Save as a new file", () => Save(true)), Ui.Button("Save", () => Save(path == null), true)), true));
            Ui.OnTab(tabs);
            LoadFields();
            ShowFolder(root);
            ShowName();
        }

        void LoadFields() { filling = true; if (load != null) load(); filling = false; }

        // ---- files ----

        TextBlock crumb;
        UIElement FilesTab()
        {
            files = Ui.Table("Files", "Name|Name|330", "Size|SizeText|90", "|State|60");
            files.OnOpen<PkgNode>(n => { if (n.IsFolder) ShowFolder(n); else if (n.Name.EndsWith(".gpd", StringComparison.OrdinalIgnoreCase)) { Shell.Show(Shell.Extras); Shell.Extras.ShowGpd(n.Name, source == null && n.SourceFile == null ? null : Content(n)); } });
            files.SelectionChanged += (s, e) => Preview();
            crumb = Ui.Text("", 13, true);
            preview = new Image { Stretch = System.Windows.Media.Stretch.Uniform };
            var side = new Border { Width = 340, BorderBrush = Ui.Line, BorderThickness = new Thickness(1, 0, 0, 0), Padding = new Thickness(16), Child = preview };
            Button up = Ui.Button("↑ Up", () => { if (folder.Parent != null) ShowFolder(folder.Parent); });
            Button extract = null;
            extract = Ui.Button("Unpack  ▾", () => Ui.Menu(extract, "Selected files", (Action)(() => Extract(Picked())), "Everything", (Action)(() => Extract(root.Children)), "Pictures only", (Action)(() => Extract(root.All.Where(n => IsPicture(n.Name) || Path.GetExtension(n.Name) == "" && !n.IsFolder && Ui.Picture(Content(n)) != null).ToList()))));
            return Ui.Frame(Ui.Bar(Ui.Row(up, crumb)), files, Ui.Bar(Ui.Row(Ui.Button("Add files", () => { string[] f = Ui.OpenFiles("Add files"); if (f.Length > 0) AddFiles(f); }, true), Ui.Button("Add folder", () => { string f = Ui.Folder("Add a folder"); if (f != null) AddFiles(new[] { f }); }),
                Ui.Button("New folder", () => { string n = Ui.Ask("New folder", "Name", "", NameProblem); if (n != null) { folder.Add(n, true, null); Edited(); } }), extract,
                Ui.Button("Replace", Replace), Ui.Button("Rename", Rename), Ui.Button("Delete", Remove)), true), side);
        }

        static bool IsPicture(string n) { return new[] { ".png", ".jpg", ".jpeg", ".bmp" }.Contains(Path.GetExtension(n).ToLowerInvariant()); }
        static string NameProblem(string n) { try { PkgNode.CheckName(n); return null; } catch (InvalidDataException e) { return e.Message; } }
        byte[] Content(PkgNode n) { return n.SourceFile != null ? File.ReadAllBytes(n.SourceFile) : source.Extract(n); }
        List<PkgNode> Picked() { var l = files.SelectedItems.Cast<PkgNode>().ToList(); if (l.Count == 0) Say("Click a file first.", true); return l; }

        void ShowFolder(PkgNode f)
        {
            folder = f;
            crumb.Text = f.Parent == null ? "Top folder, " + Fmt.Count(root.All.Count(n => !n.IsFolder), "file") : f.Path;
            files.ItemsSource = f.Children.OrderBy(c => !c.IsFolder).ToList();
            Shell.Moved();
        }
        void Edited() { Touch(); ShowFolder(folder); }
        void AddFiles(string[] f) { foreach (string x in f) folder.AddFromDisk(x); Edited(); }

        void Preview()
        {
            var n = files.SelectedItem as PkgNode;
            preview.Source = null;
            if (n == null || n.IsFolder || n.Size > 8 << 20) return;
            try { preview.Source = Ui.Picture(Content(n)); }
            catch (Exception e) { if (!LibItem.Expected(e)) throw; Say(e.Message, true); }
        }

        void Extract(List<PkgNode> nodes)
        {
            if (nodes.Count == 0) return;
            string to;
            if (nodes.Count == 1 && !nodes[0].IsFolder)
            {
                to = Ui.SaveFile("Unpack " + nodes[0].Name, nodes[0].Name);
                if (to != null) Run("Unpacking " + nodes[0].Name, job => { using (var f = File.Create(to)) source_Extract(nodes[0], f); });
                return;
            }
            to = Ui.Folder("Unpack to");
            if (to == null) return;
            PkgNode top = folder;
            Run("Unpacking", job =>
            {
                var all = nodes.SelectMany(n => new[] { n }.Concat(n.All)).Distinct().ToList();
                for (int i = 0; i < all.Count; i++)
                {
                    string target = Files.Inside(to, all[i].Path);
                    job.Report("Unpacking " + all[i].Path, (double)i / all.Count);
                    if (all[i].IsFolder) { Directory.CreateDirectory(target); continue; }
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    using (var f = File.Create(target)) source_Extract(all[i], f);
                }
            });
        }
        void source_Extract(PkgNode n, Stream to) { if (n.SourceFile != null) { using (var f = File.OpenRead(n.SourceFile)) f.CopyTo(to); } else source.Extract(n, to); }

        void Replace()
        {
            var n = files.SelectedItem as PkgNode;
            if (n == null || n.IsFolder) { Say("Click the file you want to replace first.", true); return; }
            string f = Ui.OpenFile("Replace " + n.Name);
            if (f == null) return;
            long size = new FileInfo(f).Length;
            if (size > uint.MaxValue) throw new InvalidDataException("The file is larger than 4 GB.");
            n.SourceFile = f; n.Size = size;
            Edited();
        }
        void Rename()
        {
            var n = files.SelectedItem as PkgNode;
            if (n == null) { Say("Click a file first.", true); return; }
            string to = Ui.Ask("Rename", "New name", n.Name, t => NameProblem(t) ?? (folder.Children.Any(c => c != n && c.Name.Equals(t, StringComparison.OrdinalIgnoreCase)) ? "This name is already used." : null));
            if (to == null) return;
            n.Name = to;
            Edited();
        }
        void Remove()
        {
            var l = Picked();
            foreach (PkgNode n in l) folder.Children.Remove(n);
            if (l.Count > 0) { Edited(); Say(Fmt.Count(l.Count, "entry").Replace("entrys", "entries") + " removed. The file on disk changes when you save."); }
        }

        // ---- details ----

        FrameworkElement Field(string label, int length, double width, Func<string> get, Action<string> set, bool hex)
        {
            TextBox b = hex ? Ui.Mono(label, length, width) : Ui.Box(label, "", width);
            b.MaxLength = length;
            load += () => b.Text = get();
            store += () => { if (hex) { string p = Ui.HexProblem(b.Text, length); if (p != null) throw new FormatException(label + ": " + p); } if (b.Text != get()) set(b.Text); };
            b.TextChanged += (s, e) => Touch();
            return Ui.Labeled(label, b);
        }
        FrameworkElement Number(string label, uint max, Func<uint> get, Action<uint> set)
        {
            return Field(label, 10, 90, () => get().ToString(), t => { uint v; if (!uint.TryParse(t, out v) || v > max) throw new FormatException(label + ": enter a number from 0 to " + max + "."); set(v); }, false);
        }

        UIElement DetailsTab()
        {
            PkgHeader h = header;
            language = Ui.Combo("Language", new[] { "English", "Japanese", "German", "French", "Spanish", "Italian", "Korean", "Chinese", "Portuguese" }, 0, null, 150);
            int current = 0;
            FrameworkElement title = Field("Name", 127, double.NaN, () => h.Name(current), t => h.SetName(t, current), false);
            var about = new TextBox { Height = 74, MaxLength = 127 };
            about.SetResourceReference(FrameworkElement.StyleProperty, "Area");
            load += () => about.Text = h.Description(current);
            store += () => { if (about.Text != h.Description(current)) h.SetDescription(about.Text, current); };
            about.TextChanged += (s, e) => Touch();
            language.SelectionChanged += (s, e) => { store(); current = language.SelectedIndex; LoadFields(); };

            var types = ContentTypes.Names.ToList();
            ComboBox type = Ui.Combo("Type", types.Select(t => t.Value).ToList(), types.FindIndex(t => t.Key == h.Type), null, 200);
            type.SelectionChanged += (s, e) => { if (type.SelectedIndex >= 0) { h.Type = types[type.SelectedIndex].Key; Touch(); } };

            var pictures = Ui.Row();
            for (int i = 0; i < 2; i++)
            {
                int which = i;
                var image = new Image { Source = Ui.Picture(h.Picture(i)) };
                pictures.Children.Add(new StackPanel
                {
                    Margin = new Thickness(0, 0, 24, 8), Children = { Ui.Text(i == 0 ? "Package picture" : "Game picture", 13, false, true), Ui.PictureFrame(image, 110, 110), Ui.Row(Ui.Button("Replace", () =>
                    {
                        string f = Ui.OpenFile("Choose a picture", "Pictures|*.png;*.jpg;*.jpeg;*.bmp;*.ico");
                        if (f == null) return;
                        h.SetPicture(which, Thumb(f)); image.Source = Ui.Picture(h.Picture(which)); Touch();
                    }), Ui.Button("Save", () =>
                    {
                        byte[] p = h.Picture(which);
                        string f = p == null ? null : Ui.SaveFile("Save the picture", (h.BestName == "" ? "picture" : Files.Clean(h.BestName)) + ".png", "PNG picture|*.png");
                        if (f != null) File.WriteAllBytes(f, p);
                    })) }
                });
            }
            pictures.Children.OfType<StackPanel>().ToList().ForEach(p => { ((FrameworkElement)p.Children[0]).Margin = new Thickness(0, 0, 0, 6); ((FrameworkElement)p.Children[2]).Margin = new Thickness(0, 8, 0, 0); });

            CheckBox toProfile = Ui.Check("May move to another profile", (h.Transfer & 1) != 0), toDevice = Ui.Check("May move to another device", (h.Transfer & 2) != 0);
            RoutedEventHandler lockChange = (s, e) => { h.Transfer = (toProfile.IsChecked == true ? 1 : 0) | (toDevice.IsChecked == true ? 2 : 0); Touch(); };
            toProfile.Click += lockChange; toDevice.Click += lockChange;

            var left = new StackPanel { Width = 560, Margin = new Thickness(0, 0, 14, 0) };
            left.Children.Add(Ui.Card("Names", Ui.Labeled("Language", language), title, Ui.Labeled("Description", about), Field("Game", 63, double.NaN, () => h.Game, t => h.Game = t, false), Field("Publisher", 63, double.NaN, () => h.Publisher, t => h.Publisher = t, false)));
            left.Children.Add(Ui.Card("Pictures", pictures));
            var right = new StackPanel { Width = 560 };
            right.Children.Add(Ui.Card("IDs", Ui.Row(Ui.Labeled("Type", type), Field("Game ID", 8, 100, () => h.TitleID, t => h.TitleID = t, true), Field("Media ID", 8, 100, () => h.MediaID, t => h.MediaID = t, true)),
                Ui.Row(Field("Profile ID", 16, 160, () => h.ProfileID, t => h.ProfileID = t, true), Field("Console ID", 10, 110, () => h.ConsoleID, t => h.ConsoleID = t, true)), Field("Device ID", 40, double.NaN, () => h.DeviceID, t => h.DeviceID = t, true)));
            right.Children.Add(Ui.Card("Other", Ui.Row(Number("Version", uint.MaxValue, () => h.Version, v => h.Version = v), Number("Disc", 255, () => (uint)h.Disc, v => h.Disc = (int)v), Number("Discs in set", 255, () => (uint)h.DiscCount, v => h.DiscCount = (int)v)), toProfile, toDevice));
            if (h.Type == 0x30000) right.Children.Add(Ui.Card("Theme", Ui.Button("Sphere color and lighting", () => { if (Theme()) Edited(); })));
            if (h.Type == 0x90000 || h.Type >= 0x100000) right.Children.Add(Ui.Card("Series", Ui.Row(Number("Season", 65535, () => (uint)h.Season, v => h.Season = (int)v), Number("Episode", 65535, () => (uint)h.Episode, v => h.Episode = (int)v)), Field("Series ID", 32, double.NaN, () => h.SeriesID, t => h.SeriesID = t, true), Field("Season ID", 32, double.NaN, () => h.SeasonID, t => h.SeasonID = t, true)));
            return Ui.Scroll(new WrapPanel { Children = { left, right } });
        }

        // Your Xbox shows 64x64; anything that does not fit is scaled down.
        internal static byte[] Thumb(string file)
        {
            byte[] d = File.ReadAllBytes(file);
            if (d.Length <= 0x3D00 && d.Length > 8 && d[0] == 0x89) return d;
            using (System.Drawing.Image i = Path.GetExtension(file).Equals(".ico", StringComparison.OrdinalIgnoreCase) ? new System.Drawing.Icon(file, 64, 64).ToBitmap() : System.Drawing.Image.FromStream(new MemoryStream(d)))
            using (var b = new System.Drawing.Bitmap(64, 64))
            {
                using (var g = System.Drawing.Graphics.FromImage(b)) { g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.DrawImage(i, new System.Drawing.Rectangle(0, 0, 64, 64)); }
                var m = new MemoryStream();
                b.Save(m, System.Drawing.Imaging.ImageFormat.Png);
                return m.ToArray();
            }
        }

        bool Theme()
        {
            ComboBox sphere = Ui.Combo("Sphere color", Enum.GetValues(typeof(SphereColor))), style = Ui.Combo("Dashboard style", Enum.GetValues(typeof(DashStyle)));
            string[] defaults = { "-0.5", "-0.6123", "-1.0" };
            TextBox[] light = defaults.Select((d, i) => Ui.Box("Light direction " + (i + 1), "", 90, d)).ToArray();
            TextBox lightColor = Ui.Mono("Light color", 8, 110), ambient = Ui.Mono("Ambient color", 8, 110);
            lightColor.Text = "B49664FF"; ambient.Text = "383838FF";
            double x;
            if (!Ui.Dialog("Theme settings", Ui.Stack(Ui.Row(Ui.Labeled("Sphere color", sphere), Ui.Labeled("Dashboard style", style)), Ui.Labeled("Direction of the light on avatars", Ui.Row(light)), Ui.Row(Ui.Labeled("Light color", lightColor), Ui.Labeled("Ambient color", ambient))), "OK",
                () => light.Any(l => !double.TryParse(l.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out x)) ? "Enter the direction as numbers such as -0.5." : Ui.HexProblem(lightColor.Text, 8) ?? Ui.HexProblem(ambient.Text, 8))) return false;
            string temp = Temp();
            File.WriteAllText(Path.Combine(temp, "parameters.ini"), "SphereColor=" + (int)(SphereColor)sphere.SelectedItem + "\r\nAvatarLightingDirectional=" + string.Join(",", light.Select(l => l.Text)) + ",0x" + lightColor.Text + "\r\nAvatarLightingAmbient=0x" + ambient.Text + "\r\n", Encoding.ASCII);
            File.WriteAllBytes(Path.Combine(temp, "DashStyle"), new byte[] { 0, 0, 0, (byte)(DashStyle)style.SelectedItem });
            root.Add("DashStyle", false, Path.Combine(temp, "DashStyle"));
            root.Add("parameters.ini", false, Path.Combine(temp, "parameters.ini"));
            return true;
        }
        // The engine empties this folder when the app closes.
        internal static string Temp() { string t = Path.Combine(Path.GetTempPath(), "X360", Guid.NewGuid().ToString("N")); Directory.CreateDirectory(t); return t; }

        // ---- security ----

        class LicenseRow : Observable { public int Number { get; set; } public string ID { get; set; } public string Bits { get; set; } public string Flags { get; set; } }

        UIElement SecurityTab()
        {
            sign = new SignForm();
            backup = Ui.Check("Keep a copy of the old file (.bak) when saving", Config.On("backup", true), on => Config.Set("backup", on ? "1" : "0"));
            hashState = Ui.Text("Not checked yet.");
            ListView licenses = Ui.Table("Licenses", "No.|Number|50", "ID|ID|170", "Bits|Bits|100", "Flags|Flags|100");
            licenses.MaxHeight = 250;
            Action rows = () => licenses.ItemsSource = header.Licenses.Select((l, i) => new LicenseRow { Number = i + 1, ID = l.ID, Bits = l.Bits.ToString("X8"), Flags = l.Flags.ToString("X8") }).ToList();
            rows();
            licenses.OnOpen<LicenseRow>(r =>
            {
                TextBox id = Ui.Mono("ID", 16, 170), bits = Ui.Mono("Bits", 8, 100), flags = Ui.Mono("Flags", 8, 100);
                id.Text = r.ID; bits.Text = r.Bits; flags.Text = r.Flags;
                if (!Ui.Dialog("License " + r.Number, Ui.Row(Ui.Labeled("ID", id), Ui.Labeled("Bits", bits), Ui.Labeled("Flags", flags)), "OK", () => Ui.HexProblem(id.Text, 16) ?? Ui.HexProblem(bits.Text, 8) ?? Ui.HexProblem(flags.Text, 8))) return;
                header.SetLicense(r.Number - 1, id.Text, Convert.ToUInt32(bits.Text, 16), Convert.ToUInt32(flags.Text, 16));
                rows(); Touch();
            });
            var left = new StackPanel { Width = 560, Margin = new Thickness(0, 0, 14, 0) };
            left.Children.Add(Ui.Card("When saving", sign.View, backup));
            var right = new StackPanel { Width = 560 };
            right.Children.Add(Ui.Card("Is the file okay?", Ui.Text(header.Magic + " package. Signature: " + (source == null ? "new" : header.SignatureState()) + ". Header hash: " + (source == null ? "new" : header.HashValid ? "correct" : "wrong") + "."), hashState, Ui.Button("Check for damage", Verify)));
            right.Children.Add(Ui.Card("Lock (licenses)", licenses, Ui.Text("Double-click a row to change it.", 12, false, true), Ui.Row(Ui.Button("Unlock", () => { header.Unlock(Config.Xuids); rows(); Touch(); }, false, "For arcade games, DLC and avatar items"), Ui.Button("Lock again", () => { header.ClearLicenses(); rows(); Touch(); }))));
            return Ui.Scroll(new WrapPanel { Children = { left, right } });
        }

        void Verify()
        {
            if (source == null) { Say("Save the package first.", true); return; }
            int bad = 0;
            Run("Checking", job => bad = source.Verify(job), () => { hashState.Text = bad == 0 ? "All hashes are correct." : bad + " hashes are wrong. Saving the package fixes them."; });
        }

        void Save(bool ask)
        {
            if (root == null) return;
            store();
            string problem = sign.Problem();
            if (problem != null) throw new FormatException(problem);
            string to = ask ? Ui.SaveFile("Save the package", path == null ? Files.Fatx(header.BestName) : Path.GetFileName(path)) : path;
            if (to == null) return;
            var h = new PkgHeader((byte[])header.Raw.Clone());
            sign.Changes()(h);
            RSAParams keys = Config.Keys(sign.Signature.SelectedIndex, h.Magic);
            bool same = path != null && Path.GetFullPath(to).Equals(Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase), keep = backup.IsChecked == true;
            Stfs from = source;
            PkgNode nodes = root;
            Run("Saving " + Path.GetFileName(to), job =>
            {
                if (same && keep && File.Exists(to)) File.Copy(to, Files.Unused(to + ".bak"));
                Stfs.Write(to, h, nodes, from, keys, job);
            }, () => { changed = false; Open(new[] { to }); Say("Saved " + to); });
        }
    }
}
