using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Better360
{
    // Draws the screens of an Aurora skin from its own layout files, the way they stand still on an Xbox.
    public class SkinView
    {
        const double Wide = 1280, High = 720;
        // Panels that Aurora shows only sometimes, and which would cover the others.
        static readonly string[] Hidden = { "RSSFeed", "SystemLayer", "NotificationUI", "Filter", "ProfileDiscContainer", "BackgroundWrapper", "Avatar", "DiscIndicator" };
        static readonly Dictionary<string, string> Samples = new Dictionary<string, string> { { "GameTitleInfo", "My favourite game" }, { "GameListCounterInfo", "4 of 92" }, { "StatusInfo", "Games" } };

        readonly Skin skin;
        readonly bool tint;
        readonly Dictionary<uint, uint> changes;
        readonly Dictionary<string, BitmapSource> pictures = new Dictionary<string, BitmapSource>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string, FontFamily> fonts = new Dictionary<string, FontFamily>();
        readonly Dictionary<string, Xur.Node> visuals = new Dictionary<string, Xur.Node>();
        readonly Xur templates;
        DrawingContext to;
        bool main;

        SkinView(Skin skin, bool tint)
        {
            this.skin = skin; this.tint = tint; changes = skin.Changes;
            templates = skin.Layout("Aurora_Skin.xur");
            if (templates != null) foreach (Xur.Node n in templates.Root.Children) visuals[n.Id] = n;
        }

        public const string Main = "Aurora_Main.xur";
        static readonly Dictionary<string, string> Names = new Dictionary<string, string> { { Main, "Main menu" }, { "Aurora_Loading.xur", "Aurora is starting" }, { "Aurora_Settings.xur", "Settings" }, { "Aurora_View.xur", "View" }, { "Aurora_QuickView.xur", "Quick view" }, { "Aurora_FileManager.xur", "File manager" }, { "Game_Options.xur", "Game details" }, { "Game_Browser.xur", "Game browser" }, { "Utilities_Popup.xur", "Message" }, { "Utilities_SystemTools.xur", "System" } };

        // The file and a name for people of every screen that can be shown, the best known first.
        public static List<KeyValuePair<string, string>> Screens(Skin skin)
        {
            return skin.Layouts.Where(f => !f.Contains("\\") && !f.Equals("Aurora_Skin.xur", StringComparison.OrdinalIgnoreCase)).Select(f =>
            {
                string name;
                return new KeyValuePair<string, string>(f, Names.TryGetValue(f, out name) ? name : Regex.Replace(Path.GetFileNameWithoutExtension(f).Replace("Aurora_", "").Replace("Game_Options_", "Game: ").Replace("Settings_Module_", "Settings: ").Replace("Utilities_", "").Replace("_", " "), "(?<=[a-z])(?=[A-Z])", " "));
            }).OrderBy(s => { int i = Names.Keys.ToList().IndexOf(s.Key); return i < 0 ? 99 : i; }).ThenBy(s => s.Value).ToList();
        }

        public static Drawing Draw(Skin skin, bool tint, string file = Main)
        {
            Xur screen = skin.Layout(file), menu = skin.Layout(Main);
            if (screen == null) return null;
            var view = new SkinView(skin, tint) { main = screen == menu };
            var all = new DrawingGroup { ClipGeometry = new RectangleGeometry(new Rect(0, 0, Wide, High)) };
            using (view.to = all.Open())
            {
                var full = new Rect(0, 0, Wide, High);
                view.to.DrawRectangle(Brushes.Black, null, full);
                // Other screens lie over the background of the menu. Small ones are parts of a window in the middle.
                if (!view.main && skin.Background != null) view.Picture(skin.Background.Name, full, 4);
                Xur.Node only = screen.Root.Children.Count == 1 ? screen.Root.Children[0] : screen.Root;
                double w = Get(only.Props, "XuiElement.1", (float)Wide), h = Get(only.Props, "XuiElement.2", (float)High);
                bool part = !view.main && w < Wide && h < High && w > 0 && h > 0 && Get(only.Props, "XuiElement.3", new float[3]).All(v => v == 0);
                view.to.PushTransform(new TranslateTransform(part ? (Wide - w) / 2 : 0, part ? (High - h) / 2 : 0));
                view.Element(screen, screen.Root, screen.Root.Props, Wide, High, Wide, High, null, 0);
                view.to.Pop();
            }
            all.Freeze();
            return all;
        }

        // ---- properties ----

        static T Get<T>(Dictionary<string, object> p, string key, T otherwise) { object v; return p.TryGetValue(key, out v) && v is T ? (T)v : otherwise; }
        Color Paint(uint argb) { uint now; if (changes.TryGetValue(argb & 0xFFFFFF, out now)) argb = argb & 0xFF000000 | now; return Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb); }

        // What the children look like at rest: their own settings, changed by the animation at that moment.
        static Dictionary<Xur.Node, Dictionary<string, object>> AtRest(Xur.Node n, bool enabled)
        {
            string known = (enabled ? new[] { "Normal", "Default", "EndTransTo" } : new[] { "NormalDisable", "Normal" }).FirstOrDefault(f => n.Frames.ContainsKey(f));
            int frame = known == null ? n.Stop : n.Frames[known];
            var all = n.Children.ToDictionary(c => c, c => c.Props);
            foreach (Xur.Line line in n.Lines.Where(l => l.Keys.Count > 0))
            {
                object[] values = line.Keys.Where(k => k.Key <= frame).Select(k => k.Value).DefaultIfEmpty(line.Keys[0].Value).Last();
                var mine = new Dictionary<string, object>(all[line.Target]);
                for (int i = 0; i < line.Paths.Count; i++)
                {
                    string[] path = line.Paths[i];
                    if (path.Length == 0 || values[i] == null) continue;
                    var at = mine;
                    for (int k = 0; k < path.Length - 1; k++) { var inner = new Dictionary<string, object>(Get(at, path[k], new Dictionary<string, object>())); at[path[k]] = inner; at = inner; }
                    at[path[path.Length - 1]] = values[i];
                }
                all[line.Target] = mine;
            }
            return all;
        }

        // ---- elements ----

        // The parent was drawn as oldWide x oldHigh and is now wide x high; control is the button or panel that a template belongs to.
        void Element(Xur from, Xur.Node n, Dictionary<string, object> p, double oldWide, double oldHigh, double wide, double high, Dictionary<string, object> control, int depth)
        {
            if (depth > 60 || main && Hidden.Contains(n.Id) || !Get(p, "XuiElement.9", true) || n.Class.StartsWith("XuiSound")) return;
            double opacity = Get(p, "XuiElement.6", 1f);
            if (opacity <= 0) return;
            float[] zero = { 0, 0, 0 }, one = { 1, 1, 1 }, position = Get(p, "XuiElement.3", zero), scale = Get(p, "XuiElement.4", one), pivot = Get(p, "XuiElement.8", zero), turn = Get(p, "XuiElement.5", new float[] { 0, 0, 0, 1 });
            double w0 = Get(p, "XuiElement.1", 60f), h0 = Get(p, "XuiElement.2", 30f), x = position[0], y = position[1], w = w0, h = h0;
            uint anchor = Get(p, "XuiElement.7", 0u);
            Grow(anchor, 1, 4, 0x10, 0x40, oldWide, wide, ref x, ref w);
            Grow(anchor, 2, 8, 0x20, 0x80, oldHigh, high, ref y, ref h);

            // Turning in space, seen from the front.
            double qx = turn[0], qy = turn[1], qz = turn[2], qw = turn[3];
            var spin = new Matrix(1 - 2 * (qy * qy + qz * qz), 2 * (qx * qy + qz * qw), 2 * (qx * qy - qz * qw), 1 - 2 * (qx * qx + qz * qz), 0, 0);
            var place = Matrix.Identity;
            place.Translate(-pivot[0], -pivot[1]); place.Scale(scale[0], scale[1]); place.Append(spin); place.Translate(pivot[0] + x, pivot[1] + y);
            to.PushTransform(new MatrixTransform(place));
            to.PushOpacity(Math.Min(1, opacity));
            bool clip = Get(p, "XuiElement.14", false) && w > 0 && h > 0;
            if (clip) to.PushClip(new RectangleGeometry(new Rect(0, 0, w, h)));

            var box = new Rect(0, 0, Math.Max(0, w), Math.Max(0, h));
            if (n.Class == "XuiImage") Picture(Get(p, "XuiImage.1", ""), box, Get(p, "XuiImage.0", 0u));
            else if (n.Class == "XuiNineGrid") Nine(p, box);
            else if (n.Class == "XuiFigure") Figure(from, p, box);
            else if (n.Class == "XuiText") { string sample; Write(p, "XuiText.", 1, Samples.TryGetValue(n.Id, out sample) ? sample : Get(p, "XuiText.0", ""), box); }
            else if (n.Class == "XuiTextPresenter" && control != null && Get(p, "XuiTextPresenter.6", 0u) == 0) Write(p, "XuiTextPresenter.", 0, Get(control, "XuiControl.10", ""), box);
            else if (n.Class == "XuiImagePresenter" && n.Id == "texCoverflow") Covers(box);
            else if (n.Class == "XuiImagePresenter" && control != null) Picture(Get(control, "XuiControl.12", ""), box, Get(p, "XuiImagePresenter.0", 0u));

            // A control looks like its template, stretched to its own size.
            Xur.Node look;
            string visual = Get(p, "XuiControl.1", n.Class);
            if (visual != "" && visuals.TryGetValue(visual, out look)) Children(templates, look, Get(look.Props, "XuiElement.1", 60f), Get(look.Props, "XuiElement.2", 30f), w, h, p, Get(p, "XuiControl.2", true), depth);
            Children(from, n, w0, h0, w, h, control, true, depth);

            if (clip) to.Pop();
            to.Pop(); to.Pop();
        }
        void Children(Xur from, Xur.Node n, double oldWide, double oldHigh, double wide, double high, Dictionary<string, object> control, bool enabled, int depth)
        {
            var rest = AtRest(n, enabled);
            foreach (Xur.Node c in n.Children) Element(from, c, rest[c], oldWide, oldHigh, wide, high, control, depth + 1);
        }

        static void Grow(uint anchor, uint near, uint far, uint centre, uint scale, double old, double now, ref double at, ref double size)
        {
            if (old <= 0 || old == now) return;
            if ((anchor & scale) != 0) { at *= now / old; size *= now / old; }
            else if ((anchor & centre) != 0) at += (now - old) / 2;
            else if ((anchor & far) != 0) { if ((anchor & near) != 0) size += now - old; else at += now - old; }
        }

        // ---- pictures ----

        BitmapSource Load(string path)
        {
            BitmapSource b;
            if (pictures.TryGetValue(path, out b)) return b;
            Xzp.Entry e = path == "" || path.Contains("://") ? null : skin.Find(path);
            if (e != null)
            {
                byte[] data = e == skin.Background && skin.NewBackground != null ? skin.NewBackground : tint && changes.Count > 0 ? Skin.Tint(e.Data, e.Name, changes) : e.Data;
                try { b = e.Name.EndsWith(".dds", StringComparison.OrdinalIgnoreCase) ? Ui.Picture(Texture.FromDds(data)) : Ui.Picture(data); } catch (Exception x) { if (!(x is InvalidDataException || x is IndexOutOfRangeException || x is ArgumentException)) throw; }
            }
            return pictures[path] = b;
        }

        // Mode 0 keeps the size of the picture, 1 puts it in the middle, 16 fits it in, the others fill the box.
        void Picture(string path, Rect box, uint mode)
        {
            BitmapSource b = Load(path);
            if (b == null || box.Width <= 0 || box.Height <= 0) return;
            bool back = skin.Background != null && skin.Find(path) == skin.Background;
            if (!back && (mode == 0 || mode == 1)) box = mode == 0 ? new Rect(0, 0, b.PixelWidth, b.PixelHeight) : new Rect((box.Width - b.PixelWidth) / 2, (box.Height - b.PixelHeight) / 2, b.PixelWidth, b.PixelHeight);
            else if (!back && mode == 16) { double s = Math.Min(box.Width / b.PixelWidth, box.Height / b.PixelHeight); box = new Rect((box.Width - b.PixelWidth * s) / 2, (box.Height - b.PixelHeight * s) / 2, b.PixelWidth * s, b.PixelHeight * s); }
            if (back && skin.NewBackground != null) { to.DrawRectangle(new ImageBrush(b) { Stretch = Stretch.UniformToFill }, null, box); return; }
            to.DrawImage(b, box);
        }

        // A frame whose corners keep their size.
        void Nine(Dictionary<string, object> p, Rect box)
        {
            BitmapSource b = Load(Get(p, "XuiNineGrid.0", ""));
            if (b == null) return;
            int l = (int)Get(p, "XuiNineGrid.1", 0u), t = (int)Get(p, "XuiNineGrid.2", 0u), r = (int)Get(p, "XuiNineGrid.3", 0u), d = (int)Get(p, "XuiNineGrid.4", 0u);
            int[] sx = { 0, l, b.PixelWidth - r, b.PixelWidth }, sy = { 0, t, b.PixelHeight - d, b.PixelHeight };
            double[] dx = { 0, l, box.Width - r, box.Width }, dy = { 0, t, box.Height - d, box.Height };
            for (int i = 0; i < 3; i++)
                for (int k = 0; k < 3; k++)
                {
                    int w = sx[i + 1] - sx[i], h = sy[k + 1] - sy[k];
                    if (w <= 0 || h <= 0 || sx[i] < 0 || sy[k] < 0 || dx[i + 1] <= dx[i] || dy[k + 1] <= dy[k] || i == 1 && k == 1 && Get(p, "XuiNineGrid.5", false)) continue;
                    to.DrawImage(new CroppedBitmap(b, new Int32Rect(sx[i], sy[k], w, h)), new Rect(dx[i], dy[k], dx[i + 1] - dx[i], dy[k + 1] - dy[k]));
                }
        }

        // ---- shapes ----

        void Figure(Xur from, Dictionary<string, object> p, Rect box)
        {
            float w, h;
            float[][] points = from.Shape(Get(p, "XuiFigure.3", 0u), out w, out h);
            if (points.Length < 2 || w <= 0 || h <= 0) return;
            bool closed = Get(p, "XuiFigure.2", false);
            Func<float, float, Point> at = (x, y) => new Point(x * box.Width / w, y * box.Height / h);
            var shape = new StreamGeometry();
            using (StreamGeometryContext g = shape.Open())
            {
                g.BeginFigure(at(points[0][0], points[0][1]), true, closed);
                for (int i = 1; i < points.Length + (closed ? 1 : 0); i++) { float[] a = points[i - 1], b = points[i % points.Length]; g.BezierTo(at(a[4], a[5]), at(b[2], b[3]), at(b[0], b[1]), true, true); }
            }
            var none = new Dictionary<string, object>();
            Dictionary<string, object> stroke = Get(p, "XuiFigure.0", none), fill = Get(p, "XuiFigure.1", none);
            double thick = Get(stroke, "XuiFigureStroke.0", 0f);
            to.DrawGeometry(Fill(fill), thick > 0 ? new Pen(new SolidColorBrush(Paint(Get(stroke, "XuiFigureStroke.1", 0xFF0F0F80u))), thick) : null, shape);
        }

        Brush Fill(Dictionary<string, object> f)
        {
            uint type = Get(f, "XuiFigureFill.0", 1u);
            if (type == 0) return null;
            if (type == 2 || type == 3)
            {
                var g = Get(f, "XuiFigureFill.3", new Dictionary<string, object>());
                object[] colours = Get(g, "XuiFigureFillGradient.2", new object[0]), places = Get(g, "XuiFigureFillGradient.3", new object[0]);
                var stops = new GradientStopCollection(colours.Take(places.Length).Select((c, i) => new GradientStop(Paint((uint)c), (float)places[i])));
                if (stops.Count == 0) return null;
                if (type == 3 || Get(g, "XuiFigureFillGradient.0", false)) return new RadialGradientBrush(stops);
                return new LinearGradientBrush(stops, new Point(0, 0.5), new Point(1, 0.5)) { RelativeTransform = new RotateTransform(Get(f, "XuiFigureFill.6", 0f), 0.5, 0.5) };
            }
            if (type == 4) { BitmapSource b = Load(Get(f, "XuiFigureFill.2", "")); return b == null ? null : new ImageBrush(b) { Stretch = Stretch.Fill }; }
            return new SolidColorBrush(Paint(Get(f, "XuiFigureFill.1", 0xFF0F0F80u)));
        }

        // ---- text ----

        FontFamily Font(string name, out FontWeight weight)
        {
            weight = name.Contains("Black") ? FontWeights.Black : name.Contains("Semibold") ? FontWeights.SemiBold : name.Contains("Bold") ? FontWeights.Bold : name.Contains("Light") ? FontWeights.Light : FontWeights.Normal;
            var plain = new FontFamily("Segoe UI");
            Xzp.Entry list = skin.Find("skin.xml");
            Match m = list == null || name == "" ? Match.Empty : Regex.Match(Encoding.UTF8.GetString(list.Data), "<font name=\"" + Regex.Escape(name) + "\" file=\"([^\"]+)\"");
            Xzp.Entry file = m.Success ? skin.Find(m.Groups[1].Value) : null;
            if (file == null) return plain;
            string key = name + file.Data.Length;
            FontFamily f;
            if (!fonts.TryGetValue(key, out f))
            {
                // Windows reads fonts only from files.
                string path = Path.Combine(PackagePage.Temp(), "font.ttf");
                File.WriteAllBytes(path, file.Data);
                try { f = Fonts.GetFontFamilies(path).FirstOrDefault(); } catch (Exception e) { if (!(e is IOException || e is FileFormatException || e is ArgumentException || e is NotSupportedException)) throw; }
                fonts[key] = f = f ?? plain;
            }
            return f;
        }

        void Write(Dictionary<string, object> p, string kind, int first, string text, Rect box)
        {
            if (text == "" || box.Width <= 0 || box.Height <= 0) return;
            FontWeight weight;
            FontFamily family = Font(Get(p, kind + (first + 3), ""), out weight);
            uint style = Get(p, kind + (first + 4), 0u);
            double size = Get(p, kind + (first + 2), 14f) * 4 / 3;
            if (size < 1 || size > 400) return;
            var t = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(family, FontStyles.Normal, weight, FontStretches.Normal), size, new SolidColorBrush(Paint(Get(p, kind + first, 0xFF0F0F0Fu))), 1)
            { MaxTextWidth = box.Width, MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis, TextAlignment = (style & 0x200) != 0 ? TextAlignment.Right : (style & 0x400) != 0 ? TextAlignment.Center : TextAlignment.Left };
            to.DrawText(t, new Point(0, (style & 0x10) != 0 ? Math.Max(0, (box.Height - t.Height) / 2) : 0));
        }

        // ---- games ----

        // Where the covers stand and where they are seen from. Numbers of the layout that Aurora uses when a skin brings none.
        class Flow
        {
            public double[] Left = { -0.94, 0, 0 }, Right = { 0.94, 0, 0 }, Centre = { 0, 0, -2 }, LeftStep = { -0.75, 0, 0 }, RightStep = { 0.75, 0, 0 }, LeftTurn = { 0, 0, 0 }, RightTurn = { 0, 0, 0 }, CentreTurn = { 0, 0, 0 }, LeftMore = { 0, 0, 0 }, RightMore = { 0, 0, 0 }, LeftSize = { 1, 1, 1 }, RightSize = { 1, 1, 1 }, CentreSize = { 1, 1, 1 }, Eye = { 0, 0, -6 }, Aim = { 0, 0, -1 }, Mirror = { 0, 1, 0 };
            public bool Floor = true;
        }

        static object Step(object o, params string[] path) { foreach (string p in path) { var d = o as Dictionary<string, object>; if (d == null || !d.TryGetValue(p, out o)) return null; } return o; }
        Flow ReadFlow()
        {
            var f = new Flow();
            Xzp.Entry list = skin.Find("skin.xml");
            Match m = list == null ? Match.Empty : Regex.Match(Encoding.UTF8.GetString(list.Data), "<LAYOUTPATH1>([^<]+)</LAYOUTPATH1>");
            Xzp.Entry file = m.Success ? skin.Find(m.Groups[1].Value.Trim()) : null;
            if (file == null) return f;
            try
            {
                var modes = Step(new JavaScriptSerializer().DeserializeObject(Encoding.UTF8.GetString(file.Data).TrimStart('\uFEFF')), "modes") as object[];
                object mode = modes == null ? null : modes.FirstOrDefault(x => "Normal".Equals(Step(x, "name")));
                Func<double[], string[], double[]> three = (old, path) => { var v = Step(mode, path) as object[]; return v == null || v.Length < 3 ? old : v.Take(3).Select(x => Convert.ToDouble(x, CultureInfo.InvariantCulture)).ToArray(); };
                f.Left = three(f.Left, new[] { "covers", "position", "left" }); f.Right = three(f.Right, new[] { "covers", "position", "right" }); f.Centre = three(f.Centre, new[] { "covers", "position", "center" });
                f.LeftStep = three(f.LeftStep, new[] { "covers", "spacer", "left" }); f.RightStep = three(f.RightStep, new[] { "covers", "spacer", "right" });
                f.LeftTurn = three(f.LeftTurn, new[] { "covers", "angle", "left" }); f.RightTurn = three(f.RightTurn, new[] { "covers", "angle", "right" }); f.CentreTurn = three(f.CentreTurn, new[] { "covers", "angle", "center" });
                f.LeftMore = three(f.LeftMore, new[] { "covers", "deltaangle", "left" }); f.RightMore = three(f.RightMore, new[] { "covers", "deltaangle", "right" });
                f.LeftSize = three(f.LeftSize, new[] { "covers", "scale", "left" }); f.RightSize = three(f.RightSize, new[] { "covers", "scale", "right" }); f.CentreSize = three(f.CentreSize, new[] { "covers", "scale", "center" });
                f.Eye = three(f.Eye, new[] { "camera", "position" }); f.Aim = three(f.Aim, new[] { "camera", "aim" }); f.Mirror = three(f.Mirror, new[] { "mirror", "offset" });
                f.Floor = !false.Equals(Step(mode, "mirror", "enabled"));
            }
            catch (Exception e) { if (!(e is ArgumentException || e is FormatException || e is InvalidCastException || e is InvalidOperationException)) throw; }
            return f;
        }

        class Case { public double[] At, Turn, Size; public uint Colour; public double Far; }

        // Aurora draws the covers itself, as boxes in space that are seen in the box of the skin.
        void Covers(Rect box)
        {
            Flow f = ReadFlow();
            uint[] colours = { 0xB0752A, 0x2F7D5B, 0x7A4A8C, 0x5A6470, 0x3B6EA5, 0x8C3B3B, 0x4B4B8F };
            var all = new List<Case> { new Case { At = f.Centre, Turn = f.CentreTurn, Size = f.CentreSize, Colour = colours[0] } };
            Func<double[], double[], int, double[]> add = (a, b, n) => a.Select((v, i) => v + b[i] * n).ToArray();
            for (int n = 0; n < 10; n++)
            {
                all.Add(new Case { At = add(f.Left, f.LeftStep, n), Turn = add(f.LeftTurn, f.LeftMore, n), Size = f.LeftSize, Colour = colours[6 - n % 6] });
                all.Add(new Case { At = add(f.Right, f.RightStep, n), Turn = add(f.RightTurn, f.RightMore, n), Size = f.RightSize, Colour = colours[1 + n % 6] });
            }

            // The direction of the eye, and what is right and up from there.
            var ahead = new System.Windows.Media.Media3D.Vector3D(f.Aim[0] - f.Eye[0], f.Aim[1] - f.Eye[1], f.Aim[2] - f.Eye[2]);
            if (ahead.Length < 0.001) return;
            ahead.Normalize();
            var right = System.Windows.Media.Media3D.Vector3D.CrossProduct(new System.Windows.Media.Media3D.Vector3D(0, 1, 0), ahead);
            if (right.Length < 0.001) return;
            right.Normalize();
            var up = System.Windows.Media.Media3D.Vector3D.CrossProduct(ahead, right);
            Func<double, double, double, double[]> see = (x, y, z) =>
            {
                var v = new System.Windows.Media.Media3D.Vector3D(x - f.Eye[0], y - f.Eye[1], z - f.Eye[2]);
                double far = System.Windows.Media.Media3D.Vector3D.DotProduct(v, ahead);
                return new[] { box.Width / 2 + System.Windows.Media.Media3D.Vector3D.DotProduct(v, right) / far * box.Height, box.Height / 2 - System.Windows.Media.Media3D.Vector3D.DotProduct(v, up) / far * box.Height, far };
            };
            foreach (Case c in all) c.Far = see(c.At[0], c.At[1], c.At[2])[2];
            foreach (Case c in all.Where(c => c.Far > 0.5 && c.Far < 40).OrderByDescending(c => c.Far))
            {
                if (f.Floor) { to.PushOpacity(0.16); Cover(c, see, f.Mirror[1]); to.Pop(); }
                Cover(c, see, 0);
            }
        }

        // An example game. With a floor it is the mirror image, which ends after a third.
        void Cover(Case c, Func<double, double, double, double[]> see, double floor)
        {
            const double half = 0.365, tall = 0.5;
            double cy = Math.Cos(c.Turn[1]), sy = Math.Sin(c.Turn[1]), cx = Math.Cos(c.Turn[0]), sx = Math.Sin(c.Turn[0]), cz = Math.Cos(c.Turn[2]), sz = Math.Sin(c.Turn[2]);
            Func<double, double, Point> at = (u, v) =>
            {
                double x = u * c.Size[0], y = v * c.Size[1], x2 = x * cz - y * sz, y2 = x * sz + y * cz, y3 = y2 * cx, z3 = y2 * sx, x4 = x2 * cy + z3 * sy, z4 = z3 * cy - x2 * sy;
                double high = c.At[1] + y3;
                if (floor != 0) high = 2 * (c.At[1] - tall * c.Size[1]) - high + (1 - floor);
                double[] p = see(c.At[0] + x4, high, c.At[2] + z4);
                return new Point(p[0], p[1]);
            };
            Func<double, double, Geometry> strip = (top, bottom) =>
            {
                var g = new StreamGeometry();
                using (StreamGeometryContext s = g.Open()) { s.BeginFigure(at(-half, top), true, true); s.LineTo(at(half, top), true, true); s.LineTo(at(half, bottom), true, true); s.LineTo(at(-half, bottom), true, true); }
                return g;
            };
            Color light = Color.FromRgb((byte)(c.Colour >> 16), (byte)(c.Colour >> 8), (byte)c.Colour), dark = Color.FromRgb((byte)(light.R / 3), (byte)(light.G / 3), (byte)(light.B / 3)), green = Color.FromRgb(0x7C, 0xB5, 0x2E);
            if (floor != 0) { to.DrawGeometry(new SolidColorBrush(dark), null, strip(-tall * 0.35, -tall)); return; }
            to.DrawGeometry(new LinearGradientBrush(light, dark, 70), new Pen(new SolidColorBrush(green), 2), strip(tall, -tall));
            to.DrawGeometry(new SolidColorBrush(green), null, strip(tall, tall * 0.82));
        }
    }
}
