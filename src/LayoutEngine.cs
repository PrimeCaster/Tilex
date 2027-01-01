using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Tilex
{
    public struct SeamHandleDef
    {
        public string Id;           // "V", "V2", "H", "C"
        public PixelRect Bounds;
        public bool Vertical;
        public bool Horizontal;
    }

    public class ManagedSlot
    {
        public int Index { get; set; }
        public IntPtr Handle { get; set; }
        public string Label { get; set; }
        public string ProcessName { get; set; }
        public int PadLeft { get; set; }
        public int PadTop { get; set; }
        public int PadRight { get; set; }
        public int PadBottom { get; set; }
    }

    public static class LayoutEngine
    {
        public const double MinRatio = 0.15;
        public const double MaxRatio = 0.85;
        public const int SeamThickness = 8;
        public const int CenterSize = 26;

        public static double Clamp(double v, double lo, double hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }

        public static PixelRect GetWorkingArea(int monitorIndex)
        {
            Screen[] screens = Screen.AllScreens;
            if (screens == null || screens.Length == 0)
            {
                return new PixelRect(0, 0, 1920, 1040);
            }
            if (monitorIndex < 0 || monitorIndex >= screens.Length)
            {
                monitorIndex = 0;
            }
            System.Drawing.Rectangle wa = screens[monitorIndex].WorkingArea;
            return new PixelRect(wa.X, wa.Y, wa.Width, wa.Height);
        }

        public static List<PixelRect> ComputeSlotRects(LayoutMode mode, PixelRect wa, double splitX, double splitX2, double splitY, int gap)
        {
            List<PixelRect> rects = new List<PixelRect>();
            if (gap < 0) gap = 0;
            if (gap > 32) gap = 32;

            double sx = Clamp(splitX, MinRatio, MaxRatio);
            double sy = Clamp(splitY, MinRatio, MaxRatio);
            double sx2 = Clamp(splitX2, sx + 0.12, 0.90);

            int halfGap = gap / 2;
            int splitPxX = wa.X + (int)Math.Round(wa.Width * sx);
            int splitPxX2 = wa.X + (int)Math.Round(wa.Width * sx2);
            int splitPxY = wa.Y + (int)Math.Round(wa.Height * sy);

            switch (mode)
            {
                case LayoutMode.TwoVertical:
                    rects.Add(new PixelRect(wa.X, wa.Y, (splitPxX - halfGap) - wa.X, wa.Height));
                    rects.Add(new PixelRect(splitPxX + (gap - halfGap), wa.Y, (wa.X + wa.Width) - (splitPxX + (gap - halfGap)), wa.Height));
                    break;

                case LayoutMode.TwoHorizontal:
                    rects.Add(new PixelRect(wa.X, wa.Y, wa.Width, (splitPxY - halfGap) - wa.Y));
                    rects.Add(new PixelRect(wa.X, splitPxY + (gap - halfGap), wa.Width, (wa.Y + wa.Height) - (splitPxY + (gap - halfGap))));
                    break;

                case LayoutMode.ThreeLeftMain:
                    int rightX = splitPxX + (gap - halfGap);
                    int rightW = (wa.X + wa.Width) - rightX;
                    rects.Add(new PixelRect(wa.X, wa.Y, (splitPxX - halfGap) - wa.X, wa.Height));
                    rects.Add(new PixelRect(rightX, wa.Y, rightW, (splitPxY - halfGap) - wa.Y));
                    rects.Add(new PixelRect(rightX, splitPxY + (gap - halfGap), rightW, (wa.Y + wa.Height) - (splitPxY + (gap - halfGap))));
                    break;

                case LayoutMode.ThreeTopMain:
                    int botY = splitPxY + (gap - halfGap);
                    int botH = (wa.Y + wa.Height) - botY;
                    rects.Add(new PixelRect(wa.X, wa.Y, wa.Width, (splitPxY - halfGap) - wa.Y));
                    rects.Add(new PixelRect(wa.X, botY, (splitPxX - halfGap) - wa.X, botH));
                    rects.Add(new PixelRect(splitPxX + (gap - halfGap), botY, (wa.X + wa.Width) - (splitPxX + (gap - halfGap)), botH));
                    break;

                case LayoutMode.ThreeColumns:
                    int col2X = splitPxX + (gap - halfGap);
                    int col3X = splitPxX2 + (gap - halfGap);
                    rects.Add(new PixelRect(wa.X, wa.Y, (splitPxX - halfGap) - wa.X, wa.Height));
                    rects.Add(new PixelRect(col2X, wa.Y, (splitPxX2 - halfGap) - col2X, wa.Height));
                    rects.Add(new PixelRect(col3X, wa.Y, (wa.X + wa.Width) - col3X, wa.Height));
                    break;

                case LayoutMode.FourGrid:
                default:
                    int rx = splitPxX + (gap - halfGap);
                    int rw = (wa.X + wa.Width) - rx;
                    int lw = (splitPxX - halfGap) - wa.X;
                    int th = (splitPxY - halfGap) - wa.Y;
                    int by = splitPxY + (gap - halfGap);
                    int bh = (wa.Y + wa.Height) - by;
                    rects.Add(new PixelRect(wa.X, wa.Y, lw, th));
                    rects.Add(new PixelRect(rx, wa.Y, rw, th));
                    rects.Add(new PixelRect(wa.X, by, lw, bh));
                    rects.Add(new PixelRect(rx, by, rw, bh));
                    break;
            }
            return rects;
        }

        public static List<SeamHandleDef> ComputeSeams(LayoutMode mode, PixelRect wa, double splitX, double splitX2, double splitY)
        {
            List<SeamHandleDef> seams = new List<SeamHandleDef>();
            double sx = Clamp(splitX, MinRatio, MaxRatio);
            double sy = Clamp(splitY, MinRatio, MaxRatio);
            double sx2 = Clamp(splitX2, sx + 0.12, 0.90);

            int px = wa.X + (int)Math.Round(wa.Width * sx);
            int px2 = wa.X + (int)Math.Round(wa.Width * sx2);
            int py = wa.Y + (int)Math.Round(wa.Height * sy);
            int t = SeamThickness;
            int ht = t / 2;
            int cs = CenterSize;
            int hcs = cs / 2;

            switch (mode)
            {
                case LayoutMode.TwoVertical:
                    seams.Add(MakeSeam("V", px - ht, wa.Y, t, wa.Height, true, false));
                    break;

                case LayoutMode.TwoHorizontal:
                    seams.Add(MakeSeam("H", wa.X, py - ht, wa.Width, t, false, true));
                    break;

                case LayoutMode.ThreeLeftMain:
                    seams.Add(MakeSeam("V", px - ht, wa.Y, t, wa.Height, true, false));
                    seams.Add(MakeSeam("H", px + ht, py - ht, (wa.X + wa.Width) - (px + ht), t, false, true));
                    break;

                case LayoutMode.ThreeTopMain:
                    seams.Add(MakeSeam("H", wa.X, py - ht, wa.Width, t, false, true));
                    seams.Add(MakeSeam("V", px - ht, py + ht, t, (wa.Y + wa.Height) - (py + ht), true, false));
                    break;

                case LayoutMode.ThreeColumns:
                    seams.Add(MakeSeam("V", px - ht, wa.Y, t, wa.Height, true, false));
                    seams.Add(MakeSeam("V2", px2 - ht, wa.Y, t, wa.Height, true, false));
                    break;

                case LayoutMode.FourGrid:
                default:
                    seams.Add(MakeSeam("V", px - ht, wa.Y, t, wa.Height, true, false));
                    seams.Add(MakeSeam("H", wa.X, py - ht, wa.Width, t, false, true));
                    seams.Add(MakeSeam("C", px - hcs, py - hcs, cs, cs, true, true));
                    break;
            }
            return seams;
        }

        private static SeamHandleDef MakeSeam(string id, int x, int y, int w, int h, bool vert, bool horiz)
        {
            SeamHandleDef d = new SeamHandleDef();
            d.Id = id;
            d.Bounds = new PixelRect(x, y, w, h);
            d.Vertical = vert;
            d.Horizontal = horiz;
            return d;
        }

        public static WindowInfo FindMatchingWindow(SlotConfig slot, List<WindowInfo> openWindows, HashSet<IntPtr> alreadyUsed)
        {
            if (slot == null || string.IsNullOrWhiteSpace(slot.ProcessName)) return null;

            // Exact process + title match first
            if (!string.IsNullOrWhiteSpace(slot.TitleContains))
            {
                for (int i = 0; i < openWindows.Count; i++)
                {
                    WindowInfo w = openWindows[i];
                    if (alreadyUsed.Contains(w.Handle)) continue;
                    if (string.Equals(w.ProcessName, slot.ProcessName, StringComparison.OrdinalIgnoreCase) &&
                        w.Title.IndexOf(slot.TitleContains, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return w;
                    }
                }
            }

            // Exact process name match
            for (int i = 0; i < openWindows.Count; i++)
            {
                WindowInfo w = openWindows[i];
                if (alreadyUsed.Contains(w.Handle)) continue;
                if (string.Equals(w.ProcessName, slot.ProcessName, StringComparison.OrdinalIgnoreCase))
                {
                    return w;
                }
            }

            // Partial process name match fallback
            for (int i = 0; i < openWindows.Count; i++)
            {
                WindowInfo w = openWindows[i];
                if (alreadyUsed.Contains(w.Handle)) continue;
                if (w.ProcessName.IndexOf(slot.ProcessName, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return w;
                }
            }
            return null;
        }
    }
}
