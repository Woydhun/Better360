using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;

#if !BETTER360     // Better360 compiles this file too and has its own
[assembly: AssemblyTitle("Avatar Gallery")]
[assembly: TargetFramework(".NETFramework,Version=v4.8")]
#endif

namespace AvatarGallery
{
    public class Row
    {
        public Item[] Items { get; set; }
        public int Columns { get; set; }
        public string Header { get; set; }      // only on the first row of a group
        public string CountText { get; set; }
        public Item[] Group;
    }

    public class GameEntry
    {
        public string Title { get; set; }
        public string Count { get; set; }
        public bool IsLetter { get; set; }     // an A-Z divider, not a game
        public Func<Item, bool> Match = i => true;
        public Func<List<Item>> Packages;      // set for a list of finished items instead of the library
    }

    public class App
    {
        public static string Home = AppDomain.CurrentDomain.BaseDirectory;     // where the settings are kept
        static string XuidFile { get { return Path.Combine(Home, "xuid.txt"); } }
        static string SettingsFile { get { return Path.Combine(Home, "settings.txt"); } }
        static readonly Brush Normal = Brushes.White, Problem = new SolidColorBrush(Color.FromRgb(0xFF, 0x9A, 0x8C));

        readonly Window window, host;       // window: the layout. host: the window on screen, another one when this runs inside Better360
        readonly TextBox search, gameSearch, xuid, output, titleId;
        readonly ListBox places, games;
        readonly ItemsControl rows;
        readonly TextBlock shownText, empty, status, countText, libraryPath, placeTitle;
        readonly ProgressBar countBar;
        readonly Button install, selectShown, clearSelection, rescan, libraryBrowse, outputBrowse, newTitleId, openPlace, resetFilters;
        readonly StackPanel bodies, statuses, sorts, statusFilter;
        readonly WrapPanel types;
        readonly UIElement settings;

        List<Item> all = new List<Item>(), shown = new List<Item>();
        List<Item> place = new List<Item>();
        List<GameEntry> gameEntries = new List<GameEntry>();
        GameEntry current;                  // the place or game that is open
        bool resetting, typeForGame;
        Dictionary<string, Item> bySign = new Dictionary<string, Item>();
        string library = "", placePath;     // placePath: the other drive or folder that is open
        OutputState state;          // null while the output settings are not valid
        int stateVersion, columns = 1;
        bool installing, stop, scanning, selectionPending;

        [STAThread]
        static void Main()
        {
            var application = new Application();
            application.DispatcherUnhandledException += (s, e) =>
            {
                MessageBox.Show(e.Exception.Message, "Avatar Gallery", MessageBoxButton.OK, MessageBoxImage.Error);
                e.Handled = true;
            };
            application.Run(new App().window);
        }

        T Find<T>(string name) where T : class { return (T)window.FindName(name); }

        // The whole gallery as a part of another window.
        public static FrameworkElement Embed(Window host)
        {
            var app = new App(host);
            var root = (FrameworkElement)app.window.Content;
            app.window.Content = null;
            root.Resources = app.window.Resources;
            return root;
        }

