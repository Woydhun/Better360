using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using X360.STFS;

namespace Better360
{
    // IDs a person wants to put into packages, kept under a name.
    public class IdSet
    {
        public string Name = "", Profile = "", Device = "", Console = "";
        public override string ToString() { return Name; }
        public static List<IdSet> All
        {
            get { return Config.Get("idsets").Split('|').Select(s => s.Split(',')).Where(p => p.Length == 4).Select(p => new IdSet { Name = p[0], Profile = p[1], Device = p[2], Console = p[3] }).ToList(); }
            set { Config.Set("idsets", string.Join("|", value.Select(s => s.Name.Replace("|", " ").Replace(",", " ") + "," + s.Profile + "," + s.Device + "," + s.Console))); }
        }
    }

    // The fields for signing and changing IDs, used by the library and the package editor.
    public class SignForm
    {
        public readonly ComboBox Signature = Ui.Combo("Signature", Config.Signatures);
        public readonly CheckBox Null = Ui.Check("Remove all IDs, so nobody can see whose file it is");
        readonly TextBox profile = Ui.Mono("Profile ID", 16, 160), device = Ui.Mono("Device ID", 40, double.NaN), console = Ui.Mono("Console ID", 10, 110);
        readonly ComboBox sets = Ui.Combo("Saved ID set", IdSet.All, -1, null, 200);
        public readonly StackPanel View;

        public SignForm()
        {
            sets.SelectionChanged += (s, e) => { var i = sets.SelectedItem as IdSet; if (i != null) { profile.Text = i.Profile; device.Text = i.Device; console.Text = i.Console; Null.IsChecked = false; } };
            View = Ui.Stack(
                Ui.Labeled("Sign as", Signature), Null,
                Ui.Text("New IDs. Leave a box empty to keep what is in the file.", 13, false, true),
                Ui.Row(Ui.Labeled("Profile ID", profile), Ui.Labeled("Console ID", console)), Ui.Labeled("Device ID", device),
                Ui.Row(Ui.Labeled("My saved IDs", sets), Ui.Button("Remember these", Save), Ui.Button("Forget", Delete)));
        }

        void Save()
        {
            string problem = Problem(), name = problem == null ? Ui.Ask("Save ID set", "Name", "", n => n.Trim() == "" ? "Enter a name." : null) : null;
            if (problem != null) Shell.Say(problem, true);
            if (name == null) return;
            IdSet.All = IdSet.All.Where(s => s.Name != name).Concat(new[] { new IdSet { Name = name, Profile = profile.Text, Device = device.Text, Console = console.Text } }).ToList();
            sets.ItemsSource = IdSet.All;
        }
        void Delete()
        {
            var i = sets.SelectedItem as IdSet;
            if (i == null) return;
            IdSet.All = IdSet.All.Where(s => s.Name != i.Name).ToList();
            sets.ItemsSource = IdSet.All;
        }

        public string Problem()
        {
            foreach (TextBox b in new[] { profile, device, console }) if (b.Text != "" && Ui.HexProblem(b.Text, b.MaxLength) != null) return b.GetValue(System.Windows.Automation.AutomationProperties.NameProperty) + ": " + Ui.HexProblem(b.Text, b.MaxLength);
            return null;
        }

        // Call in the window's thread; the result may run in the background.
        public Action<PkgHeader> Changes()
        {
            string p = profile.Text, d = device.Text, c = console.Text;
            bool clear = Null.IsChecked == true;
            return h => { if (clear) h.NullIds(); if (p != "") h.ProfileID = p; if (d != "") h.DeviceID = d; if (c != "") h.ConsoleID = c; };
        }
    }

    public class LibraryPage : Page
    {
        public LibraryPage() { Title = "My Xbox files"; Glyph = "\uE8F1"; About = "See your saves, DLC and games with their real names, unlock them and send them to your Xbox"; }

        List<LibItem> items = new List<LibItem>();
        ListView table;
        TextBox folder, filter;
        ComboBox kind;
        CheckBox deep, group;
        TextBlock count;
        ContentControl details;
        string[] loose;             // dropped files instead of a folder

