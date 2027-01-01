using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;

[assembly: AssemblyTitle("Better360")]
[assembly: AssemblyProduct("Better360")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.8")]

namespace Better360
{
    // One tool. The view is built the first time it is shown.
    public abstract class Page
    {
        public string Title, Glyph, About;
        UIElement view;
        public UIElement View { get { return view ?? (view = Build()); } }
        protected abstract UIElement Build();
        public virtual void Open(string[] files) { }
        public virtual void Shown() { }
        // Where in the page the person is, and how to get back there. Used by Back and Forward.
        public virtual KeyValuePair<string, Action> Place { get { return new KeyValuePair<string, Action>("", () => { }); } }
        public virtual string Unsaved { get { return null; } }      // what would be lost by closing the app
        protected static void Say(string text, bool problem = false) { Shell.Say(text, problem); }
        protected static void Run(string title, Action<Job> work, Action done = null) { Shell.Run(title, work, done); }
    }

    public static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            var application = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            application.DispatcherUnhandledException += (s, e) => { Shell.Failed(e.Exception); e.Handled = true; };
            Shell.Create();
            application.MainWindow = Shell.Window;
            if (args.Length > 0) Shell.Window.Loaded += (s, e) => Shell.OpenFiles(args);
            application.Run(Shell.Window);
        }
    }

    public static class Shell
    {
        public static Window Window;
        static ContentControl content;
        static TextBlock status, title, about;
        static ProgressBar bar;
        static Button stop;
        static FrameworkElement header;
        static readonly Dictionary<Page, RadioButton> nav = new Dictionary<Page, RadioButton>();
        static Page current;
        static Button back, forward;

        // One history for the whole app: pages, tabs, opened games and folders.
        class Spot { public Page Page; public string Key; public Action Go; public bool Passing; }
        static readonly Stack<Spot> past = new Stack<Spot>(), future = new Stack<Spot>();
        static Spot here;
        static bool travelling;
        static Job job;

        public static readonly HomePage Home = new HomePage();
        public static readonly LibraryPage Library = new LibraryPage();
        public static readonly PackagePage Package = new PackagePage();
        public static readonly ProfilePage Profile = new ProfilePage();
        public static readonly GodPage God = new GodPage();
        public static readonly DiscPage Discs = new DiscPage();
        public static readonly UpdatesPage Updates = new UpdatesPage();
        public static readonly AuroraPage Aurora = new AuroraPage();
        public static readonly ThemePage Theme = new ThemePage();
        public static readonly XzpPage Xzp = new XzpPage();
        public static readonly ConsolePage Console = new ConsolePage();
        public static readonly DrivePage Drives = new DrivePage();
        public static readonly ExtrasPage Extras = new ExtrasPage();
        public static readonly SettingsPage Settings = new SettingsPage();
        public static readonly GalleryPage Gallery = new GalleryPage();

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
        public static void DarkTitle(Window w) { w.SourceInitialized += (s, e) => { int on = 1; DwmSetWindowAttribute(new WindowInteropHelper(w).Handle, 20, ref on, 4); }; }

        static object Xaml(string name) { using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)) return XamlReader.Load(s); }

        public static void Create()
        {
            AvatarGallery.App.Home = Path.Combine(Config.Home, "avatar");
            AvatarGallery.Pictures.CacheFolder = Path.Combine(AvatarGallery.App.Home, "image-cache");
            Directory.CreateDirectory(AvatarGallery.App.Home);

            Window = new Window
            {
                Title = "Better360", Width = 1440, Height = 900, MinWidth = 1100, MinHeight = 640, WindowStartupLocation = WindowStartupLocation.CenterScreen, Background = (Brush)new BrushConverter().ConvertFromString("#171A1F"), Foreground = (Brush)new BrushConverter().ConvertFromString("#EEF1F4"),
                FontFamily = new FontFamily("Segoe UI"), FontSize = 13, UseLayoutRounding = true
            };
            TextOptions.SetTextFormattingMode(Window, TextFormattingMode.Display);
            var layout = (Window)Xaml("Window.xaml");
            Window.Resources.MergedDictionaries.Add(layout.Resources);
            Window.Resources.MergedDictionaries.Add((ResourceDictionary)Xaml("Theme.xaml"));
            layout.Close();
            DarkTitle(Window);

            var menu = new StackPanel();
            var logo = new TextBlock { FontSize = 23, FontWeight = FontWeights.SemiBold, Margin = new Thickness(22, 18, 0, 12) };
            logo.Inlines.Add("Better");
            logo.Inlines.Add(new System.Windows.Documents.Run("360") { Foreground = Ui.Green });
            menu.Children.Add(logo);
            Add(menu, null, Home);
            Add(menu, "Games", God, Discs, Updates);
            Add(menu, "Saves, DLC and avatars", Library, Gallery, Package, Profile);
            Add(menu, "Look of the menu", Aurora, Theme, Xzp);
            Add(menu, "My Xbox", Console, Drives);
            Add(menu, "More", Extras, Settings);

            title = Ui.Text("", 22, true);
            about = Ui.Text("", 13, false, true);
            about.Margin = new Thickness(0, 2, 0, 0);
            var head = new StackPanel();
            head.Children.Add(title); head.Children.Add(about);
            Button info = Ui.Button("ⓘ  Info", () => Help.Show(current), false, "Explains this page and all its buttons (F1)");
            info.Height = 38; info.FontSize = 14; info.BorderThickness = new Thickness(1);
            back = Ui.Button("←  Back", GoBack, false, "Back to where you were (side button of the mouse, or Alt+Left)");
            forward = Ui.Button("→", GoForward, false, "Forward (other side button of the mouse, or Alt+Right)");
            AutomationProperties.SetName(forward, "Forward");
            back.Height = forward.Height = 38; back.FontSize = 14;
            forward.Margin = new Thickness(6, 0, 18, 0);
            var line = new DockPanel();
            var arrows = new StackPanel { Orientation = Orientation.Horizontal, Children = { back, forward } };
            DockPanel.SetDock(arrows, Dock.Left);
            line.Children.Add(arrows); line.Children.Add(head);
            header = new Border { Margin = new Thickness(22, 14, 22, 12), Child = Ui.Wide(line, info) };
            Window.SourceInitialized += (s, e) => HwndSource.FromHwnd(new WindowInteropHelper(Window).Handle).AddHook(SideButtons);
            Window.PreviewKeyDown += (s, e) =>
            {
                bool alt = System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Alt;
                if (alt && e.SystemKey == System.Windows.Input.Key.Left || e.Key == System.Windows.Input.Key.BrowserBack) { GoBack(); e.Handled = true; }
                if (alt && e.SystemKey == System.Windows.Input.Key.Right || e.Key == System.Windows.Input.Key.BrowserForward) { GoForward(); e.Handled = true; }
            };
            Window.PreviewKeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.F1) { Help.Show(current); e.Handled = true; } };

            content = new ContentControl { Focusable = false };
            status = Ui.Text("Ready");
            status.TextWrapping = TextWrapping.NoWrap;
            status.TextTrimming = TextTrimming.CharacterEllipsis;
            AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
            bar = new ProgressBar { Width = 220, Maximum = 1, Visibility = Visibility.Collapsed, VerticalAlignment = VerticalAlignment.Center };
            AutomationProperties.SetName(bar, "Progress");
            stop = Ui.Button("Stop", () => { if (job != null) { job.Stop = true; stop.IsEnabled = false; } });
            stop.Height = 28;
            stop.Visibility = Visibility.Collapsed;
            var bottom = new Border { Background = (Brush)new BrushConverter().ConvertFromString("#262B33"), BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(20, 0, 20, 0), Height = 44, Child = Ui.Wide(status, bar, stop) };

            var side = new Border { Background = Ui.Panel, BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 0, 1, 0), Width = 236, Child = new ScrollViewer { Content = menu, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false } };
            DockPanel.SetDock(side, Dock.Left);
            DockPanel all = Ui.Frame(null, Ui.Frame(header, content), bottom);
            all.Children.Insert(1, side);
            Window.Content = all.OnDrop(OpenFiles);
            Window.Closing += (s, e) =>
            {
                string open = string.Join("\n", nav.Keys.Select(p => p.Unsaved).Where(u => u != null));
                if (job != null) open = ("The app is still working: " + status.Text + "\n" + open).Trim();
                if (open != "" && !Ui.Confirm("Close Better360?", open + "\n\nThis is lost when you close now.", "Close anyway")) { e.Cancel = true; return; }
                if (job != null) job.Stop = true;
            };
            Window.Closed += (s, e) => X360.Other.VariousFunctions.DeleteTempFiles();
            Show(Home);
        }

        static void Add(Panel menu, string group, params Page[] pages)
        {
            if (group != null) menu.Children.Add(new TextBlock { Text = group, Foreground = Ui.Muted, FontSize = 12, Margin = new Thickness(24, 12, 0, 4) });
            foreach (Page p in pages)
            {
                Page page = p;
                var b = new RadioButton { Content = p.Title, Tag = p.Glyph };
                b.SetResourceReference(FrameworkElement.StyleProperty, "Nav");
                b.Checked += (s, e) => Show(page);
                nav[p] = b;
                menu.Children.Add(b);
            }
        }

        public static IEnumerable<Page> Pages { get { return nav.Keys; } }

        public static void Show(Page page)
        {
            if (current == page) return;
            current = page;
            nav[page].IsChecked = true;
            title.Text = page.Title;
            about.Text = page.About;
            content.Content = page.View;
            page.Shown();
            Moved();
        }

        // Call after the person went somewhere else inside a page.
        public static void Moved()
        {
            if (travelling || current == null) return;
            var place = current.Place;
            var now = new Spot { Page = current, Key = current.Title + "|" + place.Key, Go = place.Value };
            if (here != null && here.Key == now.Key) return;
            // A page that was only opened to load a file into it is not a stop of its own.
            if (here != null && !(here.Passing && here.Page == current)) past.Push(here);
            future.Clear();
            here = now;
            Arrows();
        }
        static void Arrows() { back.IsEnabled = past.Count > 0; forward.IsEnabled = future.Count > 0; }
        // The two extra buttons on the side of a mouse.
        static IntPtr SideButtons(IntPtr window, int message, IntPtr w, IntPtr l, ref bool handled)
        {
            const int XButtonDown = 0x20B;
            if (message != XButtonDown) return IntPtr.Zero;
            handled = true;
            bool first = (w.ToInt64() >> 16 & 0xFFFF) == 1;
            Window.Dispatcher.BeginInvoke(new Action(() => { if (first) GoBack(); else GoForward(); }));
            return new IntPtr(1);
        }
        static void GoBack() { Travel(past, future); }
        static void GoForward() { Travel(future, past); }
        static void Travel(Stack<Spot> from, Stack<Spot> to)
        {
            if (from.Count == 0) return;
            if (job != null) { Say("Still busy: " + status.Text, true); return; }
            to.Push(here);
            here = from.Pop();
            here.Passing = false;
            travelling = true;
            try { Show(here.Page); here.Go(); }
            finally { travelling = false; Arrows(); }
        }

        // Opens a page to load something into it.
        static void PassTo(Page p) { bool other = p != current; Show(p); if (other) here.Passing = true; }

        public static void Say(string text, bool problem = false) { status.Text = text; status.ToolTip = text; status.Foreground = problem ? Ui.Problem : Brushes.White; }

        // Mistakes in a file or in what was typed show as a message; the app goes on.
        public static void Failed(Exception e)
        {
            while (e is AggregateException || e is TargetInvocationException) e = e.InnerException;
            if (e is OperationCanceledException) { Say("Stopped."); return; }
            Say(e.Message.Replace("\r", "").Replace("\n", " "), true);
            bool expected = e is InvalidDataException || e is IOException || e is UnauthorizedAccessException || e is FormatException || e is InvalidOperationException || e is System.Net.WebException || e is System.Net.Sockets.SocketException || e is NotSupportedException;
            if (!expected) try { File.AppendAllText(Path.Combine(Config.Home, "error.log"), DateTime.Now + "\r\n" + e + "\r\n\r\n"); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            MessageBox.Show(Window, e.Message + (expected ? "" : "\n\nDetails were written to error.log."), "That did not work", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        // Runs work in the background, one job at a time. done runs afterwards in the window, only when the work succeeded.
        public static async void Run(string name, Action<Job> work, Action done = null)
        {
            if (job != null) { Say("Still busy: " + status.Text, true); return; }
            var mine = job = new Job();
            string text = name;
            double part = 0;
            mine.OnReport = (t, p) => { if (t != null) text = t; part = p; };
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
            timer.Tick += (s, e) => { Say(text); bar.IsIndeterminate = false; bar.Value = part; };
            UIElement page = content.Content as UIElement;
            Say(name + "…");
            bar.Value = 0;
            bar.Visibility = stop.Visibility = Visibility.Visible;
            stop.IsEnabled = true;
            if (page != null) page.IsEnabled = false;
            timer.Start();
            Exception problem = null;
            try { await Task.Run(() => work(mine)); }
            catch (Exception e) { problem = e; }
            timer.Stop();
            job = null;
            bar.Visibility = stop.Visibility = Visibility.Collapsed;
            if (page != null) page.IsEnabled = true;
            if (problem != null) { Failed(problem); return; }
            Say(name + ": done.");
            if (done != null) done();
        }

        // Finds out what the files are and hands them to the right tool.
        public static void OpenFiles(string[] files)
        {
            if (files.Length == 0) return;
            Page p = files.Length > 1 || Directory.Exists(files[0]) ? files.All(f => f.EndsWith(".iso", StringComparison.OrdinalIgnoreCase)) ? (Page)God : Library : ToolFor(files[0]);
            if (p == cancelled) return;
            if (p == null) { Say("Better360 does not know this kind of file: " + files[0], true); return; }
            PassTo(p);
            p.Open(files);
        }

        public static void OpenFilesIn(Page p, string file) { PassTo(p); p.Open(new[] { file }); }

        static readonly Page cancelled = new HomePage();
        static Page AskIso()
        {
            if (current == God || current == Discs) return current;
            var god = new RadioButton { Content = "Make a GOD game, to play it from the hard drive or USB stick", IsChecked = true };
            var look = new RadioButton { Content = "Open it, to unpack, check or burn it" };
            if (!Ui.Dialog("What do you want to do with this game?", Ui.Stack(god, look), "Go")) return cancelled;
            return god.IsChecked == true ? (Page)God : Discs;
        }

        static Page ToolFor(string file)
        {
            byte[] b = new byte[4];
            using (var f = File.OpenRead(file)) f.Read(b, 0, 4);
            string magic = Encoding.ASCII.GetString(b);
            if (PkgHeader.IsPackage(b))
            {
                PkgHeader h = PkgHeader.Read(file);
                return h.IsSvod ? (Page)Discs : h.Type == 0x10000 ? (Page)Profile : Package;
            }
            switch (magic)
            {
                case "RXEA": case "FSDA": return Aurora;
                case "XUIZ": return Xzp;
                case "XDBF": case "FMIM": return Extras;
                case "XEX2": case "XBEH": return Updates;
                case "XTAF": return Drives;
            }
            string ext = Path.GetExtension(file).ToLowerInvariant();
            if (ext == ".iso" || ext == ".000") return AskIso();
            if (ext == ".img" || ext == ".bin" && new FileInfo(file).Length > 1 << 26) return Drives;
            return null;
        }
    }

    public class GalleryPage : Page
    {
        public GalleryPage() { Title = "Avatar Gallery"; Glyph = "\uE77B"; About = "Clothes and items for your avatar"; }
        protected override UIElement Build()
        {
            FrameworkElement view = AvatarGallery.App.Embed(Shell.Window);
            // The page header shows the title already.
            var side = view as Grid == null ? null : ((Grid)view).Children[0] as DockPanel;
            if (side != null && side.Children[0] is TextBlock) side.Children[0].Visibility = Visibility.Collapsed;
            var steps = new WrapPanel();
            string[] texts = { "Fill in Settings once", "Click the items you want", "Click Install selected", "Copy the folder to your Xbox" };
            for (int i = 0; i < texts.Length; i++) { DockPanel s = Ui.Step((i + 1).ToString(), texts[i], ""); s.Margin = new Thickness(0, 0, 26, 8); steps.Children.Add(s); }
            return Ui.Frame(Ui.Bar(steps), view);
        }
    }

    public class HomePage : Page
    {
        public HomePage() { Title = "Home"; Glyph = "\uE80F"; About = "Everything for your Xbox 360 in one place"; }

        // What people want to do, and where it is.
        static object[][] Tasks { get { return new[] {
            new object[] { Shell.Library, "Unlock arcade games, DLC and avatar items", "patch license crack" }, new object[] { Shell.Library, "Sort files into folders or rename them", "organize avatar sorter" }, new object[] { Shell.Library, "Send games, DLC and saves to my Xbox", "ftp upload install console copy" },
            new object[] { Shell.Library, "Repair and sign files that my Xbox calls damaged", "resign rehash batch multi stfs corrupt save" }, new object[] { Shell.Library, "Set up games with several discs", "multi.ini diskswapper two discs" }, new object[] { Shell.Library, "Save a list of my files for Excel", "csv report export" },
            new object[] { Shell.Gallery, "Browse and install avatar items", "clothes props" }, new object[] { Shell.Package, "Change a save, DLC or other Xbox file", "stfs con live pirs package edit resign mod" }, new object[] { Shell.Package, "Make my own theme or package", "create dlc" },
            new object[] { Shell.Package, "Remove my personal numbers from a save", "protect anonymous null console profile device" }, new object[] { Shell.Package, "Get the pictures out of an nxeart file", "background slot nxe" }, new object[] { Shell.Profile, "Change a gamertag, XUID or pass code", "account name offline online" },
            new object[] { Shell.Profile, "Unlock achievements and add games to a profile", "unlock gamerscore gpd" }, new object[] { Shell.Profile, "Back up a profile", "copy" }, new object[] { Shell.God, "Play an ISO from the hard drive or USB (make a GOD game)", "convert games on demand disc install" }, new object[] { Shell.Discs, "Turn a GOD game back into an ISO", "convert games on demand" },
            new object[] { Shell.Discs, "Unpack an ISO into a folder", "extract xex" }, new object[] { Shell.Discs, "Make an ISO from a folder", "create pack xex" }, new object[] { Shell.Discs, "Check an ISO or burn it to DVD", "abgx360 stealth verify imgburn" },
            new object[] { Shell.Updates, "Update a game", "title update tu xboxunity media id patch" }, new object[] { Shell.Updates, "Find out the IDs and region of a game", "title id media id xex info" }, new object[] { Shell.Aurora, "Change game covers and pictures in Aurora", "asset art icon banner background screenshot fsd" },
            new object[] { Shell.Theme, "Make my own Aurora theme", "skin colour color background xzp xur xui xuitool" }, new object[] { Shell.Xzp, "Open or make a skin (XZP)", "xuiz xur theme" }, new object[] { Shell.Console, "See and copy the files on my Xbox", "ftp delete rename" }, new object[] { Shell.Console, "Show the drives of my Xbox in Windows", "samba smb network map" },
            new object[] { Shell.Drives, "Open an Xbox hard drive or USB stick on this PC", "fatx memory unit backup restore" }, new object[] { Shell.Extras, "Look into a GPD file", "achievement settings" }, new object[] { Shell.Extras, "Play songs from my Xbox on this PC", "extract music wma" }, new object[] { Shell.Settings, "Enter the IP address of my Xbox", "ftp password kv key vault xuid connect settings" } }; } }

        protected override UIElement Build()
        {
            var tiles = new WrapPanel();
            TextBox search = Ui.Box("What do you want to do?", "What do you want to do?  For example \"play iso\", \"unlock\", \"cover\" or \"gamertag\"");
            search.Height = 44; search.FontSize = 15;
            Action fill = () =>
            {
                tiles.Children.Clear();
                string[] words = search.Text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 0)
                    foreach (Page p in Shell.Pages.Where(p => p != this && p != Shell.Settings)) tiles.Children.Add(Tile(p, p.Title, p.About));
                else
                    foreach (object[] t in Tasks.Where(t => words.All(w => (t[1] + " " + t[2] + " " + ((Page)t[0]).Title).IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0))) tiles.Children.Add(Tile((Page)t[0], (string)t[1], ((Page)t[0]).Title));
                if (tiles.Children.Count == 0) tiles.Children.Add(Ui.Text("Nothing found. Try another word.", 14, false, true));
            };
            search.TextChanged += (s, e) => fill();
            var drop = new Border { CornerRadius = new CornerRadius(12), Background = Ui.Panel, Padding = new Thickness(26, 22, 26, 22), Margin = new Thickness(0, 0, 12, 20) };
            var words1 = new StackPanel();
            words1.Children.Add(Ui.Text("Drop a file here and it opens in the right tool", 20, true));
            TextBlock kinds = Ui.Text("Games (ISO), saves, DLC, arcade games, profiles, updates, or a whole folder. Not sure what to do? Click Info at the top right.", 13, false, true);
            kinds.Margin = new Thickness(0, 6, 0, 0);
            words1.Children.Add(kinds);
            Button open = Ui.Button("Open files", () => Shell.OpenFiles(Ui.OpenFiles("Open files")), true), folder = Ui.Button("Open folder", () => { string f = Ui.Folder("Open a folder with Xbox 360 content"); if (f != null) Shell.OpenFiles(new[] { f }); });
            open.Height = folder.Height = 40;
            drop.Child = Ui.Wide(words1, folder, open);
            search.Margin = new Thickness(0, 0, 12, 14);
            var all = new StackPanel();
            all.Children.Add(drop); all.Children.Add(search); all.Children.Add(tiles);
            fill();
            return Ui.Scroll(all, 26);
        }

        static Button Tile(Page page, string text, string about)
        {
            var icon = new TextBlock { Text = page.Glyph, FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 24, Foreground = Ui.Green, Width = 42, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 2, 0, 0) };
            var words = new StackPanel();
            words.Children.Add(Ui.Text(text, 15, true));
            TextBlock a = Ui.Text(about, 12, false, true);
            a.Margin = new Thickness(0, 4, 0, 0);
            words.Children.Add(a);
            var d = new DockPanel();
            DockPanel.SetDock(icon, Dock.Left);
            d.Children.Add(icon); d.Children.Add(words);
            var b = new Button { Content = d, Width = 288, Height = 118 };
            AutomationProperties.SetName(b, text);
            b.SetResourceReference(FrameworkElement.StyleProperty, "Tile");
            b.Click += (s, e) => Shell.Show(page);
            return b;
        }
    }
}