        App(Window owner = null)
        {
            using (Stream xaml = Assembly.GetExecutingAssembly().GetManifestResourceStream("Window.xaml")) window = (Window)XamlReader.Load(xaml);
            host = owner ?? window;
            search = Find<TextBox>("Search"); xuid = Find<TextBox>("Xuid"); output = Find<TextBox>("Output"); titleId = Find<TextBox>("TitleId");
            games = Find<ListBox>("Games"); rows = Find<ItemsControl>("Rows"); bodies = Find<StackPanel>("Bodies"); countBar = Find<ProgressBar>("CountBar");
            shownText = Find<TextBlock>("Shown"); empty = Find<TextBlock>("Empty"); status = Find<TextBlock>("Status"); countText = Find<TextBlock>("CountText"); libraryPath = Find<TextBlock>("LibraryPath");
            install = Find<Button>("Install"); selectShown = Find<Button>("SelectShown"); clearSelection = Find<Button>("ClearSelection"); rescan = Find<Button>("Rescan");
            libraryBrowse = Find<Button>("LibraryBrowse"); outputBrowse = Find<Button>("OutputBrowse"); newTitleId = Find<Button>("NewTitleId"); openPlace = Find<Button>("OpenPlace");

            gameSearch = Find<TextBox>("GameSearch"); places = Find<ListBox>("Places"); placeTitle = Find<TextBlock>("PlaceTitle"); resetFilters = Find<Button>("ResetFilters");
            statuses = Find<StackPanel>("Statuses"); sorts = Find<StackPanel>("Sorts"); statusFilter = Find<StackPanel>("StatusFilter"); types = Find<WrapPanel>("Types"); settings = Find<UIElement>("Settings");
            foreach (string type in new[] { "All types" }.Concat(Item.Types))
                types.Children.Add(new RadioButton { Tag = type, Content = type, Style = (Style)window.FindResource("Chip"), IsChecked = type == "All types" });

            LoadSettings();

            search.TextChanged += (s, e) => { if (!resetting) Filter(); };
            places.SelectionChanged += (s, e) => Open(places, games);
            games.SelectionChanged += (s, e) => Open(games, places);
            gameSearch.TextChanged += (s, e) => ListGames();
            foreach (Panel options in new Panel[] { types, bodies, statuses, sorts })
                foreach (RadioButton option in options.Children) option.Checked += (s, e) => { if (!resetting) Filter(); };
            resetFilters.Click += (s, e) => ResetFilters();
            Find<Button>("SettingsToggle").Click += (s, e) => ShowSettings(settings.Visibility != Visibility.Visible);
            rows.SizeChanged += (s, e) => { if (ColumnCount() != columns) Layout(); };
            rows.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((s, e) =>
            {
                var button = e.OriginalSource as Button;
                if (button == null) return;
                if ((button.Tag as string) == "group")
                {
                    var pick = ((Row)button.DataContext).Group.Where(i => ShowsPackages || !i.Installed).ToList();
                    bool on = !pick.All(i => i.Selected);       // a second click clears the group again
                    foreach (Item i in pick) i.Selected = on;
                    return;
                }
                var item = (Item)button.DataContext;
                if ((button.Tag as string) == "install") Install(new List<Item> { item });
                else if (item.PackagePath != null) Uninstall(new List<Item> { item });
                else if (state != null) Uninstall(state.Find(item).ToList());
            }));
            Item.SelectionChanged += () =>
            {
                if (selectionPending) return;
                selectionPending = true;
                window.Dispatcher.BeginInvoke(new Action(() => { selectionPending = false; UpdateInstall(); }), DispatcherPriority.Background);
            };
            selectShown.Click += (s, e) => { bool on = !AllShownSelected; foreach (Item i in Selectable) i.Selected = on; };
            clearSelection.Click += (s, e) => { foreach (Item i in Source()) i.Selected = false; };
            install.Click += (s, e) =>
            {
                if (installing) { stop = true; install.IsEnabled = false; }
                else if (ShowsPackages) Uninstall(Source().Where(i => i.Selected).ToList());
                else Install(all.Where(i => i.Selected).ToList());
            };

            foreach (TextBox box in new[] { xuid, output, titleId }) box.TextChanged += (s, e) => { SaveSettings(); RefreshState(); };
            output.LostFocus += (s, e) => TidyOutput();
            newTitleId.Click += (s, e) => titleId.Text = NewId();
            outputBrowse.Click += (s, e) => { string f = Browse("Choose where the finished items go", output.Text); if (f != null) { output.Text = f; TidyOutput(); } };
            libraryBrowse.Click += (s, e) => ChooseLibrary();
            Find<Button>("FirstRun").Click += (s, e) => ChooseLibrary();
            openPlace.Click += (s, e) => ChoosePlace();
            rescan.Click += (s, e) => Scan();
            host.Activated += async (s, e) => { RefreshState(); if (!installing) await RefreshPlace(); };
            window.SourceInitialized += (s, e) => { int on = 1; DwmSetWindowAttribute(new WindowInteropHelper(window).Handle, 20, ref on, 4); };
            bool started = false;
            ((FrameworkElement)window.Content).Loaded += (s, e) => { if (started) return; started = true; ShowSettings(SettingsProblem() != null || !Directory.Exists(library)); Scan(); };
        }

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        // ---- settings ----