        protected override UIElement Build()
        {
            folder = Ui.Box("Folder", "Choose a folder, or drop files here", double.NaN, Config.Get("library.folder"));
            folder.KeyDown += (s, e) => { if (e.Key == Key.Enter) Scan(folder.Text); };
            deep = Ui.Check("Include subfolders", Config.On("library.deep", true), on => { Config.Set("library.deep", on ? "1" : "0"); if (loose == null) Scan(folder.Text); });
            group = Ui.Check("Group by type", Config.On("library.group", true), on => { Config.Set("library.group", on ? "1" : "0"); Group(); });
            filter = Ui.Box("Filter", "Search in this list", 280);
            filter.TextChanged += (s, e) => Refresh();
            kind = Ui.Combo("Type", new[] { "All types" }, 0, Refresh, 190);
            count = Ui.Text("", 13, false, true);
            table = Ui.Table("Files", "|Selected|34", "Name|Name|250", "Game|Game|170", "Type|Type|130", "Game ID|TitleID|78", "Status|State|84", "Size|SizeText|74", "File|File|190", "Date|DateText|120");
            table.GroupStyle.Add(new GroupStyle { HeaderTemplate = GroupHeader() });
            table.OnOpen<LibItem>(i => Shell.OpenFiles(new[] { i.Path }));
            table.SelectionChanged += (s, e) => ShowDetails(table.SelectedItem as LibItem);
            table.KeyDown += (s, e) => { if (e.Key == Key.Space) { foreach (LibItem i in table.SelectedItems) i.Selected = !i.Selected; e.Handled = true; } };
            details = new ContentControl { Focusable = false };
            ShowDetails(null);
            var side = new Border { Width = 330, BorderBrush = Ui.Line, BorderThickness = new Thickness(1, 0, 0, 0), Child = Ui.Scroll(details, 18) };

            Button more = null;
            more = Ui.Button("More  ▾", () => Ui.Menu(more, "Save list for Excel", (Action)Csv, "Set up games with several discs", (Action)DiskSwapper, "Check files for damage", (Action)Check, "Delete files", (Action)Delete));
            var actions = Ui.Row(
                Ui.Button("Send to my Xbox", Upload, true, "Sends the checked files to the right folders on your Xbox"), Ui.Button("Unlock", Unlock, false, "Removes the license lock of the checked arcade games, DLC and avatar items"),
                Ui.Button("Repair and sign", Resign, false, "For files that your Xbox calls damaged, and for saves from another profile"), Ui.Button("Sort into folders", Organize), Ui.Button("Rename files", Rename), more);
            Button pick = null;
            pick = Ui.Button("Tick files  ▾", () => Ui.Menu(pick, "All shown", (Action)(() => Pick(i => true)), "None", (Action)(() => Pick(i => false)), "Locked only", (Action)(() => Pick(i => i.State == "Locked")), "Highlighted rows", (Action)(() => Pick(i => table.SelectedItems.Contains(i)))));

            var top = new StackPanel();
            DockPanel path = Ui.Wide(folder, Ui.Button("Choose folder", () => { string f = Ui.Folder("Choose a folder with Xbox 360 files", folder.Text); if (f != null) Scan(f); }, true), Ui.Button("Reload", () => { if (loose != null) Load(loose); else Scan(folder.Text); }));
            path.Margin = new Thickness(0, 0, 0, 14);
            top.Children.Add(Ui.Step("1", "Choose the folder with your Xbox files", "Or drag files and folders here."));
            top.Children.Add(Ui.Under(path));
            top.Children.Add(Ui.Step("2", "Tick the files you want", "Click the small boxes in the list. Click a name to see its details on the right."));
            top.Children.Add(Ui.Under(Ui.Row(pick, filter, kind, deep, group, count)));
            return Ui.Frame(Ui.Bar(top), table, Ui.StepBar(true, Ui.Step("3", "Choose what to do with the ticked files", "Not sure? Click Info at the top right."), Ui.Under(actions)), side).OnDrop(Open);
        }

        static DataTemplate GroupHeader()
        {
            var text = new FrameworkElementFactory(typeof(TextBlock));
            var both = new MultiBinding { StringFormat = "{0}   {1:N0}" };
            both.Bindings.Add(new Binding("Name")); both.Bindings.Add(new Binding("ItemCount"));
            text.SetBinding(TextBlock.TextProperty, both);
            text.SetValue(TextBlock.FontSizeProperty, 15.0);
            text.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
            text.SetValue(FrameworkElement.MarginProperty, new Thickness(8, 14, 0, 6));
            return new DataTemplate { VisualTree = text };
        }

