using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using X360.Profile;

namespace Better360
{
    public class ProfilePage : Page
    {
        public ProfilePage() { Title = "Gamer profiles"; Glyph = "\uE779"; About = "Change the name, pass code, achievements and games of a profile"; }

        class Game { public uint ID; public string TitleID { get { return ID.ToString("X8"); } } public string Name { get; set; } public string Count { get; set; } public string Score { get; set; } public string Played { get; set; } public TitlePlayedEntry Entry; }
        class Goal { public AchievementEntry Entry; public string Name { get { return Entry.Title.TrimEnd('\0'); } } public string About { get { return (Entry.Unlocked ? Entry.Description1 : Entry.Description2).TrimEnd('\0'); } } public uint Worth { get { return Entry.Worth; } }
            public string State { get { return Entry.LockType == FlagType.UnlockedOnline ? "Unlocked online" : Entry.LockType == FlagType.UnlockedOffline ? "Unlocked offline" : Entry.Unlocked ? "Unlocked" : "Locked"; } }
            public string Date { get { return Entry.LockType == FlagType.UnlockedOnline ? Entry.UnlockTime.ToString("yyyy-MM-dd HH:mm") : ""; } } }

        static readonly KeyValuePair<string, byte>[] Buttons = new[] { "Up:1", "Down:2", "Left:3", "Right:4", "X:5", "Y:6", "LT:9", "RT:10", "LB:11", "RB:12" }.Select(s => s.Split(':')).Select(p => new KeyValuePair<string, byte>(p[0], byte.Parse(p[1]))).ToArray();
        const long NameId = 1090781248, MottoId = 1076625425, PlaceId = 1079115841, BioId = 1139277891, ZoneId = 268697604, RepId = 1342439435;

        string path, temp;
        Stfs file;
        Account account;
        DashGPD dash;
        readonly Dictionary<uint, GameGPD> games = new Dictionary<uint, GameGPD>();      // opened games
        readonly HashSet<uint> touched = new HashSet<uint>();
        bool dashTouched, changed;
        ContentControl body;
        object start;
        UIElement view;             // the opened profile; kept while the start screen is shown
        TabControl tabs;
        ListView gameList, goals;
        TextBlock heading, score;
        Action storeAccount;

        public override string Unsaved { get { return changed ? "The profile " + Path.GetFileName(path) + " has unsaved changes." : null; } }

        protected override UIElement Build()
        {
            body = new ContentControl
            {
                Focusable = false, Content = new StackPanel
                {
                    MaxWidth = 760, VerticalAlignment = VerticalAlignment.Center, Children = {
                        Ui.Card(null, Ui.Step("1", "Copy your profile to this PC", "Sign out on your Xbox first. The file starts with E0 and is in Content, in a folder with the same name.", Ui.Button("Files on my Xbox", () => Shell.Show(Shell.Console)))),
                        Ui.Card(null, Ui.Step("2", "Open it", "Make a backup too, so you can always go back.", Ui.Button("Make a backup", Backup), Ui.Button("Open profile", Ask, true))),
                        Ui.Card(null, Ui.Step("3", "Change what you want and save", "Name, pass code, achievements or games.")),
                        Ui.Card(null, Ui.Step("4", "Copy it back to your Xbox", "To the same place, before you sign in again.")) }
                }
            };
            start = body.Content;
            return body;
        }

        void Ask() { string f = Ui.OpenFile("Open a gamer profile"); if (f != null) Open(new[] { f }); }

        void Backup()
        {
            string f = path ?? Ui.OpenFile("Choose the profile to back up");
            if (f == null) return;
            if (PkgHeader.Read(f).Type != 0x10000) throw new InvalidDataException("This is not a gamer profile.");
            string folder = Path.Combine(Config.Home, "profile-backups");
            Directory.CreateDirectory(folder);
            string to = Files.Unused(Path.Combine(folder, Path.GetFileName(f) + "_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss")));
            File.Copy(f, to);
            Say("Copied to " + to + ". Remove the date from the name before you copy it back to your Xbox.");
        }

        public override KeyValuePair<string, Action> Place
        {
            get
            {
                if (file == null || body.Content != view) return new KeyValuePair<string, Action>("start", () => { body.Content = start; });
                string mine = path;
                int tab = Math.Max(0, tabs.SelectedIndex);
                return new KeyValuePair<string, Action>(mine + "|" + tab, () => { if (file != null && path == mine) body.Content = view; else Open(new[] { mine }); if (file != null) tabs.SelectedIndex = tab; });
            }
        }

