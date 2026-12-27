using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Xml;

namespace Better360
{
    public class FtpItem { public string Name { get; set; } public bool IsFolder { get; set; } public long Size { get; set; } public string SizeText { get { return IsFolder ? "" : Fmt.Size(Size); } } }

    // A small FTP client. The FTP servers of 360 homebrew understand only the basic commands, so it changes folders instead of using full paths.
    public class Ftp : IDisposable
    {
        readonly string host;
        readonly TcpClient control = new TcpClient();
        readonly StreamReader reader;
        readonly Stream stream;
        const int Timeout = 15000;

        public Ftp(string host, int port, string user, string password)
        {
            this.host = host;
            try
            {
                if (!control.BeginConnect(host, port, null, null).AsyncWaitHandle.WaitOne(6000) || !control.Connected) throw new IOException("No answer from " + host + ". Is your Xbox on, in Aurora, FreeStyle Dash or XeXMenu, and is the address right?");
                stream = control.GetStream();
                stream.ReadTimeout = stream.WriteTimeout = Timeout;
                reader = new StreamReader(stream, Encoding.GetEncoding(1252));
                Expect(Reply(), 2);
                string r = Send("USER " + user);
                if (r[0] == '3') r = Send("PASS " + password);
                if (r[0] != '2') throw new IOException("Your Xbox refused the user name or password.");
                Expect(Send("TYPE I"), 2);
            }
            catch { Dispose(); throw; }
        }

        public static Ftp Connect()
        {
            if (Config.Get("ftp.host") == "") throw new InvalidOperationException("Enter your Xbox's IP address in Settings first.");
            return new Ftp(Config.Get("ftp.host"), Config.Int("ftp.port", 21), Config.Get("ftp.user", "xbox"), Config.Secret("ftp.password", "xbox"));
        }

        string Reply()
        {
            string line = reader.ReadLine();
            if (line == null || line.Length < 3) throw new IOException("Your Xbox closed the connection.");
            if (line.Length > 3 && line[3] == '-') { string code = line.Substring(0, 3) + " ", next; while ((next = reader.ReadLine()) != null && !next.StartsWith(code)) { } }
            return line;
        }

        public string Send(string command)
        {
            if (command.IndexOfAny(new[] { '\r', '\n' }) >= 0) throw new ArgumentException("A name holds a line break.");
            byte[] b = Encoding.GetEncoding(1252).GetBytes(command + "\r\n");
            stream.Write(b, 0, b.Length);
            return Reply();
        }

        static void Expect(string reply, int kind) { if (reply[0] - '0' != kind) throw new IOException("Your Xbox answered: " + reply); }

        TcpClient Data()
        {
            string r = Send("PASV");
            Match m = Regex.Match(r, @"(\d+),(\d+),(\d+),(\d+),(\d+),(\d+)");
            if (r[0] != '2' || !m.Success) throw new IOException("Your Xbox answered: " + r);
            var c = new TcpClient();
            // The address in the answer is ignored on purpose: always talk to your Xbox itself.
            if (!c.BeginConnect(host, int.Parse(m.Groups[5].Value) * 256 + int.Parse(m.Groups[6].Value), null, null).AsyncWaitHandle.WaitOne(Timeout) || !c.Connected) { c.Close(); throw new IOException("Your Xbox did not open a data connection."); }
            c.ReceiveTimeout = c.SendTimeout = Timeout;
            return c;
        }

        public bool Exists(string folder) { return Send("CWD " + folder)[0] == '2'; }
        public void Enter(string folder) { Expect(Send("CWD " + folder), 2); }

        public void Make(string folder)
        {
            string at = "";
            foreach (string part in folder.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries))
            {
                at += "/" + part;
                if (Exists(at)) continue;
                Send("MKD " + at);
                if (Exists(at)) continue;
                Enter(at.Substring(0, at.LastIndexOf('/')) + "/");
                Send("MKD " + part);
                Enter(at);
            }
        }

