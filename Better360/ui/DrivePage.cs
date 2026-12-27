using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Windows;
using System.Windows.Controls;
using X360;
using X360.FATX;

namespace Better360
{
    public class DrivePage : Page
    {
        public DrivePage() { Title = "Xbox drive on this PC"; Glyph = "\uEDA2"; About = "Open a hard drive or USB stick from your Xbox that is connected to this PC"; }

        class Entry { public string Name { get; set; } public string Kind { get; set; } public string SizeText { get; set; } public long Size { get; set; } public string Title { get; set; } public FATXPartition Partition; public FATXFolderEntry Folder; public FATXFileEntry File; }

        FATXDrive drive;
        readonly Stack<Entry> way = new Stack<Entry>();       // from the partition down to the open folder
        ListView list;
        TextBlock what, crumb;

        static bool IsAdmin { get { using (WindowsIdentity i = WindowsIdentity.GetCurrent()) return new WindowsPrincipal(i).IsInRole(WindowsBuiltInRole.Administrator); } }

        protected override UIElement Build()
        {
            what = Ui.Text(IsAdmin ? "Choose a drive or open an image." : "Click Find my Xbox drive. Hard drives also need \"Restart as administrator\".", 13, false, true);
            crumb = Ui.Text("", 13, true);
            Button backups = null;
            backups = Ui.Button("Backups  ▾", () => Ui.Menu(backups, "Back up whole drive", (Action)BackUp, "Open a backup file", (Action)(() => { string f = Ui.OpenFile("Open a backup of a drive"); if (f != null) Open(new[] { f }); }), "Restore a backup", (Action)Restore));
            var first = new List<UIElement> { backups };
            if (!IsAdmin) first.Add(Ui.Button("Restart as administrator", Elevate));
            first.Add(Ui.Button("Find my Xbox drive", Find, true));
            list = Ui.Table("Contents of the drive", "Name|Name|330", "Title|Title|270", "Kind|Kind|100", "Size|SizeText|100").OnOpen<Entry>(e => { if (e.File == null) { way.Push(e); Show(); } });
            return Ui.Frame(Ui.StepBar(false, Ui.Step("1", "Connect the drive and find it", "If Windows asks to format the drive, click Cancel.", first.ToArray()), Ui.Under(what), Ui.Step("2", "Open a folder", "Double-click Content, then the folder you need."), Ui.Under(Ui.Row(Ui.Button("↑ Up", () => { if (way.Count > 0) { way.Pop(); Show(); } }), crumb))), list,
                Ui.StepBar(true, Ui.Step("3", "Copy or change files", "Copying to this PC is always safe. Everything else changes the drive at once."), Ui.Under(Ui.Row(Ui.Button("Copy to this PC", Extract, true), Ui.Button("Add files", () => Add(Ui.OpenFiles("Add files to the drive"))), Ui.Button("New folder", NewFolder), Ui.Button("Replace", Replace), Ui.Button("Rename", Rename), Ui.Button("Delete", Delete), Ui.Button("Show real names", Titles))))).OnDrop(f => { if (way.Count == 0) Open(f); else Add(f); });
        }

        void Elevate()
        {
            try { Process.Start(new ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location) { UseShellExecute = true, Verb = "runas" }); Shell.Window.Close(); }
            catch (System.ComponentModel.Win32Exception) { Say("Windows did not start it as administrator.", true); }
        }

        void Find()
        {
            DeviceReturn[] found = null;
            Run("Looking for Xbox drives", job => found = FATXManagement.GetFATXDrives(10), () =>
            {
                if (found.Length == 0) { Say("No Xbox drive found." + (IsAdmin ? "" : " Hard drives are only visible with administrator rights."), true); return; }
                ComboBox c = Ui.Combo("Drive", found.Select(d => d.ToString() == typeof(DeviceReturn).ToString() ? Describe(d) : d.ToString()).ToList());
                if (found.Length > 1 && !Ui.Dialog("Choose a drive", Ui.Stack(Ui.Labeled("Drive", c)), "Open")) return;
                Use(() => new FATXDrive(found[c.SelectedIndex]), null);
            });
        }
        static string Describe(DeviceReturn d) { var i = new X360.IO.Drive(d.index, d.type); return i.DeviceName; }

        public override void Open(string[] files) { object keep = View; Use(() => new FATXDrive(files[0]), files[0]); }

