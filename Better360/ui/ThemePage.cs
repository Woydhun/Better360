using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Better360
{
    public class ThemePage : Page
    {
        public ThemePage() { Title = "Make a theme"; Glyph = "\uE771"; About = "Give Aurora your own colours, background and sounds, without any other program"; }

        const string Folder = "/Game/Skins/";       // the folder of Aurora itself, wherever it is installed
        Skin skin;
        string path;
        bool dirty;
        TextBlock what;
        WrapPanel swatches;
        StackPanel sounds;
        System.Media.SoundPlayer player;
        string playing;
        Image example;
        ComboBox screens;
        List<KeyValuePair<string, string>> files = new List<KeyValuePair<string, string>>();
        TextBox name;
        CheckBox pictures;
        FrameworkElement work, empty;
        public override string Unsaved { get { return dirty ? "Your theme is not saved yet." : null; } }

        protected override UIElement Build()
        {
            what = Ui.Text("No skin opened yet.", 13, false, true);
            swatches = new WrapPanel();
            sounds = new StackPanel();
            example = new Image { Width = 480, Height = 270, Stretch = Stretch.Uniform, Cursor = System.Windows.Input.Cursors.Hand, ToolTip = "Click to make it bigger" };
            AutomationProperties.SetName(example, "Preview of the theme");
            example.MouseLeftButtonUp += (s, e) => { if (example.Source != null) Ui.Dialog("Your theme", new Image { Source = example.Source, Stretch = Stretch.Uniform }, "Close", null, 1180, false); };
            name = Ui.Box("Name of the theme", "My theme", 300);
            name.TextChanged += (s, e) => { if (skin != null && name.Text != skin.Name) dirty = true; };
            pictures = Ui.Check("Also change icons and pictures in these colours", true, on => { dirty = skin != null; Draw(); });
            screens = Ui.Combo("Screen", new string[0], -1, Draw, 300);
            var colours = Ui.Card(null, Ui.Step("2", "Choose your colours", "Click a colour to change it. The ones used most come first."),
                Ui.Row(Ui.Button("One colour for everything", () => { uint c; if (Pick(Main('L', 'K'), out c)) { skin.OneColour(c); Changed(); } }, true), Ui.Button("Undo all colours", () => { foreach (Skin.Colour c in skin.Colours) c.Now = c.Was; Changed(); })), swatches, pictures);
            colours.Width = 560; colours.Margin = new Thickness(0, 0, 14, 12); colours.VerticalAlignment = VerticalAlignment.Top;
            var look = Ui.Card(null, Ui.Step("3", "Choose a background", "Any picture works. It gets the right size by itself.", Ui.Button("Choose picture", () => NewBackground(Ui.OpenFile("Choose a background", "Pictures|*.jpg;*.jpeg;*.png;*.bmp")), true)),
                Ui.Labeled("Show this screen of the skin", screens), new Border { Child = example, CornerRadius = new CornerRadius(8), HorizontalAlignment = HorizontalAlignment.Left }, Ui.Text("Drawn from the files of this skin, with example games. Click it to make it bigger.", 12, false, true),
                Ui.Row(Ui.Button("Back to the old background", () => { skin.NewBackground = null; Changed(); })));
            look.Width = 530; look.VerticalAlignment = VerticalAlignment.Top;
            var hear = Ui.Card(null, Ui.Step("4", "Choose sounds", "You can skip this. MP3, WAV and most other sound files work."), sounds, Ui.Text("Moving and pressing use the first 2 seconds of a sound, the start 30 seconds and the music 2 minutes.", 12, false, true));
            hear.Width = 530;
            var right = new StackPanel { Children = { look, hear } };
            work = Ui.Scroll(new WrapPanel { Children = { colours, right } });
            work.Visibility = Visibility.Collapsed;
            empty = Ui.Text("Start with step 1. A theme is always made from a skin that works, so nothing important can be missing.", 14, false, true);
            empty.HorizontalAlignment = HorizontalAlignment.Center; empty.VerticalAlignment = VerticalAlignment.Center;
            return Ui.Frame(Ui.StepBar(false, Ui.Step("1", "Choose a skin to start from", "The skin you choose is not changed. You can also drag an .xzp file here.", Ui.Button("Open from this PC", () => { string f = Ui.OpenFile("Choose a skin", "Aurora skins|*.xzp|All files|*.*"); if (f != null) Open(new[] { f }); }), Ui.Button("Take from my Xbox", Fetch, true)), Ui.Under(what)),
                new Grid { Children = { empty, work } },
                Ui.StepBar(true, Ui.Step("5", "Name it and put it on your Xbox", "Then press B in Aurora, choose Skin, Change, and restart Aurora.", name, Ui.Button("Save on this PC", Save), Ui.Button("Send to my Xbox", Send, true))))
                .OnDrop(f => { if (f[0].EndsWith(".xzp", StringComparison.OrdinalIgnoreCase)) Open(f); else if (skin != null) NewBackground(f[0]); else Say("Choose a skin first.", true); });
        }

        bool Leave() { return !dirty || Ui.Confirm("Unsaved changes", Unsaved + " Continue anyway?", "Discard changes"); }

        public override void Open(string[] f)
        {
            object keep = View;
            if (!Leave()) return;
            Skin made = null;
            Run("Opening the skin", job => made = new Skin(Xzp.Load(f[0])), () =>
            {
                Quiet(); skin = made; path = f[0];
                name.Text = skin.Name == "" ? Path.GetFileNameWithoutExtension(path) + " 2" : "My " + skin.Name;
                what.Text = Path.GetFileName(path) + (skin.Unread == 0 ? "" : "  ·  " + Fmt.Count(skin.Unread, "layout file") + " could not be read and will keep the old colours");
                work.Visibility = Visibility.Visible; empty.Visibility = Visibility.Collapsed;
                files = SkinView.Screens(skin);
                screens.ItemsSource = files.Select(s => s.Value).ToList(); screens.SelectedIndex = files.Count > 0 ? 0 : -1;
                Changed(); Sounds(); dirty = false;
                Say("Ready. Change the colours and sounds you want.");
            });
        }

        void Fetch()
        {
            if (!Connected() || !Leave()) return;
            List<FtpItem> skins = null;
            Run("Looking for skins on your Xbox", job => { using (Ftp f = Ftp.Connect()) skins = f.List(Folder).Where(i => !i.IsFolder && i.Name.EndsWith(".xzp", StringComparison.OrdinalIgnoreCase)).ToList(); }, () =>
            {
                if (skins.Count == 0) { Say("No skins were found. Start Aurora on your Xbox and try again.", true); return; }
                ComboBox list = Ui.Combo("Skin", skins.Select(i => i.Name));
                if (!Ui.Dialog("Choose a skin from your Xbox", Ui.Stack(Ui.Labeled("Skin", list)), "Use this skin")) return;
                string file = Path.Combine(PackagePage.Temp(), (string)list.SelectedItem), from = (string)list.SelectedItem;
                Run("Copying the skin", job => { using (Ftp f = Ftp.Connect()) File.WriteAllBytes(file, f.Download(Folder, from)); }, () => { dirty = false; Open(new[] { file }); });
            });
        }
        static bool Connected()
        {
            if (Config.Get("ftp.host") != "") return true;
            Shell.Show(Shell.Settings); Say("Enter your Xbox's IP address first.", true);
            return false;
        }

        void NewBackground(string file)
        {
            if (file == null) return;
            if (skin.Background == null) { Say("This skin has no background picture that can be changed.", true); return; }
            byte[] data = File.ReadAllBytes(file);
            if (Ui.Picture(data) == null) { Say("This is not a picture.", true); return; }
            skin.NewBackground = data;
            Changed();
        }

        // ---- colours ----

        static Color Rgb(uint c) { return Color.FromRgb((byte)(c >> 16), (byte)(c >> 8), (byte)c); }
        static int Strength(uint c) { int[] p = { (int)(c >> 16 & 255), (int)(c >> 8 & 255), (int)(c & 255) }; return p.Max() - p.Min(); }
        // The strongest of the often used colours of these kinds.
        uint Main(params char[] kinds) { Skin.Colour c = skin.Colours.Where(x => kinds.Contains(x.Kind) && Strength(x.Was) > 60).FirstOrDefault() ?? skin.Colours.FirstOrDefault(x => kinds.Contains(x.Kind)) ?? skin.Colours[0]; return c.Now; }

        static bool Pick(uint now, out uint picked)
        {
            using (var d = new System.Windows.Forms.ColorDialog { FullOpen = true, AnyColor = true, Color = System.Drawing.Color.FromArgb((int)(now | 0xFF000000)) })
            {
                bool ok = d.ShowDialog(new Owner()) == System.Windows.Forms.DialogResult.OK;
                picked = (uint)d.Color.ToArgb() & 0xFFFFFF;
                return ok;
            }
        }
        class Owner : System.Windows.Forms.IWin32Window { public IntPtr Handle { get { return new System.Windows.Interop.WindowInteropHelper(Shell.Window).Handle; } } }

        void Changed()
        {
            dirty = true;
            swatches.Children.Clear();
            foreach (Skin.Colour c in skin.Colours)
            {
                Skin.Colour mine = c;
                var square = new Border { Height = 34, CornerRadius = new CornerRadius(5), Background = new SolidColorBrush(Rgb(c.Now)), BorderBrush = Ui.Line, BorderThickness = new Thickness(1) };
                TextBlock label = Ui.Text(c.Name + (c.Changed ? "  ✓" : ""), 12);
                label.HorizontalAlignment = HorizontalAlignment.Center; label.Margin = new Thickness(0, 4, 0, 0);
                Button b = Ui.Button("", () => { uint p; if (Pick(mine.Now, out p)) { mine.Now = p; Changed(); } }, false, "Used in " + Fmt.Count(c.Count, "place") + " of the skin. Click to change it.");
                b.Content = new StackPanel { Width = 84, Children = { square, label } };
                b.Height = 68; b.Padding = new Thickness(5); b.Margin = new Thickness(0, 0, 6, 6);
                AutomationProperties.SetName(b, c.Name);
                swatches.Children.Add(b);
            }
            Draw();
        }

        // ---- sounds ----

        void Sounds()
        {
            sounds.Children.Clear();
            foreach (Skin.Sound s in skin.Sounds)
            {
                Skin.Sound mine = s;
                bool there = s.Files.Any(f => skin.Find(f) != null), xbox = s.Files.Any(f => f.Contains("://"));
                string now = s.New != null ? "✓ Your sound" : s.Silent ? "✓ No sound" : there ? "Sound of this skin" : xbox ? "Sound of the Xbox" : "No sound";
                var words = new StackPanel { Children = { Ui.Text(s.Title), Ui.Text(now, 12, false, true) } };
                Button play = Ui.Button(playing == s.Role ? "Stop" : "Play", () => Play(mine)), choose = Ui.Button("Choose", () => Choose(mine)), off = Ui.Button(s.Changed ? "Undo" : "No sound", () => { bool undo = mine.Changed; mine.New = null; mine.Silent = !undo; dirty = true; Quiet(); Sounds(); });
                play.IsEnabled = s.New != null || !s.Silent && there; choose.IsEnabled = s.Files.Count > 0 || s.CanAdd; off.IsEnabled = s.Changed || there || xbox;
                foreach (Button b in new[] { play, choose, off }) AutomationProperties.SetName(b, b.Content + ": " + s.Title);
                DockPanel row = Ui.Wide(words, play, choose, off);
                row.Margin = new Thickness(0, 0, 0, 8);
                sounds.Children.Add(row);
            }
        }

        void Quiet() { if (player != null) { player.Stop(); player.Dispose(); player = null; } playing = null; }

        void Play(Skin.Sound s)
        {
            bool stop = playing == s.Role;
            Quiet();
            if (!stop)
            {
                byte[] data = s.New ?? s.Files.Select(f => skin.Find(f)).First(e => e != null).Data;
                try { player = new System.Media.SoundPlayer(new MemoryStream(data)); player.Play(); playing = s.Role; }
                catch (InvalidOperationException) { Quiet(); Say("This sound is in a format of the Xbox that a PC cannot play. You can still replace it.", true); }
            }
            Sounds();
        }

        void Choose(Skin.Sound s)
        {
            string file = Ui.OpenFile("Choose a sound: " + s.Title, "Sounds|*.mp3;*.wav;*.wma;*.m4a;*.aac;*.flac|All files|*.*");
            if (file == null) return;
            Quiet();
            byte[] wav = null; bool cut = false;
            Skin to = skin;
            Run("Reading the sound", job => wav = Audio.ToWav(file, s.Role == "music" ? 120 : s.Role == "move" || s.Role == "press" ? 2 : 30, out cut), () =>
            {
                if (to != skin) return;
                s.New = wav; s.Silent = false; dirty = true; Sounds();
                Say(s.Title + ": " + Path.GetFileName(file) + (cut ? ". It was too long, so only the first part is used." : ""));
            });
        }

        // ---- example ----

        void Draw()
        {
            if (skin == null) return;
            int at = screens.SelectedIndex;
            Drawing screen = at < 0 || at >= files.Count ? null : SkinView.Draw(skin, pictures.IsChecked == true, files[at].Key);
            Xzp.Entry back = skin.Background;
            example.Source = screen != null ? new DrawingImage(screen) : (ImageSource)Ui.Picture(skin.NewBackground ?? (back == null ? null : back.Data));
        }

        // ---- save ----

        string Problem()
        {
            if (skin == null) return "Choose a skin first.";
            string n = name.Text.Trim();
            return n == "" || n.Length > 32 || n.Any(c => c < 32 || c > 126 || "\"*/:<>?\\|".IndexOf(c) >= 0) ? "Give your theme a name of 1 to 32 plain letters and numbers." : null;
        }

        void Save()
        {
            if (Problem() != null) { Say(Problem(), true); return; }
            string title = name.Text.Trim(), to = Ui.SaveFile("Save your theme", title + ".xzp", "Aurora skins|*.xzp");
            if (to == null) return;
            if (Path.GetFullPath(to).Equals(Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase)) { Say("Choose another name, so the skin you started from stays as it is.", true); return; }
            bool all = pictures.IsChecked == true;
            Run("Making your theme", job => { File.WriteAllBytes(to + ".tmp", skin.Make(title, all, p => job.Report("Making your theme", p)).Save()); Files.Replace(to + ".tmp", to); }, () => { dirty = false; Say("Saved " + to + ". Copy it to the folder Skins of Aurora."); });
        }

        void Send()
        {
            if (Problem() != null) { Say(Problem(), true); return; }
            if (!Connected()) return;
            string title = name.Text.Trim(), file = title + ".xzp";
            bool all = pictures.IsChecked == true, there = false;
            Run("Connecting", job => { using (Ftp f = Ftp.Connect()) there = f.List(Folder).Any(i => i.Name.Equals(file, StringComparison.OrdinalIgnoreCase)); }, () =>
            {
                if (there && !Ui.Confirm("Replace the theme?", file + " is already on your Xbox. If it is the skin that Aurora uses now, choose another name instead: then the old one still works if something goes wrong.", "Replace")) return;
                Run("Making your theme", job =>
                {
                    byte[] data = skin.Make(title, all, p => job.Report("Making your theme", p / 2)).Save();
                    long done = 0;
                    using (Ftp f = Ftp.Connect()) { f.Enter(Folder); f.Upload(file, new MemoryStream(data), n => { done += n; job.Report("Sending your theme", 0.5 + done / 2.0 / data.Length); }); }
                }, () => { dirty = false; Say("Your theme is on your Xbox. In Aurora press B, choose Skin, Change, pick " + title + " and restart Aurora."); });
            });
        }
    }
}