        void LoadSettings()
        {
            string[] lines = File.Exists(SettingsFile) ? File.ReadAllLines(SettingsFile) : new string[0];
            library = lines.ElementAtOrDefault(0) ?? "";
            output.Text = lines.ElementAtOrDefault(1) ?? "";
            titleId.Text = lines.ElementAtOrDefault(2) ?? NewId();
            TidyOutput();
            if (File.Exists(XuidFile)) xuid.Text = File.ReadAllText(XuidFile).Trim();
        }

        void SaveSettings()
        {
            try
            {
                File.WriteAllLines(SettingsFile, new[] { library, output.Text, titleId.Text });
                if (Valid(xuid.Text, 16)) File.WriteAllText(XuidFile, xuid.Text);
            }
            catch (Exception e)
            {
                if (!(e is IOException || e is UnauthorizedAccessException)) throw;
                Say("Could not save your settings: " + e.Message, true);
            }
        }

        static bool Valid(string text, int length) { return Regex.IsMatch(text, "^[0-9A-Fa-f]{" + length + "}$"); }

        static string NewId()
        {
            var bytes = new byte[4];
            using (var random = RandomNumberGenerator.Create()) random.GetBytes(bytes);
            return BitConverter.ToString(bytes).Replace("-", "");
        }

        void TidyOutput()
        {
            string id, folder = OutputState.Tidy(output.Text, out id);
            if (id != null) titleId.Text = id;
            if (folder != output.Text) output.Text = folder;
        }

        string Browse(string title, string start) { return FolderPicker.Show(host, title, start); }

        void Say(string text, bool problem = false) { status.Text = text; status.Foreground = problem ? Problem : Normal; status.ToolTip = text; }

        // ---- library ----

        async void ChooseLibrary()
        {
            string f = Browse("Choose the folder that holds your avatar items", library);
            if (f == null || scanning || installing) return;
            empty.Text = "Looking for avatar items…";
            library = await Task.Run(() => Library.FindRoot(f));
            SaveSettings();
            Scan();
        }

        async void Scan()
        {
            if (scanning || installing) return;
            libraryPath.Text = library == "" ? "Not chosen" : library;
            libraryPath.ToolTip = library;
            all = new List<Item>();
            places.ItemsSource = games.ItemsSource = null;
            gameEntries.Clear();
            current = null;
            Find<Button>("FirstRun").Visibility = Directory.Exists(library) ? Visibility.Collapsed : Visibility.Visible;
            if (!Directory.Exists(library))
            {
                Filter();
                empty.Text = library == "" ? "Avatar items are not included. Choose the folder with the avatar items you have.\n\nInside are folders with the names of games, then the items with their .bin files." : "The item library was not found:\n" + library;
                return;
            }
            scanning = true;
            Filter();
            rescan.IsEnabled = libraryBrowse.IsEnabled = false;
            empty.Text = "Reading your library…";
            try
            {
                var errors = new ConcurrentQueue<string>();
                string root = library;
                all = await Task.Run(() => Library.Scan(root, n => window.Dispatcher.BeginInvoke(new Action(() => { if (scanning) empty.Text = "Reading your library… " + n.ToString("N0") + " items"; })), errors));
                if (!errors.IsEmpty) Say(errors.Count + " folders could not be read. First: " + errors.First(), true);
            }
            catch (Exception e)
            {
                if (!(e is IOException || e is UnauthorizedAccessException)) throw;
                Say("Could not read the library: " + e.Message, true);
            }
            finally { scanning = false; rescan.IsEnabled = libraryBrowse.IsEnabled = true; }

            bySign = all.GroupBy(i => i.Sign).ToDictionary(g => g.Key, g => g.First());
            foreach (var letter in all.GroupBy(i => i.Game).GroupBy(g => Letter(g.Key)))
            {
                gameEntries.Add(new GameEntry { Title = letter.Key, IsLetter = true });
                gameEntries.AddRange(letter.Select(g => new GameEntry { Title = g.Key, Count = g.Count().ToString("N0"), Match = i => i.Game == g.Key }));
            }
            ListGames();
            ListPlaces();
            places.SelectedIndex = 0;
            RefreshState();
        }