        void Use(Func<FATXDrive> open, string path)
        {
            FATXDrive d = null;
            Run("Opening the drive", job => { try { d = open(); } catch (Exception e) { throw new InvalidDataException("This is not a drive or image in the Xbox format. " + e.Message); } if (!d.Success) throw new InvalidDataException("The drive could not be opened."); }, () =>
            {
                if (drive != null) drive.Close();
                drive = d;
                way.Clear();
                what.Text = (path ?? d.DriveName) + "  ·  " + d.Type + "  ·  " + d.DriveSizeFriendly;
                Show();
            });
        }

        public override KeyValuePair<string, Action> Place
        {
            get
            {
                FATXDrive mine = drive;
                Entry[] steps = way.Reverse().ToArray();
                return new KeyValuePair<string, Action>(mine == null ? "start" : mine.GetHashCode() + "|" + string.Join("|", steps.Select(e => e.Name)), () =>
                {
                    if (mine == null || mine != drive) { list.ItemsSource = null; crumb.Text = ""; return; }
                    way.Clear();
                    foreach (Entry e in steps) way.Push(e);
                    Show();
                });
            }
        }

        void Show()
        {
            var rows = new List<Entry>();
            Action<FATXFolderEntry[], FATXFileEntry[], FATXPartition[]> add = (folders, files, parts) =>
            {
                foreach (FATXPartition p in parts ?? new FATXPartition[0]) rows.Add(new Entry { Name = p.PartitionName, Kind = "Partition", Partition = p });
                foreach (FATXFolderEntry f in folders) rows.Add(new Entry { Name = f.Name, Kind = "Folder", Folder = f, Title = Known(f.Name) });
                foreach (FATXFileEntry f in files) rows.Add(new Entry { Name = f.Name, Kind = "File", File = f, Size = (uint)f.Size, SizeText = Fmt.Size((uint)f.Size) });
            };
            if (way.Count == 0) foreach (FATXPartition p in drive.Partitions) rows.Add(new Entry { Name = p.PartitionName, Kind = "Partition", Partition = p });
            else if (way.Peek().Partition != null) { FATXPartition p = way.Peek().Partition; add(p.Folders, p.Files, p.SubPartitions); }
            else
            {
                FATXReadContents c = way.Peek().Folder.Read();
                if (c == null) throw new IOException("The folder could not be read.");
                add(c.Folders, c.Files, null);
            }
            crumb.Text = way.Count == 0 ? "Partitions" : string.Join(" \\ ", way.Reverse().Select(e => e.Name));
            list.ItemsSource = rows.OrderBy(r => r.File != null).ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToList();
            Shell.Moved();
        }

        // Folder names in Content are content types in hex.
        static string Known(string name) { uint t; string n; return name.Length == 8 && uint.TryParse(name, System.Globalization.NumberStyles.HexNumber, null, out t) && ContentTypes.Names.TryGetValue(t, out n) ? n : ""; }

        List<Entry> Picked() { var l = list.SelectedItems.Cast<Entry>().Where(e => e.Partition == null).ToList(); if (l.Count == 0) Say("Click a file or folder first.", true); return l; }
        FATXFolderEntry Here() { FATXFolderEntry f = way.Count == 0 ? null : way.Peek().Folder; if (f == null) Say("Open a folder on the drive first.", true); return f; }
        static void Must(bool ok, string what) { if (!ok) throw new IOException(what); }

        void Extract()
        {
            var l = Picked();
            string to = l.Count == 0 ? null : Ui.Folder("Copy to");
            if (to == null) return;
            Run("Copying", job =>
            {
                for (int i = 0; i < l.Count; i++)
                {
                    job.Report("Copying " + l[i].Name, (double)i / l.Count);
                    if (l[i].File != null) Must(l[i].File.Extract(Files.Inside(to, l[i].Name)), l[i].Name + " could not be copied.");
                    else { string f = Files.Inside(to, l[i].Name); Directory.CreateDirectory(f); Must(l[i].Folder.Extract(f, true), l[i].Name + " could not be copied."); }
                }
            }, () => Say("Copied to " + to));
        }

