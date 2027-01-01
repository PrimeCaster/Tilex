using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Tilex
{
    public class WindowInfo
    {
        public IntPtr Handle { get; set; }
        public int ProcessId { get; set; }
        public string ProcessName { get; set; }
        public string Title { get; set; }
        public string ExecutablePath { get; set; }

        public WindowInfo()
        {
            ProcessName = "";
            Title = "";
            ExecutablePath = "";
        }

        public string DisplayText
        {
            get
            {
                string t = Title;
                if (t.Length > 52) t = t.Substring(0, 49) + "...";
                return string.Format("{0}  —  {1}", ProcessName, t);
            }
        }
    }

    public struct PixelRect
    {
        public int X;
        public int Y;
        public int Width;
        public int Height;

        public PixelRect(int x, int y, int width, int height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }
    }

    public static class Win32
    {
        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        public const int SW_SHOWNORMAL = 1;
        public const int SW_MAXIMIZE = 3;
        public const int SW_SHOWMAXIMIZED = 3;
        public const int SW_SHOW = 5;
        public const int SW_RESTORE = 9;
        public const int WM_SYSCOMMAND = 0x0112;
        public const int SC_MAXIMIZE = 0xF030;
        public const uint SMTO_ABORTIFHUNG = 0x0002;
        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public static readonly IntPtr HWND_TOP = IntPtr.Zero;
        public static readonly IntPtr HWND_BOTTOM = new IntPtr(1);
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
        public const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;
        public const int DWMWA_CLOAKED = 14;
        public const int WM_HOTKEY = 0x0312;
        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_NOREPEAT = 0x4000;

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsZoomed(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [StructLayout(LayoutKind.Sequential)]
        public struct WINDOWPLACEMENT
        {
            public int length;
            public int flags;
            public int showCmd;
            public POINT ptMinPosition;
            public POINT ptMaxPosition;
            public RECT rcNormalPosition;
        }

        [DllImport("user32.dll")]
        public static extern bool GetWindowPlacement(IntPtr hWnd, ref WINDOWPLACEMENT lpwndpl);

        [DllImport("user32.dll")]
        public static extern bool SetWindowPlacement(IntPtr hWnd, ref WINDOWPLACEMENT lpwndpl);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SendMessageTimeout(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam, uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool ShowWindowAsync(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern IntPtr GetAncestor(IntPtr hwnd, uint gaFlags);

        public const uint GA_ROOT = 2;
        public const uint SWP_HIDEWINDOW = 0x0080;

        [DllImport("user32.dll")]
        public static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("dwmapi.dll")]
        public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);

        [DllImport("dwmapi.dll")]
        public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

        [DllImport("user32.dll")]
        public static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

        [DllImport("kernel32.dll")]
        public static extern uint GetCurrentThreadId();

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint processAccess, bool bInheritHandle, int processId);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool QueryFullProcessImageName(IntPtr hProcess, uint dwFlags, StringBuilder lpExeName, ref uint lpdwSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        private const uint GW_OWNER = 4;

        private static readonly HashSet<string> IgnoredClassesOrProcs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "TextInputHost",
            "ApplicationFrameWindow",
            "ShellExperienceHost",
            "SearchHost",
            "StartMenuExperienceHost"
        };

        public static string GetWindowTitle(IntPtr hWnd)
        {
            int len = GetWindowTextLength(hWnd);
            if (len <= 0) return "";
            StringBuilder sb = new StringBuilder(len + 1);
            GetWindowText(hWnd, sb, sb.Capacity);
            return sb.ToString();
        }

        public static string TryGetProcessPath(int pid)
        {
            IntPtr hProc = IntPtr.Zero;
            try
            {
                hProc = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
                if (hProc == IntPtr.Zero) return "";
                StringBuilder sb = new StringBuilder(1024);
                uint size = (uint)sb.Capacity;
                if (QueryFullProcessImageName(hProc, 0, sb, ref size))
                {
                    return sb.ToString();
                }
            }
            catch
            {
            }
            finally
            {
                if (hProc != IntPtr.Zero) CloseHandle(hProc);
            }
            return "";
        }

        public static bool IsWindowCloaked(IntPtr hWnd)
        {
            int cloaked = 0;
            int hr = DwmGetWindowAttribute(hWnd, DWMWA_CLOAKED, out cloaked, Marshal.SizeOf(typeof(int)));
            return hr == 0 && cloaked != 0;
        }

        public static List<WindowInfo> GetOpenWindows(int excludePid)
        {
            List<WindowInfo> result = new List<WindowInfo>();
            EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                if (!IsWindowVisible(hWnd)) return true;
                if (IsWindowCloaked(hWnd)) return true;

                int exStyle = GetWindowLong(hWnd, GWL_EXSTYLE);
                if ((exStyle & WS_EX_TOOLWINDOW) != 0) return true;

                if (GetWindow(hWnd, GW_OWNER) != IntPtr.Zero) return true;

                string title = GetWindowTitle(hWnd);
                if (string.IsNullOrWhiteSpace(title)) return true;

                uint pidRaw = 0;
                GetWindowThreadProcessId(hWnd, out pidRaw);
                int pid = (int)pidRaw;
                if (pid == excludePid) return true;

                string procName = "";
                try
                {
                    Process p = Process.GetProcessById(pid);
                    procName = p.ProcessName;
                }
                catch
                {
                    return true;
                }

                if (IgnoredClassesOrProcs.Contains(procName)) return true;
                if (string.Equals(procName, "explorer", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(title, "Program Manager", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                WindowInfo info = new WindowInfo();
                info.Handle = hWnd;
                info.ProcessId = pid;
                info.ProcessName = procName;
                info.Title = title;
                info.ExecutablePath = TryGetProcessPath(pid);
                result.Add(info);
                return true;
            }, IntPtr.Zero);

            result.Sort(delegate(WindowInfo a, WindowInfo b)
            {
                int cmp = string.Compare(a.ProcessName, b.ProcessName, StringComparison.OrdinalIgnoreCase);
                if (cmp != 0) return cmp;
                return string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase);
            });
            return result;
        }

        /// <summary>
        /// Raises a single window cleanly above unrelated apps without leaving it stuck topmost.
        /// </summary>
        public static void BringWindowToFront(IntPtr hWnd, bool activate)
        {
            if (hWnd == IntPtr.Zero || !IsWindow(hWnd)) return;
            uint flags = SWP_NOMOVE | SWP_NOSIZE | SWP_SHOWWINDOW;
            if (!activate) flags |= SWP_NOACTIVATE;

            SetWindowPos(hWnd, HWND_TOPMOST, 0, 0, 0, 0, flags);
            SetWindowPos(hWnd, HWND_NOTOPMOST, 0, 0, 0, 0, flags);
            SetWindowPos(hWnd, HWND_TOP, 0, 0, 0, 0, flags);

            if (activate)
            {
                ForceForeground(hWnd);
            }
        }

        /// <summary>
        /// Pushes a window (such as Tilex itself after Apply Layout) to the bottom of the Z-order
        /// so it never sits over the newly tiled split workspace.
        /// </summary>
        public static void SendWindowToBack(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero || !IsWindow(hWnd)) return;
            SetWindowPos(hWnd, HWND_BOTTOM, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }

        /// <summary>
        /// Atomically raises all managed split windows together above any unrelated apps
        /// (Explorer, browsers, Task Manager, etc.) using a 2-pass TOPMOST -> NOTOPMOST block lift,
        /// leaving activeTarget (or handles[0]) focused on top and all windows non-topmost afterward.
        /// </summary>
        public static void BringGroupToFront(List<IntPtr> handles, IntPtr activeTarget)
        {
            if (handles == null || handles.Count == 0) return;

            List<IntPtr> valid = new List<IntPtr>();
            for (int i = 0; i < handles.Count; i++)
            {
                IntPtr h = handles[i];
                if (h != IntPtr.Zero && IsWindow(h) && !IsIconic(h) && !valid.Contains(h))
                {
                    valid.Add(h);
                }
            }
            if (valid.Count == 0) return;

            IntPtr focusHwnd = (activeTarget != IntPtr.Zero && valid.Contains(activeTarget)) ? activeTarget : valid[0];
            // Order: focusHwnd goes last so it sits highest within the split group
            List<IntPtr> ordered = new List<IntPtr>();
            for (int i = 0; i < valid.Count; i++)
            {
                if (valid[i] != focusHwnd) ordered.Add(valid[i]);
            }
            ordered.Add(focusHwnd);

            uint bgFlags = SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW;

            // Pass 1: Lift every window in the split group into the topmost band as one block
            for (int i = 0; i < ordered.Count; i++)
            {
                SetWindowPos(ordered[i], HWND_TOPMOST, 0, 0, 0, 0, bgFlags);
            }
            // Pass 2: Return all of them to normal (non-topmost) right at the top of normal Z-order
            for (int i = 0; i < ordered.Count; i++)
            {
                SetWindowPos(ordered[i], HWND_NOTOPMOST, 0, 0, 0, 0, bgFlags);
            }
            // Pass 3: Re-assert focusHwnd on top and activate it cleanly
            SetWindowPos(focusHwnd, HWND_TOP, 0, 0, 0, 0, bgFlags);
            ForceForeground(focusHwnd);
        }

        public static void BringGroupToFront(List<IntPtr> handles)
        {
            BringGroupToFront(handles, IntPtr.Zero);
        }

        private static void ForceForeground(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero || !IsWindow(hWnd)) return;
            IntPtr fg = GetForegroundWindow();
            if (fg == hWnd) return;

            uint dummy;
            uint fgThread = (fg != IntPtr.Zero) ? GetWindowThreadProcessId(fg, out dummy) : 0;
            uint curThread = GetCurrentThreadId();
            bool attached = false;
            try
            {
                if (fgThread != 0 && fgThread != curThread)
                {
                    attached = AttachThreadInput(curThread, fgThread, true);
                }
                SetForegroundWindow(hWnd);
            }
            catch { }
            finally
            {
                if (attached)
                {
                    try { AttachThreadInput(curThread, fgThread, false); } catch { }
                }
            }
        }

        public static bool MaximizeWindow(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero || !IsWindow(hWnd)) return false;

            // 1. If minimized (e.g. Chrome/Firefox minimized to taskbar), restore first so
            //    Chromium/Gecko process the transition cleanly before maximizing.
            if (IsIconic(hWnd))
            {
                ShowWindow(hWnd, SW_RESTORE);
                int wMin = 0;
                while (IsIconic(hWnd) && wMin < 450)
                {
                    System.Threading.Thread.Sleep(25);
                    wMin += 25;
                }
            }

            if (IsZoomed(hWnd)) return true;

            // 2. Primary maximize call
            ShowWindow(hWnd, SW_MAXIMIZE);
            int waited = 0;
            while (!IsZoomed(hWnd) && waited < 400)
            {
                System.Threading.Thread.Sleep(25);
                waited += 25;
            }
            if (IsZoomed(hWnd)) return true;

            // 3. Fallback: send WM_SYSCOMMAND SC_MAXIMIZE (same handler as clicking the titlebar button)
            IntPtr msgResult;
            SendMessageTimeout(hWnd, WM_SYSCOMMAND, new IntPtr(SC_MAXIMIZE), IntPtr.Zero, SMTO_ABORTIFHUNG, 500, out msgResult);
            waited = 0;
            while (!IsZoomed(hWnd) && waited < 350)
            {
                System.Threading.Thread.Sleep(25);
                waited += 25;
            }
            if (IsZoomed(hWnd)) return true;

            // 4. Final fallback: SetWindowPlacement to SW_SHOWMAXIMIZED
            WINDOWPLACEMENT wp = new WINDOWPLACEMENT();
            wp.length = Marshal.SizeOf(typeof(WINDOWPLACEMENT));
            if (GetWindowPlacement(hWnd, ref wp))
            {
                wp.showCmd = SW_SHOWMAXIMIZED;
                SetWindowPlacement(hWnd, ref wp);
                System.Threading.Thread.Sleep(120);
            }
            return IsZoomed(hWnd);
        }

        public static void EnsureRestored(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero || !IsWindow(hWnd)) return;
            if (!IsIconic(hWnd) && !IsZoomed(hWnd)) return;

            ShowWindow(hWnd, SW_RESTORE);
            int waited = 0;
            while ((IsIconic(hWnd) || IsZoomed(hWnd)) && waited < 450)
            {
                System.Threading.Thread.Sleep(25);
                waited += 25;
                if (waited == 150 && (IsIconic(hWnd) || IsZoomed(hWnd)))
                {
                    // Fallback for browsers/Electron apps that occasionally ignore first SW_RESTORE
                    ShowWindow(hWnd, SW_SHOWNORMAL);
                }
            }
        }

        /// <summary>
        /// Places a window so its visible DWM frame (excluding Windows 10 invisible shadow borders)
        /// aligns exactly with targetRect in physical screen pixels.
        /// </summary>
        public static void PlaceWindowExact(IntPtr hWnd, PixelRect target, bool restoreIfMaxOrMin)
        {
            if (hWnd == IntPtr.Zero || !IsWindow(hWnd)) return;

            if (restoreIfMaxOrMin)
            {
                EnsureRestored(hWnd);
            }

            // Measure border margins (difference between outer window rect and visible frame bounds)
            int padLeft, padTop, padRight, padBottom;
            GetFramePadding(hWnd, out padLeft, out padTop, out padRight, out padBottom);

            int adjX = target.X - padLeft;
            int adjY = target.Y - padTop;
            int adjW = target.Width + padLeft + padRight;
            int adjH = target.Height + padTop + padBottom;

            SetWindowPos(hWnd, IntPtr.Zero, adjX, adjY, adjW, adjH, SWP_NOZORDER | SWP_NOACTIVATE | SWP_SHOWWINDOW);

            // Verify placement for Chromium/Gecko windows that occasionally re-apply their own restored size
            System.Threading.Thread.Sleep(40);
            if (restoreIfMaxOrMin && (IsZoomed(hWnd) || IsIconic(hWnd)))
            {
                EnsureRestored(hWnd);
            }
            RECT actual;
            if (GetWindowRect(hWnd, out actual))
            {
                int aw = actual.Right - actual.Left;
                int ah = actual.Bottom - actual.Top;
                if (Math.Abs(actual.Left - adjX) > 12 || Math.Abs(actual.Top - adjY) > 12 ||
                    Math.Abs(aw - adjW) > 12 || Math.Abs(ah - adjH) > 12)
                {
                    GetFramePadding(hWnd, out padLeft, out padTop, out padRight, out padBottom);
                    adjX = target.X - padLeft;
                    adjY = target.Y - padTop;
                    adjW = target.Width + padLeft + padRight;
                    adjH = target.Height + padTop + padBottom;
                    SetWindowPos(hWnd, IntPtr.Zero, adjX, adjY, adjW, adjH, SWP_NOZORDER | SWP_NOACTIVATE | SWP_SHOWWINDOW);
                }
            }
        }

        public static void PlaceWindowFast(IntPtr hWnd, PixelRect target, int padLeft, int padTop, int padRight, int padBottom)
        {
            if (hWnd == IntPtr.Zero || !IsWindow(hWnd)) return;
            int adjX = target.X - padLeft;
            int adjY = target.Y - padTop;
            int adjW = target.Width + padLeft + padRight;
            int adjH = target.Height + padTop + padBottom;
            SetWindowPos(hWnd, IntPtr.Zero, adjX, adjY, adjW, adjH, SWP_NOZORDER | SWP_NOACTIVATE | SWP_SHOWWINDOW);
        }

        public static void GetFramePadding(IntPtr hWnd, out int padLeft, out int padTop, out int padRight, out int padBottom)
        {
            padLeft = 0; padTop = 0; padRight = 0; padBottom = 0;
            if (hWnd == IntPtr.Zero || !IsWindow(hWnd)) return;
            RECT winRect;
            RECT frameRect;
            if (GetWindowRect(hWnd, out winRect) &&
                DwmGetWindowAttribute(hWnd, DWMWA_EXTENDED_FRAME_BOUNDS, out frameRect, Marshal.SizeOf(typeof(RECT))) == 0)
            {
                int l = frameRect.Left - winRect.Left;
                int t = frameRect.Top - winRect.Top;
                int r = winRect.Right - frameRect.Right;
                int b = winRect.Bottom - frameRect.Bottom;
                if (l >= 0 && l <= 30) padLeft = l;
                if (t >= 0 && t <= 30) padTop = t;
                if (r >= 0 && r <= 30) padRight = r;
                if (b >= 0 && b <= 30) padBottom = b;
            }
        }

        public static bool LaunchExecutable(string exePath, string args, out string error)
        {
            error = "";
            if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath))
            {
                error = "Executable not found: " + exePath;
                return false;
            }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = exePath;
                psi.Arguments = args ?? "";
                psi.WorkingDirectory = Path.GetDirectoryName(exePath);
                psi.UseShellExecute = true;
                Process.Start(psi);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }
}
