using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;

namespace Better360
{
    public class Observable : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        public void Changed(string property = "") { if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs(property)); }
        bool selected;
        public bool Selected { get { return selected; } set { if (selected != value) { selected = value; Changed("Selected"); } } }
    }

    // One file in the list: a package, a disc image or a program.
    public class LibItem : Observable
    {
        public string Path;
        public PkgHeader Header;            // null for images and programs
        public string Name { get; set; }
        public string Game { get; set; }
        public string Type { get; set; }
        public string TitleID { get; set; }
        public string MediaID { get; set; }
        public string State { get; set; }
        public long Size { get; set; }
        public DateTime Date { get; set; }
        public string SizeText { get { return Fmt.Size(Size); } }
        public string DateText { get { return Date.ToString("yyyy-MM-dd HH:mm"); } }
        public string File { get { return System.IO.Path.GetFileName(Path); } }
        public string Folder { get { return System.IO.Path.GetDirectoryName(Path); } }
        public string DataFolder { get { return Header != null && Header.IsSvod ? GodStream.DataFolder(Path) : null; } }

        public static LibItem Read(string path)
        {
            var info = new FileInfo(path);
            var start = new byte[4];
            using (var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                if (f.Read(start, 0, 4) < 4) return null;
            var item = new LibItem { Path = path, Size = info.Length, Date = info.LastWriteTime, State = "", Name = info.Name, Game = "", MediaID = "" };
            string magic = Encoding.ASCII.GetString(start), ext = info.Extension.ToLowerInvariant();
            if (PkgHeader.IsPackage(start)) { item.Header = PkgHeader.Read(path); item.Refresh(); return item; }
            GameInfo g = null;
            if (magic == "XEX2" || magic == "XBEH") g = GameInfo.Read(System.IO.File.ReadAllBytes(path), "");
            else if (ext == ".iso" || ext == ".000") using (var d = new Disc(path)) g = GameInfo.Read(d, "");
            if (g == null) return null;
            item.Type = magic == "XEX2" || magic == "XBEH" ? "Program" : "Disc image";
            item.TitleID = g.TitleID; item.MediaID = g.MediaID; item.Game = g.Name;
            if (g.DiscCount > 1) item.State = "Disc " + g.Disc + " of " + g.DiscCount;
            return item;
        }

        public void Refresh()
        {
            Name = Header.BestName == "" ? File : Header.BestName;
            Game = Header.Game; TitleID = Header.TitleID; Type = ContentTypes.Name(Header.Type);
            MediaID = Header.MediaID == "00000000" ? "" : Header.MediaID;
            State = Header.Type == 0xB0000 ? "" : Header.IsSvod ? Header.DiscCount > 1 ? "Disc " + Header.Disc + " of " + Header.DiscCount : "" : Header.Magic == "CON" ? "Console" : Header.Unlocked ? "Unlocked" : "Locked";
            if (Header.IsSvod) Size = Directory.Exists(DataFolder) ? Header.Size + new DirectoryInfo(DataFolder).GetFiles().Sum(f => f.Length) : Header.Size;
            Changed();
        }

        public static List<LibItem> Scan(string folder, bool deep, Job job, List<string> problems)
        {
            var list = new List<LibItem>();
            var open = new Stack<string>();
            open.Push(folder);
            while (open.Count > 0)
            {
                string at = open.Pop();
                try
                {
                    foreach (string f in Directory.GetFiles(at))
                    {
                        job.Report("Reading " + at + " (" + Fmt.Count(list.Count, "file") + " found)", 0);
                        try { LibItem i = Read(f); if (i != null) list.Add(i); }
                        catch (Exception e) { if (!Expected(e)) throw; problems.Add(System.IO.Path.GetFileName(f) + ": " + e.Message); }
                    }
                    if (deep) foreach (string d in Directory.GetDirectories(at)) if (!d.EndsWith(".data", StringComparison.OrdinalIgnoreCase)) open.Push(d);
                }
                catch (Exception e) { if (!Expected(e)) throw; problems.Add(at + ": " + e.Message); }
            }
            return list;
        }
        public static bool Expected(Exception e) { return e is IOException || e is UnauthorizedAccessException || e is InvalidDataException || e is FormatException; }
    }

    // Sends packages to the folders where your Xbox looks for them.
    public static class Uploader
    {
        // Old title updates (TU_ in capitals) belong in the cache, everything else in Content.
        public static string Target(PkgHeader h, string file) { return h.Type == 0xB0000 && file.StartsWith("TU", StringComparison.Ordinal) ? "Cache/" + file : h.InstallPath(file).Replace('\\', '/'); }

        public static void Send(Ftp ftp, List<LibItem> list, string root, bool overwrite, Job job, ref int sent, ref int skipped)
        {
            long total = Math.Max(1, list.Sum(i => i.Size)), done = 0;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            foreach (LibItem i in list)
            {
                string target = root + "/" + Target(i.Header, i.File), folder = target.Substring(0, target.LastIndexOf('/'));
                // The header goes last, so your Xbox never lists a game that is only half there.
                var parts = new List<KeyValuePair<string, string>>();
                if (i.DataFolder != null)
                {
                    if (!Directory.Exists(i.DataFolder)) throw new IOException("The data folder of " + i.Name + " is missing.");
                    parts.AddRange(Directory.GetFiles(i.DataFolder).OrderBy(f => f).Select(f => new KeyValuePair<string, string>(f, target + ".data")));
                }
                parts.Add(new KeyValuePair<string, string>(i.Path, folder));
                bool any = false;
                foreach (var g in parts.GroupBy(p => p.Value))
                {
                    ftp.Make(g.Key);
                    List<FtpItem> there = ftp.List(g.Key);
                    foreach (var p in g)
                    {
                        string name = Path.GetFileName(p.Key);
                        long size = new FileInfo(p.Key).Length;
                        FtpItem old = there.FirstOrDefault(t => t.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
                        // A shorter file is a broken upload, so it is sent again.
                        if (old != null && !overwrite && old.Size == size) { done += size; continue; }
                        if (old != null) ftp.Delete(g.Key, old);
                        ftp.Enter(g.Key);
                        using (var f = File.OpenRead(p.Key))
                            ftp.Upload(name, f, n =>
                            {
                                done += n;
                                double speed = done / Math.Max(0.5, clock.Elapsed.TotalSeconds);
                                job.Report("Uploading " + i.Name + " · " + Fmt.Size(done) + " of " + Fmt.Size(total) + " · " + Fmt.Size((long)speed) + "/s · " + TimeSpan.FromSeconds(Math.Min(359999, (total - done) / Math.Max(1, speed))).ToString(@"hh\:mm\:ss") + " left", (double)done / total);
                            });
                        any = true;
                    }
                }
                if (any) sent++; else skipped++;
            }
        }

        public static string DiskSwapper(IEnumerable<LibItem> discs)
        {
            var b = new StringBuilder();
            foreach (var g in discs.GroupBy(i => i.TitleID))
            {
                b.Append(";" + System.Text.RegularExpressions.Regex.Replace(g.First().Name, @"\s*[-(]?\s*Disc \d+\)?\s*$", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase) + "\r\n[" + g.Key.ToLowerInvariant() + "]\r\n");
                foreach (LibItem i in g.OrderBy(i => i.Header.Disc)) b.Append("disk" + i.Header.Disc + " = Hdd:\\Content\\0000000000000000\\" + g.Key.ToLowerInvariant() + "\\00007000\\" + i.File + "\r\n");
                b.Append("\r\n");
            }
            return b.ToString();
        }

        // Replaces entries of the same games and keeps the others.
        public static string Merge(string old, string fresh)
        {
            Func<string, List<string>> split = t => System.Text.RegularExpressions.Regex.Split(t.Trim(), @"\r?\n(?=(?:;[^\r\n]*\r?\n)?\[)").Where(p => p.Trim() != "").ToList();
            Func<string, string> key = p => System.Text.RegularExpressions.Regex.Match(p, @"\[([^\]]+)\]").Groups[1].Value.ToLowerInvariant();
            var parts = split(fresh);
            var names = new HashSet<string>(parts.Select(key));
            return string.Join("\r\n\r\n", split(old).Where(p => key(p) == "" || !names.Contains(key(p))).Concat(parts).Select(p => p.Trim())) + "\r\n";
        }

        public static void AddToMultiIni(string entries)
        {
            using (Ftp ftp = Ftp.Connect())
            {
                FtpItem there = ftp.List("/Hdd1").FirstOrDefault(i => i.Name.Equals("multi.ini", StringComparison.OrdinalIgnoreCase));
                string old = there == null ? "" : Encoding.GetEncoding(1252).GetString(ftp.Download("/Hdd1", there.Name));
                if (there != null) ftp.Delete("/Hdd1", there);
                ftp.Enter("/Hdd1");
                ftp.Upload("multi.ini", new MemoryStream(Encoding.GetEncoding(1252).GetBytes(Merge(old, entries))), null);
            }
        }
    }
}