        void Add(string[] files)
        {
            FATXFolderEntry here = files.Length == 0 ? null : Here();
            if (here == null) return;
            if (files.Any(Directory.Exists)) { Say("Add files, not folders. Make the folder first with New folder.", true); return; }
            var there = list.Items.Cast<Entry>().Select(e => e.Name).Intersect(files.Select(Path.GetFileName), StringComparer.OrdinalIgnoreCase).ToList();
            if (there.Count > 0 && !Ui.Confirm("Overwrite?", string.Join("\n", there.Take(10)), "Overwrite")) return;
            Run("Adding files", job => { for (int i = 0; i < files.Length; i++) { job.Report("Adding " + Path.GetFileName(files[i]), (double)i / files.Length); Must(here.AddFile(Path.GetFileName(files[i]), files[i], AddType.Replace), Path.GetFileName(files[i]) + " could not be added. Is there enough space?"); } }, Show);
        }
        static string NameProblem(string n) { return n == "" || n.Length > 42 || n.Any(c => c < 32 || c > 126 || "\"*/:<>?\\|".IndexOf(c) >= 0) ? "Use 1 to 42 plain characters." : null; }
        void NewFolder() { FATXFolderEntry here = Here(); string n = here == null ? null : Ui.Ask("New folder", "Name", "", NameProblem); if (n != null) Run("Making the folder", job => Must(here.AddFolder(n), "The folder could not be made."), Show); }
        void Replace()
        {
            var e = list.SelectedItem as Entry;
            if (e == null || e.File == null) { Say("Click the file you want to replace first.", true); return; }
            string f = Ui.OpenFile("Replace " + e.Name);
            if (f != null && Ui.Confirm("Replace " + e.Name + "?", "The file on the Xbox drive is overwritten. This cannot be undone.", "Replace")) Run("Replacing", job => Must(e.File.Replace(f), "The file could not be replaced."), Show);
        }
        void Rename()
        {
            var e = list.SelectedItem as Entry;
            FATXEntry x = e == null ? null : (FATXEntry)e.File ?? e.Folder;
            string n = x == null ? null : Ui.Ask("Rename", "New name", x.Name, NameProblem);
            if (n != null) Run("Renaming", job => { x.Name = n; Must(x.WriteEntry(), "The name could not be changed."); }, Show);
        }
        void Delete()
        {
            var l = Picked();
            if (l.Count == 0) return;
            if (l.Any(e => e.File == null)) { Say("Only files can be deleted here. Delete the files in the folder first.", true); return; }
            if (!Ui.Confirm("Delete from the Xbox drive?", string.Join("\n", l.Take(10).Select(e => e.Name)) + (l.Count > 10 ? "\n…and " + (l.Count - 10) + " more" : "") + "\n\nThis cannot be undone.", "Delete")) return;
            Run("Deleting", job => { foreach (Entry e in l) Must(e.File.Delete(), e.Name + " could not be deleted."); }, Show);
        }
        void Titles()
        {
            var rows = (List<Entry>)list.ItemsSource;
            if (rows == null) return;
            Run("Reading titles", job => { for (int i = 0; i < rows.Count; i++) { job.Report("Reading " + rows[i].Name, (double)i / rows.Count); if (rows[i].File != null) rows[i].Title = (rows[i].File.GetSTFSName() ?? "").Trim('\0'); } }, () => list.Items.Refresh());
        }

        void BackUp()
        {
            if (drive == null) { Say("Open a drive first.", true); return; }
            string f = Ui.SaveFile("Save the drive image", "xbox-drive.img", "Drive images|*.img;*.bin");
            if (f == null) return;
            Files.NeedSpace(f, drive.DriveSize);
            Run("Backing up the drive", job => { bool ok = false; try { drive.CopyImage(f, false, p => job.Report("Backing up the drive, " + p.ToString("P1"), p)); ok = true; } finally { if (!ok) File.Delete(f); } }, () => Say("Saved " + f));
        }
        void Restore()
        {
            if (drive == null) { Say("Open the drive you want to write to first.", true); return; }
            string f = Ui.OpenFile("Choose the image to restore");
            if (f == null) return;
            string target = drive.DriveName, size = drive.DriveSizeFriendly;
            if (Ui.Ask("Overwrite the whole drive?", "Everything on " + target + " (" + size + ") is replaced by the image. This cannot be undone. Type RESTORE to go on.", "", t => t == "RESTORE" ? null : "Type RESTORE in capitals.") == null) return;
            Run("Restoring the drive", job => drive.CopyImage(f, true, p => job.Report("Restoring the drive, " + p.ToString("P1") + ". Do not unplug it", p)), () => { way.Clear(); Show(); });
        }
    }
}
