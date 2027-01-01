using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Better360
{
    // Finds the colours and sounds in a layout file (.xur, version 5, the kind Aurora uses). They are changed in place, so nothing has to be converted.
    public class Xur
    {
        // Kind: T text, D text shadow, L fill, K line, P fade, C other, x a line without width.
        public class Spot { public int At; public uint Argb; public char Kind; }
        // Where the name of a sound file is used. Role: start, music, move, press, or empty.
        public class Sound { public int At; public string File, Role; }
        // An element that has children. The places are where a count is kept and where something new can be put. Stop is the moment when its animation first stands still.
        public class Node { public string Id, Class; public int Depth, Stop, ChildCount, ChildEnd, TimelineCount, TimelineEnd; public bool HasSound; public Dictionary<string, int> Frames = new Dictionary<string, int>(); internal List<Sound> Own = new List<Sound>();
            // Everything that is set, by class and number in the list below, and what the animations change.
            public Dictionary<string, object> Props = new Dictionary<string, object>(); public List<Node> Children = new List<Node>(); public List<Line> Lines = new List<Line>(); }
        public class Line { public Node Target; public List<string[]> Paths = new List<string[]>(); public List<KeyValuePair<int, object[]>> Keys = new List<KeyValuePair<int, object[]>>(); }

        // name:base:properties in file order. s text, f number, v vector, q rotation, u and i whole numbers, b yes or no, m shape, 1 stroke, 2 fill, 3 gradient, * a list; capitals are colours.
        const string List = "XuiElement::sffvvqfuvbubbubbbbbbbuuuuCb XuiFigure:XuiElement:12bm XuiControl:XuiElement:ssbbsssssssfsbbbsfb XuiScene:XuiControl:sssssubb XuiButton:XuiControl:ussssss XuiNavButton:XuiButton:sbuu XuiCheckbox:XuiControl:u XuiRadioButton:XuiControl:u XuiText:XuiElement:sTDfsuif XuiTextPresenter:XuiElement:TDfsuiuf XuiSound:XuiElement:ubbf XuiListItem:XuiCheckbox:ubvbvbfff XuiScrollEnd:XuiControl:u XuiScrollBar:XuiElement:uu XuiList:XuiControl:bb XuiCommonList:XuiList:sss XuiProgressBar:XuiControl:iii XuiSlider:XuiControl:iiiibiu XuiEdit:XuiControl:issbbb XuiImagePresenter:XuiElement:uuuu XuiImage:XuiElement:ususu XuiLabel:XuiControl:u XuiTabScene:XuiScene:ubbbbu XuiPerspectiveScene:XuiScene:fff XuiNineGrid:XuiElement:suuuub XuiShader:XuiElement:ssssuuufbvvvvv XuiTextureSurface:XuiGroup:bbbb XuiVariable:XuiElement:svfi XuiGridPanel:XuiElement:ssfffff XuiSoundXAudio:XuiSound:s XuiCanvas:XuiElement: XuiGroup:XuiElement: XuiVisual:XuiElement: XuiRadioGroup:XuiControl: XuiCaret:XuiControl: XuiBackButton:XuiButton: XuiFigureFill::uLs3vvfuuuu XuiFigureFillGradient::biP*f* XuiFigureStroke::fK XuiDivider1:XuiElement: XuiDivider2:XuiElement: GuideDashCommandNavButton:XuiNavButton:i AccountManagementNavButton:GuideDashCommandNavButton: AvatarEditorNavButton:XuiNavButton:s GuideMainSceneNavButton:XuiNavButton:s HUDScene:XuiScene:ussssb ScriptActionNavButton:XuiNavButton:ssssss XuiGuideNavButton:XuiNavButton:is XuiAnimEvent:XuiElement:u XuiVideoPresenter:XuiElement:sbbfb XuiMarqueePresenter:XuiElement:TDfsuubbfff XuiAvatarPresenter:XuiElement:bubuvvv XuiEffect:XuiElement:s XuiHVBlurEffect:XuiEffect:ff XuiHBlurEffect:XuiEffect:ff";
        static readonly Dictionary<string, string[]> Classes = List.Split(' ').Select(c => c.Split(':')).ToDictionary(c => c[0]);
        static readonly Dictionary<char, string> Parts = new Dictionary<char, string> { { '1', "XuiFigureStroke" }, { '2', "XuiFigureFill" }, { '3', "XuiFigureFillGradient" } };

        readonly byte[] d;
        readonly List<string> text = new List<string> { "" };
        public readonly List<Spot> Spots = new List<Spot>();
        public readonly List<Sound> Sounds = new List<Sound>();
        public readonly List<Node> Nodes = new List<Node>();
        public readonly Node Root;
        readonly Dictionary<uint, int> sectionAt = new Dictionary<uint, int>();
        List<Sound> own; bool loop;
        int table, stringsAt, stringsEnd;
        int at, end;
        string lastId;

        public static List<Spot> Colours(byte[] file) { return new Xur(file).Spots; }

        public Xur(byte[] file)
        {
            d = file; end = d.Length;
            if (d.Length < 32 || Encoding.ASCII.GetString(d, 0, 4) != "XUIB" || Be.U32(d, 4) != 5) throw Bad();
            table = (Be.U32(d, 8) & 1) != 0 ? 60 : 20;
            int sections = Be.U16(d, 18), data = 0, dataEnd = 0;
            for (int i = 0; i < sections; i++)
            {
                at = table + i * 12;
                uint name = N(4), offset = N(4), size = N(4);
                if (offset > d.Length || size > d.Length - offset) throw Bad();
                sectionAt[name] = (int)offset;
                if (name == 0x5354524E) { stringsAt = (int)offset; stringsEnd = (int)(offset + size); }
                if (name == 0x44415441) { data = (int)offset; dataEnd = (int)(offset + size); }
            }
            at = stringsAt; end = stringsEnd;
            while (at < end) { int bytes = (int)N(2) * 2; if (bytes > end - at) throw Bad(); text.Add(Encoding.BigEndianUnicode.GetString(d, at, bytes)); at += bytes; }
            at = data; end = dataEnd; DataAt = (uint)data;
            Root = Read(0);
            if (at != end) throw Bad();     // anything left over means that something was misread
        }

        public IEnumerable<string> Strings { get { return text; } }
        public int Table { get { return table; } }
        public int StringsAt { get { return stringsAt; } }
        public int StringsEnd { get { return stringsEnd; } }
        public uint DataAt { get; private set; }

        static InvalidDataException Bad() { return new InvalidDataException("This layout file cannot be read."); }
        uint N(int bytes) { if (bytes > end - at) throw Bad(); uint v = 0; while (bytes-- > 0) v = v << 8 | d[at++]; return v; }
        string Text() { uint i = N(2); if (i >= text.Count) throw Bad(); return text[(int)i]; }

        // The class and what it is based on, the class itself first.
        static List<string> Family(string name)
        {
            var all = new List<string>();
            for (; name != ""; name = Classes[name][1]) { if (!Classes.ContainsKey(name)) throw Bad(); all.Add(name); }
            return all;
        }
        static List<string> Types(string name) { return Regex.Matches(Classes[name][2], @".\*?").Cast<Match>().Select(m => m.Value).ToList(); }

        object Value(char type, bool thin)
        {
            if (Parts.ContainsKey(type)) { var inner = new Dictionary<string, object>(); Properties(new List<string> { Parts[type] }, inner); return inner; }
            if (char.IsUpper(type)) { int here = at; uint argb = N(4); Spots.Add(new Spot { At = here, Argb = argb, Kind = thin && type == 'K' ? 'x' : type }); return argb; }
            if (type == 's') return Text();
            if (type == 'b') return N(1) != 0;
            uint v = N(4);
            return type == 'f' ? Float(v) : type == 'v' ? Floats(0x56454354, v, 3) : type == 'q' ? Floats(0x51554154, v, 4) : (object)v;
        }
        static float Float(uint v) { return BitConverter.ToSingle(BitConverter.GetBytes(v), 0); }
        object Floats(uint section, uint index, int many)
        {
            int start;
            if (!sectionAt.TryGetValue(section, out start) || index > 1 << 24 || start + ((long)index + 1) * many * 4 > d.Length) return null;
            return Enumerable.Range(0, many).Select(i => Float(Be.U32(d, start + ((int)index * many + i) * 4))).ToArray();
        }
        // The corners of a shape, each with the two handles of its curve, and the size it was drawn in.
        public float[][] Shape(uint offset, out float width, out float height)
        {
            int start; width = height = 0;
            if (!sectionAt.TryGetValue(0x43555354, out start) || offset > d.Length || start + (int)offset + 16 > d.Length) return new float[0][];
            start += (int)offset;
            uint n = Be.U32(d, start + 12);
            if (n > 10000 || start + 16 + n * 24 > d.Length) return new float[0][];
            width = Float(Be.U32(d, start + 4)); height = Float(Be.U32(d, start + 8));
            return Enumerable.Range(0, (int)n).Select(i => Enumerable.Range(0, 6).Select(k => Float(Be.U32(d, start + 16 + i * 24 + k * 4))).ToArray()).ToArray();
        }

        void Properties(List<string> family, Dictionary<string, object> to)
        {
            int expected = (int)N(2), found = 0;
            foreach (string name in Enumerable.Reverse(family))
            {
                uint head = N(1);
                if (head == 0) continue;
                uint mask = N((int)(head & 7));
                List<string> types = Types(name);
                if ((head & 7) > 4 || types.Count < 32 && mask >> types.Count != 0) throw Bad();
                for (int i = 0; i < types.Count; i++)
                {
                    if ((mask >> i & 1) == 0) continue;
                    int many = types[i].Length > 1 ? (int)N(1) : 1;
                    found += many;
                    string key = name + "." + i;
                    if (name == "XuiElement" && i == 0) lastId = Text();
                    else if (name == "XuiSoundXAudio" && i == 0) own.Add(new Sound { At = at, File = Text(), Role = "" });
                    else if (name == "XuiSound" && i == 1) loop = N(1) != 0;
                    else if (types[i].Length > 1) to[key] = Enumerable.Range(0, many).Select(k => Value(types[i][0], (mask & 1) == 0)).ToArray();
                    else to[key] = Value(types[i][0], (mask & 1) == 0);
                }
            }
            if (found != expected) throw Bad();
        }

        Node Read(int depth)
        {
            if (depth > 100) throw Bad();
            var node = new Node { Class = Text(), Id = "", Depth = depth };
            List<string> family = Family(node.Class);
            uint flags = N(1);
            if (flags > 7) throw Bad();
            if ((flags & 1) != 0) 
            {
                lastId = ""; loop = false; own = node.Own; Properties(family, node.Props); node.Id = lastId;
                foreach (Sound s in node.Own) { Sounds.Add(s); s.Role = loop ? "music" : node.Id.StartsWith("startup", StringComparison.OrdinalIgnoreCase) ? "start" : ""; }
            }
            List<Node> children = node.Children;
            if ((flags & 2) != 0) { node.ChildCount = at; for (uint n = N(4); n > 0; n--) children.Add(Read(depth + 1)); node.ChildEnd = at; node.HasSound = children.Any(c => c.Class.StartsWith("XuiSound")); Nodes.Add(node); }
            if ((flags & 4) != 0)
            {
                for (uint n = N(4); n > 0; n--) { string name = Text(); int time = (int)N(4); node.Frames[name] = time; if (N(1) == 1 && node.Stop == 0) node.Stop = time; N(2); }
                if ((flags & 2) != 0) { node.TimelineCount = at; for (uint n = N(4); n > 0; n--) Timeline(node, children); node.TimelineEnd = at; }
            }
            return node;
        }

        // What a button is doing at this moment of its animation.
        static string Role(Node button, int frame)
        {
            string name = button.Frames.Where(f => f.Value <= frame && !f.Key.StartsWith("End")).OrderByDescending(f => f.Value).Select(f => f.Key).FirstOrDefault() ?? "";
            return name.StartsWith("Press") ? "press" : name == "Focus" || name == "InitFocus" || name == "FocusDisable" ? "move" : "";
        }

        void Timeline(Node parent, List<Node> children)
        {
            string id = Text();
            Node target = children.FirstOrDefault(c => c.Id == id);
            if (target == null) throw Bad();
            List<string> family = Family(target.Class);
            var animated = new List<string>();
            var line = new Line { Target = target };
            parent.Lines.Add(line);
            for (uint n = N(4); n > 0; n--)
            {
                uint depth = N(1), level = N(1);
                if (level >= family.Count) throw Bad();
                string name = family[(int)level];
                char type = ' ';
                var path = new List<string>();
                for (uint i = depth & 127; i > 0; i--)
                {
                    List<string> types = Types(name);
                    uint p = N(1);
                    if (p >= types.Count) throw Bad();
                    type = types[(int)p][0]; path.Add(name + "." + p);
                    if (i > 1 && !Parts.TryGetValue(type, out name)) throw Bad();
                }
                if (type == ' ' || Parts.ContainsKey(type)) throw Bad();
                if ((depth & 128) != 0) { N(4); path.Clear(); }      // one colour of a fade: not shown in the preview
                line.Paths.Add(path.ToArray());
                animated.Add(name == "XuiSoundXAudio" ? "file" : name == "XuiSound" && type == 'u' ? "state" : type.ToString());
            }
            for (uint n = N(4); n > 0; n--) 
            {
                int frame = (int)N(4); N(4);
                var values = new List<object>();
                line.Keys.Add(new KeyValuePair<int, object[]>(frame, null));
                foreach (string type in animated)
                {
                    object value = null;
                    if (type == "file") { int here = at; string file = Text(); if (file != "") Sounds.Add(new Sound { At = here, File = file, Role = Role(parent, frame) }); }
                    else if (type == "state") { if (N(4) == 2) foreach (Sound s in target.Own.Where(s => s.Role == "")) s.Role = Role(parent, frame); }      // 2 is play
                    else value = Value(type[0], false);
                    values.Add(value);
                }
                line.Keys[line.Keys.Count - 1] = new KeyValuePair<int, object[]>(frame, values.ToArray());
            }
        }
    }

    // Puts sounds into a layout file. Everything new is inserted, and the totals in the head of the file are kept right.
    public class XurEdit
    {
        readonly byte[] d;
        readonly Xur x;
        readonly List<byte> strings = new List<byte>();
        readonly List<string> names;
        readonly List<KeyValuePair<int, byte[]>> inserts = new List<KeyValuePair<int, byte[]>>();
        readonly int[] more = new int[10];      // elements, properties, property lists, animated values, path steps, paths, keys, animations, named frames, parents

        public XurEdit(byte[] file) { d = (byte[])file.Clone(); x = new Xur(file); names = x.Strings.ToList(); }

        int Name(string s)
        {
            int i = names.IndexOf(s);
            if (i >= 0) return i;
            if (names.Count > ushort.MaxValue) throw new InvalidDataException("This skin has too many names.");
            names.Add(s); strings.AddRange(Bytes((uint)s.Length, 2)); strings.AddRange(Encoding.BigEndianUnicode.GetBytes(s));
            return names.Count - 1;
        }
        static byte[] Bytes(uint v, int n) { return Enumerable.Range(0, n).Select(i => (byte)(v >> (n - 1 - i) * 8)).ToArray(); }
        static byte[] Join(params byte[][] parts) { return parts.SelectMany(p => p).ToArray(); }

        public void Point(Xur.Sound at, string file) { Bytes((uint)Name(file), 2).CopyTo(d, at.At); }

        // A sound that starts with the screen it is in. It is loud enough to hear, and goes on when the screen changes.
        public void Add(Xur.Node parent, string id, string file, bool loop)
        {
            Child(parent, Join(Bytes((uint)Name("XuiSoundXAudio"), 2), new byte[] { 1 }, Bytes(4, 2), new byte[] { 0x04, 0, 0, 0, 1 }, Bytes((uint)Name(id), 2), new byte[] { 0x09, (byte)(loop ? 0x0A : 0x0C), 1, 0, 0, 0, 0, 0x01, 1 }, Bytes((uint)Name(file), 2)), 4);
        }

        // A sound for moving onto a button and one for pressing it.
        public void AddButton(Xur.Node button, string move, string press)
        {
            const string id = "Better360Sound";
            Child(button, Join(Bytes((uint)Name("XuiSoundXAudio"), 2), new byte[] { 1 }, Bytes(2, 2), new byte[] { 0x04, 0, 0, 0, 1 }, Bytes((uint)Name(id), 2), new byte[] { 0x01, 8, 0, 0, 0, 0, 0 }), 2);
            var keys = new SortedDictionary<int, string> { { 0, "" } };
            var wanted = new[] { new { Frame = "Focus", File = move }, new { Frame = "Press", File = press } }.Where(w => button.Frames.ContainsKey(w.Frame)).ToList();
            foreach (var w in wanted) keys[button.Frames[w.Frame] + 2] = "";
            foreach (var w in wanted) keys[button.Frames[w.Frame]] = w.File ?? "";
            var line = Join(Bytes((uint)Name(id), 2), Bytes(1, 4), new byte[] { 1, 0, 0 }, Bytes((uint)keys.Count, 4), keys.SelectMany(k => Join(Bytes((uint)k.Key, 4), Bytes(0x01000032, 4), Bytes((uint)(k.Value == "" ? 0 : Name(k.Value)), 2))).ToArray());
            Be.Put32(d, button.TimelineCount, Be.U32(d, button.TimelineCount) + 1);
            inserts.Add(new KeyValuePair<int, byte[]>(button.TimelineEnd, line));
            more[3] += keys.Count; more[4]++; more[5]++; more[6] += keys.Count; more[7]++;
        }

        void Child(Xur.Node parent, byte[] element, int properties)
        {
            Be.Put32(d, parent.ChildCount, Be.U32(d, parent.ChildCount) + 1);
            inserts.Add(new KeyValuePair<int, byte[]>(parent.ChildEnd, element));
            more[0]++; more[1] += properties; more[2]++;
        }

        public byte[] Save()
        {
            uint grown = (uint)inserts.Sum(i => i.Value.Length);
            if (x.Table == 60) for (int i = 0; i < 10; i++) Be.Put32(d, 20 + i * 4, Be.U32(d, 20 + i * 4) + (uint)more[i]);
            Be.Put32(d, 14, Be.U32(d, 14) + grown + (uint)strings.Count);
            for (int i = 0, at = x.Table; i < Be.U16(d, 18); i++, at += 12)
            {
                uint name = Be.U32(d, at), offset = Be.U32(d, at + 4), data = x.DataAt;
                Be.Put32(d, at + 4, offset + (offset > x.StringsAt ? (uint)strings.Count : 0) + (offset > data ? grown : 0));
                Be.Put32(d, at + 8, Be.U32(d, at + 8) + (name == 0x5354524E ? (uint)strings.Count : name == 0x44415441 ? grown : 0));
            }
            inserts.Add(new KeyValuePair<int, byte[]>(x.StringsEnd, strings.ToArray()));
            var all = new MemoryStream();
            int done = 0;
            foreach (var i in inserts.OrderBy(i => i.Key)) { all.Write(d, done, i.Key - done); all.Write(i.Value, 0, i.Value.Length); done = i.Key; }
            all.Write(d, done, d.Length - done);
            byte[] made = all.ToArray();
            new Xur(made);      // reads everything once more; a mistake must never reach an Xbox
            return made;
        }
    }

    // A skin of Aurora as something with colours, a background and a name. The opened file stays as it was until it is saved.
    public class Skin
    {
        public class Colour { public uint Was, Now; public int Count; public char Kind; public string Name; public bool Changed { get { return Was != Now; } } }

        public readonly Xzp Source;
        public readonly List<Colour> Colours = new List<Colour>();
        public readonly int Unread;             // layout files that are left alone
        public byte[] NewBackground;
        public readonly List<Sound> Sounds = new List<Sound>();
        readonly Dictionary<string, Xur> layouts = new Dictionary<string, Xur>(StringComparer.OrdinalIgnoreCase);

        // One sound that a person can choose. New is a WAV file; Silent takes the sound away.
        public class Sound
        {
            public string Role, Title;
            public byte[] New;
            public bool Silent, CanAdd;
            public List<string> Files = new List<string>();         // what the skin plays now
            public bool Changed { get { return New != null || Silent; } }
            public string Target { get { return "Sounds\\Better360_" + Role + ".wav"; } }
        }
        static readonly string[] Roles = { "start", "music", "move", "press" };
        static readonly string[] Titles = { "When Aurora starts", "Music in the menu", "Moving in the menu", "Pressing A" };

        // The screen or the buttons that a new sound goes into.
        IEnumerable<KeyValuePair<string, Xur.Node>> Places(string role)
        {
            string file = role == "start" ? "Aurora_Loading.xur" : role == "music" ? "Aurora_Main.xur" : "Aurora_Skin.xur";
            Xur x;
            if (!layouts.TryGetValue(file, out x)) return new KeyValuePair<string, Xur.Node>[0];
            IEnumerable<Xur.Node> found = role == "start" || role == "music" ? x.Nodes.Where(n => n.Class.EndsWith("Scene")).OrderBy(n => n.Depth).Take(1) : x.Nodes.Where(n => n.Class == "XuiVisual" && n.TimelineCount > 0 && !n.HasSound && n.Frames.ContainsKey("Focus") && n.Frames.ContainsKey("Press"));
            return found.Select(n => new KeyValuePair<string, Xur.Node>(file, n));
        }
        static string RoleOf(string file, Xur.Sound s) { return s.Role == "" && file.Equals("Aurora_Loading.xur", StringComparison.OrdinalIgnoreCase) ? "start" : s.Role; }
        static bool Same(string a, string b) { return a.Replace('/', '\\').TrimStart('\\').Equals(b.Replace('/', '\\').TrimStart('\\'), StringComparison.OrdinalIgnoreCase); }
        public IEnumerable<string> Layouts { get { return layouts.Keys; } }
        public Xur Layout(string file) { Xur x; return layouts.TryGetValue(file, out x) ? x : null; }
        public Xzp.Entry Find(string file) { return Source.Entries.FirstOrDefault(e => Same(e.Name, file)); }

        void FindSounds()
        {
            var used = layouts.SelectMany(l => l.Value.Sounds.Where(s => s.File != "").Select(s => new { Role = RoleOf(l.Key, s), s.File })).ToList();
            for (int i = 0; i < 4; i++) Sounds.Add(new Sound { Role = Roles[i], Title = Titles[i], Files = used.Where(u => u.Role == Roles[i]).Select(u => u.File).Distinct(StringComparer.OrdinalIgnoreCase).ToList(), CanAdd = Places(Roles[i]).Any() });
            int n = 0;
            foreach (var g in used.Where(u => u.Role == "" && Find(u.File) != null).GroupBy(u => u.File, StringComparer.OrdinalIgnoreCase)) Sounds.Add(new Sound { Role = "other" + ++n, Title = Path.GetFileNameWithoutExtension(g.Key), Files = { g.Key } });
        }

        byte[] WithSounds(string name, byte[] data)
        {
            Xur x = layouts[name];
            Sound move = Sounds[2], press = Sounds[3];
            var edit = new XurEdit(data);
            bool changed = false;
            foreach (Sound s in Sounds.Where(s => s.Changed))
            {
                string file = s.New == null ? "" : s.Target;
                var here = x.Sounds.Where(u => u.File != "" && (s.Role.StartsWith("other") ? RoleOf(name, u) == "" && u.File.Equals(s.Files[0], StringComparison.OrdinalIgnoreCase) : RoleOf(name, u) == s.Role)).ToList();
                foreach (Xur.Sound u in here) { edit.Point(u, file); changed = true; }
                if (s.New == null || s != Sounds[0] && s != Sounds[1] || s.Files.Count > 0) continue;
                foreach (var p in Places(s.Role).Where(p => p.Key.Equals(name, StringComparison.OrdinalIgnoreCase))) { edit.Add(p.Value, "Better360" + s.Role, file, s.Role == "music"); changed = true; }
            }
            if (move.New != null || press.New != null)
                foreach (var p in Places("move").Where(p => p.Key.Equals(name, StringComparison.OrdinalIgnoreCase))) { edit.AddButton(p.Value, move.New == null ? null : move.Target, press.New == null ? null : press.Target); changed = true; }
            return changed ? edit.Save() : data;
        }

        static bool Ends(string name, params string[] ends) { return ends.Any(e => name.EndsWith(e, StringComparison.OrdinalIgnoreCase)); }

        public Skin(Xzp source)
        {
            Source = source;
            foreach (Xzp.Entry e in source.Entries.Where(e => Ends(e.Name, ".xur")))
                try { layouts[e.Name] = new Xur(e.Data); } catch (InvalidDataException) { Unread++; }
            if (layouts.Values.All(l => l.Spots.Count == 0)) throw new InvalidDataException("No colours were found in this file. Choose a skin of Aurora.");
            var seen = layouts.Values.SelectMany(l => l.Spots).Where(s => s.Argb >> 24 > 16 && s.Kind != 'x');
            foreach (var g in seen.GroupBy(s => s.Argb & 0xFFFFFF).OrderByDescending(g => g.Count()))
                Colours.Add(new Colour { Was = g.Key, Now = g.Key, Count = g.Count(), Kind = g.GroupBy(s => s.Kind).OrderByDescending(k => k.Count()).First().Key });
            foreach (var g in Colours.GroupBy(c => c.Kind))
            {
                int n = 0;
                foreach (Colour c in g) c.Name = (g.Key == 'T' ? "Text" : g.Key == 'L' ? "Box" : g.Key == 'K' ? "Line" : g.Key == 'D' ? "Text shadow" : g.Key == 'P' ? "Fade" : "Other") + " " + ++n;
            }
            FindSounds();
        }

        public string Name
        {
            get { Xzp.Entry e = Source.Entries.FirstOrDefault(x => Ends(x.Name, "skin.meta")); Match m = e == null ? Match.Empty : Regex.Match(Encoding.UTF8.GetString(e.Data), "\"skinname\"\\s*:\\s*\"([^\"]*)\""); return m.Success ? m.Groups[1].Value : ""; }
        }
        public Xzp.Entry Background { get { return Source.Entries.Where(e => Ends(e.Name, ".jpg", ".jpeg", ".png") && Path.GetFileName(e.Name).IndexOf("background", StringComparison.OrdinalIgnoreCase) >= 0).OrderByDescending(e => e.Data.Length).FirstOrDefault(); } }

        // The strong colours take the new hue; greys, dark and nearly white ones stay, so text stays readable.
        public void OneColour(uint rgb)
        {
            Colour main = null;
            foreach (Colour c in Colours.Where(c => Strength(c.Was) > 60))
            {
                if (main == null) { main = c; c.Now = rgb; continue; }
                Color old = Color.FromArgb((int)(c.Was | 0xFF000000));
                c.Now = FromHsl(Color.FromArgb((int)(rgb | 0xFF000000)).GetHue(), Strength(rgb) < 20 ? 0 : old.GetSaturation(), old.GetBrightness());
            }
        }
        static int Strength(uint c) { int r = (int)(c >> 16 & 255), g = (int)(c >> 8 & 255), b = (int)(c & 255); return Math.Max(r, Math.Max(g, b)) - Math.Min(r, Math.Min(g, b)); }
        static uint FromHsl(double h, double s, double l)
        {
            double a = s * Math.Min(l, 1 - l);
            Func<double, uint> part = n => { double k = (n + h / 30) % 12; return (uint)Math.Round(255 * (l - a * Math.Max(-1, Math.Min(Math.Min(k - 3, 9 - k), 1)))); };
            return part(0) << 16 | part(8) << 8 | part(4);
        }

        public Dictionary<uint, uint> Changes { get { return Colours.Where(c => c.Changed).ToDictionary(c => c.Was, c => c.Now); } }

        // A new archive with everything applied.
        public Xzp Make(string name, bool pictures, Action<double> progress)
        {
            Dictionary<uint, uint> changes = Changes;
            var made = new Xzp { Version = Source.Version };
            Xzp.Entry background = NewBackground == null ? null : Background;
            foreach (Xzp.Entry e in Source.Entries)
            {
                byte[] data = e.Data;
                Xur here;
                if (e == background) data = Fit(NewBackground, e);
                else if (layouts.TryGetValue(e.Name, out here)) data = WithSounds(e.Name, Recolour(data, here.Spots, changes));
                else if (pictures && changes.Count > 0 && Ends(e.Name, ".png", ".jpg", ".jpeg", ".dds")) data = Tint(data, e.Name, changes);
                else if (Ends(e.Name, "skin.meta") && name != Name) data = Encoding.UTF8.GetBytes(Regex.Replace(Encoding.UTF8.GetString(data), "(\"skinname\"\\s*:\\s*\")[^\"]*", m => m.Groups[1].Value + name));
                made.Entries.Add(new Xzp.Entry { Name = e.Name, Data = data });
                if (progress != null) progress((double)made.Entries.Count / Source.Entries.Count);
            }
            // Old sounds that nothing plays any more only waste space.
            var gone = Sounds.Where(s => s.Changed).SelectMany(s => s.Files).Where(f => !Sounds.Any(s => !s.Changed && s.Files.Any(o => Same(o, f)))).ToList();
            made.Entries.RemoveAll(e => gone.Any(f => Same(e.Name, f)) || Sounds.Any(s => s.New != null && Same(e.Name, s.Target)));
            foreach (Sound s in Sounds.Where(s => s.New != null)) made.Entries.Add(new Xzp.Entry { Name = s.Target, Data = s.New });
            return made;
        }

        // The see-through part of a colour stays.
        public static byte[] Recolour(byte[] file, List<Xur.Spot> spots, Dictionary<uint, uint> changes)
        {
            var copy = (byte[])file.Clone();
            uint now;
            foreach (Xur.Spot s in spots) if (changes.TryGetValue(s.Argb & 0xFFFFFF, out now)) Be.Put32(copy, s.At, s.Argb & 0xFF000000 | now);
            return copy;
        }

        public static byte[] Tint(byte[] file, string name, Dictionary<uint, uint> changes)
        {
            if (Ends(name, ".dds"))
            {
                // Only plain 32 bit pictures; a compressed one is left alone.
                if (file.Length < 132 || Encoding.ASCII.GetString(file, 0, 4) != "DDS " || BitConverter.ToInt32(file, 84) != 0 || BitConverter.ToInt32(file, 88) != 32 || BitConverter.ToUInt32(file, 92) != 0xFF0000) return file;
                var copy = (byte[])file.Clone();
                return Tint(copy, 128, copy.Length - 3, changes) ? copy : file;
            }
            Bitmap b;
            // A plain copy: drawing would round the colours of see-through pixels.
            try { using (var i = new Bitmap(new MemoryStream(file))) b = i.Clone(new Rectangle(0, 0, i.Width, i.Height), PixelFormat.Format32bppArgb); }
            catch (ArgumentException) { return file; }
            using (b)
            {
                BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
                var raw = new byte[d.Stride * d.Height];
                System.Runtime.InteropServices.Marshal.Copy(d.Scan0, raw, 0, raw.Length);
                bool changed = Tint(raw, 0, raw.Length - 3, changes);
                System.Runtime.InteropServices.Marshal.Copy(raw, 0, d.Scan0, raw.Length);
                b.UnlockBits(d);
                return changed ? Encode(b, name) : file;
            }
        }

        // Pixels near a changed colour move along with it, less the further away they are, so soft edges stay soft.
        static bool Tint(byte[] bgra, int from, int to, Dictionary<uint, uint> changes)
        {
            bool changed = false;
            var known = new Dictionary<uint, uint>();
            for (int i = from; i < to; i += 4)
            {
                if (bgra[i + 3] == 0) continue;
                uint c = (uint)(bgra[i + 2] << 16 | bgra[i + 1] << 8 | bgra[i]), now;
                if (!known.TryGetValue(c, out now)) known[c] = now = Near(c, changes);
                if (now == c) continue;
                bgra[i + 2] = (byte)(now >> 16); bgra[i + 1] = (byte)(now >> 8); bgra[i] = (byte)now; changed = true;
            }
            return changed;
        }
        static uint Near(uint c, Dictionary<uint, uint> changes)
        {
            uint best = 0; int distance = 40;
            foreach (uint k in changes.Keys)
            {
                int far = Enumerable.Range(0, 3).Max(i => Math.Abs((int)(c >> i * 8 & 255) - (int)(k >> i * 8 & 255)));
                if (far < distance) { distance = far; best = k; }
            }
            if (distance == 40) return c;
            double weight = Math.Min(1, (40 - distance) / 32.0);
            return (uint)Enumerable.Range(0, 3).Sum(i => (long)Math.Max(0, Math.Min(255, (int)(c >> i * 8 & 255) + (int)Math.Round(weight * ((int)(changes[best] >> i * 8 & 255) - (int)(best >> i * 8 & 255))))) << i * 8);
        }

        // Fills the size of the old picture and cuts off what sticks out.
        static byte[] Fit(byte[] picture, Xzp.Entry old)
        {
            using (Image from = Image.FromStream(new MemoryStream(picture)))
            using (Image was = Image.FromStream(new MemoryStream(old.Data)))
            using (var b = new Bitmap(was.Width, was.Height, PixelFormat.Format32bppArgb))
            {
                double scale = Math.Max((double)b.Width / from.Width, (double)b.Height / from.Height);
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(from, (float)(b.Width - from.Width * scale) / 2, (float)(b.Height - from.Height * scale) / 2, (float)(from.Width * scale), (float)(from.Height * scale));
                }
                return Encode(b, old.Name);
            }
        }
        static byte[] Encode(Bitmap b, string name)
        {
            var m = new MemoryStream();
            if (Ends(name, ".png")) { b.Save(m, ImageFormat.Png); return m.ToArray(); }
            using (Bitmap plain = b.Clone(new Rectangle(0, 0, b.Width, b.Height), PixelFormat.Format24bppRgb))
            using (var quality = new EncoderParameters(1))
            {
                quality.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 92L);
                plain.Save(m, ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid), quality);
            }
            return m.ToArray();
        }
    }
}