        public List<FtpItem> List(string folder)
        {
            Enter(folder);
            string text;
            using (TcpClient d = Data())
            {
                Expect(Send("LIST"), 1);
                text = new StreamReader(d.GetStream(), Encoding.GetEncoding(1252)).ReadToEnd();
            }
            Expect(Reply(), 2);
            return Parse(text);
        }

        public static List<FtpItem> Parse(string text)
        {
            var list = new List<FtpItem>();
            foreach (string line in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                Match u = Regex.Match(line, @"^([dl-])\S*\s+(?:\d+\s+)?\S+\s+\S+\s+(\d+)\s+\w+\s+\d+\s+[\d:]+\s(.+)$"), w = Regex.Match(line, @"^\S+\s+\S+\s+(<DIR>|\d+)\s+(.+)$");
                Match m = u.Success ? u : w;
                if (!m.Success) { if (!line.Contains(" ") && line.EndsWith(":")) list.Add(new FtpItem { Name = line, IsFolder = true }); continue; }
                long size;
                bool folder = u.Success ? u.Groups[1].Value != "-" : w.Groups[1].Value == "<DIR>";
                long.TryParse(u.Success ? u.Groups[2].Value : w.Groups[1].Value, out size);
                string name = (u.Success ? u.Groups[3] : w.Groups[2]).Value.TrimEnd();
                if (name != "." && name != "..") list.Add(new FtpItem { Name = name, IsFolder = folder, Size = size });
            }
            return list.OrderBy(i => !i.IsFolder).ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public void Download(string folder, string name, Stream to, Action<long> progress)
        {
            Enter(folder);
            using (TcpClient d = Data())
            {
                Expect(Send("RETR " + name), 1);
                var b = new byte[1 << 16];
                Stream s = d.GetStream();
                for (int n; (n = s.Read(b, 0, b.Length)) > 0; ) { to.Write(b, 0, n); if (progress != null) progress(n); }
            }
            Expect(Reply(), 2);
        }
        public byte[] Download(string folder, string name) { var m = new MemoryStream(); Download(folder, name, m, null); return m.ToArray(); }

        // The current folder must be the target folder already.
        public void Upload(string name, Stream from, Action<long> progress)
        {
            using (TcpClient d = Data())
            {
                Expect(Send("STOR " + name), 1);
                var b = new byte[1 << 16];
                Stream s = d.GetStream();
                for (int n; (n = from.Read(b, 0, b.Length)) > 0; ) { s.Write(b, 0, n); if (progress != null) progress(n); }
            }
            stream.ReadTimeout = 60000;         // your Xbox may still be writing to its disk
            try { Expect(Reply(), 2); } finally { stream.ReadTimeout = Timeout; }
        }

        public void Delete(string folder, FtpItem item)
        {
            if (item.IsFolder)
            {
                string inner = folder.TrimEnd('/') + "/" + item.Name;
                foreach (FtpItem i in List(inner)) Delete(inner, i);
                Enter(folder);
                Expect(Send("RMD " + item.Name), 2);
            }
            else { Enter(folder); Expect(Send("DELE " + item.Name), 2); }
        }
        public void Rename(string folder, string name, string to) { Enter(folder); Expect(Send("RNFR " + name), 3); Expect(Send("RNTO " + to), 2); }

        public void Dispose()
        {
            try { if (stream != null) { stream.WriteTimeout = 1000; byte[] q = Encoding.ASCII.GetBytes("QUIT\r\n"); stream.Write(q, 0, q.Length); } }
            catch (IOException) { }
            control.Close();
        }
    }

    // Title updates, covers and store pictures. Only the title ID or the search text leaves the PC.
    public static class Online
    {
        public class TitleUpdate { public string ID { get; set; } public string Name { get; set; } public string MediaID { get; set; } public string Version { get; set; } public string SizeText { get; set; } public string Date { get; set; } public string Match { get; set; } }
        public class Art { public string Label { get; set; } public string Url; public int Slot; }

        static Online() { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; }