        static string Letter(string name) { return name != "" && char.IsLetter(name[0]) ? char.ToUpper(name[0]).ToString() : "#"; }
        static string Choice(Panel options) { var b = options.Children.Cast<RadioButton>().First(o => o.IsChecked == true); return (string)(b.Tag ?? b.Content); }

        void ShowSettings(bool show) { settings.Visibility = show ? Visibility.Visible : Visibility.Collapsed; }

        void ListPlaces()
        {
            var entries = new List<GameEntry> {
                new GameEntry { Title = "All items", Count = all.Count.ToString("N0") },
                new GameEntry { Title = "My selection", Match = i => i.Selected },
                new GameEntry { Title = "Installed in my output folder", Packages = () => state == null ? new List<Item>() : state.Packages } };
            if (placePath != null) entries.Add(PlaceEntry());
            places.ItemsSource = entries;
        }

        void ListGames()
        {
            string text = gameSearch.Text.Trim();
            games.ItemsSource = text == "" ? gameEntries.ToList() : gameEntries.Where(g => !g.IsLetter && g.Title.IndexOf(text, StringComparison.CurrentCultureIgnoreCase) >= 0).ToList();
            if (current != null && ((List<GameEntry>)games.ItemsSource).Contains(current)) games.SelectedItem = current;
        }

        // The two lists on the left act as one: choosing in one clears the other.
        void Open(ListBox chosen, ListBox other)
        {
            var entry = chosen.SelectedItem as GameEntry;
            if (entry == null || entry == current) return;
            current = entry;
            other.SelectedItem = null;
            // Inside one game a heading per game says nothing, so group by type there and switch back afterwards.
            var byGame = (RadioButton)sorts.Children[0];
            resetting = true;
            if (chosen == games && byGame.IsChecked == true) { typeForGame = true; ((RadioButton)sorts.Children[1]).IsChecked = true; }
            else if (chosen == places && typeForGame) { typeForGame = false; byGame.IsChecked = true; }
            resetting = false;
            byGame.Visibility = chosen == games ? Visibility.Collapsed : Visibility.Visible;
            Filter();
            UpdateInstall();
        }

        void ResetFilters()
        {
            resetting = true;
            search.Text = "";
            foreach (Panel options in new Panel[] { types, bodies, statuses }) ((RadioButton)options.Children[0]).IsChecked = true;
            resetting = false;
            Filter();
        }

        bool ShowsPackages { get { return current != null && current.Packages != null; } }
        List<Item> Source() { return ShowsPackages ? current.Packages() : all; }

        GameEntry PlaceEntry() { return new GameEntry { Title = placePath, Packages = () => place }; }

        void ChoosePlace()
        {
            var menu = new ContextMenu { PlacementTarget = openPlace, Placement = PlacementMode.Bottom };
            foreach (DriveInfo drive in DriveInfo.GetDrives().Where(d => d.IsReady))
            {
                string root = drive.Name;
                var entry = new MenuItem { Header = root + "  " + drive.VolumeLabel + "  (" + (drive.TotalSize >> 30).ToString("N0") + " GB)" };
                entry.Click += (s, e) => OpenPlace(root);
                menu.Items.Add(entry);
            }
            menu.Items.Add(new Separator());
            var folder = new MenuItem { Header = "Choose a folder…" };
            folder.Click += (s, e) => { string f = Browse("Choose a folder with avatar items", placePath ?? ""); if (f != null) OpenPlace(f); };
            menu.Items.Add(folder);
            menu.IsOpen = true;
        }

        // Shows the finished items of another drive or folder as an entry in the list on the left.
        async void OpenPlace(string folder)
        {
            if (scanning || installing) return;
            placePath = folder;
            place = new List<Item>();
            ListPlaces();
            places.SelectedIndex = 3;
            empty.Text = "Looking for avatar items in " + folder + "…";
            await RefreshPlace();
        }