        public override void Shown() { if (items.Count == 0 && loose == null && folder.Text != "" && Directory.Exists(folder.Text)) Scan(folder.Text); }

        public override void Open(string[] files)
        {
            object keep = View;         // builds the page when needed
            if (files.Length == 1 && Directory.Exists(files[0])) Scan(files[0]); else Load(files);
        }

        void Scan(string path)
        {
            if (!Directory.Exists(path)) { Say(path == "" ? "Choose a folder first." : "This folder does not exist: " + path, true); return; }
            folder.Text = path;
            Config.Set("library.folder", path);
            loose = null;
            bool all = deep.IsChecked == true;
            Fill((job, problems) => LibItem.Scan(path, all, job, problems));
        }

        void Load(string[] files)
        {
            loose = files;
            Fill((job, problems) =>
            {
                var list = new List<LibItem>();
                foreach (string f in files)
                    if (Directory.Exists(f)) list.AddRange(LibItem.Scan(f, true, job, problems));
                    else try { LibItem i = LibItem.Read(f); if (i != null) list.Add(i); else problems.Add(Path.GetFileName(f) + ": unknown kind of file"); }
                        catch (Exception e) { if (!LibItem.Expected(e)) throw; problems.Add(Path.GetFileName(f) + ": " + e.Message); }
                return list;
            });
        }

        void Fill(Func<Job, List<string>, List<LibItem>> read)
        {
            List<LibItem> found = null;
            var problems = new List<string>();
            Run("Reading files", job => found = read(job, problems), () =>
            {
                items = found;
                foreach (LibItem i in items) i.PropertyChanged += (s, e) => { if (e.PropertyName == "Selected") Count(); };
                kind.ItemsSource = new[] { "All types" }.Concat(items.Select(i => i.Type).Distinct().OrderBy(t => t)).ToList();
                kind.SelectedIndex = 0;
                table.ItemsSource = items;
                Group();
                Refresh();
                Say(problems.Count == 0 ? Fmt.Count(items.Count, "file") + " found." : Fmt.Count(items.Count, "file") + " found, " + problems.Count + " could not be read. First: " + problems[0], problems.Count > 0);
            });
        }

        void Group()
        {
            if (table.ItemsSource == null) return;
            ICollectionView v = CollectionViewSource.GetDefaultView(items);
            v.GroupDescriptions.Clear();
            if (group.IsChecked == true) v.GroupDescriptions.Add(new PropertyGroupDescription("Type"));
        }

        void Refresh()
        {
            if (table == null || table.ItemsSource == null) return;
            string[] words = filter.Text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string type = kind.SelectedIndex <= 0 ? null : (string)kind.SelectedItem;
            CollectionViewSource.GetDefaultView(items).Filter = o => { var i = (LibItem)o; return (type == null || i.Type == type) && words.All(w => (i.Name + " " + i.Game + " " + i.TitleID + " " + i.MediaID + " " + i.File).IndexOf(w, StringComparison.CurrentCultureIgnoreCase) >= 0); };
            Count();
        }

        IEnumerable<LibItem> Visible { get { return table.Items.Cast<LibItem>(); } }
        void Pick(Func<LibItem, bool> which) { var shown = new HashSet<LibItem>(Visible); foreach (LibItem i in items) i.Selected = shown.Contains(i) && which(i); }
        void Count() { var on = items.Where(i => i.Selected).ToList(); count.Text = table.Items.Count.ToString("N0") + " shown, " + on.Count.ToString("N0") + " selected" + (on.Count > 0 ? " (" + Fmt.Size(on.Sum(i => i.Size)) + ")" : ""); }

        // The checked files, or the highlighted ones when nothing is checked.
        List<LibItem> Chosen(bool packagesOnly = true)
        {
            var list = items.Where(i => i.Selected).ToList();
            if (list.Count == 0) list = table.SelectedItems.Cast<LibItem>().ToList();
            if (packagesOnly) list = list.Where(i => i.Header != null).ToList();
            if (list.Count == 0) Say(packagesOnly ? "Tick the files you want first." : "Tick the files you want first.", true);
            return list;
        }

