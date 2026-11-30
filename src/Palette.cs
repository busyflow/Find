using System;
using System.Windows.Media;
using Microsoft.Win32;

namespace SearchBrowser
{
    // Exact 1:1 color tokens from oriel-ref/src/shared/tokens.css & driceroland/Search Design.swift
    public static class Palette
    {
        public static bool IsDark { get; private set; }

        // Solid tokens (tokens.css:8-20, 152-164)
        public static SolidColorBrush Ground { get; private set; }
        public static SolidColorBrush Frame { get; private set; }
        public static SolidColorBrush Ink { get; private set; }
        public static SolidColorBrush Muted { get; private set; }
        public static SolidColorBrush Faint { get; private set; }
        public static SolidColorBrush Hairline { get; private set; }
        public static SolidColorBrush Wash { get; private set; }
        public static SolidColorBrush Hover { get; private set; }
        public static SolidColorBrush Safe { get; private set; }
        public static SolidColorBrush Unsafe { get; private set; }
        public static SolidColorBrush CardSurface { get; private set; }
        public static SolidColorBrush OverlayScrim { get; private set; }

        // Translucent .on-frame tokens (tokens.css:185-204)
        public static SolidColorBrush FrameWash { get; private set; }
        public static SolidColorBrush FrameHover { get; private set; }
        public static SolidColorBrush FrameTile { get; private set; }
        public static SolidColorBrush FramePinLive { get; private set; }
        public static SolidColorBrush FrameMuted { get; private set; }
        public static SolidColorBrush FrameFaint { get; private set; }

        // Ink alpha & UI surface tokens (tokens.css:34-46, menus.css:5-25, app.css:94-109)
        public static SolidColorBrush InkHoverText { get; private set; }
        public static SolidColorBrush InkMarkBg { get; private set; }
        public static SolidColorBrush InkCloseDisc { get; private set; }
        public static SolidColorBrush InkGhostEdge { get; private set; }
        public static SolidColorBrush InkPickedOutline { get; private set; }
        public static SolidColorBrush CardEdge { get; private set; }
        public static SolidColorBrush MenuBg { get; private set; }
        public static SolidColorBrush MenuBorder { get; private set; }
        public static SolidColorBrush MenuHot { get; private set; }
        public static SolidColorBrush MenuSep { get; private set; }
        public static SolidColorBrush MenuSecondary { get; private set; }
        public static SolidColorBrush CloseHoverBg { get; private set; }
        public static SolidColorBrush CloseHoverFg { get; private set; }
        public static SolidColorBrush UnreadRed { get; private set; }
        public static SolidColorBrush RestingLight { get; private set; }
        public static SolidColorBrush TrafficClose { get; private set; }
        public static SolidColorBrush TrafficMin { get; private set; }
        public static SolidColorBrush TrafficMax { get; private set; }
        public static SolidColorBrush TrafficCloseEdge { get; private set; }
        public static SolidColorBrush TrafficMinEdge { get; private set; }
        public static SolidColorBrush TrafficMaxEdge { get; private set; }
        public static SolidColorBrush TrafficGlyph { get; private set; }