        static WebClient Client() { return new WebClient { Encoding = Encoding.UTF8 }; }
        static object Json(string text) { return new JavaScriptSerializer { MaxJsonLength = 50000000 }.DeserializeObject(text); }
        static string Text(object map, string key) { object v; var d = map as Dictionary<string, object>; return d != null && d.TryGetValue(key, out v) && v != null ? Convert.ToString(v, CultureInfo.InvariantCulture) : ""; }
        static IEnumerable<object> Rows(object map, string key) { object v; var d = map as Dictionary<string, object>; return d != null && d.TryGetValue(key, out v) && v is object[] ? (object[])v : new object[0]; }

        public static List<TitleUpdate> TitleUpdates(string titleId, string mediaId)
        {
            using (WebClient c = Client()) return ParseUpdates(c.DownloadString("https://xboxunity.net/Resources/Lib/TitleUpdateInfo.php?titleid=" + Uri.EscapeDataString(titleId)), mediaId);
        }
        public static List<TitleUpdate> ParseUpdates(string json, string mediaId)
        {
            object o = Json(json);
            IEnumerable<object> media = Rows(o, "MediaIDS");
            if (!media.Any()) media = new[] { o };
            return media.SelectMany(m => Rows(m, "Updates").Select(u => new TitleUpdate
            {
                ID = Text(u, "TitleUpdateID"), Name = Text(u, "Name"), MediaID = Text(m, "MediaID"), Version = Text(u, "Version"), SizeText = Text(u, "Size") + " KB", Date = Text(u, "UploadDate").Split(' ')[0],
                Match = mediaId != "" && Text(m, "MediaID").Equals(mediaId, StringComparison.OrdinalIgnoreCase) ? "✓ Your disc" : ""
            })).OrderBy(u => u.Match == "").ThenBy(u => u.MediaID).ThenByDescending(u => { int v; int.TryParse(u.Version, out v); return v; }).ToList();
        }
        // Returns the file name the server gave it.
        public static string DownloadUpdate(TitleUpdate u, string folder)
        {
            using (WebClient c = Client())
            {
                byte[] d = c.DownloadData("https://xboxunity.net/Resources/Lib/TitleUpdate.php?tuid=" + Uri.EscapeDataString(u.ID));
                if (!PkgHeader.IsPackage(d)) throw new InvalidDataException("The server did not send a title update.");
                Match m = Regex.Match(c.ResponseHeaders["Content-Disposition"] ?? "", "filename=\"?([^\";]+)");
                string name = m.Success ? Files.Fatx(Path.GetFileName(m.Groups[1].Value.Trim())) : "";
                string path = Path.Combine(folder, name != "" ? name : "tu" + u.Version.PadLeft(8, '0') + "_" + u.MediaID);
                File.WriteAllBytes(path, d);
                return path;
            }
        }

        public static List<KeyValuePair<string, string>> SearchTitles(string text)
        {
            using (WebClient c = Client())
                return Rows(Json(c.DownloadString("https://xboxunity.net/Resources/Lib/TitleList.php?page=0&count=40&sort=3&direction=1&category=0&filter=0&search=" + Uri.EscapeDataString(text))), "Items")
                    .Select(i => new KeyValuePair<string, string>(Text(i, "TitleID"), Text(i, "Name"))).ToList();
        }

        public static List<Art> Covers(string search)
        {
            using (WebClient c = Client())
                return (Json(c.DownloadString("https://xboxunity.net/api/Covers/" + Uri.EscapeDataString(search))) as object[] ?? new object[0])
                    .Select(i => new Art { Label = Text(i, "name") + (Text(i, "official") == "True" ? ", official" : "") + ", rating " + (Text(i, "rating") == "" ? "none" : Text(i, "rating")), Url = Text(i, "url"), Slot = 2 }).Where(a => a.Url != "").ToList();
        }