        // Does something to every file; one bad file does not stop the others.
        void Each(string what, List<LibItem> list, Action<LibItem, Job> work, Action done = null)
        {
            if (list.Count == 0) return;
            var failed = new List<string>();
            int good = 0;
            Run(what, job =>
            {
                for (int n = 0; n < list.Count; n++)
                {
                    LibItem i = list[n];
                    job.Report(what + " " + (n + 1) + " of " + list.Count + ": " + i.Name, (double)n / list.Count);
                    try { work(i, job); good++; }
                    catch (Exception e) { if (!LibItem.Expected(e)) throw; failed.Add(i.Name + ": " + e.Message); }
                }
            }, () =>
            {
                foreach (LibItem i in list.Where(i => i.Header != null)) i.Refresh();
                ShowDetails(table.SelectedItem as LibItem);
                if (done != null) done();
                Report(what, good, failed);
            });
        }

        static void Report(string what, int good, List<string> failed)
        {
            Say(what + ": " + good + " done" + (failed.Count > 0 ? ", " + failed.Count + " not" : ""), failed.Count > 0);
            if (failed.Count > 0) MessageBox.Show(Shell.Window, string.Join("\n", failed.Take(12)) + (failed.Count > 12 ? "\n…and " + (failed.Count - 12) + " more" : ""), what + ": " + failed.Count + " not done", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        // ---- details ----

        void ShowDetails(LibItem i)
        {
            if (i == null) { details.Content = Ui.Text("Click a file to see its details.", 13, false, true); return; }
            var s = Ui.Stack();
            if (i.Header != null)
            {
                PkgHeader h = i.Header;
                var pictures = Ui.Row();
                for (int n = 0; n < 2; n++) { var p = Ui.Picture(h.Picture(n)); if (p != null) pictures.Children.Add(new Border { Child = Ui.PictureFrame(new Image { Source = p }, 96, 96), Margin = new Thickness(0, 0, 8, 8) }); }
                s.Children.Add(pictures);
                TextBox name = Ui.Box("Name", "", double.NaN, h.BestName), game = Ui.Box("Game", "", double.NaN, h.Game);
                name.MaxLength = 127; game.MaxLength = 63;
                s.Children.Add(Ui.Labeled("Name", name)); s.Children.Add(Ui.Labeled("Game", game));
                s.Children.Add(Ui.Row(Ui.Button("Save names", () => Run("Saving", job =>
                {
                    PkgHeader fresh = PkgHeader.Read(i.Path);
                    string n = null, g = null;
                    Shell.Window.Dispatcher.Invoke(() => { n = name.Text; g = game.Text; });
                    int language = Enumerable.Range(0, 9).FirstOrDefault(l => fresh.Name(l) != "");
                    fresh.SetName(n, language); fresh.Game = g;
                    fresh.Seal(Config.Keys(0, fresh.Magic));
                    fresh.WriteTo(i.Path);
                    i.Header = fresh;
                }, i.Refresh)), Ui.Button("Open in " + (h.IsSvod ? "Game discs" : h.Type == 0x10000 ? "Gamer profiles" : "Save and DLC editor"), () => Shell.OpenFiles(new[] { i.Path }))));
                Facts(s, "Type", i.Type + ", " + h.Magic, "Game ID", h.TitleID, "Media ID", h.MediaID, "State", i.State, "Description", h.Description(), "Publisher", h.Publisher, "Profile ID", h.ProfileID, "Console ID", h.ConsoleID, "Device ID", h.DeviceID, "Content ID", h.ContentID, "On your Xbox", h.InstallPath(i.File));
            }
            else Facts(s, "File", i.File, "Type", i.Type, "Game ID", i.TitleID, "Media ID", i.MediaID, "State", i.State);
            Facts(s, "Size", i.SizeText, "Folder", i.Folder);
            s.Children.Add(Ui.Row(Ui.Button("Find updates", () => { Shell.Show(Shell.Updates); Shell.Updates.Search(i.TitleID, i.MediaID); }), Ui.Button("Show in Explorer", () => System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + i.Path + "\""))));
            details.Content = s;
        }

        static void Facts(Panel to, params string[] pairs)
        {
            for (int i = 0; i < pairs.Length; i += 2)
            {
                if (string.IsNullOrEmpty(pairs[i + 1])) continue;
                var box = new TextBox { Text = pairs[i + 1], IsReadOnly = true, TextWrapping = TextWrapping.Wrap, Height = double.NaN, Background = System.Windows.Media.Brushes.Transparent, BorderThickness = new Thickness(0), Template = Plain };
                FrameworkElement f = Ui.Labeled(pairs[i], box);
                f.Margin = new Thickness(0, 0, 0, 8);
                to.Children.Add(f);
            }
        }
        // A text box that looks like text, so IDs can be copied.
        static readonly ControlTemplate Plain = (ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='TextBox'><ScrollViewer x:Name='PART_ContentHost' Margin='-2,0'/></ControlTemplate>");

        // ---- actions ----

        void Unlock()
        {
            var list = Chosen().Where(i => i.Header.Magic != "CON").ToList();
            if (list.Count == 0) { Say("Only LIVE and PIRS packages can be unlocked.", true); return; }
            string[] xuids = Config.Xuids;
            if (list.Any(i => i.Header.Type == 0x9000) && xuids.Length == 0) { Say("Avatar items need your XUID. Enter it in Settings.", true); return; }
            Each("Unlocking", list, (i, job) => Change(i, h => h.Unlock(xuids), 0));
        }

        static void Change(LibItem i, Action<PkgHeader> change, int signature)
        {
            PkgHeader h = PkgHeader.Read(i.Path);
            change(h);
            h.Seal(Config.Keys(signature, h.Magic));
            h.WriteTo(i.Path);
            i.Header = h;
        }

        void Resign()
        {
            var list = Chosen();
            if (list.Count == 0) return;
            var form = new SignForm();
            CheckBox rehash = Ui.Check("Also repair the content, not only the header (recommended, slower)", true), backup = Ui.Check("Keep a copy of every file (.bak)", Config.On("backup", true));
            form.View.Children.Add(rehash); form.View.Children.Add(backup);
            if (!Ui.Dialog("Repair and sign " + Fmt.Count(list.Count, "file"), form.View, "Start", form.Problem)) return;
            int signature = form.Signature.SelectedIndex;
            bool deepFix = rehash.IsChecked == true, keep = backup.IsChecked == true;
            Action<PkgHeader> change = form.Changes();
            Config.Set("backup", keep ? "1" : "0");
            Each("Repairing", list, (i, job) =>
            {
                if (keep) File.Copy(i.Path, Files.Unused(i.Path + ".bak"));
                PkgHeader h = PkgHeader.Read(i.Path);
                if (!deepFix) { Change(i, change, signature); return; }
                if (h.IsSvod) GodStream.Verify(i.Path, true, Config.Keys(signature, h.Magic), job);
                else using (var s = new Stfs(i.Path)) { change(s.Header); Stfs.Write(i.Path, s.Header, s.Root, s, Config.Keys(signature, h.Magic), job); }
                if (h.IsSvod) Change(i, change, signature);
                i.Header = PkgHeader.Read(i.Path);
            });
        }

        void Check()
        {
            Each("Checking", Chosen(), (i, job) =>
            {
                int bad;
                if (i.Header.IsSvod) bad = GodStream.Verify(i.Path, false, null, job);
                else using (var s = new Stfs(i.Path)) bad = s.Verify(job) + (s.Header.HashValid ? 0 : 1);
                if (bad > 0) throw new InvalidDataException(Fmt.Count(bad, "wrong hash").Replace("hashs", "hashes") + ". Use Repair and sign to fix them.");
            });
        }

        void Organize()
        {
            var list = Chosen();
            if (list.Count == 0) return;
            TextBox to = Ui.Box("Output folder", "Where the sorted files go", double.NaN, Config.Get("organize.folder"));
            ComboBox pattern = Ui.Combo("How to sort", Organizer.Patterns);
            pattern.IsEditable = true;
            pattern.Text = Config.Get("organize.pattern", Organizer.Patterns[0]);
            CheckBox move = Ui.Check("Move the files instead of copying them"), over = Ui.Check("Overwrite files that already exist");
            TextBlock preview = Ui.Text("", 13, false, true);
            Action show = () => { try { preview.Text = "Example: " + Organizer.Fill(pattern.Text, list[0].Header, list[0].File); } catch (Exception e) { if (!LibItem.Expected(e)) throw; preview.Text = e.Message; } };
            pattern.AddHandler(System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent, new TextChangedEventHandler((s, e) => show()));
            show();
            if (!Ui.Dialog("Sort " + Fmt.Count(list.Count, "file") + " into folders", Ui.Stack(Ui.Labeled("Output folder", Ui.Wide(to, Ui.Button("Browse", () => { string f = Ui.Folder("Where should the sorted files go?", to.Text); if (f != null) to.Text = f; }))),
                Ui.Labeled("How to sort (choose one, or write your own)", pattern), preview, Ui.Text("Parts: {Type} {TypeID} {Game} {Name} {TitleID} {File} {Install}, and for avatar items {Gender} {AvatarType}", 12, false, true), move, over), "Sort", () =>
                {
                    if (!Directory.Exists(to.Text)) return "Choose an existing output folder.";
                    try { Organizer.Fill(pattern.Text, list[0].Header, list[0].File); return null; } catch (Exception e) { if (!LibItem.Expected(e)) throw; return e.Message; }
                }, 600)) return;
            string root = to.Text, p = pattern.Text;
            bool moving = move.IsChecked == true, overwrite = over.IsChecked == true;
            Config.Set("organize.folder", root); Config.Set("organize.pattern", p);
            Each(moving ? "Moving" : "Copying", list, (i, job) => Transfer(i, Files.Inside(root, Organizer.Fill(p, i.Header, i.File)), moving, overwrite), () => { if (moving && loose == null) Scan(folder.Text); });
        }

        static void Transfer(LibItem i, string target, bool move, bool overwrite)
        {
            if (string.Equals(Path.GetFullPath(i.Path), target, StringComparison.OrdinalIgnoreCase)) return;
            string data = i.DataFolder, dataTo = GodStream.DataFolder(target);
            if (data != null && !Directory.Exists(data)) throw new IOException("The data folder of this game is missing.");
            if (!overwrite && (File.Exists(target) || data != null && Directory.Exists(dataTo))) throw new IOException("A file with this name already exists there.");
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            // The big part first: the header only arrives when the game is complete.
            if (data != null)
            {
                Directory.CreateDirectory(dataTo);
                foreach (string f in Directory.GetFiles(data)) File.Copy(f, Path.Combine(dataTo, Path.GetFileName(f)), overwrite);
            }
            File.Copy(i.Path, target, overwrite);
            if (!move) return;
            File.Delete(i.Path);
            if (data != null) Directory.Delete(data, true);
            i.Path = target;
        }

        void Rename()
        {
            var list = Chosen();
            if (list.Count == 0) return;
            ComboBox how = Ui.Combo("New name", new[] { "Package title, readable (at most 42 characters)", "Original Xbox Live file name (content ID)" });
            if (!Ui.Dialog("Rename " + Fmt.Count(list.Count, "file"), Ui.Stack(Ui.Labeled("New name", how), Ui.Text("GOD games keep their name, because their data folder and DiskSwapper depend on it.", 13, false, true)), "Rename")) return;
            bool title = how.SelectedIndex == 0;
            Each("Renaming", list, (i, job) =>
            {
                if (i.Header.IsSvod) throw new InvalidDataException("GOD games keep their name.");
                if (!title && i.Header.Magic == "CON") throw new InvalidDataException("Console packages have no Xbox Live name.");
                // Xbox Live names end with the publisher byte of the title ID.
                string name = title ? Files.Fatx(i.Header.BestName) : i.Header.ContentID + i.Header.TitleID.Substring(2, 2);
                if (name == "") throw new InvalidDataException("The package has no title that can be used as a file name.");
                string target = Path.Combine(i.Folder, name);
                if (target.Equals(i.Path, StringComparison.OrdinalIgnoreCase)) return;
                if (File.Exists(target)) throw new IOException("There is already a file with the name " + name + ".");
                File.Move(i.Path, target);
                i.Path = target;
            });
        }

        void Delete()
        {
            var list = Chosen(false);
            if (list.Count == 0 || !Ui.Confirm("Delete " + Fmt.Count(list.Count, "file") + "?", string.Join("\n", list.Take(8).Select(i => i.Name + "  (" + i.File + ")")) + (list.Count > 8 ? "\n…and " + (list.Count - 8) + " more" : "") + "\n\nThe data folders of GOD games are deleted too. This cannot be undone.", "Delete")) return;
            Each("Deleting", list, (i, job) => { File.Delete(i.Path); if (i.DataFolder != null && Directory.Exists(i.DataFolder)) Directory.Delete(i.DataFolder, true); }, () => { if (loose != null) Load(loose.Where(f => File.Exists(f) || Directory.Exists(f)).ToArray()); else Scan(folder.Text); });
        }

        void Csv()
        {
            if (items.Count == 0) { Say("The list is empty.", true); return; }
            string f = Ui.SaveFile("Save the list", "Xbox 360 content.csv", "CSV file|*.csv");
            if (f == null) return;
            // A leading = + - @ would be a formula in Excel.
            Func<string, string> q = t => "\"" + (t.Length > 0 && "=+-@".IndexOf(t[0]) >= 0 ? "'" : "") + t.Replace("\"", "\"\"") + "\"";
            File.WriteAllLines(f, new[] { "Name,Game,Type,Game ID,Media ID,State,Size,File,Folder,Date" }.Concat(Visible.Select(i => string.Join(",", new[] { i.Name, i.Game, i.Type, i.TitleID, i.MediaID, i.State, i.Size.ToString(), i.File, i.Folder, i.DateText }.Select(q)))), new UTF8Encoding(true));
            Say("Saved " + f);
        }

        void DiskSwapper()
        {
            var games = Chosen().Where(i => i.Header.IsSvod && i.Header.DiscCount > 1).GroupBy(i => i.TitleID).ToList();
            if (games.Count == 0) { Say("Tick all discs of a GOD game that has several discs first.", true); return; }
            string text = Uploader.DiskSwapper(games.SelectMany(g => g));
            var box = new TextBox { Text = text, IsReadOnly = true, Height = 220, FontFamily = new System.Windows.Media.FontFamily("Consolas") };
            box.SetResourceReference(FrameworkElement.StyleProperty, "Area");
            CheckBox send = Ui.Check("Add them to multi.ini on your Xbox (internal hard drive)");
            if (!Ui.Dialog("Several discs: " + Fmt.Count(games.Count, "game"), Ui.Stack(box, send, Ui.Text("Without the check mark the text is copied to the clipboard.", 13, false, true)), "OK", null, 640)) return;
            if (send.IsChecked != true) { Clipboard.SetText(text); Say("Copied to the clipboard."); return; }
            Run("Updating multi.ini", job => Uploader.AddToMultiIni(text));
        }

        public static void Upload(List<LibItem> list, string device, bool overwrite)
        {
            Config.Set("ftp.device", device);
            int sent = 0, skipped = 0;
            Run("Sending", job => { using (Ftp ftp = Ftp.Connect()) Uploader.Send(ftp, list, "/" + device, overwrite, job, ref sent, ref skipped); }, () => Say("Finished: " + sent + " sent" + (skipped > 0 ? ", " + skipped + " were already there" : "") + "."));
        }

        void Upload()
        {
            var list = Chosen();
            if (list.Count == 0) return;
            if (Config.Get("ftp.host") == "") { Shell.Show(Shell.Settings); Say("Enter your Xbox's IP address first.", true); return; }
            ComboBox exists = Ui.Combo("Files that are already there", new[] { "Skip", "Overwrite" });
            TextBox device = Ui.Box("Device", "", 160, Config.Get("ftp.device", "Hdd1"));
            string example = string.Join("\n", list.Take(6).Select(i => i.Name + "  →  " + Uploader.Target(i.Header, i.File)));
            if (!Ui.Dialog("Send " + Fmt.Count(list.Count, "file") + ", " + Fmt.Size(list.Sum(i => i.Size)), Ui.Stack(Ui.Row(Ui.Labeled("Drive (Hdd1 = hard drive, Usb0 = USB)", device), Ui.Labeled("Files that are already there", exists)), Ui.Text(example, 12, false, true)), "Send", () => device.Text.Trim('/', ' ') == "" ? "Enter a device such as Hdd1 or Usb0." : null, 640)) return;
            Upload(list, device.Text.Trim('/', ' '), exists.SelectedIndex == 1);
        }
    }

}