        public override void Open(string[] f)
        {
            object keep = View;
            if (changed && !Ui.Confirm("Unsaved changes", Unsaved + "\n\nOpen another one anyway?", "Discard changes")) return;
            var s = new Stfs(f[0]);
            if (s.Header.Type != 0x10000) { s.Dispose(); throw new InvalidDataException("This is not a gamer profile. Open it with the Save and DLC editor."); }
            Close();
            file = s; path = f[0]; temp = PackagePage.Temp();
            PkgNode a = s.Root.Find("Account"), d = s.Root.Find("FFFE07D1.gpd");
            string trouble = null;
            if (a != null) try { account = new Account(s.Extract(a)); } catch (InvalidDataException e) { trouble = e.Message; }
            if (d != null) { string t = Path.Combine(temp, "FFFE07D1.gpd"); File.WriteAllBytes(t, s.Extract(d)); dash = new DashGPD(t); if (!dash.IsValid) { dash = null; trouble = "The profile's game list is damaged."; } }
            Fill();
            Shell.Moved();
            Say(trouble ?? "Opened " + path, trouble != null);
        }

        void Close()
        {
            foreach (GameGPD g in games.Values) g.Close();
            if (dash != null) dash.Close();
            if (file != null) file.Dispose();
            games.Clear(); touched.Clear();
            dash = null; account = null; file = null; storeAccount = null;
            dashTouched = changed = false;
        }

        void Touch() { changed = true; Head(); }
        void Head() { heading.Text = (account == null ? Path.GetFileName(path) : account.Gamertag) + (changed ? "  •" : ""); score.Text = Path.GetFileName(path) + (dash == null ? "" : "  ·  " + dash.CalculateGamerScoreTotal().ToString("N0") + " G  ·  " + dash.TitlesPlayed.Length + " games") + (changed ? "  ·  unsaved changes" : ""); }

        void Fill()
        {
            heading = Ui.Text("", 17, true); score = Ui.Text("", 12, false, true);
            var titles = new StackPanel { Children = { heading, score } };
            tabs = new TabControl();
            Ui.OnTab(tabs);
            tabs.Items.Add(new TabItem { Header = "Account", Content = AccountTab() });
            tabs.Items.Add(new TabItem { Header = "Games and achievements", Content = GamesTab() });
            titles.VerticalAlignment = VerticalAlignment.Center;
            body.Content = view = Ui.Frame(Ui.StepBar(false, Ui.Step("1", titles, Ui.Button("Files inside", () => Shell.OpenFilesIn(Shell.Package, path)), Ui.Button("Make a backup", Backup), Ui.Button("Open another profile", Ask)), Ui.Step("2", "Change what you want", "The name is on the first tab, achievements are on the second.")), tabs,
                Ui.Bar(Ui.Step("3", "Save, then copy the file back to your Xbox", "The old profile stays next to it with .bak at the end.", Ui.Button("Save profile", Save, true)), true));
            Head();
        }

        // ---- account ----

