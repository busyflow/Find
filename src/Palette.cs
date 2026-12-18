using System;
using System.Windows.Media;
using Microsoft.Win32;

namespace FindBrowser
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
        public static SolidColorBrush FolderCardBg { get; private set; }
        public static SolidColorBrush FolderCardBorder { get; private set; }
        public static SolidColorBrush FolderCardActiveRow { get; private set; }
        public static SolidColorBrush PinTileBg { get; private set; }
        public static SolidColorBrush PinTileBorder { get; private set; }
        public static SolidColorBrush SearchPillBg { get; private set; }
        public static SolidColorBrush SearchPillBorder { get; private set; }
        public static SolidColorBrush UpdateDot { get; private set; }
        public static SolidColorBrush UnreadDot { get; private set; }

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
            UpdateDot = Freeze(Color.FromRgb(245, 185, 66)); // #F5B942 warm amber indicator
            UnreadDot = Freeze(Color.FromArgb(210, 237, 237, 237));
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
                FrameMuted = Freeze(Color.FromArgb(148, 255, 255, 255));  // .58 crisp readable secondary
                FrameFaint = Freeze(Color.FromArgb(74, 255, 255, 255));   // .29
                FolderCardBg = Freeze(Color.FromArgb(12, 255, 255, 255)); // .047 subtle glass folder card
                FolderCardBorder = Freeze(Color.FromArgb(22, 255, 255, 255)); // .086 hairline card edge
                FolderCardActiveRow = Freeze(Color.FromArgb(28, 255, 255, 255)); // .11 elevated active row
                PinTileBg = Freeze(Color.FromArgb(14, 255, 255, 255));    // .055 translucent app tile
                PinTileBorder = Freeze(Color.FromArgb(18, 255, 255, 255)); // .07 soft tile edge
                SearchPillBg = Freeze(Color.FromArgb(16, 255, 255, 255)); // .063 subtle search pill
                SearchPillBorder = Freeze(Color.FromArgb(22, 255, 255, 255)); // .086 pill hairline
                UnreadDot = Freeze(Color.FromArgb(205, 255, 255, 255));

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
                // Cool Blue-Slate Daylight light tokens — crisp contrast & effortless sunlight legibility
                Ground = Freeze(Color.FromRgb(252, 252, 254));       // #FCFCFE (luminous porcelain)
                Frame = Freeze(Color.FromRgb(223, 228, 236));        // #DFE4EC (subtle cool blue-slate sidebar & top bar)
                Ink = Freeze(Color.FromRgb(20, 24, 31));             // #14181F (deep slate-graphite ink)
                Muted = Freeze(Color.FromRgb(74, 83, 99));           // #4A5363 (clear slate muted)
                Faint = Freeze(Color.FromRgb(100, 110, 128));        // #646E80 (clearly legible sleeping tabs)
                Hairline = Freeze(Color.FromRgb(195, 203, 216));     // #C3CBD8 (crisp visible outlines & rules)
                Wash = Freeze(Color.FromRgb(220, 226, 236));         // #DCE2EC (tactile pills, tiles & preview frames)
                Hover = Freeze(Color.FromRgb(228, 233, 241));        // #E4E9F1
                Safe = Freeze(Color.FromRgb(18, 128, 61));           // #12803D
                Unsafe = Freeze(Color.FromRgb(181, 84, 10));         // #B5540A
                CardSurface = Ground;                                // #FCFCFE
                OverlayScrim = Freeze(Color.FromArgb(196, 238, 242, 248)); // 77%

                FrameWash = Freeze(Color.FromArgb(30, 20, 24, 31));    // .12 active tab pill
                FrameHover = Freeze(Color.FromArgb(18, 20, 24, 31));   // .07 hover
                FrameTile = Freeze(Color.FromArgb(22, 20, 24, 31));    // .086 pinned tile
                FramePinLive = Freeze(Color.FromArgb(40, 20, 24, 31)); // .157 active pinned tile
                FrameMuted = Freeze(Color.FromArgb(196, 20, 24, 31));  // .77 crisp chrome icons & labels
                FrameFaint = Freeze(Color.FromArgb(166, 20, 24, 31));  // .65 clearly readable sleeping tabs
                FolderCardBg = Freeze(Color.FromArgb(118, 255, 255, 255)); // luminous frosted folder card
                FolderCardBorder = Freeze(Color.FromArgb(28, 20, 24, 31)); // .11 crisp hairline
                FolderCardActiveRow = Freeze(Color.FromArgb(215, 255, 255, 255)); // elevated active row
                PinTileBg = Freeze(Color.FromArgb(138, 255, 255, 255));    // crisp light app tile
                PinTileBorder = Freeze(Color.FromArgb(26, 20, 24, 31));    // .10 subtle tile edge
                SearchPillBg = Freeze(Color.FromArgb(158, 255, 255, 255)); // crisp search pill
                SearchPillBorder = Freeze(Color.FromArgb(30, 20, 24, 31)); // .12 hairline
                UnreadDot = Freeze(Color.FromArgb(180, 20, 24, 31));

                InkHoverText = Freeze(Color.FromArgb(212, 20, 24, 31));    // .83
                InkMarkBg = Freeze(Color.FromArgb(24, 20, 24, 31));        // .094
                InkCloseDisc = Freeze(Color.FromArgb(28, 20, 24, 31));     // .11
                InkGhostEdge = Freeze(Color.FromArgb(64, 20, 24, 31));     // .25
                InkPickedOutline = Freeze(Color.FromArgb(118, 20, 24, 31));// .46
                CardEdge = Freeze(Color.FromArgb(48, 20, 24, 31));         // .19 crisp card border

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
