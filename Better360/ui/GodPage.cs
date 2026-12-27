using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Better360
{
    // Three steps: add games, choose a folder, press the button. Everything else is optional.
    public class GodPage : Page
    {
        public GodPage() { Title = "Make GOD games"; Glyph = "\uE945"; About = "Turn game discs (ISO files) into games that start from your Xbox hard drive or USB stick, without the disc"; }

        class Row : Observable
        {
            public string Path; public GameInfo Info; public long Size { get; set; }
            public string Name { get { return Info.Name; } }
            public string DiscText { get { return Info.DiscCount > 1 ? "Disc " + Info.Disc + " of " + Info.DiscCount : "One disc"; } }
            public string SizeText { get { return Fmt.Size(Size); } }
            public string File { get { return System.IO.Path.GetFileName(Path); } }
            public string Status { get; set; }
        }
        const string Waiting = "Waiting", Ready = "✓ Ready";

        readonly ObservableCollection<Row> rows = new ObservableCollection<Row>();
        readonly List<string> made = new List<string>();
        ListView queue;
        TextBox output;
        ComboBox size;
        CheckBox upload;
        Border finished;
        TextBlock finishedText;
        Button make;

        protected override UIElement Build()
        {
            queue = Ui.Table("Games to convert", "Game|Name|290", "Disc|DiscText|100", "Size|SizeText|90", "Status|Status|300", "File|File|260").OnOpen<Row>(Edit);
            queue.ItemsSource = rows;
            TextBlock hint = Ui.Text("Drag your ISO files here\nor click \"Add games\"", 18, false, true);
            hint.TextAlignment = TextAlignment.Center; hint.HorizontalAlignment = HorizontalAlignment.Center; hint.IsHitTestVisible = false;
            rows.CollectionChanged += (s, e) => { hint.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed; };

            Button add = Ui.Button("Add games", () => AddRows(Ui.OpenFiles("Choose your ISO files", "Game discs (ISO)|*.iso;*.000|All files|*.*")), true);
            add.Height = 40;
            var top = Ui.Bar(Ui.Step("1", "Add your games", "Choose the ISO files. An ISO is a copy of a game disc.", Ui.Button("Change name or picture", () => { if (queue.SelectedItem == null) Say("Click a game in the list first.", true); else Edit((Row)queue.SelectedItem); }), Ui.Button("Remove from list", () => { foreach (Row r in queue.SelectedItems.Cast<Row>().ToList()) rows.Remove(r); }), add));

            output = Ui.Box("Folder for the finished games", "Filled in by itself when you add a game", double.NaN, Config.Get("god.output"));
            var folder = new StackPanel { Children = { Ui.Step("2", "Where should the finished games go?", "Any folder on this PC with enough free space."), new Border { Margin = new Thickness(40, 0, 8, 12), Child = Ui.Wide(output, Ui.Button("Choose folder", () => { string f = Ui.Folder("Where should the finished games go?", output.Text); if (f != null) output.Text = f; })) } } };

            size = Ui.Combo("File size", new[] { "Normal: smaller than the ISO and quick (recommended)", "Smallest: saves the most space, takes about twice as long", "Exact copy: keeps everything, biggest" }, Config.Int("god.padding", 0), () => Config.Set("god.padding", size.SelectedIndex.ToString()), 400);
            upload = Ui.Check("Send the games to my Xbox when they are ready", Config.On("god.upload"), on => Config.Set("god.upload", on ? "1" : "0"));
            var more = new Expander
            {
                Header = Ui.Text("More options (you can skip this)", 13), Foreground = System.Windows.Media.Brushes.White, Margin = new Thickness(40, 0, 0, 14),
                Content = new StackPanel { Margin = new Thickness(0, 10, 0, 0), Children = { Ui.Row(Ui.Labeled("File size", size), upload), Ui.Row(Ui.Button("Only unpack the games into folders", UnpackAll, false, "Does not make GOD games. Takes the files out of every ISO in the list.")) } }
            };

            make = Ui.Button("Make GOD games", Convert, true);
            make.Height = 44; make.MinWidth = 200; make.FontSize = 15;
            finishedText = Ui.Text("");
            finished = new Border { Background = Ui.Panel, BorderBrush = Ui.Green, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(16, 12, 8, 4), Margin = new Thickness(0, 14, 0, 0), Visibility = Visibility.Collapsed, Child = Ui.Stack(finishedText, Ui.Row(Ui.Button("Send to my Xbox", Send, true), Ui.Button("Open the folder", () => { if (Directory.Exists(output.Text)) Process.Start("explorer.exe", "\"" + output.Text + "\""); }))) };
            var bottom = Ui.Bar(new StackPanel { Margin = new Thickness(0, 0, 8, 10), Children = { folder, more, Ui.Step("3", "Press the button and wait", "One game takes a few minutes. Your ISO files are not changed.", make), finished } }, true);
            return Ui.Frame(top, new Grid { Children = { queue, hint }, MinHeight = 110 }, bottom).OnDrop(Open);
        }

        public override void Open(string[] files) { object keep = View; AddRows(files); }

        void AddRows(string[] list)
        {
            if (list.Length == 0) return;
            var found = new List<Row>();
            var bad = new List<string>();
            var known = new HashSet<string>(rows.Select(r => r.Path), StringComparer.OrdinalIgnoreCase);
            Run("Reading your games", job =>
            {
                var files = list.SelectMany(p => Directory.Exists(p) ? Directory.GetFiles(p, "*.iso", SearchOption.AllDirectories) : new[] { p }).Where(known.Add).ToList();
                for (int i = 0; i < files.Count; i++)
                {
                    string f = files[i];
                    job.Report("Reading " + Path.GetFileName(f), (double)i / files.Count);
                    try
                    {
                        using (var d = new Disc(f))
                        {
                            if (d.Image is GodStream) throw new InvalidDataException("this is already a GOD game");
                            GameInfo g = GameInfo.Read(d, Config.Tool("xextool.exe"));
                            if (g.Name == "") g.Name = Path.GetFileNameWithoutExtension(f);
                            found.Add(new Row { Path = f, Info = g, Size = new FileInfo(f).Length, Status = Waiting });
                        }
                    }
                    catch (Exception e) { if (!LibItem.Expected(e)) throw; bad.Add(Path.GetFileName(f) + ": " + e.Message); }
                }
            }, () =>
            {
                foreach (Row r in found) rows.Add(r);
                if (found.Count > 0) finished.Visibility = Visibility.Collapsed;
                if (output.Text == "" && found.Count > 0) output.Text = Path.Combine(Path.GetDirectoryName(found[0].Path), "GOD games");
                Say(Fmt.Count(found.Count, "game") + " added." + (bad.Count > 0 ? " Not added: " + string.Join("; ", bad) : ""), bad.Count > 0);
            });
        }

        void Edit(Row r)
        {
            TextBox n = Ui.Box("Name", "", double.NaN, r.Info.Name), t = Ui.Mono("Game ID", 8, 100), m = Ui.Mono("Media ID", 8, 100), d = Ui.Box("Disc number", "", 60, r.Info.Disc.ToString()), c = Ui.Box("Number of discs", "", 60, r.Info.DiscCount.ToString());
            n.MaxLength = 63; t.Text = r.Info.TitleID; m.Text = r.Info.MediaID;
            byte[] pic = r.Info.Picture;
            var image = new Image { Source = Ui.Picture(pic) };
            byte x;
            var ids = new Expander { Header = Ui.Text("Game numbers (only change these if you know why)", 13), Foreground = System.Windows.Media.Brushes.White, Content = new Border { Margin = new Thickness(0, 10, 0, 0), Child = Ui.Row(Ui.Labeled("Game ID", t), Ui.Labeled("Media ID", m), Ui.Labeled("Disc", d), Ui.Labeled("of", c)) } };
            if (!Ui.Dialog("Name and picture", Ui.Stack(Ui.Labeled("Name shown on your Xbox", n), Ui.Row(Ui.PictureFrame(image, 90, 90), Ui.Button("Choose picture", () => { string f = Ui.OpenFile("Choose a picture", "Pictures|*.png;*.jpg;*.jpeg;*.bmp"); if (f == null) return; pic = PackagePage.Thumb(f); image.Source = Ui.Picture(pic); })), ids), "Save",
                () => n.Text.Trim() == "" ? "Enter a name." : Ui.HexProblem(t.Text, 8) ?? Ui.HexProblem(m.Text, 8) ?? (!byte.TryParse(d.Text, out x) || !byte.TryParse(c.Text, out x) ? "Enter the disc as a number." : null))) return;
            r.Info.Name = n.Text.Trim(); r.Info.TitleID = t.Text; r.Info.MediaID = m.Text; r.Info.Disc = byte.Parse(d.Text); r.Info.DiscCount = byte.Parse(c.Text); r.Info.Picture = pic;
            r.Changed();
        }

        void Convert()
        {
            var work = rows.Where(r => r.Status != Ready).ToList();
            if (work.Count == 0) { Say(rows.Count == 0 ? "Step 1 is missing: add a game first." : "All games in the list are ready.", rows.Count == 0); return; }
            string to = output.Text.Trim();
            if (to == "" || !Path.IsPathRooted(to)) { Say("Step 2 is missing: choose a folder.", true); return; }
            Directory.CreateDirectory(to);
            Config.Set("god.output", to);
            int mode = size.SelectedIndex, good = 0;
            bool send = upload.IsChecked == true;
            made.Clear();
            finished.Visibility = Visibility.Collapsed;
            Run("Making GOD games", job =>
            {
                for (int i = 0; i < work.Count; i++)
                {
                    Row r = work[i];
                    string head = "Game " + (i + 1) + " of " + work.Count + ", " + r.Name + ": ";
                    var inner = new Job();
                    inner.OnReport = (t, p) => job.Report(t == null ? null : head + p.ToString("P0"), p);
                    string temp = Path.Combine(to, "better360-" + Guid.NewGuid().ToString("N") + ".iso");
                    Status(r, "Working on it…");
                    try
                    {
                        string from = r.Path;
                        if (mode == 1) { Disc.Rebuild(from, temp, inner); from = temp; }
                        using (var d = new Disc(from)) made.Add(GodStream.Create(d, mode == 0 ? Math.Min(d.UsedLength, d.Image.Length - d.Start) : d.Image.Length - d.Start, r.Info, to, inner));
                        good++;
                        Status(r, Ready);
                    }
                    catch (OperationCanceledException) { Status(r, "Stopped"); throw; }
                    catch (Exception e) { if (!LibItem.Expected(e)) throw; Status(r, e.Message.Replace("\r", "").Replace("\n", " ")); }
                    finally { if (File.Exists(temp)) File.Delete(temp); }
                }
            }, () =>
            {
                Say(good == work.Count ? Fmt.Count(good, "game") + " ready." : good + " of " + work.Count + " ready. The Status column tells what went wrong with the others.", good < work.Count);
                if (good == 0) return;
                finishedText.Text = "Finished! Now the games have to get onto your Xbox. Choose one way:\n•  Over the network: click \"Send to my Xbox\".\n•  With a USB stick or hard drive: open the folder and copy the folders with 8 letters and numbers (like 4D5307E6) into Content\\0000000000000000 on the Xbox drive.";
                finished.Visibility = Visibility.Visible;
                if (send) Send();
            });
        }

        void Send()
        {
            if (made.Count == 0) return;
            if (Config.Get("ftp.host") == "") { Shell.Show(Shell.Settings); Say("First tell Better360 where your Xbox is: enter its IP address here, then go back to Make GOD games.", true); return; }
            LibraryPage.Upload(made.Select(LibItem.Read).ToList(), Config.Get("ftp.device", "Hdd1"), false);
        }

        static void Status(Row r, string s) { Shell.Window.Dispatcher.BeginInvoke(new Action(() => { r.Status = s; r.Changed("Status"); })); }

        void UnpackAll()
        {
            var work = rows.ToList();
            if (work.Count == 0) { Say("Add a game first.", true); return; }
            string to = Ui.Folder("Unpack all games to");
            if (to == null) return;
            bool leave = Config.On("disc.skip", true);
            int good = 0;
            Run("Unpacking", job =>
            {
                foreach (Row r in work)
                {
                    Status(r, "Unpacking…");
                    try { using (var d = new Disc(r.Path)) d.Extract(d.Root.Children, Files.Unused(Path.Combine(to, Files.Clean(r.Name))), leave, job); Status(r, "Unpacked"); good++; }
                    catch (OperationCanceledException) { Status(r, "Stopped"); throw; }
                    catch (Exception e) { if (!LibItem.Expected(e)) throw; Status(r, e.Message); }
                }
            }, () => Say(good + " of " + work.Count + " unpacked to " + to, good < work.Count));
        }
    }
}
