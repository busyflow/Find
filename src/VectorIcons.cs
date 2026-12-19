using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace FindBrowser
{
    // Exact vector paths from oriel-ref/src/ui/sidebar/glyphs.tsx, ui/chrome/Buttons.tsx, and ui/lib/icons.tsx
    public static class VectorIcons
    {
        // Sidebar & Helm glyphs (glyphs.tsx:52-97, 16x16 viewBox)
        public const string BackPath = "M 10.2,2.6 L 4.8,8 L 10.2,13.4";
        public const string ForwardPath = "M 5.8,2.6 L 11.2,8 L 5.8,13.4";
        public const string ReloadPath = "M 13.2,8.4 A 5.2,5.2 0 1 1 11.5,4 M 12.2,1.6 L 12.2,4.7 L 9.1,4.7";
        public const string StopPath = "M 4.2,4.2 L 11.8,11.8 M 11.8,4.2 L 4.2,11.8";
        public const string PlusPath = "M 8,2.2 L 8,13.8 M 2.2,8 L 13.8,8";
        public const string CloseSmallPath = "M 4.4,4.4 L 11.6,11.6 M 11.6,4.4 L 4.4,11.6";
        public const string MinusSmallPath = "M 4,8 L 12,8";
        public const string SearchPath = "M 11.2,7 A 4.2,4.2 0 1 1 2.8,7 A 4.2,4.2 0 1 1 11.2,7 M 10.2,10.2 L 13.5,13.5";
        public const string SidebarPath = "M 4.5,3 L 11.5,3 C 12.6,3 13.5,3.9 13.5,5 L 13.5,11 C 13.5,12.1 12.6,13 11.5,13 L 4.5,13 C 3.4,13 2.5,12.1 2.5,11 L 2.5,5 C 2.5,3.9 3.4,3 4.5,3 Z M 6.3,3 L 6.3,13";
        public const string SplitPath = "M 4.5,3 L 11.5,3 C 12.6,3 13.5,3.9 13.5,5 L 13.5,11 C 13.5,12.1 12.6,13 11.5,13 L 4.5,13 C 3.4,13 2.5,12.1 2.5,11 L 2.5,5 C 2.5,3.9 3.4,3 4.5,3 Z M 8,3 L 8,13";
        public const string PuzzlePath = "M 6,2.8 A 1.4,1.4 0 0 1 8.8,2.8 L 8.8,3.8 L 11.4,3.8 L 11.4,6.4 L 12.4,6.4 A 1.4,1.4 0 0 1 12.4,9.2 L 11.4,9.2 L 11.4,12.4 L 8.6,12.4 L 8.6,11.4 A 1.4,1.4 0 0 0 5.8,11.4 L 5.8,12.4 L 2.6,12.4 L 2.6,9.2 L 3.6,9.2 A 1.4,1.4 0 0 0 3.6,6.4 L 2.6,6.4 L 2.6,3.8 L 6,3.8 Z";
        public const string ExtensionPath = PuzzlePath;
        public const string FolderPath = "M 2.5,5.2 C 2.5,4.3 3.2,3.6 4.1,3.6 L 6.8,3.6 L 8.2,5.1 L 11.9,5.1 C 12.8,5.1 13.5,5.8 13.5,6.7 L 13.5,11.2 C 13.5,12.1 12.8,12.8 11.9,12.8 L 4.1,12.8 C 3.2,12.8 2.5,12.1 2.5,11.2 Z";
        public const string BookmarkPath = "M 4.6,3.4 C 4.6,2.74 5.14,2.2 5.8,2.2 L 10.2,2.2 C 10.86,2.2 11.4,2.74 11.4,3.4 L 11.4,13.6 L 8,11.1 L 4.6,13.6 Z";
        public const string HomePath = "M 2.2,7.8 L 8,2.6 L 13.8,7.8 M 4,6.4 L 4,13.4 L 12,13.4 L 12,6.4 M 6.6,13.4 L 6.6,9.8 L 9.4,9.8 L 9.4,13.4";
        public const string EyeOffPath = "M 2.2,8 C 3.8,5 5.8,3.8 8,3.8 C 10.2,3.8 12.2,5 13.8,8 C 12.2,11 10.2,12.2 8,12.2 C 5.8,12.2 3.8,11 2.2,8 Z M 3,3 L 13,13";
        public const string DownloadsPath = "M 8,2.8 L 8,10.2 M 5,7.4 L 8,10.5 L 11,7.4 M 3,13 L 13,13";
        public const string PausePath = "M 5.6,3.4 L 5.6,12.6 M 10.4,3.4 L 10.4,12.6";
        public const string PlayPath = "M 5.2,3.4 L 12.6,8 L 5.2,12.6 Z";
        public const string FileDocPath = "M 4.2,2.4 L 9.4,2.4 L 12.2,5.2 L 12.2,13.6 L 4.2,13.6 Z M 9.2,2.4 L 9.2,5.4 L 12.2,5.4";
        public const string AlertPath = "M 8,2.6 L 13.8,13.2 L 2.2,13.2 Z M 8,6.6 L 8,9.8 M 8,11.4 L 8,11.6";
        public const string CopyLinkPath = "M 6.2,9.8 L 9.8,6.2 M 5.2,7.2 L 3.8,8.6 A 2.4,2.4 0 0 0 7.2,12 L 8.6,10.6 M 7.4,5.4 L 8.8,4 A 2.4,2.4 0 0 1 12.2,7.4 L 10.8,8.8";
        public const string TrashPath = "M 3,4.6 L 13,4.6 M 6,4.6 L 6,3 L 10,3 L 10,4.6 M 4.4,4.6 L 5,13.2 L 11,13.2 L 11.6,4.6 M 6.8,7 L 6.8,11 M 9.2,7 L 9.2,11";
        public const string ExternalOpenPath = "M 6.2,3.2 L 3.2,3.2 L 3.2,12.8 L 12.8,12.8 L 12.8,9.8 M 8.6,3.2 L 12.8,3.2 L 12.8,7.4 M 12.5,3.5 L 7.2,8.8";
        public const string ArrowDownSmallPath = "M 8,2.8 L 8,12.4 M 4.5,8.9 L 8,12.4 L 11.5,8.9";
        public const string ChevronUpPath = "M 3.6,10.2 L 8,5.8 L 12.4,10.2";
        public const string ChevronDownPath = "M 3.6,5.8 L 8,10.2 L 12.4,5.8";
        public const string CheckPath = "M 3.2,8.4 L 6.4,11.6 L 12.8,4.6";
        public const string MoreDotsPath = "M 4,8 A 0.9,0.9 0 1 1 2.2,8 A 0.9,0.9 0 1 1 4,8 M 8.9,8 A 0.9,0.9 0 1 1 7.1,8 A 0.9,0.9 0 1 1 8.9,8 M 13.8,8 A 0.9,0.9 0 1 1 12,8 A 0.9,0.9 0 1 1 13.8,8";
        public const string SlidersPath = "M 2.5,4.2 L 13.5,4.2 M 2.5,8 L 13.5,8 M 2.5,11.8 L 13.5,11.8 M 5.5,2.7 L 5.5,5.7 M 10.5,6.5 L 10.5,9.5 M 6.8,10.3 L 6.8,13.3";
        public const string TidyPath = "M 8,2.2 L 8,7.4 M 4.4,7.4 L 11.6,7.4 L 12.6,13.4 L 3.4,13.4 Z M 6.3,10.2 L 6.0,13.4 M 9.7,10.2 L 10.0,13.4";
        public const string SpeakerOnPath = "M 2.4,6.2 L 4.8,6.2 L 7.8,3.6 L 7.8,12.4 L 4.8,9.8 L 2.4,9.8 Z M 10.2,5.6 C 11.3,6.6 11.3,9.4 10.2,10.4 M 12.2,3.8 C 14.1,5.7 14.1,10.3 12.2,12.2";
        public const string SpeakerOffPath = "M 2.4,6.2 L 4.8,6.2 L 7.8,3.6 L 7.8,12.4 L 4.8,9.8 L 2.4,9.8 Z M 10.2,6 L 13.8,10 M 13.8,6 L 10.2,10";
        public const string MoonPath = "M 11.6,10.2 A 4.8,4.8 0 0 1 5.8,4.4 A 5.0,5.0 0 1 0 11.6,10.2 Z";
        public const string BoltPath = "M 9.1,2.2 L 3.9,8.8 L 8.0,8.8 L 6.9,13.8 L 12.1,7.2 L 8.0,7.2 Z";
        public const string PinSmallPath = "M 5.6,2.6 L 10.4,2.6 L 9.8,6.6 L 11.8,8.6 L 4.2,8.6 L 6.2,6.6 Z M 8,8.6 L 8,13.6";
        public const string GlobeSmallPath = "M 8,2.2 A 5.8,5.8 0 1 0 8,13.8 A 5.8,5.8 0 1 0 8,2.2 Z M 2.5,8 L 13.5,8 M 8,2.2 C 6.2,4.3 6.2,11.7 8,13.8 C 9.8,11.7 9.8,4.3 8,2.2";

        // Oriel Inline Caption Buttons (Buttons.tsx:20-25, 16x16 viewBox, shown at 12x12, sw=1.45)
        public const string WinMinimizePath = "M 2.6,8 L 13.4,8";
        public const string WinMaximizePath = "M 5.4,2.8 L 10.6,2.8 C 12,2.8 13.2,4 13.2,5.4 L 13.2,10.6 C 13.2,12 12,13.2 10.6,13.2 L 5.4,13.2 C 4,13.2 2.8,12 2.8,10.6 L 2.8,5.4 C 2.8,4 4,2.8 5.4,2.8 Z";
        public const string WinRestorePath = "M 4.6,5.2 L 8.6,5.2 C 9.8,5.2 10.8,6.2 10.8,7.4 L 10.8,11.4 C 10.8,12.6 9.8,13.6 8.6,13.6 L 4.6,13.6 C 3.4,13.6 2.4,12.6 2.4,11.4 L 2.4,7.4 C 2.4,6.2 3.4,5.2 4.6,5.2 Z M 5.2,5.2 L 5.2,4.8 C 5.2,3.6 6.2,2.6 7.4,2.6 L 11.4,2.6 C 12.6,2.6 13.6,3.6 13.6,4.8 L 13.6,8.8 C 13.6,10 12.6,11 11.4,11 L 10.8,11";
        public const string WinClosePath = "M 3.6,3.6 L 12.4,12.4 M 12.4,3.6 L 3.6,12.4";

        // All 24 Oriel Space Icons (16x16 viewBox, exact order & names)
        public static readonly string[] SpaceIconNames = new[]
        {
            "Work", "Office", "Desktop", "Laptop", "Code", "Terminal",
            "AI", "Thinking", "Ideas", "Games", "Leisure", "Café",
            "Music", "Film", "Art", "Photos", "Home", "Reading",
            "Studies", "Shopping", "Travel", "Sport", "Nature", "Personal"
        };

        public static string GetSpaceIconPath(string name)
        {
            switch (name ?? "Home")
            {
                case "Work": return "M 2.5,5.5 L 13.5,5.5 L 13.5,12.5 L 2.5,12.5 Z M 5.8,5.5 L 5.8,3.5 L 10.2,3.5 L 10.2,5.5 M 2.5,8.5 L 13.5,8.5";
                case "Office": return "M 3,13.5 L 3,3 L 9.5,3 L 9.5,13.5 M 9.5,6.5 L 13,6.5 L 13,13.5 M 2,13.5 L 14,13.5 M 5.2,5.5 L 5.2,6.5 M 7.3,5.5 L 7.3,6.5 M 5.2,8.5 L 5.2,9.5 M 7.3,8.5 L 7.3,9.5";
                case "Desktop": return "M 2.2,3.2 L 13.8,3.2 L 13.8,10.5 L 2.2,10.5 Z M 6,13.2 L 10,13.2 M 8,10.5 L 8,13.2";
                case "Laptop": return "M 3.2,4 L 12.8,4 L 12.8,10.5 L 3.2,10.5 Z M 1.6,12.5 L 14.4,12.5";
                case "Code": return "M 5.5,4.5 L 2,8 L 5.5,11.5 M 10.5,4.5 L 14,8 L 10.5,11.5 M 9,3.5 L 7,12.5";
                case "Terminal": return "M 2.2,3.2 L 13.8,3.2 L 13.8,12.8 L 2.2,12.8 Z M 4.8,6.2 L 7.2,8.2 L 4.8,10.2 M 8.2,10.2 L 11.2,10.2";
                case "AI": return "M 8,2 L 9.2,6.2 L 13.4,7.4 L 9.2,8.6 L 8,12.8 L 6.8,8.6 L 2.6,7.4 L 6.8,6.2 Z M 12.5,2.5 L 12.5,4.3 M 11.6,3.4 L 13.4,3.4";
                case "Thinking": return "M 8,13.5 L 8,11.5 C 10.8,11.5 12.8,9.6 12.8,7 C 12.8,4.4 10.6,2.5 8,2.5 C 5.4,2.5 3.2,4.4 3.2,7 C 3.2,8.6 4.1,10 5.5,10.8 L 5.5,13.5 M 6.2,6.5 A 1.2,1.2 0 1 1 8.6,6.5";
                case "Ideas": return "M 5.6,11.2 L 10.4,11.2 M 6.2,13.2 L 9.8,13.2 M 8,2.2 C 5.6,2.2 4,3.9 4,6.1 C 4,7.5 4.8,8.5 5.6,9.4 L 5.6,11.2 L 10.4,11.2 L 10.4,9.4 C 11.2,8.5 12,7.5 12,6.1 C 12,3.9 10.4,2.2 8,2.2 Z";
                case "Games": return "M 4.2,5.2 L 11.8,5.2 C 13,5.2 14,6.2 14,7.6 L 13.5,11.2 C 13.3,12.2 12.2,12.6 11.4,12 L 9.8,10.5 L 6.2,10.5 L 4.6,12 C 3.8,12.6 2.7,12.2 2.5,11.2 L 2,7.6 C 2,6.2 3,5.2 4.2,5.2 Z M 5.2,7.2 L 5.2,9.2 M 4.2,8.2 L 6.2,8.2 M 10.8,7.6 L 10.8,7.7 M 11.8,8.6 L 11.8,8.7";
                case "Leisure": return "M 8,2.5 C 4.5,2.5 2.2,5 2.2,7.5 L 13.8,7.5 C 13.8,5 11.5,2.5 8,2.5 Z M 8,7.5 L 8,13.2 M 5.5,13.2 L 10.5,13.2";
                case "Café": return "M 3,5.2 L 11,5.2 L 10.2,11.8 C 10.1,12.5 9.5,13 8.8,13 L 5.2,13 C 4.5,13 3.9,12.5 3.8,11.8 Z M 11,6.4 L 12.4,6.4 C 13.2,6.4 13.8,7 13.8,7.8 C 13.8,8.6 13.2,9.2 12.4,9.2 L 10.6,9.2 M 2.5,13.5 L 11.5,13.5";
                case "Music": return "M 6.2,11.6 L 6.2,4 L 12.6,2.8 L 12.6,10.4 M 4.6,11.6 A 1.6,1.6 0 1 0 6.2,11.6 M 11,10.4 A 1.6,1.6 0 1 0 12.6,10.4";
                case "Film": return "M 2.5,3.2 L 13.5,3.2 L 13.5,12.8 L 2.5,12.8 Z M 5.2,3.2 L 5.2,12.8 M 10.8,3.2 L 10.8,12.8 M 2.5,6.4 L 5.2,6.4 M 2.5,9.6 L 5.2,9.6 M 10.8,6.4 L 13.5,6.4 M 10.8,9.6 L 13.5,9.6";
                case "Art": return "M 8,2.2 C 4.6,2.2 2.2,4.8 2.2,8 C 2.2,11.2 4.8,13.6 8,13.6 C 9,13.6 9.6,13 9.6,12.2 C 9.6,11.6 9.2,11.2 9.2,10.8 C 9.2,10.2 9.7,9.8 10.4,9.8 L 11.4,9.8 C 12.8,9.8 13.8,8.8 13.8,7.4 C 13.8,4.4 11.2,2.2 8,2.2 Z M 5.5,6.5 L 5.5,6.6 M 8,5.2 L 8,5.3 M 10.5,6.5 L 10.5,6.6";
                case "Photos": return "M 2.2,5.2 L 5,5.2 L 6.2,3.4 L 9.8,3.4 L 11,5.2 L 13.8,5.2 L 13.8,12.6 L 2.2,12.6 Z M 8,6.8 A 2.2,2.2 0 1 0 8,11.2 A 2.2,2.2 0 1 0 8,6.8";
                case "Reading": return "M 8,4.2 C 6.6,3.2 4.4,3 2.4,3.6 L 2.4,12.2 C 4.4,11.6 6.6,11.8 8,12.8 C 9.4,11.8 11.6,11.6 13.6,12.2 L 13.6,3.6 C 11.6,3 9.4,3.2 8,4.2 Z M 8,4.2 L 8,12.8";
                case "Studies": return "M 1.8,6.5 L 8,3.4 L 14.2,6.5 L 8,9.6 Z M 4.2,7.8 L 4.2,11.2 C 5.4,12.2 6.8,12.6 8,12.6 C 9.2,12.6 10.6,12.2 11.8,11.2 L 11.8,7.8 M 13.8,6.8 L 13.8,10.8";
                case "Shopping": return "M 2,3.2 L 3.8,3.2 L 5.2,10.2 L 12.2,10.2 L 13.6,5.2 L 4.4,5.2 M 6,12.8 A 0.8,0.8 0 1 0 6,12.9 M 11.4,12.8 A 0.8,0.8 0 1 0 11.4,12.9";
                case "Travel": return "M 13.6,2.4 L 9.2,13.6 L 7.6,8.8 L 2.4,7.2 Z M 7.6,8.8 L 13.6,2.4";
                case "Sport": return "M 2.6,6.2 L 2.6,9.8 M 4.4,5 L 4.4,11 M 11.6,5 L 11.6,11 M 13.4,6.2 L 13.4,9.8 M 4.4,8 L 11.6,8";
                case "Nature": return "M 13.2,2.8 C 7.5,2.8 3.2,6 3.2,11.5 L 3.2,13.2 L 4.8,13.2 C 10.4,13.2 13.2,9 13.2,2.8 Z M 3.2,13.2 L 9.5,6.8";
                case "Personal": return "M 8,13.2 L 3.4,8.6 C 2,7.2 2,4.8 3.5,3.5 C 4.9,2.4 6.9,2.8 8,4.3 C 9.1,2.8 11.1,2.4 12.5,3.5 C 14,4.8 14,7.2 12.6,8.6 Z";
                default: return HomePath;
            }
        }

        public static UIElement Draw(string pathData, Brush stroke, double size = 12, double strokeThickness = 1.45)
        {
            var path = new Path
            {
                Data = Geometry.Parse(pathData),
                Stroke = stroke,
                StrokeThickness = strokeThickness,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Stretch = Stretch.None,
                Width = 16,
                Height = 16
            };

            return new Viewbox
            {
                Width = size,
                Height = size,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Child = path
            };
        }

        public static UIElement DrawFilled(string pathData, Brush fill, double size = 12)
        {
            var path = new Path
            {
                Data = Geometry.Parse(pathData),
                Fill = fill,
                Stroke = fill,
                StrokeThickness = 1.1,
                StrokeLineJoin = PenLineJoin.Round,
                Stretch = Stretch.None,
                Width = 16,
                Height = 16
            };

            return new Viewbox
            {
                Width = size,
                Height = size,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Child = path
            };
        }

        // Crisp native vector brand icons for popular sites (zero network delay, works offline & in dark/light mode)
        public static UIElement TryDrawBrandIcon(string url, double size)
        {
            if (string.IsNullOrWhiteSpace(url)) return null;
            string host = Address.DisplayHost(url);
            if (string.IsNullOrEmpty(host)) return null;
            host = host.ToLowerInvariant();

            // 1. YouTube Music
            if (host == "music.youtube.com")
            {
                var c = new Canvas { Width = 16, Height = 16 };
                c.Children.Add(new Ellipse { Width = 14, Height = 14, Fill = new SolidColorBrush(Color.FromRgb(0xFF, 0x00, 0x00)), Margin = new Thickness(1) });
                c.Children.Add(new Ellipse { Width = 8.4, Height = 8.4, Stroke = Brushes.White, StrokeThickness = 1.0, Margin = new Thickness(3.8) });
                c.Children.Add(new Path { Data = Geometry.Parse("M 6.8,5.8 L 10.6,8 L 6.8,10.2 Z"), Fill = Brushes.White });
                return new Viewbox { Width = size, Height = size, Child = c };
            }
            // 2. YouTube
            if (host == "youtube.com" || host.EndsWith(".youtube.com") || host == "youtu.be")
            {
                var c = new Canvas { Width = 16, Height = 16 };
                c.Children.Add(new Path { Data = Geometry.Parse("M 1.4,5.2 C 1.4,3.8 2.4,3.0 3.8,3.0 L 12.2,3.0 C 13.6,3.0 14.6,3.8 14.6,5.2 L 14.6,10.8 C 14.6,12.2 13.6,13.0 12.2,13.0 L 3.8,13.0 C 2.4,13.0 1.4,12.2 1.4,10.8 Z"), Fill = new SolidColorBrush(Color.FromRgb(0xFF, 0x00, 0x00)) });
                c.Children.Add(new Path { Data = Geometry.Parse("M 6.5,5.6 L 10.8,8.0 L 6.5,10.4 Z"), Fill = Brushes.White });
                return new Viewbox { Width = size, Height = size, Child = c };
            }
            // 3. Spotify
            if (host == "spotify.com" || host.EndsWith(".spotify.com"))
            {
                var c = new Canvas { Width = 16, Height = 16 };
                c.Children.Add(new Ellipse { Width = 14, Height = 14, Fill = new SolidColorBrush(Color.FromRgb(0x1D, 0xB9, 0x54)), Margin = new Thickness(1) });
                c.Children.Add(new Path { Data = Geometry.Parse("M 4.4,6.4 Q 8.2,5.3 11.8,6.8 M 4.9,8.7 Q 8.1,7.8 11.1,9.0 M 5.5,10.9 Q 8.0,10.2 10.4,11.2"), Stroke = new SolidColorBrush(Color.FromRgb(0x12, 0x12, 0x12)), StrokeThickness = 1.25, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
                return new Viewbox { Width = size, Height = size, Child = c };
            }
            // 4. Gmail
            if (host == "mail.google.com")
            {
                var c = new Canvas { Width = 16, Height = 16 };
                c.Children.Add(new Path { Data = Geometry.Parse("M 2.2,4.2 L 13.8,4.2 L 13.8,12.2 L 2.2,12.2 Z"), Fill = Brushes.White });
                c.Children.Add(new Path { Data = Geometry.Parse("M 2.2,12.2 L 2.2,4.6 L 8,8.8 L 13.8,4.6 L 13.8,12.2"), Stroke = new SolidColorBrush(Color.FromRgb(0xEA, 0x43, 0x35)), StrokeThickness = 2.0, StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
                return new Viewbox { Width = size, Height = size, Child = c };
            }
            // 5. Google Calendar
            if (host == "calendar.google.com")
            {
                var c = new Canvas { Width = 16, Height = 16 };
                c.Children.Add(new Path { Data = Geometry.Parse("M 2.5,3.2 C 2.5,2.5 3.1,2 3.8,2 L 12.2,2 C 12.9,2 13.5,2.5 13.5,3.2 L 13.5,12.8 C 13.5,13.5 12.9,14 12.2,14 L 3.8,14 C 3.1,14 2.5,13.5 2.5,12.8 Z"), Fill = new SolidColorBrush(Color.FromRgb(0x42, 0x85, 0xF4)) });
                c.Children.Add(new Path { Data = Geometry.Parse("M 4.5,5.5 L 11.5,5.5 L 11.5,11.8 L 4.5,11.8 Z"), Fill = Brushes.White });
                var tb = new TextBlock { Text = "31", FontSize = 5.4, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0x42, 0x85, 0xF4)) };
                Canvas.SetLeft(tb, 5.2); Canvas.SetTop(tb, 5.3);
                c.Children.Add(tb);
                return new Viewbox { Width = size, Height = size, Child = c };
            }
            // 6. Google Docs
            if (host == "docs.google.com")
            {
                var c = new Canvas { Width = 16, Height = 16 };
                c.Children.Add(new Path { Data = Geometry.Parse("M 3.4,1.8 L 9.8,1.8 L 12.8,4.8 L 12.8,14.2 L 3.4,14.2 Z"), Fill = new SolidColorBrush(Color.FromRgb(0x42, 0x85, 0xF4)) });
                c.Children.Add(new Path { Data = Geometry.Parse("M 5.4,7.4 L 10.6,7.4 M 5.4,9.6 L 10.6,9.6 M 5.4,11.8 L 8.8,11.8"), Stroke = Brushes.White, StrokeThickness = 1.2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
                return new Viewbox { Width = size, Height = size, Child = c };
            }
            // 7. GitHub
            if (host == "github.com" || host.EndsWith(".github.com"))
            {
                var c = new Canvas { Width = 16, Height = 16 };
                c.Children.Add(new Path { Data = Geometry.Parse("M 8,1.5 C 4.4,1.5 1.5,4.4 1.5,8 C 1.5,10.9 3.4,13.3 6,14.2 C 6.3,14.2 6.4,14 6.4,13.8 L 6.4,12.5 C 4.6,12.9 4.2,11.7 4.2,11.7 C 3.9,11 3.5,10.8 3.5,10.8 C 2.9,10.4 3.5,10.4 3.5,10.4 C 4.2,10.4 4.5,11.1 4.5,11.1 C 5.1,12.1 6.1,11.8 6.5,11.6 C 6.6,11.2 6.7,10.9 6.9,10.7 C 5.4,10.5 3.9,10 3.9,7.5 C 3.9,6.8 4.2,6.2 4.6,5.8 C 4.5,5.6 4.3,4.9 4.7,4 C 4.7,4 5.2,3.8 6.4,4.6 C 6.9,4.5 7.5,4.4 8,4.4 C 8.5,4.4 9.1,4.5 9.6,4.6 C 10.8,3.8 11.3,4 11.3,4 C 11.7,4.9 11.5,5.6 11.4,5.8 C 11.8,6.2 12.1,6.8 12.1,7.5 C 12.1,10 10.6,10.5 9.1,10.7 C 9.3,10.9 9.5,11.3 9.5,11.9 L 9.5,13.8 C 9.5,14 9.6,14.2 10,14.2 C 12.6,13.3 14.5,10.9 14.5,8 C 14.5,4.4 11.6,1.5 8,1.5 Z"), Fill = Palette.Ink });
                return new Viewbox { Width = size, Height = size, Child = c };
            }
            // 8. Google
            if (host == "google.com" || host.EndsWith(".google.com"))
            {
                var c = new Canvas { Width = 16, Height = 16 };
                c.Children.Add(new Path { Data = Geometry.Parse("M 13.6,8.2 C 13.6,7.8 13.6,7.4 13.5,7.0 L 8,7.0 L 8,9.3 L 11.2,9.3 C 11.0,10.1 10.5,10.8 9.8,11.2 L 9.8,12.8 L 11.9,12.8 C 13.0,11.7 13.6,10.1 13.6,8.2 Z"), Fill = new SolidColorBrush(Color.FromRgb(0x42, 0x85, 0xF4)) });
                c.Children.Add(new Path { Data = Geometry.Parse("M 8,14 C 9.6,14 10.9,13.5 11.9,12.8 L 9.8,11.2 C 9.3,11.5 8.7,11.7 8,11.7 C 6.6,11.7 5.4,10.8 5.0,9.5 L 2.9,9.5 L 2.9,11.1 C 3.9,13.0 5.8,14 8,14 Z"), Fill = new SolidColorBrush(Color.FromRgb(0x34, 0xA8, 0x53)) });
                c.Children.Add(new Path { Data = Geometry.Parse("M 5.0,9.5 C 4.9,9.1 4.8,8.6 4.8,8 C 4.8,7.4 4.9,6.9 5.0,6.5 L 5.0,4.9 L 2.9,4.9 C 2.3,5.9 2.0,6.9 2.0,8 C 2.0,9.1 2.3,10.1 2.9,11.1 Z"), Fill = new SolidColorBrush(Color.FromRgb(0xFB, 0xBC, 0x05)) });
                c.Children.Add(new Path { Data = Geometry.Parse("M 8,4.3 C 8.9,4.3 9.7,4.6 10.3,5.2 L 12.0,3.5 C 10.9,2.5 9.6,2.0 8,2.0 C 5.8,2.0 3.9,3.0 2.9,4.9 L 5.0,6.5 C 5.4,5.2 6.6,4.3 8,4.3 Z"), Fill = new SolidColorBrush(Color.FromRgb(0xEA, 0x43, 0x35)) });
                return new Viewbox { Width = size, Height = size, Child = c };
            }
            return null;
        }
    }
}
