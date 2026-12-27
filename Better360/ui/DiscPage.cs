using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Better360
{
    public class DiscPage : Page
    {
        public DiscPage() { Title = "Game discs (ISO)"; Glyph = "\uE958"; About = "Look into a game disc, unpack it, make an ISO, or burn it"; }

        TabControl tabs;
        protected override UIElement Build()
        {
            tabs = new TabControl();
            tabs.Items.Add(new TabItem { Header = "Open a game", Content = BrowseTab() });
            tabs.Items.Add(new TabItem { Header = "Make an ISO from a folder", Content = CreateTab() });
            tabs.Items.Add(new TabItem { Header = "Check and burn to DVD", Content = CheckTab() });
            Ui.OnTab(tabs);
            return tabs.OnDrop(Open);
        }

        public override KeyValuePair<string, Action> Place
        {
            get
            {
                int tab = Math.Max(0, tabs.SelectedIndex);
                string game = disc == null ? null : discPath, at = disc == null || folder == null ? "" : folder.Path;
                return new KeyValuePair<string, Action>(tab + "|" + (tab == 0 ? game + "|" + at : ""), () =>
                {
                    tabs.SelectedIndex = tab;
                    if (tab != 0) return;
                    if (game == null) CloseGame();
                    else if (disc != null && discPath == game) ShowFolder(FolderAt(at));
                    else Load(game, at);
                });
            }
        }
        DiscNode FolderAt(string path) { return disc.Root.All.FirstOrDefault(n => n.IsFolder && n.Path == path) ?? disc.Root; }
        void CloseGame()
        {
            if (disc != null) disc.Dispose();
            disc = null; folder = null; files.ItemsSource = null; crumb.Text = "";
            name.Text = NoGame; about.Text = NoGameHint; picture.Visibility = Visibility.Collapsed;
        }
        const string NoGame = "Open an ISO file or a GOD game", NoGameHint = "Or drop it here. For a GOD game, choose the file next to the .data folder.";

        public override void Open(string[] files)
        {
            object keep = View;
            if (files.Length > 1) { Shell.Show(Shell.God); Shell.God.Open(files); }
            else if (tabs.SelectedIndex == 2) checkFile.Text = files[0];
            else { tabs.SelectedIndex = 0; Load(files[0]); }
        }

        // ---- browse ----

        Disc disc;
        string discPath;
        DiscNode folder;
        ListView files;
        TextBlock name, about, crumb;
        Image picture;
        CheckBox skip;

        UIElement BrowseTab()
        {
            name = Ui.Text(NoGame, 17, true);
            about = Ui.Text(NoGameHint, 12, false, true);
            picture = new Image { Width = 48, Height = 48, Margin = new Thickness(0, 0, 14, 0), Visibility = Visibility.Collapsed };
            var titles = new StackPanel { Children = { name, about }, VerticalAlignment = VerticalAlignment.Center };
            var head = new DockPanel();
            head.Children.Add(picture); head.Children.Add(titles);
            files = Ui.Table("Files on the disc", "Name|Name|420", "Size|SizeText|110").OnOpen<DiscNode>(n => { if (n.IsFolder) ShowFolder(n); });
            crumb = Ui.Text("", 13, true);
            skip = Ui.Check("Skip the Xbox update folder", Config.On("disc.skip", true), on => Config.Set("disc.skip", on ? "1" : "0"));
            Button more = null;
            more = Ui.Button("More  ▾", () => Ui.Menu(more, "Replace a file in the ISO (same size)", (Action)Inject, "Check a GOD game for damage", (Action)(() => Hashes(false)), "Repair a GOD game", (Action)(() => Hashes(true))));
            return Ui.Frame(new StackPanel { Children = { Ui.Bar(Ui.Step("1", head, Ui.Button("Open a game", () => { string f = Ui.OpenFile("Open an ISO image or a GOD game", "Images and GOD games|*.*"); if (f != null) Load(f); }, true))), Ui.StepBar(false, Ui.Step("2", "Look at the files on the disc", "You can skip this. Double-click a folder to open it."), Ui.Under(Ui.Row(Ui.Button("↑ Up", () => { if (folder != null && folder.Parent != null) ShowFolder(folder.Parent); }), crumb))) } }, files,
                Ui.StepBar(true, Ui.Step("3", "Choose what to do with the game", "To play it from the hard drive or USB stick, click Make a GOD game."), Ui.Under(Ui.Row(Ui.Button("Unpack everything", () => Extract(true), true), Ui.Button("Unpack selected", () => Extract(false)), skip, Ui.Button("Make a GOD game", ToGod, false, "To play it from the hard drive or USB stick"), Ui.Button("Make an ISO", SaveImage, false, "Turns a GOD game back into an ISO"), Ui.Button("Make a smaller ISO", Shrink, false, "Leaves out the empty space on the disc"), more))));
        }

        void Load(string path, string inner = "")
        {
            Disc d = null; GameInfo g = null;
            Run("Opening " + Path.GetFileName(path), job =>
            {
                d = new Disc(path);
                try { g = GameInfo.Read(d, Config.Tool("xextool.exe")); } catch (InvalidDataException) { }
                var god = d.Image as GodStream;
                if (g != null && god != null) { if (g.Name == "") g.Name = god.Header.BestName; if (g.Picture == null) g.Picture = god.Header.Picture(0); }
            }, () =>
            {
                if (disc != null) disc.Dispose();
                disc = d; discPath = path;
                name.Text = g == null || g.Name == "" ? Path.GetFileName(path) : g.Name;
                about.Text = d.Layout + "  ·  " + Fmt.Count(d.Root.All.Count(n => !n.IsFolder), "file") + ", " + Fmt.Size(d.Root.All.Sum(n => n.Size)) + (g == null ? "" : "  ·  Game ID " + g.TitleID + (g.IsOriginalXbox ? "" : "  ·  Media ID " + g.MediaID) + "  ·  Disc " + g.Disc + " of " + g.DiscCount + (g.Region == "" ? "" : "  ·  " + g.Region));
                picture.Source = g == null ? null : Ui.Picture(g.Picture);
                picture.Visibility = picture.Source == null ? Visibility.Collapsed : Visibility.Visible;
                ShowFolder(FolderAt(inner));
            });
        }

        void ShowFolder(DiscNode n) { folder = n; crumb.Text = n.Parent == null ? "Top folder" : n.Path; files.ItemsSource = n.Children; Shell.Moved(); }
        void ToGod() { if (!Ready()) return; if (disc.Image is GodStream) { Say("This is a GOD game already.", true); return; } string f = discPath; Shell.Show(Shell.God); Shell.God.Open(new[] { f }); }
        bool Ready() { if (disc == null) Say("Open a game first.", true); return disc != null; }

        void Extract(bool all)
        {
            if (!Ready()) return;
            var nodes = all ? disc.Root.Children : files.SelectedItems.Cast<DiscNode>().ToList();
            if (nodes.Count == 0) { Say("Click the files you want first.", true); return; }
            string to = Ui.Folder("Unpack to");
            if (to == null) return;
            if (all) to = Files.Unused(Path.Combine(to, Files.Clean(name.Text == Path.GetFileName(discPath) ? Path.GetFileNameWithoutExtension(discPath) : name.Text)));
            bool leave = skip.IsChecked == true;
            Disc d = disc;
            Run("Unpacking", job => d.Extract(nodes, to, leave, job), () => Say("Unpacked to " + to));
        }

        string Target(string end) { return Ui.SaveFile("Save as ISO", Files.Clean(name.Text == Path.GetFileName(discPath) ? Path.GetFileNameWithoutExtension(discPath) : name.Text) + end, "ISO image|*.iso"); }
        void NotItself(string to) { if (Path.GetFullPath(to).Equals(Path.GetFullPath(discPath), StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Choose another name: the open image cannot be overwritten."); }
        void SaveImage() { if (!Ready()) return; string to = Target(".iso"); if (to == null) return; NotItself(to); Disc d = disc; Run("Writing the image", job => d.SaveImage(to, job), () => Say("Saved " + to)); }
        void Shrink() { if (!Ready()) return; string to = Target(" (small).iso"); if (to == null) return; NotItself(to); Disc d = disc; Run("Writing the image", job => Disc.Write(d.Root, d, to, job), () => Say("Saved " + to)); }

        void Inject()
        {
            var n = files.SelectedItem as DiscNode;
            if (!Ready()) return;
            if (disc.Image is GodStream) { Say("Files can only be replaced in an ISO image, not in a GOD game.", true); return; }
            if (n == null || n.IsFolder) { Say("Click the file you want to replace first.", true); return; }
            string f = Ui.OpenFile("Replace " + n.Name + " with");
            if (f == null || !Ui.Confirm("Change the image?", "This writes into " + Path.GetFileName(discPath) + " itself.", "Replace")) return;
            Disc.Inject(discPath, n, disc.Start, f);
            Say(n.Name + " was replaced.");
        }

        void Hashes(bool fix)
        {
            if (!Ready()) return;
            if (!(disc.Image is GodStream)) { Say("Only a GOD game has hashes.", true); return; }
            if (fix && !Ui.Confirm("Repair the hashes?", "This changes the files of the GOD game. Repair it after you changed something on purpose; if it was damaged by copying, copy it again instead.", "Repair")) return;
            string p = discPath;
            disc.Dispose(); disc = null; files.ItemsSource = null;
            int bad = 0;
            Run(fix ? "Repairing" : "Checking", job => bad = GodStream.Verify(p, fix, fix ? Config.Keys(0, PkgHeader.Read(p).Magic) : null, job), () => { Load(p); MessageBox.Show(Shell.Window, bad == 0 ? "All hashes are correct." : bad + " hashes were wrong" + (fix ? " and are repaired." : "."), "GOD game", MessageBoxButton.OK, MessageBoxImage.Information); });
        }

        // ---- create ----

        UIElement CreateTab()
        {
            TextBox from = Ui.Box("Folder with the game", "The folder that holds default.xex");
            TextBlock info = Ui.Text("", 13, false, true);
            Action look = () =>
            {
                info.Text = "";
                string exe = new[] { "default.xex", "default.xbe" }.Select(n => Path.Combine(from.Text, n)).FirstOrDefault(File.Exists);
                if (!Directory.Exists(from.Text)) return;
                if (exe == null) { info.Text = "There is no default.xex or default.xbe in this folder. An image of it will not start on a console."; return; }
                GameInfo g = null;
                Run("Reading " + Path.GetFileName(exe), job => g = GameInfo.Read(File.ReadAllBytes(exe), Config.Tool("xextool.exe")), () => info.Text = (g.Name == "" ? "" : g.Name + "  ·  ") + "Game ID " + g.TitleID + "  ·  Media ID " + g.MediaID + (g.DiscCount > 1 ? "  ·  Disc " + g.Disc + " of " + g.DiscCount : "") + (g.Region == "" ? "" : "  ·  " + g.Region));
            };
            CheckBox leave = Ui.Check("Skip the Xbox update folder ($SystemUpdate)", false);
            return Ui.Scroll(new StackPanel
            {
                MaxWidth = 760, HorizontalAlignment = HorizontalAlignment.Left, Children = { Ui.Card(null, Ui.Step("1", "Choose the folder with the game", "The folder that holds default.xex."), Ui.Under(Ui.Wide(from, Ui.Button("Choose folder", () => { string f = Ui.Folder("Choose the folder with the game", from.Text); if (f != null) { from.Text = f; look(); } }, true))), Ui.Under(info)), Ui.Card(null, Ui.Step("2", "Leave something out?", "You can skip this."), Ui.Under(leave)), Ui.Card(null, Ui.Step("3", "Make the ISO", "You are asked where to save it. The folder is not changed.", Ui.Button("Make ISO", () =>
                {
                    if (!Directory.Exists(from.Text)) { Say("Choose a folder first.", true); return; }
                    string to = Ui.SaveFile("Save the ISO", Path.GetFileName(from.Text.TrimEnd('\\')) + ".iso", "ISO image|*.iso"), source = from.Text;
                    if (to == null) return;
                    if (Path.GetFullPath(to).StartsWith(Path.GetFullPath(source).TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)) { Say("Save the ISO outside the game folder.", true); return; }
                    bool without = leave.IsChecked == true;
                    Run("Making the ISO", job => { DiscNode root = DiscNode.FromFolder(source); if (without) root.Children.RemoveAll(c => c.Name.Equals("$SystemUpdate", StringComparison.OrdinalIgnoreCase)); Disc.Write(root, null, to, job); }, () => Say("Saved " + to));
                }, true))) }
            });
        }

        // ---- abgx360 and ImgBurn ----

        TextBox checkFile;
        UIElement CheckTab()
        {
            checkFile = Ui.Box("Image", "Choose an ISO file");
            var drives = DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.CDRom).Select(d => d.Name.Substring(0, 2)).ToList();
            ComboBox source = Ui.Combo("What to check", new[] { "The ISO above" }.Concat(drives.Select(d => "Burned disc in " + d)).ToList(), 0, null, 220);
            ComboBox fix = Ui.Combo("AutoFix", new[] { "Do not fix anything", "If stealth fails", "If stealth is uncertain and fails verification", "If stealth passes but fails verification" }, 0, null, 330);
            ComboBox split = Ui.Combo("SplitVid", new[] { "Leave it the way it is", "Add it if it is missing or not valid", "Remove it" }, 0, null, 260), detail = Ui.Combo("Detail", new[] { "Low", "Medium", "High" }, 1, null, 110), rebuild = Ui.Combo("Rebuilding", new[] { "Default method", "Low disk space method", "Do not rebuild" }, 0, null, 190);
            Func<string, bool, CheckBox> opt = (t, on) => { CheckBox c = Ui.Check(t, on); c.Width = 290; return c; };
            CheckBox write = opt("Let abgx360 change the image", false), dvd = opt("Check or create the .dvd file", true), stealth = opt("Check stealth", true), verify = opt("Verify if stealth passes", true), video = opt("Check and fix video padding", true), any = opt("Check for AnyDVD corruption", true), crc = opt("Check game partition CRC", true),
                show = opt("List the files", false), awards = opt("Show avatar awards", false), ach = opt("Show achievements", false), hide = opt("Hide secret achievements", true), offline = opt("Stay offline (recommended)", true), v2 = opt("Trust SS v2 angles", true), v1 = opt("Adjust SS v1 angle 359 for old firmware", false), crt = opt("Fix the C/R table if it is invalid", true), angle = opt("Adjust angles that deviate more than", true), kill = opt("Delete the original after rebuilding", false);
            TextBox degrees = Ui.Box("Degrees", "", 50, "3");
            var log = new TextBox { IsReadOnly = true, FontFamily = new System.Windows.Media.FontFamily("Consolas"), TextWrapping = TextWrapping.NoWrap, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(22, 10, 14, 10), MinHeight = 160 };
            log.SetResourceReference(FrameworkElement.StyleProperty, "Area");

            Button start = Ui.Button("Start check", () =>
            {
                string exe = Config.Tool("abgx360.exe"), target;
                if (Config.Missing("abgx360.exe") != null) { Say(Config.Missing("abgx360.exe"), true); return; }
                if (source.SelectedIndex > 0) target = "--dvd " + drives[source.SelectedIndex - 1][0];
                else { if (!File.Exists(checkFile.Text)) { Say("Choose an image first.", true); return; } target = "-- \"" + checkFile.Text + "\""; }
                int deg;
                if (!int.TryParse(degrees.Text, out deg) || deg < 1 || deg > 180) { Say("Enter the degrees as a number.", true); return; }
                Func<CheckBox, bool> on = c => c.IsChecked == true;
                if (on(write) && !Ui.Confirm("Let abgx360 change the image?", "abgx360 writes its fixes into the image file.", "Start")) return;
                string a = "-" + (detail.SelectedIndex == 0 ? "n" : detail.SelectedIndex == 2 ? "v" : "") + (on(stealth) ? "" : "r") + (on(video) ? "p" : "") + (on(any) ? "c" : "") + "s" + (on(crc) ? "" : "g") + new[] { "", "l", "b" }[rebuild.SelectedIndex] + (on(offline) ? "o" : "") + "t" + (on(dvd) ? "" : "d") + (on(v1) ? "x" : "") + (on(kill) ? "k" : "") + (on(write) ? "" : "w")
                    + (on(show) ? " --showfiles" : "") + (on(awards) ? " --aa" : "") + (on(ach) ? " --ach" + (on(hide) ? "s" : "") : "") + new[] { " --af0", " --af1", "", " --af3" }[fix.SelectedIndex] + (on(verify) ? "" : " --noverify") + " --noupdate" + (on(v2) ? "" : " --notrust") + (on(crt) ? "" : " --nofixdrt")
                    + (on(angle) ? deg == 3 ? "" : " --dev " + deg : " --nofixdev") + new[] { "", " --splitvid", " --removesplitvid" }[split.SelectedIndex] + " " + target;
                log.Text = "";
                Run("abgx360 is working", job => RunTool(exe, a, job, t => log.Dispatcher.BeginInvoke(new Action(() => { log.AppendText(t + "\n"); log.ScrollToEnd(); }))));
            }, true);
            Button burn = Ui.Button("Burn to DVD", () =>
            {
                string dvdFile = Path.ChangeExtension(checkFile.Text, ".dvd"), exe = Config.Tool("ImgBurn.exe");
                if (Config.Missing("ImgBurn.exe") != null) { Say(Config.Missing("ImgBurn.exe"), true); return; }
                if (!File.Exists(checkFile.Text)) { Say("Choose an image first.", true); return; }
                if (!File.Exists(dvdFile)) { Say("There is no .dvd file next to this image. Click Start check with \"Check or create the .dvd file\" first.", true); return; }
                Process.Start(new ProcessStartInfo(exe, "/MODE WRITE " + (File.Exists(Config.Tool("ImgBurn.ini")) ? "/PORTABLE /SETTINGS \"" + Config.Tool("ImgBurn.ini") + "\" " : "") + "/SRC \"" + dvdFile + "\"") { UseShellExecute = false });
            });
            var options = Ui.Row(write, dvd, stealth, verify, video, any, crc, show, awards, ach, hide, offline, v2, v1, crt, new StackPanel { Orientation = Orientation.Horizontal, Children = { angle, degrees } }, kill);
            degrees.Margin = new Thickness(0);
            angle.Width = 236;
            var more = new Expander { Header = Ui.Text("Advanced options (abgx360)", 13, true), Foreground = System.Windows.Media.Brushes.White, Content = new StackPanel { Margin = new Thickness(0, 10, 0, 0), Children = { options, Ui.Row(Ui.Labeled("SplitVid", split), Ui.Labeled("Rebuilding", rebuild), Ui.Labeled("Detail", detail)) } }, Margin = new Thickness(0, 0, 8, 10) };
            DockPanel path = Ui.Wide(checkFile, Ui.Button("Choose", () => { string f = Ui.OpenFile("Choose an image", "ISO files|*.iso;*.000|All files|*.*"); if (f != null) checkFile.Text = f; }));
            path.Margin = new Thickness(0, 0, 0, 14);
            return Ui.Frame(Ui.StepBar(false, Ui.Step("1", "Choose the ISO", ""), Ui.Under(path), Ui.Step("2", "Options", "You can skip this."), Ui.Under(Ui.Row(Ui.Labeled("What to check", source), Ui.Labeled("Repair (abgx360 AutoFix)", fix))), Ui.Under(more), Ui.Step("3", "Check it", "abgx360 tests if the ISO is good. The result appears below.", start)), log,
                Ui.Bar(Ui.Step("4", "Burn it to a DVD", "Only when the check found no errors. ImgBurn opens and burns the disc.", burn), true));
        }

        // Console programs count up by erasing what they wrote before; only the final text of a line is of interest.
        internal static string Settle(string line)
        {
            var b = new StringBuilder();
            foreach (char c in line) if (c != '\b') b.Append(c); else if (b.Length > 0) b.Length--;
            return b.ToString().TrimEnd();
        }

        internal static void RunTool(string exe, string arguments, Job job, Action<string> line)
        {
            using (var p = new Process { StartInfo = new ProcessStartInfo(exe, arguments) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true, WorkingDirectory = Path.GetDirectoryName(exe), StandardOutputEncoding = Encoding.GetEncoding(437) } })
            {
                p.OutputDataReceived += (s, e) => { if (e.Data != null) line(Settle(e.Data)); };
                p.ErrorDataReceived += (s, e) => { if (e.Data != null) line(Settle(e.Data)); };
                p.Start();
                p.StandardInput.Close();
                p.BeginOutputReadLine(); p.BeginErrorReadLine();
                while (!p.WaitForExit(200)) if (job.Stop) { p.Kill(); throw new OperationCanceledException(); }
                p.WaitForExit();
            }
        }
    }
}