        UIElement AccountTab()
        {
            var left = new StackPanel { Width = 470, Margin = new Thickness(0, 0, 14, 0) };
            var right = new StackPanel { Width = 520 };
            storeAccount = null;
            if (account == null) left.Children.Add(Ui.Card("Account", Ui.Text("The Account file of this profile could not be read, so gamertag and XUID cannot be changed.")));
            else
            {
                TextBox tag = Ui.Box("Gamertag", "", 220, account.Gamertag), xuid = Ui.Mono("XUID", 16, 170);
                tag.MaxLength = 15; xuid.Text = account.Xuid;
                CheckBox live = Ui.Check("Xbox Live profile (online)", account.IsLive), code = Ui.Check("Ask for a pass code", account.PassCode != null);
                ComboBox tier = Ui.Combo("Membership", new[] { "None", "Silver", "Gold" }, account.Tier == 6 ? 2 : account.Tier == 3 ? 1 : 0, Touch, 120);
                ComboBox[] keys = Enumerable.Range(0, 4).Select(i => Ui.Combo("Button " + (i + 1), Buttons.Select(b => b.Key).ToList(), account.PassCode == null ? 0 : Math.Max(0, Array.FindIndex(Buttons, b => b.Value == account.PassCode[i])), Touch, 98)).ToArray();
                tag.TextChanged += (s, e) => Touch(); xuid.TextChanged += (s, e) => Touch(); live.Click += (s, e) => Touch(); code.Click += (s, e) => Touch();
                left.Children.Add(Ui.Card("Account", Ui.Row(Ui.Labeled("Gamertag", tag), Ui.Labeled("Membership", tier)), Ui.Labeled("XUID", xuid), live, Ui.Text((account.IsDevkit ? "Development kit" : "Retail") + " profile. An online profile needs an XUID that starts with 0009. An offline profile has an XUID that starts with E.", 12, false, true)));
                left.Children.Add(Ui.Card("Pass code", code, Ui.Row(keys)));
                storeAccount = () =>
                {
                    string p = Ui.HexProblem(xuid.Text, 16);
                    if (p != null) throw new FormatException("XUID: " + p);
                    if (tag.Text != account.Gamertag) account.Gamertag = tag.Text;
                    account.Xuid = xuid.Text;
                    if (account.IsLive != (live.IsChecked == true)) account.IsLive = live.IsChecked == true;
                    int[] tiers = { 0, 3, 6 };
                    if (Array.IndexOf(tiers, account.Tier) != tier.SelectedIndex) account.Tier = tiers[tier.SelectedIndex];
                    account.PassCode = code.IsChecked == true ? keys.Select(k => Buttons[k.SelectedIndex].Value).ToArray() : null;
                };
            }
            TextBox profile = Ui.Mono("Profile ID", 16, 170), device = Ui.Mono("Device ID", 40, double.NaN), console = Ui.Mono("Console ID", 10, 120);
            profile.Text = file.Header.ProfileID; device.Text = file.Header.DeviceID; console.Text = file.Header.ConsoleID;
            foreach (TextBox b in new[] { profile, device, console }) b.TextChanged += (s, e) => Touch();
            Action old = storeAccount;
            storeAccount = () =>
            {
                if (old != null) old();
                foreach (TextBox b in new[] { profile, device, console }) { string p = Ui.HexProblem(b.Text, b.MaxLength); if (p != null) throw new FormatException("Profile, device or console ID: " + p); }
                file.Header.ProfileID = profile.Text; file.Header.DeviceID = device.Text; file.Header.ConsoleID = console.Text;
            };
            left.Children.Add(Ui.Card("IDs of the file", Ui.Row(Ui.Labeled("Profile ID", profile), Ui.Labeled("Console ID", console)), Ui.Labeled("Device ID", device)));

            if (dash != null)
            {
                Func<long, string> get = id => { var s = dash.UserSettings.FirstOrDefault(u => u.ID == id); return s == null || s.Data == null ? "" : Convert.ToString(s.Data, System.Globalization.CultureInfo.InvariantCulture).TrimEnd('\0'); };
                var fields = new List<FrameworkElement>();
                foreach (object[] f in new[] { new object[] { "Name", NameId, 34 }, new object[] { "Motto", MottoId, 21 }, new object[] { "Location", PlaceId, 40 }, new object[] { "Bio", BioId, 499 } })
                {
                    long id = (long)f[1];
                    TextBox b = Ui.Box((string)f[0], "", double.NaN, get(id));
                    b.MaxLength = (int)f[2];
                    b.LostFocus += (s, e) =>
                    {
                        if (b.Text == get(id)) return;
                        if (b.Text == "") dash.DeleteSetting(id); else if (!dash.AddSetting(id, b.Text, true, SyncType.Server)) throw new InvalidDataException("This text could not be stored in the profile.");
                        dashTouched = true; Touch();
                    };
                    fields.Add(Ui.Labeled((string)f[0], b));
                }
                right.Children.Add(Ui.Card("Gamer card", fields.ToArray()));
                uint zone;
                uint.TryParse(get(ZoneId), out zone);
                string[] zones = { "Xbox", "Recreation", "Pro", "Family", "Underground", "Cheater" };
                ComboBox z = Ui.Combo("Gamer zone", zones, (int)Math.Min(zone, 5), null, 150);
                TextBox rep = Ui.Box("Reputation", "", 90, get(RepId));
                right.Children.Add(Ui.Card("Zone and reputation", Ui.Row(Ui.Labeled("Gamer zone", z), Ui.Labeled("Reputation, 0 to 100", rep), Ui.Button("Apply", () =>
                {
                    float r;
                    if (!float.TryParse(rep.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out r) || r < 0 || r > 100) throw new FormatException("Reputation: enter a number from 0 to 100.");
                    if (!dash.AddSetting(ZoneId, (uint)z.SelectedIndex, true, SyncType.Server) || !dash.AddSetting(RepId, r, true, SyncType.Server)) throw new InvalidDataException("The values could not be stored in the profile.");
                    dashTouched = true; Touch();
                }))));
            }
            return Ui.Scroll(new WrapPanel { Children = { left, right } });
        }