        async Task RefreshPlace()
        {
            string folder = placePath;
            if (folder == null) return;
            var fresh = new List<Item>();
            string problem = null;
            try { fresh = await Task.Run(() => OutputState.ReadPlace(folder)); }
            catch (Exception e)
            {
                if (!(e is IOException || e is UnauthorizedAccessException)) throw;
                problem = "Could not read " + folder + ": " + e.Message;
            }
            if (folder != placePath) return;
            bool changed = !fresh.SequenceEqual(place);
            place = Describe(fresh);
            if (!ShowsPackages || current.Title != folder) return;
            if (changed || problem != null || place.Count == 0) Filter(true);
            if (problem != null) { empty.Text = problem; Say(problem, true); }
            UpdateInstall();
        }

        // Items that are in the library too get their proper name and picture from there.
        List<Item> Describe(List<Item> packages)
        {
            foreach (Item p in packages)
            {
                Item known;
                if (!bySign.TryGetValue(p.Sign, out known)) continue;
                p.InLibrary = true; p.Name = known.Name; p.Game = known.Game; p.Id = known.Id;
                p.LargePicture = known.LargePicture; p.SmallPicture = known.SmallPicture;
            }
            return packages.OrderBy(p => p.Game, StringComparer.CurrentCultureIgnoreCase).ThenBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        void Filter(bool keepPosition = false)
        {
            string body = Choice(bodies), type = Choice(types), show = ShowsPackages ? "All" : Choice(statuses);
            string[] words = search.Text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var matching = Source().Where(i => (current == null || current.Match(i)) && (body == "All" || i.Body == "Unisex" || i.Body == body) && (show == "All" || i.Installed == (show == "Installed"))
                && (body != "Unisex only" || i.Body == "Unisex")
                && words.All(w => i.Name.IndexOf(w, StringComparison.CurrentCultureIgnoreCase) >= 0 || i.Game.IndexOf(w, StringComparison.CurrentCultureIgnoreCase) >= 0)).ToList();
            var perType = matching.GroupBy(i => i.Type).ToDictionary(g => g.Key, g => g.Count());
            foreach (RadioButton chip in types.Children)
            {
                int n = matching.Count;
                if ((string)chip.Tag != "All types" && !perType.TryGetValue((string)chip.Tag, out n)) n = 0;
                chip.Content = chip.Tag + "  " + n.ToString("N0");
                chip.Visibility = n > 0 || chip.IsChecked == true || (string)chip.Tag == "All types" ? Visibility.Visible : Visibility.Collapsed;
            }
            shown = type == "All types" ? matching : matching.Where(i => i.Type == type).ToList();
            placeTitle.Text = current == null ? "" : current.Title;
            statusFilter.Visibility = ShowsPackages ? Visibility.Collapsed : Visibility.Visible;
            resetFilters.IsEnabled = words.Length > 0 || body != "All" || type != "All types" || show != "All";
            UpdateSelectShown();
            shownText.Text = shown.Count == 1 ? "1 item" : shown.Count.ToString("N0") + " items";
            empty.Text = shown.Count > 0 ? "" : ShowsPackages && Source().Count == 0 ? "No avatar items here." : all.Count == 0 && !scanning && library != "" ? "There are no avatar items (.bin files) in this folder:\n" + library : "No items match. Try another search or filter.";
            Layout();
            var scroll = rows.Template.FindName("Scroll", rows) as ScrollViewer;
            if (scroll != null && !keepPosition) scroll.ScrollToTop();
        }

        int ColumnCount() { return Math.Max(1, (int)((rows.ActualWidth - 35) / 186)); }

        void Layout()
        {
            columns = ColumnCount();
            var list = new List<Row>();
            string by = Choice(sorts);
            host.Tag = by;        // cards show the type instead of the game when the heading already names the game
            IEnumerable<IGrouping<string, Item>> groups =
                by == "Game" ? shown.GroupBy(i => i.Game) :
                by == "Type" ? shown.GroupBy(i => i.Type).OrderBy(g => Array.IndexOf(Item.Types, g.Key)) :
                shown.OrderBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase).GroupBy(i => Letter(i.Name));
            foreach (var g in groups)
            {
                Item[] group = g.ToArray();
                for (int i = 0; i < group.Length; i += columns)
                    list.Add(new Row
                    {
                        Items = group.Skip(i).Take(columns).ToArray(), Columns = columns, Group = group,
                        Header = i > 0 ? null : g.Key == "" ? "No game name" : g.Key, CountText = group.Length == 1 ? "1 item" : group.Length.ToString("N0") + " items"
                    });
            }
            rows.ItemsSource = list;
        }