        public static List<Art> StoreArt(string titleId, string locale)
        {
            string url = "http://catalog.xboxlive.com/Catalog/Catalog.asmx/Query?methodName=FindGames&Names=Locale&Values=" + locale + "&Names=LegalLocale&Values=" + locale + "&Names=Store&Values=1&Names=PageSize&Values=100&Names=PageNum&Values=1&Names=DetailView&Values=5&Names=OfferFilterLevel&Values=1&Names=MediaIds&Values=66acd000-77fe-1000-9115-d802" + Uri.EscapeDataString(titleId) + "&Names=UserTypes&Values=2&Names=MediaTypes&Values=1&Names=MediaTypes&Values=21&Names=MediaTypes&Values=23&Names=MediaTypes&Values=37&Names=MediaTypes&Values=46";
            using (WebClient c = Client()) return ParseStore(c.DownloadString(url));
        }
        public static List<Art> ParseStore(string xml)
        {
            var doc = new XmlDocument { XmlResolver = null };
            doc.LoadXml(xml);
            var list = new List<Art>();
            foreach (XmlNode n in doc.GetElementsByTagName("live:fileUrl"))
            {
                string url = n.InnerText, name = Path.GetFileNameWithoutExtension(url).ToLowerInvariant();
                int slot = name.StartsWith("banner") ? 1 : name.StartsWith("background") ? 4 : name.StartsWith("tile") ? 0 : name.StartsWith("screen") ? 5 : -1;
                if (slot >= 0 && list.All(a => a.Url != url)) list.Add(new Art { Label = new[] { "Banner", "Background", "Icon", "Screenshot" }[slot == 1 ? 0 : slot == 4 ? 1 : slot == 0 ? 2 : 3], Url = url, Slot = slot });
            }
            return list;
        }

        public static byte[] Get(string url) { using (WebClient c = Client()) return c.DownloadData(url); }
    }

    // Reads Aurora's content database with the SQLite that ships with Windows.
    public static class AuroraDb
    {
        public class Title { public string TitleID { get; set; } public string MediaID { get; set; } public string Name { get; set; } public string Disc { get; set; } public string DbID; public string Folder { get { return TitleID + "_" + DbID; } } }

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)] static extern int sqlite3_open_v2(byte[] name, out IntPtr db, int flags, IntPtr vfs);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)] static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int length, out IntPtr statement, IntPtr tail);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)] static extern int sqlite3_step(IntPtr statement);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)] static extern long sqlite3_column_int64(IntPtr statement, int column);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)] static extern IntPtr sqlite3_column_text(IntPtr statement, int column);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)] static extern int sqlite3_column_bytes(IntPtr statement, int column);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)] static extern int sqlite3_finalize(IntPtr statement);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)] static extern int sqlite3_close(IntPtr db);

        public static List<Title> Read(string file)
        {
            IntPtr db, s = IntPtr.Zero;
            var list = new List<Title>();
            int r = sqlite3_open_v2(Encoding.UTF8.GetBytes(file + "\0"), out db, 1, IntPtr.Zero);
            try
            {
                if (r != 0 || sqlite3_prepare_v2(db, Encoding.UTF8.GetBytes("SELECT Id, TitleId, MediaId, DiscNum, TitleName FROM ContentItems ORDER BY TitleName\0"), -1, out s, IntPtr.Zero) != 0) throw new InvalidDataException("Aurora's database could not be read.");
                while ((r = sqlite3_step(s)) == 100)
                {
                    var name = new byte[sqlite3_column_bytes(s, 4)];
                    IntPtr p = sqlite3_column_text(s, 4);
                    if (p != IntPtr.Zero) Marshal.Copy(p, name, 0, name.Length);
                    list.Add(new Title { DbID = ((int)sqlite3_column_int64(s, 0)).ToString("X8"), TitleID = ((int)sqlite3_column_int64(s, 1)).ToString("X8"), MediaID = ((int)sqlite3_column_int64(s, 2)).ToString("X8"), Disc = Math.Max(1, sqlite3_column_int64(s, 3)).ToString(), Name = Encoding.UTF8.GetString(name) });
                }
                if (r != 101) throw new InvalidDataException("Aurora's database is damaged.");
            }
            finally { if (s != IntPtr.Zero) sqlite3_finalize(s); sqlite3_close(db); }
            return list;
        }
    }
}