        // ---- games ----

        UIElement GamesTab()
        {
            if (dash == null) return Ui.Scroll(Ui.Text("This profile has no game list."));
            gameList = Ui.Table("Games", "Game|Name|210", "Unlocked|Count|74", "Score|Score|94", "Last played|Played|96");
            gameList.SelectionChanged += (s, e) => ShowGoals();
            goals = Ui.Table("Achievements", "Achievement|Name|190", "Description|About|270", "G|Worth|44", "State|State|110", "Date|Date|120");
            ListGames();
            TextBox date = Ui.Box("Date and time", "", 130, DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            var gameSide = Ui.Frame(null, gameList, Ui.Bar(Ui.Row(Ui.Button("Add games", AddGames, false, "Adds .gpd files of games to the profile"), Ui.Button("Export game data", SaveGpd), Ui.Button("Unlock all games", () =>
            {
                if (!Ui.Confirm("Unlock everything?", "All achievements of all " + dash.TitlesPlayed.Length + " games are unlocked offline.\n\n" + Warning, "Unlock all")) return;
                foreach (Game g in gameList.Items) { GameGPD d = Load(g.ID); if (d != null) Set(g, d.Achievements.Where(a => !a.Unlocked), true, null); }
                ListGames();
            })), true));
            var goalSide = Ui.Frame(null, goals, Ui.Bar(Ui.Row(Ui.Button("Unlock", () => Change(true, null), true), Ui.Button("Unlock with date", () => { DateTime d; if (!DateTime.TryParse(date.Text, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out d) || d.Year < 2005 || d > DateTime.Now.AddDays(1)) { Say("Enter the date as 2012-05-31 20:15.", true); return; } Change(true, d); }), date, Ui.Button("Lock again", () => Change(false, null)), Ui.Button("Select all", () => goals.SelectAll())), true));
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(500) });
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.Children.Add(gameSide);
            var line = new Border { BorderBrush = Ui.Line, BorderThickness = new Thickness(1, 0, 0, 0), Child = goalSide };
            Grid.SetColumn(line, 1);
            grid.Children.Add(line);
            return grid;
        }
        const string Warning = "Do not take a profile with edited achievements online: Xbox Live can reset the gamerscore.";

        void ListGames()
        {
            uint keep = gameList.SelectedItem == null ? 0 : ((Game)gameList.SelectedItem).ID;
            var list = dash.TitlesPlayed.Select(t => new Game { ID = t.TitleID, Name = t.Title.TrimEnd('\0'), Count = t.EarnedCount + " / " + t.PossibleCount, Score = t.EarnedWorth + " / " + t.PossibleWorth, Played = t.LastLoadedDT.Year < 2005 ? "" : t.LastLoadedDT.ToString("yyyy-MM-dd"), Entry = t }).OrderBy(g => g.Name).ToList();
            gameList.ItemsSource = list;
            gameList.SelectedItem = list.FirstOrDefault(g => g.ID == keep);
            Head();
        }

        GameGPD Load(uint id)
        {
            GameGPD g;
            if (games.TryGetValue(id, out g)) return g;
            PkgNode n = Gpd(id);
            if (n == null) return null;
            string t = Path.Combine(temp, id.ToString("X8") + ".gpd");
            File.WriteAllBytes(t, n.SourceFile == null ? file.Extract(n) : File.ReadAllBytes(n.SourceFile));
            g = new GameGPD(t, id);
            if (!g.IsValid) { g.Close(); return null; }
            return games[id] = g;
        }
        PkgNode Gpd(uint id) { return file.Root.Find(id.ToString("X8") + ".gpd") ?? file.Root.Find(id.ToString("X") + ".gpd"); }

        void ShowGoals()
        {
            var g = gameList.SelectedItem as Game;
            GameGPD d = g == null ? null : Load(g.ID);
            goals.ItemsSource = d == null ? new List<Goal>() : d.Achievements.Select(a => new Goal { Entry = a }).ToList();
            if (g != null && d == null) Say("This profile holds no achievement file for " + g.Name + ".", true);
        }

        void Change(bool unlock, DateTime? when)
        {
            var g = gameList.SelectedItem as Game;
            var picked = goals.SelectedItems.Cast<Goal>().Select(x => x.Entry).ToList();
            if (g == null || picked.Count == 0) { Say("Click one or more achievements first.", true); return; }
            Set(g, picked, unlock, when);
            ListGames(); ShowGoals();
            Say(Fmt.Count(picked.Count, "achievement") + " changed. " + Warning);
        }

        void Set(Game g, IEnumerable<AchievementEntry> which, bool unlock, DateTime? when)
        {
            GameGPD d = Load(g.ID);
            foreach (AchievementEntry a in which.ToList())
            {
                a.LockType = !unlock ? FlagType.Locked : when == null ? FlagType.UnlockedOffline : FlagType.UnlockedOnline;
                if (unlock && when != null) a.UnlockTime = when.Value;
                if (!a.Update()) throw new InvalidDataException("'" + a.Title + "' could not be changed.");
            }
            if (!dash.UpdateTitle(d)) throw new InvalidDataException("The gamerscore of " + g.Name + " could not be updated.");
            touched.Add(g.ID);
            dashTouched = true;
            Touch();
        }

        void AddGames()
        {
            string[] list = Ui.OpenFiles("Choose games (.gpd files named after the title ID)", "GPD files|*.gpd");
            int good = 0;
            var bad = new List<string>();
            foreach (string f in list)
            {
                string name = Path.GetFileNameWithoutExtension(f);
                uint id;
                if (!uint.TryParse(name, System.Globalization.NumberStyles.HexNumber, null, out id)) { bad.Add(name + ": the file name must be the title ID"); continue; }
                if (dash.TitlesPlayed.Any(t => t.TitleID == id)) { bad.Add(name + ": already in the profile"); continue; }
                string t1 = Path.Combine(temp, id.ToString("X8") + ".gpd");
                File.Copy(f, t1, true);
                var g = new GameGPD(t1, id);
                if (!g.IsValid || !dash.AddGameViaGPD(g)) { g.Close(); bad.Add(name + ": not a valid game file"); continue; }
                games[id] = g; touched.Add(id); dashTouched = true;
                good++;
            }
            if (list.Length == 0) return;
            if (good > 0) Touch();
            ListGames();
            Say(Fmt.Count(good, "game") + " added." + (bad.Count > 0 ? " Not added: " + string.Join("; ", bad) : ""), bad.Count > 0);
        }

        void SaveGpd()
        {
            var g = gameList.SelectedItem as Game;
            PkgNode n = g == null ? null : Gpd(g.ID);
            if (n == null) { Say("Click a game with an achievement file first.", true); return; }
            string f = Ui.SaveFile("Save the game file", g.TitleID + ".gpd", "GPD files|*.gpd");
            if (f != null) File.WriteAllBytes(f, file.Extract(n));
        }

        void Save()
        {
            if (file == null) return;
            storeAccount();
            var keys = Config.Keys(1, "CON");
            if (account != null) { string t = Path.Combine(temp, "Account"); File.WriteAllBytes(t, account.Save()); file.Root.Add("Account", false, t); }
            // Closing writes everything to the temporary files.
            foreach (uint id in games.Keys.ToList()) games[id].Close();
            dash = dash == null ? null : CloseDash();
            foreach (uint id in touched) { PkgNode n = Gpd(id); string name = n == null ? id.ToString("X8") + ".gpd" : n.Name; Swap(name, Path.Combine(temp, id.ToString("X8") + ".gpd")); }
            if (dashTouched) Swap("FFFE07D1.gpd", Path.Combine(temp, "FFFE07D1.gpd"));
            games.Clear();
            Stfs from = file;
            string to = path;
            Run("Saving the profile", job => { File.Copy(to, Files.Unused(to + ".bak")); Stfs.Write(to, from.Header, from.Root, from, keys, job); }, () => { changed = false; Open(new[] { to }); Say("Saved. The old profile is kept next to it as a .bak file."); });
        }
        DashGPD CloseDash() { dash.Close(); return null; }
        void Swap(string name, string source)
        {
            PkgNode n = file.Root.Find(name);
            if (n == null) { file.Root.Add(name, false, source); return; }
            n.SourceFile = source; n.Size = new FileInfo(source).Length;
        }
    }
}