        // ---- output ----

        string SettingsProblem()
        {
            if (!Valid(xuid.Text, 16)) return "Enter your XUID: 16 characters, 0-9 and A-F.";
            if (!Regex.IsMatch(output.Text, @"^([A-Za-z]:[\\/]|\\\\)") || output.Text.Substring(2).IndexOfAny(new[] { ':', '*', '?', '"', '<', '>', '|' }) >= 0) return "Choose an output folder.";
            if (!Valid(titleId.Text, 8)) return "The folder ID needs 8 characters, 0-9 and A-F.";
            return null;
        }

        async void RefreshState()
        {
            if (installing) return;
            int version = ++stateVersion;
            OutputState fresh = null;
            string problem = SettingsProblem();
            if (problem == null)
            {
                string folder = output.Text, title = titleId.Text, owner = xuid.Text;
                try { fresh = await Task.Run(() => OutputState.Read(folder, title, owner)); }
                catch (Exception e)
                {
                    if (!(e is IOException || e is UnauthorizedAccessException)) throw;
                    problem = "Could not read the output folder: " + e.Message;
                }
                if (version != stateVersion) return;
            }
            if (fresh != null) fresh.Packages = Describe(fresh.Packages);
            bool changed = ShowsPackages && !(state == null ? new List<Item>() : state.Packages).SequenceEqual(fresh == null ? new List<Item>() : fresh.Packages);
            state = fresh;
            if (changed) Filter(true);
            foreach (Item i in all) i.Installed = state != null && state.Has(i);
            if (problem == null && state.FolderHasOtherXuid) problem = "Folder " + titleId.Text + " holds items for another XUID. In Settings, click New to make a separate folder ID.";
            if (problem != null) Say(problem, true);
            else if (status.Foreground == Problem || status.Text == "") Say("Finished items go to " + OutputState.Folder(output.Text, titleId.Text));
            UpdateInstall();
        }

        // Installed items cannot be selected in the library, so they do not count.
        IEnumerable<Item> Selectable { get { return shown.Where(i => ShowsPackages || !i.Installed); } }
        bool AllShownSelected { get { return Selectable.Any() && Selectable.All(i => i.Selected); } }

        void UpdateSelectShown()
        {
            selectShown.Content = AllShownSelected ? "Unselect all shown" : "Select all shown";
            selectShown.IsEnabled = Selectable.Any();
        }

        void UpdateInstall()
        {
            UpdateSelectShown();
            if (installing) return;
            int selected = Source().Count(i => i.Selected);
            string verb = ShowsPackages ? "Uninstall " : "Install ";
            install.Content = verb + (selected == 0 ? "selected" : selected.ToString("N0") + (selected == 1 ? " item" : " items"));
            install.Background = ShowsPackages ? Problem : (Brush)window.FindResource("Green");
            install.IsEnabled = selected > 0 && (ShowsPackages || state != null);
            clearSelection.IsEnabled = selected > 0;
            Find<TextBlock>("XboxHint").Text = "Then paste the whole folder " + (Valid(titleId.Text, 8) ? titleId.Text : "(folder ID)") + @" on your Xbox into \Xbox360\System\Hdd1\Content\0000000000000000";
            countBar.Value = state == null ? 0 : state.Count;
            countText.Text = state == null ? "" : state.Count.ToString("N0") + " of 1,023 used";
        }

        void Busy(bool on)
        {
            installing = on;
            stop = false;
            stateVersion++;
            foreach (UIElement e in new UIElement[] { xuid, output, titleId, outputBrowse, newTitleId, libraryBrowse, rescan, openPlace, places, games }) e.IsEnabled = !on;
            if (on) { install.Content = "Stop"; install.IsEnabled = true; }
        }

