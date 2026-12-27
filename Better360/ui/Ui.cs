using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Better360
{
    // Short names for the controls every page uses.
    public static class Ui
    {
        public static readonly Brush Muted = Color("#A3ACB9"), Green = Color("#9FD12F"), Problem = Color("#FF9A8C"), Panel = Color("#1F232A"), Line = Color("#3A414D"), Field = Color("#2A2F38");
        static Brush Color(string c) { var b = (Brush)new BrushConverter().ConvertFromString(c); b.Freeze(); return b; }

        public static TextBlock Text(string text, double size = 13, bool bold = false, bool muted = false)
        {
            var t = new TextBlock { Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
            if (bold) t.FontWeight = FontWeights.SemiBold;
            if (muted) t.Foreground = Muted;
            return t;
        }

        public static Button Button(string text, Action click, bool primary = false, string tip = null)
        {
            var b = new Button { Content = text, ToolTip = tip };
            if (primary) b.SetResourceReference(FrameworkElement.StyleProperty, "Primary");
            b.Click += (s, e) => click();
            return b;
        }

        public static TextBox Box(string name, string hint = "", double width = double.NaN, string text = "")
        {
            var b = new TextBox { Tag = hint, Width = width, Text = text };
            AutomationProperties.SetName(b, name);
            return b;
        }
        public static TextBox Mono(string name, int length, double width) { var b = Box(name, "", width); b.MaxLength = length; b.CharacterCasing = CharacterCasing.Upper; b.FontFamily = new FontFamily("Consolas"); return b; }

        public static CheckBox Check(string text, bool on = false, Action<bool> changed = null)
        {
            var c = new CheckBox { Content = text, IsChecked = on, MinHeight = 24 };
            if (changed != null) c.Click += (s, e) => changed(c.IsChecked == true);
            return c;
        }

        public static ComboBox Combo(string name, IEnumerable items, int selected = 0, Action changed = null, double width = double.NaN)
        {
            var c = new ComboBox { ItemsSource = items, SelectedIndex = selected, Width = width };
            AutomationProperties.SetName(c, name);
            if (changed != null) c.SelectionChanged += (s, e) => changed();
            return c;
        }

        public static StackPanel Stack(params UIElement[] items) { return Fill(new StackPanel(), items, new Thickness(0, 0, 0, 10)); }
        public static WrapPanel Row(params UIElement[] items)
        {
            // Next to labeled fields, buttons line up with the fields and not with the labels.
            if (items.Any(i => i is StackPanel)) foreach (FrameworkElement b in items.Where(i => i is Button || i is CheckBox)) { b.VerticalAlignment = VerticalAlignment.Bottom; if (b is CheckBox) b.Margin = new Thickness(0, 0, 8, 13); }
            return Fill(new WrapPanel(), items, new Thickness(0, 0, 8, 8));
        }
        static T Fill<T>(T p, UIElement[] items, Thickness gap) where T : Panel
        {
            foreach (UIElement i in items)
            {
                if (i == null) continue;
                var f = i as FrameworkElement;
                if (f != null && f.Margin == new Thickness()) f.Margin = gap;
                p.Children.Add(i);
            }
            return p;
        }

        public static FrameworkElement Labeled(string label, FrameworkElement control)
        {
            var p = new StackPanel();
            if (!double.IsNaN(control.Width)) control.HorizontalAlignment = HorizontalAlignment.Left;
            p.Children.Add(new TextBlock { Text = label, Foreground = Muted, Margin = new Thickness(0, 0, 0, 4) });
            p.Children.Add(control);
            if (AutomationProperties.GetName(control) == "") AutomationProperties.SetName(control, label);
            return p;
        }

        // A field with buttons behind it that uses the full width.
        public static DockPanel Wide(FrameworkElement field, params UIElement[] after)
        {
            var d = new DockPanel();
            foreach (FrameworkElement a in after.Reverse()) { a.Margin = new Thickness(8, 0, 0, 0); DockPanel.SetDock(a, Dock.Right); d.Children.Add(a); }
            d.Children.Add(field);
            return d;
        }

        public static Border Card(string title, params UIElement[] items)
        {
            StackPanel s = Stack(items);
            if (title != null) s.Children.Insert(0, new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 10) });
            return new Border { Background = Panel, CornerRadius = new CornerRadius(10), Padding = new Thickness(18, 16, 18, 8), Margin = new Thickness(0, 0, 0, 12), Child = s };
        }

        static Border Circle(string number) { return new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(14), Background = Green, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center, Child = new TextBlock { Text = number, FontWeight = FontWeights.Bold, FontSize = 15, Foreground = Brushes.Black, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } }; }

        // A numbered step: what to do, a short hint, and the buttons for it on the right.
        public static DockPanel Step(string number, string text, string hint, params UIElement[] right)
        {
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            words.Children.Add(Text(text, 16, true));
            if (hint != "") words.Children.Add(Text(hint, 12, false, true));
            return Step(number, words, right);
        }
        public static DockPanel Step(string number, FrameworkElement words, params UIElement[] right)
        {
            var left = new DockPanel();
            Border circle = Circle(number);
            DockPanel.SetDock(circle, Dock.Left);
            left.Children.Add(circle); left.Children.Add(words);
            DockPanel d = Wide(left, right);
            d.Margin = new Thickness(0, 0, 8, 10);
            return d;
        }
        // What belongs to a step but needs the full width, lined up with the text of the step.
        public static T Under<T>(T content) where T : FrameworkElement { Thickness m = content.Margin; content.Margin = new Thickness(40, 0, 8, Math.Max(m.Bottom, 2)); return content; }
        public static Border StepBar(bool bottom, params UIElement[] parts) { var s = new StackPanel(); foreach (UIElement p in parts) s.Children.Add(p); return Bar(s, bottom); }

        public static ScrollViewer Scroll(UIElement content, double padding = 22) { return new ScrollViewer { Content = content, Padding = new Thickness(padding, 16, padding, 16), VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }; }

        // Top and bottom keep their size, the middle takes the rest.
        public static DockPanel Frame(UIElement top, UIElement middle, UIElement bottom = null, UIElement right = null)
        {
            var d = new DockPanel();
            if (top != null) { DockPanel.SetDock(top, Dock.Top); d.Children.Add(top); }
            if (bottom != null) { DockPanel.SetDock(bottom, Dock.Bottom); d.Children.Add(bottom); }
            if (right != null) { DockPanel.SetDock(right, Dock.Right); d.Children.Add(right); }
            d.Children.Add(middle);
            return d;
        }
        public static Border Bar(UIElement content, bool bottom = false) { return new Border { Child = content, Padding = new Thickness(22, 12, 14, 4), BorderBrush = Line, BorderThickness = bottom ? new Thickness(0, 1, 0, 0) : new Thickness(0, 0, 0, 1) }; }

        // Columns are "Header|Property|width". A property named Selected becomes a check box.
        public static ListView Table(string name, params string[] columns)
        {
            var view = new GridView();
            foreach (string c in columns)
            {
                string[] p = c.Split('|');
                var column = new GridViewColumn { Header = p[0], Width = double.Parse(p[2]) };
                if (p[1] == "Selected")
                {
                    var box = new FrameworkElementFactory(typeof(CheckBox));
                    box.SetBinding(CheckBox.IsCheckedProperty, new Binding("Selected"));
                    column.CellTemplate = new DataTemplate { VisualTree = box };
                }
                else
                {
                    var text = new FrameworkElementFactory(typeof(TextBlock));
                    text.SetBinding(TextBlock.TextProperty, new Binding(p[1]));
                    text.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
                    text.SetBinding(FrameworkElement.ToolTipProperty, new Binding(p[1]));
                    text.SetValue(ToolTipService.InitialShowDelayProperty, 900);
                    column.CellTemplate = new DataTemplate { VisualTree = text };
                    column.SetValue(SortBy, p[1]);
                }
                view.Columns.Add(column);
            }
            var list = new ListView { View = view, Margin = new Thickness(14, 0, 4, 0) };
            AutomationProperties.SetName(list, name);
            list.AddHandler(GridViewColumnHeader.ClickEvent, new RoutedEventHandler((s, e) =>
            {
                var header = e.OriginalSource as GridViewColumnHeader;
                var by = header == null || header.Column == null ? null : (string)header.Column.GetValue(SortBy);
                if (by == null || list.ItemsSource == null) return;
                if (by == "SizeText") by = "Size";
                ICollectionView v = CollectionViewSource.GetDefaultView(list.ItemsSource);
                bool down = v.SortDescriptions.Any(d => d.PropertyName == by && d.Direction == ListSortDirection.Ascending);
                v.SortDescriptions.Clear();
                v.SortDescriptions.Add(new SortDescription(by, down ? ListSortDirection.Descending : ListSortDirection.Ascending));
            }));
            return list;
        }
        static readonly DependencyProperty SortBy = DependencyProperty.RegisterAttached("SortBy", typeof(string), typeof(Ui));

        // Runs on double click or Enter on a row.
        public static ListView OnOpen<T>(this ListView list, Action<T> open) where T : class
        {
            list.MouseDoubleClick += (s, e) => { if (ItemsControl.ContainerFromElement(list, (DependencyObject)e.OriginalSource) != null && list.SelectedItem is T) open((T)list.SelectedItem); };
            list.KeyDown += (s, e) => { if (e.Key == Key.Enter && list.SelectedItem is T) { open((T)list.SelectedItem); e.Handled = true; } };
            return list;
        }

        public static T OnDrop<T>(this T target, Action<string[]> drop) where T : UIElement
        {
            target.AllowDrop = true;
            target.DragOver += (s, e) => { e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; };
            target.Drop += (s, e) =>
            {
                var files = e.Data.GetData(DataFormats.FileDrop) as string[];
                e.Handled = true;
                if (files != null) target.Dispatcher.BeginInvoke(new Action(() => drop(files)));      // let the drag finish first
            };
            return target;
        }

        // Tells the history when another tab is opened. Lists inside a tab raise the same event, so those are left out.
        public static void OnTab(TabControl tabs) { tabs.SelectionChanged += (s, e) => { if (e.OriginalSource == tabs) Shell.Moved(); }; }

        public static void Menu(FrameworkElement at, params object[] entries)
        {
            var m = new ContextMenu { PlacementTarget = at, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
            for (int i = 0; i < entries.Length; i += 2)
            {
                var action = (Action)entries[i + 1];
                var item = new MenuItem { Header = entries[i] };
                item.Click += (s, e) => action();
                m.Items.Add(item);
            }
            m.IsOpen = true;
        }

        public static BitmapSource Picture(byte[] data)
        {
            if (data == null || data.Length < 8) return null;
            try
            {
                var b = new BitmapImage();
                b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.StreamSource = new MemoryStream(data); b.EndInit(); b.Freeze();
                return b;
            }
            catch (Exception e) { if (e is NotSupportedException || e is IOException || e is FileFormatException || e is ArgumentException || e is System.Runtime.InteropServices.COMException || e is OverflowException) return null; throw; }
        }
        public static BitmapSource Picture(System.Drawing.Image image)
        {
            if (image == null) return null;
            var m = new MemoryStream();
            image.Save(m, System.Drawing.Imaging.ImageFormat.Png);
            return Picture(m.ToArray());
        }

        public static Border PictureFrame(Image image, double width, double height) { image.Stretch = Stretch.Uniform; return new Border { Child = image, Width = width, Height = height, CornerRadius = new CornerRadius(8), Background = Field, Padding = new Thickness(4), HorizontalAlignment = HorizontalAlignment.Left }; }

        // ---- questions ----

        public static string OpenFile(string title, string filter = "All files|*.*") { return OpenFiles(title, filter, false).FirstOrDefault(); }
        public static string[] OpenFiles(string title, string filter = "All files|*.*", bool many = true)
        {
            var d = new Microsoft.Win32.OpenFileDialog { Title = title, Filter = filter, Multiselect = many };
            return d.ShowDialog(Shell.Window) == true ? d.FileNames : new string[0];
        }
        public static string SaveFile(string title, string name, string filter = "All files|*.*")
        {
            var d = new Microsoft.Win32.SaveFileDialog { Title = title, FileName = name, Filter = filter };
            return d.ShowDialog(Shell.Window) == true ? d.FileName : null;
        }
        public static string Folder(string title, string start = "")
        {
            return AvatarGallery.FolderPicker.Show(Shell.Window, title, start);
        }

        public static bool Confirm(string title, string text, string yes) { return Dialog(title, Text(text), yes); }

        public static bool Dialog(string title, UIElement content, string ok, Func<string> problem = null, double width = 480, bool cancel = true)
        {
            var w = new Window
            {
                Title = title, Owner = Shell.Window, Width = width, SizeToContent = SizeToContent.Height, MaxHeight = 780, WindowStartupLocation = WindowStartupLocation.CenterOwner, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false,
                Background = Shell.Window.Background, Foreground = Shell.Window.Foreground, FontFamily = Shell.Window.FontFamily, FontSize = 13, UseLayoutRounding = true, Resources = Shell.Window.Resources
            };
            Shell.DarkTitle(w);
            TextBlock error = Text("");
            error.Foreground = Problem;
            Button yes = Button(ok, () => { string p = problem == null ? null : problem(); if (p != null) error.Text = p; else w.DialogResult = true; }, true);
            yes.IsDefault = true;
            Button no = Button("Cancel", () => { });
            no.IsCancel = true;
            if (!cancel) { no.Visibility = Visibility.Collapsed; w.KeyDown += (s, e) => { if (e.Key == Key.Escape) w.Close(); }; }
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            no.Margin = new Thickness(0, 0, 8, 0);
            buttons.Children.Add(no); buttons.Children.Add(yes);
            w.Content = Frame(null, new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = content, Padding = new Thickness(22, 20, 22, 6), Focusable = false }, new Border { Background = Panel, Padding = new Thickness(22, 12, 22, 12), Child = Wide(error, buttons) });
            return w.ShowDialog() == true;
        }

        public static string Ask(string title, string label, string value = "", Func<string, string> problem = null)
        {
            TextBox b = Box(label, "", double.NaN, value);
            b.Loaded += (s, e) => { b.Focus(); b.SelectAll(); };
            return Dialog(title, Stack(Labeled(label, b)), "OK", () => problem == null ? null : problem(b.Text)) ? b.Text : null;
        }

        public static string HexProblem(string s, int length) { return s.Length == length && s.All(Uri.IsHexDigit) ? null : "Enter " + length + " characters, 0-9 and A-F."; }
    }
}
