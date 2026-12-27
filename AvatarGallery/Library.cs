using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace AvatarGallery
{
    public class Item : INotifyPropertyChanged
    {
        public string Name { get; set; }
        public string Game { get; set; }
        public string BinPath;
        public Guid Id;
        public int AssetSize;
        public string LargePicture, SmallPicture;   // null: this item has no picture of its own on disk
        public string PackagePath, Owner;           // set for a finished item found in an output folder or on a drive
        public bool InLibrary;
        internal volatile WeakReference Loaded;
        internal volatile bool Loading;

        // The third group of an item ID ends in 1 (male), 2 (female) or 3 (both).
        public string Body
        {
            get { char c = Id.ToString()[17]; return c == '1' ? "Male" : c == '2' ? "Female" : "Unisex"; }
        }

        // The first group says which parts of the avatar the item covers, one bit per part.
        public static readonly string[] Types = { "Tops", "Bottoms", "Shoes", "Full outfits", "Hats", "Masks & hair", "Glasses", "Gloves", "Jewelry & watches", "Props & pets", "Other" };
        string type;
        public string Type { get { return type ?? (type = TypeOf(Convert.ToInt32(Id.ToString("N").Substring(0, 8), 16))); } }

        public static string TypeOf(int parts)
        {
            const int Hair = 0x4, Shirt = 0x8, Trousers = 0x10, Shoes = 0x20, Hat = 0x40, Gloves = 0x80, Glasses = 0x100, Wrist = 0x200, Ears = 0x400, Ring = 0x800, Prop = 0x1000;
            Func<int, bool> has = bits => (parts & bits) != 0;
            if (has(Prop)) return "Props & pets";
            if (has(Shirt)) return has(Trousers | Shoes) ? "Full outfits" : "Tops";
            if (has(Trousers)) return "Bottoms";
            if (has(Shoes)) return "Shoes";
            if (parts == Hat) return "Hats";
            if (has(Hat | Hair) || (has(Glasses) && has(Ears))) return "Masks & hair";
            if (has(Gloves)) return "Gloves";
            if (has(Glasses)) return "Glasses";
            return has(Wrist | Ears | Ring) ? "Jewelry & watches" : "Other";
        }
        public string Key { get { return Id.ToString("N").Substring(0, 24).ToUpperInvariant(); } }
        public string Sign { get { return Key + ":" + AssetSize; } }
        public string Label { get { return Name + ", " + Body + ", " + Game + (PackagePath == null ? "" : "\n" + PackagePath); } }

        bool selected, installed;
        public bool Selected
        {
            get { return selected; }
            set { if (selected != value) { selected = value; Changed("Selected"); if (SelectionChanged != null) SelectionChanged(); } }
        }
        public bool Installed
        {
            get { return installed; }
            set { if (installed != value) { installed = value; Changed("Installed"); } }
        }
        public BitmapSource Picture { get { return Pictures.Get(this); } }

        public static event Action SelectionChanged;
        public event PropertyChangedEventHandler PropertyChanged;
        public void Changed(string property)
        {
            if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs(property));
        }
    }

    public static class Library
    {
        // People often choose a folder above or below the right one. The item files show where the list of games starts.
        public static string FindRoot(string chosen)
        {
            try
            {
                Guid id;
                string root = Path.GetFullPath(chosen).TrimEnd('\\');
                string[] best = Directory.EnumerateFiles(root, "*.bin", SearchOption.AllDirectories).Where(f => Guid.TryParse(Path.GetFileNameWithoutExtension(f), out id)).Take(200)
                    .Select(f => f.Substring(root.Length + 1).Split('\\')).OrderBy(p => p.Length).FirstOrDefault();
                if (best == null) return chosen;
                int folders = best.Length - 1;          // the right folder has two levels below it: game and item
                if (folders >= 2) return Path.Combine(new[] { root }.Concat(best.Take(folders - 2)).ToArray());
                for (; folders < 2 && Path.GetDirectoryName(root) != null; folders++) root = Path.GetDirectoryName(root);
                return root;
            }
            catch (IOException) { return chosen; }
            catch (UnauthorizedAccessException) { return chosen; }
        }

        // <root>\<game>\<item>\<id>.bin. A "/" in an item name became an extra folder level.
        public static List<Item> Scan(string root, Action<int> progress, ConcurrentQueue<string> errors)
        {
            var found = new ConcurrentBag<Item>();
            int count = 0;
            Parallel.ForEach(new DirectoryInfo(root).GetDirectories(), new ParallelOptions { MaxDegreeOfParallelism = 8 }, game =>
            {
                try
                {
                    foreach (var folder in game.EnumerateFiles("*", SearchOption.AllDirectories).GroupBy(f => f.DirectoryName))
                        foreach (Item item in ReadFolder(game, folder.Key, folder.ToList()))
                        {
                            found.Add(item);
                            int n = Interlocked.Increment(ref count);
                            if (n % 250 == 0) progress(n);
                        }
                }
                catch (Exception e)
                {
                    if (!(e is IOException || e is UnauthorizedAccessException)) throw;
                    errors.Enqueue(game.Name + ": " + e.Message);
                }
            });
            return found.OrderBy(i => i.Game, StringComparer.CurrentCultureIgnoreCase)
                        .ThenBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase)
                        .ThenBy(i => i.Body == "Female").ThenBy(i => i.Id.ToString()).ToList();
        }

        static IEnumerable<Item> ReadFolder(DirectoryInfo game, string folder, List<FileInfo> files)
        {
            Guid id;
            var bins = files.Where(f => f.Extension.ToLowerInvariant() == ".bin" && Guid.TryParseExact(Path.GetFileNameWithoutExtension(f.Name), "D", out id)).ToList();
            var large = Owners(bins, files, "thumblg");
            var small = Owners(bins, files, "thumbm");
            string name = folder == game.FullName ? game.Name : folder.Substring(game.FullName.Length + 1).Replace('\\', '/');
            foreach (FileInfo bin in bins)
            {
                string l, s;
                large.TryGetValue(bin.Name, out l);
                small.TryGetValue(bin.Name, out s);
                yield return new Item
                {
                    Name = name, Game = game.Name, BinPath = bin.FullName,
                    Id = Guid.Parse(Path.GetFileNameWithoutExtension(bin.Name)),
                    AssetSize = (int)bin.Length - 0x140, LargePicture = l ?? s, SmallPicture = s
                };
            }
        }

        // The library was saved item by item, so a picture belongs to the newest .bin written before it.
        // If one .bin would own two pictures the dates are unreliable, and none is used.
        static Dictionary<string, string> Owners(List<FileInfo> bins, List<FileInfo> files, string kind)
        {
            var pictures = files.Where(f => f.Name.StartsWith(kind, StringComparison.OrdinalIgnoreCase)).ToList();
            if (bins.Count == 1 && pictures.Count == 1)
                return new Dictionary<string, string> { { bins[0].Name, pictures[0].FullName } };
            return pictures
                .Select(p => new { p, owner = bins.Where(b => b.LastWriteTimeUtc <= p.LastWriteTimeUtc).OrderByDescending(b => b.LastWriteTimeUtc).FirstOrDefault() })
                .Where(x => x.owner != null).GroupBy(x => x.owner.Name).Where(g => g.Count() == 1)
                .ToDictionary(g => g.Key, g => g.First().p.FullName);
        }
    }

    public static class Pictures
    {
        public static string CacheFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "image-cache");
        static readonly Queue<BitmapSource> recent = new Queue<BitmapSource>();     // keeps the last few screens alive
        static readonly ConcurrentStack<Item> local = new ConcurrentStack<Item>(), online = new ConcurrentStack<Item>();
        static readonly SemaphoreSlim localWork = new SemaphoreSlim(0), onlineWork = new SemaphoreSlim(0);
        static readonly BitmapSource missing = Decode(Placeholder());

        static Pictures()
        {
            ServicePointManager.DefaultConnectionLimit = 8;
            for (int i = 0; i < 4; i++) { Start(local, localWork); Start(online, onlineWork); }
        }

        static void Start(ConcurrentStack<Item> work, SemaphoreSlim signal)
        {
            new Thread(() =>
            {
                while (true)
                {
                    signal.Wait();
                    Item item;
                    if (!work.TryPop(out item)) continue;       // newest first: what is on screen now
                    BitmapSource picture = missing;
                    try { picture = Decode(item.LargePicture != null ? File.ReadAllBytes(item.LargePicture) : FromPackage(item) ? Package.Picture(item.PackagePath) : Small(item)); }
                    catch (Exception) { }                       // any unreadable picture shows the placeholder
                    lock (recent) { recent.Enqueue(picture); if (recent.Count > 400) recent.Dequeue(); }
                    item.Loaded = new WeakReference(picture);
                    item.Loading = false;
                    item.Changed("Picture");
                }
            }) { IsBackground = true }.Start();
        }

        public static BitmapSource Get(Item item)
        {
            WeakReference entry = item.Loaded;
            var picture = entry == null ? null : (BitmapSource)entry.Target;
            if (picture != null || item.Loading) return picture;
            item.Loading = true;
            bool fromDisk = item.LargePicture != null || FromPackage(item) || File.Exists(CachePath(item));
            (fromDisk ? local : online).Push(item);
            (fromDisk ? localWork : onlineWork).Release();
            return null;
        }

        static bool FromPackage(Item item) { return item.PackagePath != null && !item.InLibrary; }

        // 128 px picture: own file, then cache, then the Xbox image server the old Downloader used.
        public static byte[] Small(Item item)
        {
            if (item.SmallPicture != null) return File.ReadAllBytes(item.SmallPicture);
            string cache = CachePath(item);
            if (File.Exists(cache)) return File.ReadAllBytes(cache);

            string id = item.Id.ToString();
            var request = (HttpWebRequest)WebRequest.Create("http://avatar.xboxlive.com/global/t." + id.Substring(28) + "/avataritem/" + id + "/128");
            request.Timeout = request.ReadWriteTimeout = 8000;
            var bytes = new MemoryStream();
            using (var response = request.GetResponse())
            using (var stream = response.GetResponseStream()) stream.CopyTo(bytes);
            byte[] png = bytes.ToArray();
            if (png.Length < 8 || BitConverter.ToUInt32(png, 0) != 0x474E5089) throw new InvalidDataException("Not a PNG.");

            Directory.CreateDirectory(CacheFolder);
            string temp = cache + "." + Guid.NewGuid().ToString("N");
            File.WriteAllBytes(temp, png);
            try { File.Move(temp, cache); } catch (IOException) { File.Delete(temp); }
            return png;
        }

        static string CachePath(Item item) { return Path.Combine(CacheFolder, item.Id + ".png"); }

        public static byte[] Placeholder()
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("placeholder.png"))
            using (var m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); }
        }

        static BitmapSource Decode(byte[] bytes)
        {
            var b = new BitmapImage();
            b.BeginInit();
            b.CacheOption = BitmapCacheOption.OnLoad;
            b.DecodePixelWidth = 256;
            b.StreamSource = new MemoryStream(bytes);
            b.EndInit();
            b.Freeze();
            return b;
        }
    }

    // What is already in the output folder: <output>\<folder ID>\00009000\<item>
    public class OutputState
    {
        public const int Max = 1023;    // the console reads no more items than this for one XUID
        public int Count;
        public bool FolderHasOtherXuid;
        public List<Item> Packages = new List<Item>();      // every finished item in the output, whoever owns it
        ILookup<string, Item> mine;

        public IEnumerable<Item> Find(Item i) { return mine[i.Sign]; }
        public bool Has(Item i) { return mine.Contains(i.Sign); }

        public static string Folder(string output, string titleId) { return Path.Combine(output, titleId, "00009000"); }

        // Splits a picked path into output folder and folder ID (null when the path has none): F:\8D28942F\00009000 becomes F:\ and 8D28942F.
        public static string Tidy(string path, out string titleId)
        {
            path = path.Trim();
            Match m = Regex.Match(path.TrimEnd('\\', '/'), @"^(.+?)[\\/]([0-9A-Fa-f]{8})([\\/]00009000)?$");
            titleId = m.Success ? m.Groups[2].Value.ToUpperInvariant() : null;
            if (m.Success) path = m.Groups[1].Value;
            return path.EndsWith(":") ? path + "\\" : path;
        }

        public static OutputState Read(string output, string titleId, string xuid)
        {
            var state = new OutputState();
            if (Directory.Exists(output)) state.Packages = ReadPackages(Folders(output, 2));
            state.mine = state.Packages.Where(p => p.Owner == xuid.ToUpperInvariant()).ToLookup(p => p.Sign);
            state.Count = state.mine.Sum(g => g.Count());
            string folder = Folder(output, titleId);
            state.FolderHasOtherXuid = state.Packages.Any(p => p.Owner != xuid.ToUpperInvariant() && Path.GetDirectoryName(p.PackagePath).Equals(folder, StringComparison.OrdinalIgnoreCase));
            return state;
        }

        // Any folder or drive. Items sit in Content\<account>\<title>\00009000, but <title>\00009000 is often copied elsewhere on the drive.
        public static List<Item> ReadPlace(string root)
        {
            return ReadPackages(new[] { root }.Union(Folders(root, 4)));
        }

        static IEnumerable<string> Folders(string root, int depth)
        {
            if (Path.GetFileName(root) == "00009000") return new[] { root };
            if (depth == 0 || Path.GetFileName(root).Equals("$RECYCLE.BIN", StringComparison.OrdinalIgnoreCase)) return new string[0];
            string[] children;
            try { children = Directory.GetDirectories(root); }
            catch (Exception e)
            {
                // Skip Windows' own folders and damaged ones (illegal names give ArgumentException), keep searching the rest.
                if (!(e is UnauthorizedAccessException || e is IOException || e is ArgumentException)) throw;
                return new string[0];
            }
            return children.SelectMany(c => Folders(c, depth - 1));
        }

        // A file that did not change keeps its Item, so a refresh is quick and keeps the selection.
        static readonly ConcurrentDictionary<string, Item> known = new ConcurrentDictionary<string, Item>();

        static List<Item> ReadPackages(IEnumerable<string> folders)
        {
            return folders.SelectMany(f => new DirectoryInfo(f).GetFiles())
                .Where(f => f.Extension != ".tmp")
                .Select(f => known.GetOrAdd(f.FullName + "|" + f.Length + "|" + f.LastWriteTimeUtc.Ticks, k => Package.Read(f.FullName)))
                .Where(i => i != null).ToList();
        }

        // Permanent. Looks at the file again first, because a drive letter can point to another drive by now.
        public static void Uninstall(Item item)
        {
            if (!File.Exists(item.PackagePath)) return;
            Item now = Package.Read(item.PackagePath);
            if (now == null || now.Sign != item.Sign || now.Owner != item.Owner) throw new IOException("The file has changed. Open the folder again.");
            File.Delete(item.PackagePath);
        }

        // Returns false when the item could only get the placeholder picture.
        public static bool Install(Item item, string output, string titleId, string xuid)
        {
            string folder = Folder(output, titleId), target = Path.Combine(folder, item.Key + titleId);
            if (File.Exists(target)) throw new IOException("Another item already uses this ID in folder " + titleId + ". Use a new folder ID for it.");
            bool hasPicture = true;
            byte[] icon;
            try { icon = Pictures.Small(item); }
            catch (Exception e)
            {
                if (!(e is IOException || e is WebException || e is UnauthorizedAccessException)) throw;
                icon = Pictures.Placeholder();
                hasPicture = false;
            }
            byte[] package = Package.Build(File.ReadAllBytes(item.BinPath), item.Id, icon, item.Name, item.Game, xuid, titleId);
            Directory.CreateDirectory(folder);
            string temp = target + ".tmp";
            File.WriteAllBytes(temp, package);
            File.Move(temp, target);        // a half-written item never gets a real name
            return hasPicture;
        }
    }
}