        async void Uninstall(List<Item> packages)
        {
            if (installing || packages.Count == 0) return;
            int lost = packages.Count(p => !p.InLibrary);
            // One item of this XUID that Install can bring back needs no question.
            if (packages.Count > 1 || lost > 0 || packages[0].Owner != xuid.Text.ToUpperInvariant())
            {
                string question = (packages.Count == 1 ? "Delete " + packages[0].Name + "?\n\n" + packages[0].PackagePath : "Delete " + packages.Count.ToString("N0") + " items from " + (ShowsPackages && current.Title == placePath ? placePath : output.Text) + "?")
                    + "\n\nThis cannot be undone." + (lost == 0 ? "" : packages.Count == 1 ? " This item is not in your library." : " " + lost.ToString("N0") + " of them are not in your library.");
                if (MessageBox.Show(host, question, "Uninstall", MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.Cancel) != MessageBoxResult.OK) return;
            }
            Busy(true);
            var failed = new List<string>();
            int done = 0;
            bool stopped;
            try
            {
                foreach (Item item in packages)
                {
                    if (stop) break;
                    Say("Uninstalling " + (done + failed.Count + 1) + " of " + packages.Count + ": " + item.Name);
                    try { await Task.Run(() => OutputState.Uninstall(item)); item.Selected = false; done++; }
                    catch (Exception e) { failed.Add(item.Name + " (" + item.Body + "): " + e.Message); }
                }
            }
            finally { stopped = stop; Busy(false); }
            Say((stopped ? "Stopped. " : "") + "Uninstalled " + done.ToString("N0") + (done == 1 ? " item" : " items"), failed.Count > 0);
            ShowFailed(failed, "not uninstalled");
            RefreshState();
            await RefreshPlace();
        }

        void ShowFailed(List<string> failed, string what)
        {
            if (failed.Count > 0)
                MessageBox.Show(host, string.Join("\n", failed.Take(10)) + (failed.Count > 10 ? "\n…and " + (failed.Count - 10) + " more" : ""),
                    failed.Count + " " + what, MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        async void Install(List<Item> chosen)
        {
            if (installing) return;
            TidyOutput();
            string problem = SettingsProblem();
            if (problem != null) { Say(problem, true); ShowSettings(true); return; }

            string folder = output.Text, title = titleId.Text, owner = xuid.Text;
            Busy(true);

            string message = null;
            var failed = new List<string>();
            int done = 0, plain = 0;
            bool stopped = false;
            try
            {
                OutputState now = await Task.Run(() => OutputState.Read(folder, title, owner));
                List<Item> work = chosen.Where(i => !now.Has(i)).ToList();
                int free = Math.Max(0, OutputState.Max - now.Count);
                if (now.FolderHasOtherXuid) message = "Folder " + title + " holds items for another XUID. In Settings, click New to make a separate folder ID.";
                else if (work.Count > free) message = "The Xbox reads at most 1,023 items for one XUID. You picked " + work.Count.ToString("N0") + ", but only " + free.ToString("N0") + " more fit.";
                else
                    foreach (Item item in work)
                    {
                        if (stop) break;
                        Say("Installing " + (done + failed.Count + 1) + " of " + work.Count + ": " + item.Name);
                        try
                        {
                            if (!await Task.Run(() => OutputState.Install(item, folder, title, owner))) plain++;
                            item.Installed = true;
                            item.Selected = false;
                            done++;
                        }
                        catch (Exception e) { failed.Add(item.Name + " (" + item.Body + "): " + e.Message); }
                    }
            }
            catch (Exception e)
            {
                if (!(e is IOException || e is UnauthorizedAccessException)) throw;
                message = "Could not read the output folder: " + e.Message;
            }
            finally
            {
                stopped = stop;
                Busy(false);
            }

            if (message == null)
            {
                message = (stopped ? "Stopped. " : "") + "Installed " + done.ToString("N0") + (done == 1 ? " item" : " items") + " to " + OutputState.Folder(folder, title);
                if (plain > 0) message += ". " + plain + " without a picture, because the Xbox image server did not answer";
                Say(message, failed.Count > 0);
                ShowFailed(failed, "not installed");
            }
            else MessageBox.Show(host, message, "Nothing was installed", MessageBoxButton.OK, MessageBoxImage.Warning);
            RefreshState();
        }
    }
}