        public static void ResolveTheme()
        {
            string mode = Store.Prefs != null ? Store.Prefs.Appearance : "System";
            if (string.Equals(mode, "Dark", StringComparison.OrdinalIgnoreCase))
                IsDark = true;
            else if (string.Equals(mode, "Light", StringComparison.OrdinalIgnoreCase))
                IsDark = false;
            else
                IsDark = IsWindowsInDarkMode();

            UnreadRed = Freeze(Color.FromRgb(237, 61, 54)); // #ED3D36
            TrafficClose = Freeze(Color.FromRgb(255, 95, 87));      // #FF5F57
            TrafficMin = Freeze(Color.FromRgb(254, 188, 46));       // #FEBC2E
            TrafficMax = Freeze(Color.FromRgb(40, 200, 64));        // #28C840
            TrafficCloseEdge = Freeze(Color.FromArgb(40, 0, 0, 0));
            TrafficMinEdge = Freeze(Color.FromArgb(40, 0, 0, 0));
            TrafficMaxEdge = Freeze(Color.FromArgb(40, 0, 0, 0));
            TrafficGlyph = Freeze(Color.FromArgb(168, 0, 0, 0));
            RestingLight = IsDark
                ? Freeze(Color.FromRgb(77, 77, 77))                 // Design.swift NS.resting dark 0.30
                : Freeze(Color.FromRgb(204, 204, 204));             // Design.swift NS.resting light 0.80

            if (IsDark)
            {
                // Exact dark tokens (tokens.css:152-204)
                Ground = Freeze(Color.FromRgb(28, 28, 28));          // #1C1C1C
                Frame = Freeze(Color.FromRgb(19, 19, 19));           // #131313
                Ink = Freeze(Color.FromRgb(237, 237, 237));          // #EDEDED
                Muted = Freeze(Color.FromRgb(148, 148, 148));        // #949494
                Faint = Freeze(Color.FromRgb(82, 82, 82));           // #525252
                Hairline = Freeze(Color.FromRgb(51, 51, 51));        // #333333
                Wash = Freeze(Color.FromRgb(45, 45, 45));            // #2D2D2D
                Hover = Freeze(Color.FromRgb(38, 38, 38));           // #262626
                Safe = Freeze(Color.FromRgb(74, 222, 128));          // #4ADE80
                Unsafe = Freeze(Color.FromRgb(250, 191, 36));        // #FABF24
                CardSurface = Ground;                                // #1C1C1C
                OverlayScrim = Freeze(Color.FromArgb(189, 28, 28, 28)); // 74%

                FrameWash = Freeze(Color.FromArgb(22, 255, 255, 255));    // .0865
                FrameHover = Freeze(Color.FromArgb(15, 255, 255, 255));   // .0595
                FrameTile = Freeze(Color.FromArgb(11, 255, 255, 255));    // .0432
                FramePinLive = Freeze(Color.FromArgb(32, 255, 255, 255)); // .1243
                FrameMuted = Freeze(Color.FromArgb(139, 255, 255, 255));  // .5459
                FrameFaint = Freeze(Color.FromArgb(68, 255, 255, 255));   // .2649

                InkHoverText = Freeze(Color.FromArgb(179, 237, 237, 237));    // .70
                InkMarkBg = Freeze(Color.FromArgb(15, 237, 237, 237));        // .06
                InkCloseDisc = Freeze(Color.FromArgb(18, 237, 237, 237));     // .07
                InkGhostEdge = Freeze(Color.FromArgb(41, 237, 237, 237));     // .16
                InkPickedOutline = Freeze(Color.FromArgb(89, 237, 237, 237)); // .35
                CardEdge = Freeze(Color.FromArgb(20, 255, 255, 255));         // .08

                MenuBg = Freeze(Color.FromArgb(247, 40, 40, 40));             // rgba(40,40,40,.97)
                MenuBorder = Freeze(Color.FromArgb(46, 255, 255, 255));       // .18
                MenuHot = Freeze(Color.FromArgb(23, 255, 255, 255));          // .09
                MenuSep = Freeze(Color.FromArgb(31, 255, 255, 255));          // .12
                MenuSecondary = Freeze(Color.FromArgb(140, 255, 255, 255));   // .55
                CloseHoverBg = Freeze(Color.FromArgb(51, 232, 72, 56));       // .20
                CloseHoverFg = Freeze(Color.FromRgb(255, 107, 90));           // #FF6B5A
            }
            else
            {
                // Porcelain Daylight light tokens — crisp, luminous, high-contrast in bright sunlight
                Ground = Freeze(Color.FromRgb(252, 252, 253));       // #FCFCFD (porcelain white)
                Frame = Freeze(Color.FromRgb(236, 238, 242));        // #ECEEF2 (crisp pearl frame)
                Ink = Freeze(Color.FromRgb(24, 26, 31));             // #181A1F (rich graphite ink)
                Muted = Freeze(Color.FromRgb(82, 88, 102));          // #525866 (clear slate muted)
                Faint = Freeze(Color.FromRgb(122, 130, 145));        // #7A8291 (readable sleeping/subtle)
                Hairline = Freeze(Color.FromRgb(212, 216, 224));     // #D4D8E0 (crisp outlines & rules)
                Wash = Freeze(Color.FromRgb(228, 231, 237));         // #E4E7ED (tactile pills & tiles)
                Hover = Freeze(Color.FromRgb(234, 237, 242));        // #EAEDF2
                Safe = Freeze(Color.FromRgb(18, 128, 61));           // #12803D
                Unsafe = Freeze(Color.FromRgb(181, 84, 10));         // #B5540A
                CardSurface = Ground;                                // #FCFCFD
                OverlayScrim = Freeze(Color.FromArgb(196, 244, 246, 249)); // 77%

                FrameWash = Freeze(Color.FromArgb(26, 24, 26, 31));    // .10 active tab pill
                FrameHover = Freeze(Color.FromArgb(17, 24, 26, 31));   // .067 hover
                FrameTile = Freeze(Color.FromArgb(19, 24, 26, 31));    // .075 pinned tile
                FramePinLive = Freeze(Color.FromArgb(36, 24, 26, 31)); // .14 active pinned tile
                FrameMuted = Freeze(Color.FromArgb(184, 24, 26, 31));  // .72 clear chrome icons & labels
                FrameFaint = Freeze(Color.FromArgb(156, 24, 26, 31));  // .61 clearly legible sleeping tabs

                InkHoverText = Freeze(Color.FromArgb(204, 24, 26, 31));    // .80
                InkMarkBg = Freeze(Color.FromArgb(20, 24, 26, 31));        // .08
                InkCloseDisc = Freeze(Color.FromArgb(26, 24, 26, 31));     // .10
                InkGhostEdge = Freeze(Color.FromArgb(56, 24, 26, 31));     // .22
                InkPickedOutline = Freeze(Color.FromArgb(108, 24, 26, 31));// .42
                CardEdge = Freeze(Color.FromArgb(36, 24, 26, 31));         // .14 crisp card border

                MenuBg = Freeze(Color.FromArgb(250, 250, 251, 253));       // rgba(250,251,253,.98)
                MenuBorder = Freeze(Color.FromArgb(66, 24, 26, 31));       // .26
                MenuHot = Freeze(Color.FromArgb(22, 24, 26, 31));          // .086
                MenuSep = Freeze(Color.FromArgb(36, 24, 26, 31));          // .14
                MenuSecondary = Freeze(Color.FromArgb(153, 24, 26, 31));   // .60
                CloseHoverBg = Freeze(Color.FromArgb(36, 196, 43, 28));    // .14
                CloseHoverFg = Freeze(Color.FromRgb(196, 43, 28));         // #C42B1C
            }
        }

        public static bool IsWindowsInDarkMode()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("AppsUseLightTheme");
                        if (val is int) return ((int)val) == 0;
                    }
                }
            }
            catch { }
            return false;
        }

        private static SolidColorBrush Freeze(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }
    }
}
