using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Tilex
{
    public class SeamBarForm : Form
    {
        public string SeamId { get; set; }
        public bool DragX { get; set; }
        public bool DragY { get; set; }

        private DividerOverlay _owner;
        private bool _dragging;
        private Color _idleColor = Color.FromArgb(203, 213, 225);
        private Color _hoverColor = Color.FromArgb(0, 112, 255);
        private Color _dragColor = Color.FromArgb(37, 99, 235);
        private bool _isCenter;
        private bool _hovered;

        public SeamBarForm(DividerOverlay owner, SeamHandleDef def)
        {
            _owner = owner;
            SeamId = def.Id;
            DragX = def.Vertical;
            DragY = def.Horizontal;
            _isCenter = (def.Id == "C");

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            BackColor = _isCenter ? Color.FromArgb(248, 251, 255) : _idleColor;
            Opacity = _isCenter ? 0.94 : 0.45;

            if (_isCenter)
            {
                Cursor = Cursors.SizeAll;
                ApplyCircularRegion();
            }
            else if (DragX)
            {
                Cursor = Cursors.SizeWE;
            }
            else
            {
                Cursor = Cursors.SizeNS;
            }

            SetBoundsExact(def.Bounds);

            MouseEnter += OnBarEnter;
            MouseLeave += OnBarLeave;
            MouseDown += OnBarDown;
            MouseMove += OnBarMove;
            MouseUp += OnBarUp;
            DoubleClick += OnBarDoubleClick;
            Paint += OnBarPaint;
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        public void SetBoundsExact(PixelRect r)
        {
            Win32.SetWindowPos(Handle, new IntPtr(-1), r.X, r.Y, Math.Max(4, r.Width), Math.Max(4, r.Height), Win32.SWP_NOACTIVATE);
        }

        public void ShowNoActivate()
        {
            Win32.SetWindowPos(Handle, new IntPtr(-1), Left, Top, Math.Max(4, Width), Math.Max(4, Height), Win32.SWP_NOACTIVATE | Win32.SWP_SHOWWINDOW);
        }

        public void HideBar()
        {
            Win32.SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, Win32.SWP_NOZORDER | Win32.SWP_NOACTIVATE | Win32.SWP_HIDEWINDOW | 0x0001 | 0x0002);
        }

        private void ApplyCircularRegion()
        {
            System.Drawing.Drawing2D.GraphicsPath gp = new System.Drawing.Drawing2D.GraphicsPath();
            gp.AddEllipse(0, 0, Math.Max(4, Width), Math.Max(4, Height));
            Region = new Region(gp);
        }

        private void OnBarPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            if (_isCenter)
            {
                Color ringCol = (_hovered || _dragging) ? Color.FromArgb(255, 255, 255) : Color.FromArgb(0, 112, 255);
                using (Pen ring = new Pen(ringCol, 1.8f))
                {
                    g.DrawEllipse(ring, 1, 1, Width - 3, Height - 3);
                }
                Color plusCol = (_hovered || _dragging) ? Color.FromArgb(255, 255, 255) : Color.FromArgb(0, 112, 255);
                using (Pen pen = new Pen(plusCol, 2f))
                {
                    pen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                    pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                    int cx = Width / 2;
                    int cy = Height / 2;
                    g.DrawLine(pen, cx - 5, cy, cx + 5, cy);
                    g.DrawLine(pen, cx, cy - 5, cx, cy + 5);
                }
                return;
            }

            if (_hovered || _dragging)
            {
                using (SolidBrush grip = new SolidBrush(Color.FromArgb(240, 248, 255)))
                {
                    if (DragX)
                    {
                        int gy = Math.Max(0, (Height - 64) / 2);
                        g.FillRectangle(grip, (Width - 4) / 2, gy, 4, Math.Min(64, Height));
                    }
                    else
                    {
                        int gx = Math.Max(0, (Width - 64) / 2);
                        g.FillRectangle(grip, gx, (Height - 4) / 2, Math.Min(64, Width), 4);
                    }
                }
            }
        }

        private void OnBarEnter(object sender, EventArgs e)
        {
            _hovered = true;
            if (!_dragging)
            {
                BackColor = _hoverColor;
                Opacity = _isCenter ? 0.96 : 0.88;
                Invalidate();
            }
        }

        private void OnBarLeave(object sender, EventArgs e)
        {
            _hovered = false;
            if (!_dragging)
            {
                BackColor = _isCenter ? Color.FromArgb(248, 251, 255) : _idleColor;
                Opacity = _isCenter ? 0.94 : 0.45;
                Invalidate();
            }
        }

        private void OnBarDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            _dragging = true;
            Capture = true;
            BackColor = _dragColor;
            Opacity = 0.95;
            Invalidate();
            _owner.BeginDrag();
        }

        private void OnBarMove(object sender, MouseEventArgs e)
        {
            if (!_dragging) return;
            Win32.POINT pt;
            if (Win32.GetCursorPos(out pt))
            {
                _owner.UpdateDrag(SeamId, DragX, DragY, pt.X, pt.Y);
            }
        }

        private void OnBarUp(object sender, MouseEventArgs e)
        {
            if (!_dragging) return;
            _dragging = false;
            Capture = false;
            BackColor = _isCenter ? Color.FromArgb(248, 251, 255) : _idleColor;
            Opacity = _isCenter ? 0.94 : 0.45;
            Invalidate();
            _owner.EndDrag();
        }

        private void OnBarDoubleClick(object sender, EventArgs e)
        {
            _owner.ResetAxisEqual(SeamId);
        }
    }

    public class DividerOverlay
    {
        private List<SeamBarForm> _bars = new List<SeamBarForm>();
        private List<ManagedSlot> _slots = new List<ManagedSlot>();
        private LayoutMode _mode;
        private PixelRect _workingArea;
        private double _splitX;
        private double _splitX2;
        private double _splitY;
        private int _gap;
        private bool _visible;
        private bool _barsShown;
        private bool _draggingAny;
        private bool _wasSplitFocused;
        private bool _keepGroupTogether = true;
        private IntPtr _ownerHwnd;
        private Timer _focusTimer;
        private int _lastApplyTick;

        public Action<double, double, double> OnRatiosChanged;
        public Action OnDragEnded;

        public DividerOverlay()
        {
            _focusTimer = new Timer();
            _focusTimer.Interval = 100;
            _focusTimer.Tick += delegate { SyncVisibilityToForeground(); };
        }

        public void SetOwnerWindow(IntPtr hwnd)
        {
            _ownerHwnd = hwnd;
        }

        public void SetKeepGroupTogether(bool enabled)
        {
            _keepGroupTogether = enabled;
        }

        public void NotifyGroupJustRaised()
        {
            _wasSplitFocused = true;
        }

        public bool IsVisible
        {
            get { return _visible; }
        }

        public void Configure(LayoutMode mode, PixelRect workingArea, double splitX, double splitX2, double splitY, int gap, List<ManagedSlot> slots)
        {
            _mode = mode;
            _workingArea = workingArea;
            _splitX = splitX;
            _splitX2 = splitX2;
            _splitY = splitY;
            _gap = gap;
            _slots = slots ?? new List<ManagedSlot>();

            if (_visible)
            {
                RebuildBars();
                SyncVisibilityToForeground();
            }
        }

        public void UpdateRatiosOnly(double splitX, double splitX2, double splitY)
        {
            _splitX = splitX;
            _splitX2 = splitX2;
            _splitY = splitY;
            if (_visible)
            {
                RepositionBars();
            }
        }

        public void Show()
        {
            _visible = true;
            RebuildBars();
            _focusTimer.Start();
            SyncVisibilityToForeground();
        }

        public void Hide()
        {
            _visible = false;
            _barsShown = false;
            if (_focusTimer != null) _focusTimer.Stop();
            DestroyBars();
        }

        public void Dispose()
        {
            Hide();
            if (_focusTimer != null)
            {
                _focusTimer.Dispose();
                _focusTimer = null;
            }
        }

        private void SyncVisibilityToForeground()
        {
            if (!_visible || _bars.Count == 0) return;
            if (_draggingAny)
            {
                SetBarsShown(true);
                return;
            }

            // If no managed windows are assigned (e.g., user clicked Show Dividers before applying),
            // only display the seams while Tilex itself is focused.
            bool hasLiveSlot = false;
            bool anySlotRestored = false;
            for (int i = 0; i < _slots.Count; i++)
            {
                IntPtr sh = _slots[i].Handle;
                if (sh != IntPtr.Zero && Win32.IsWindow(sh))
                {
                    hasLiveSlot = true;
                    if (!Win32.IsIconic(sh))
                    {
                        anySlotRestored = true;
                    }
                }
            }

            IntPtr fg = Win32.GetForegroundWindow();
            if (fg == IntPtr.Zero)
            {
                SetBarsShown(false);
                return;
            }

            IntPtr fgRoot = Win32.GetAncestor(fg, Win32.GA_ROOT);
            if (fgRoot == IntPtr.Zero) fgRoot = fg;

            bool isSplitFocused = false;
            bool focusedManagedSlot = false;
            IntPtr matchedSlotHwnd = IntPtr.Zero;
            if (_ownerHwnd != IntPtr.Zero && (fg == _ownerHwnd || fgRoot == _ownerHwnd))
            {
                isSplitFocused = true;
            }
            if (!isSplitFocused)
            {
                for (int i = 0; i < _bars.Count; i++)
                {
                    IntPtr bh = _bars[i].Handle;
                    if (fg == bh || fgRoot == bh)
                    {
                        isSplitFocused = true;
                        break;
                    }
                }
            }
            if (!isSplitFocused && hasLiveSlot && anySlotRestored)
            {
                IntPtr fgOwner = Win32.GetWindow(fgRoot, 4); // GW_OWNER (handles dialogs owned by tiled apps)
                for (int i = 0; i < _slots.Count; i++)
                {
                    IntPtr sh = _slots[i].Handle;
                    if (sh != IntPtr.Zero && (fg == sh || fgRoot == sh || fgOwner == sh))
                    {
                        isSplitFocused = true;
                        focusedManagedSlot = true;
                        matchedSlotHwnd = sh;
                        break;
                    }
                }
            }

            // When returning from an unrelated app into ANY split window, lift all sibling
            // split windows together so the unrelated app never stays covering the rest of the grid.
            if (_keepGroupTogether && focusedManagedSlot && !_wasSplitFocused && _slots.Count > 1)
            {
                List<IntPtr> group = new List<IntPtr>();
                for (int i = 0; i < _slots.Count; i++)
                {
                    IntPtr sh = _slots[i].Handle;
                    if (sh != IntPtr.Zero && Win32.IsWindow(sh) && !Win32.IsIconic(sh))
                    {
                        group.Add(sh);
                    }
                }
                if (group.Count > 1)
                {
                    Win32.BringGroupToFront(group, matchedSlotHwnd);
                    // Ensure seam bars stay above the freshly lifted split group
                    _barsShown = false;
                }
            }

            _wasSplitFocused = isSplitFocused;

            // Hide when user switches to any unrelated app or minimizes all tiled windows
            if (hasLiveSlot && !anySlotRestored && !(fg == _ownerHwnd || fgRoot == _ownerHwnd))
            {
                SetBarsShown(false);
                return;
            }
            SetBarsShown(isSplitFocused);
        }

        private void SetBarsShown(bool show)
        {
            if (show == _barsShown) return;
            _barsShown = show;
            for (int i = 0; i < _bars.Count; i++)
            {
                try
                {
                    if (show) _bars[i].ShowNoActivate();
                    else _bars[i].HideBar();
                }
                catch { }
            }
        }

        private void DestroyBars()
        {
            _barsShown = false;
            for (int i = 0; i < _bars.Count; i++)
            {
                try
                {
                    _bars[i].Close();
                    _bars[i].Dispose();
                }
                catch { }
            }
            _bars.Clear();
        }

        private void RebuildBars()
        {
            DestroyBars();
            List<SeamHandleDef> defs = LayoutEngine.ComputeSeams(_mode, _workingArea, _splitX, _splitX2, _splitY);
            for (int i = 0; i < defs.Count; i++)
            {
                SeamBarForm bar = new SeamBarForm(this, defs[i]);
                bar.Show();
                bar.SetBoundsExact(defs[i].Bounds);
                _bars.Add(bar);
            }
            _barsShown = (_bars.Count > 0);
        }

        private void RepositionBars()
        {
            List<SeamHandleDef> defs = LayoutEngine.ComputeSeams(_mode, _workingArea, _splitX, _splitX2, _splitY);
            if (defs.Count != _bars.Count)
            {
                RebuildBars();
                return;
            }
            for (int i = 0; i < defs.Count; i++)
            {
                _bars[i].SetBoundsExact(defs[i].Bounds);
            }
        }

        internal void BeginDrag()
        {
            _draggingAny = true;
            // Ensure any maximized/minimized managed window (e.g. Chrome/Firefox) is restored and refresh frame padding
            for (int i = 0; i < _slots.Count; i++)
            {
                ManagedSlot s = _slots[i];
                if (s.Handle != IntPtr.Zero && Win32.IsWindow(s.Handle))
                {
                    Win32.EnsureRestored(s.Handle);
                    int l, t, r, b;
                    Win32.GetFramePadding(s.Handle, out l, out t, out r, out b);
                    s.PadLeft = l; s.PadTop = t; s.PadRight = r; s.PadBottom = b;
                }
            }
        }

        internal void UpdateDrag(string seamId, bool dragX, bool dragY, int cursorX, int cursorY)
        {
            bool changed = false;
            if (dragX && _workingArea.Width > 0)
            {
                double rx = (cursorX - _workingArea.X) / (double)_workingArea.Width;
                if (seamId == "V2")
                {
                    rx = LayoutEngine.Clamp(rx, _splitX + 0.12, 0.90);
                    if (Math.Abs(rx - _splitX2) > 0.001) { _splitX2 = rx; changed = true; }
                }
                else
                {
                    double maxX = (_mode == LayoutMode.ThreeColumns) ? (_splitX2 - 0.12) : LayoutEngine.MaxRatio;
                    rx = LayoutEngine.Clamp(rx, LayoutEngine.MinRatio, maxX);
                    if (Math.Abs(rx - _splitX) > 0.001) { _splitX = rx; changed = true; }
                }
            }
            if (dragY && _workingArea.Height > 0)
            {
                double ry = (cursorY - _workingArea.Y) / (double)_workingArea.Height;
                ry = LayoutEngine.Clamp(ry, LayoutEngine.MinRatio, LayoutEngine.MaxRatio);
                if (Math.Abs(ry - _splitY) > 0.001) { _splitY = ry; changed = true; }
            }

            if (!changed) return;

            RepositionBars();

            int now = Environment.TickCount;
            if (unchecked(now - _lastApplyTick) >= 16)
            {
                _lastApplyTick = now;
                ApplyManagedSlotsFast();
                if (OnRatiosChanged != null)
                {
                    OnRatiosChanged(_splitX, _splitX2, _splitY);
                }
            }
        }

        internal void EndDrag()
        {
            _draggingAny = false;
            ApplyManagedSlotsFast();
            RepositionBars();
            if (OnRatiosChanged != null) OnRatiosChanged(_splitX, _splitX2, _splitY);
            if (OnDragEnded != null) OnDragEnded();
        }

        internal void ResetAxisEqual(string seamId)
        {
            if (seamId == "V" || seamId == "V2" || seamId == "C")
            {
                _splitX = (_mode == LayoutMode.ThreeColumns) ? (1.0 / 3.0) : 0.5;
                _splitX2 = 2.0 / 3.0;
            }
            if (seamId == "H" || seamId == "C")
            {
                _splitY = 0.5;
            }
            ApplyManagedSlotsFast();
            RepositionBars();
            if (OnRatiosChanged != null) OnRatiosChanged(_splitX, _splitX2, _splitY);
            if (OnDragEnded != null) OnDragEnded();
        }

        private void ApplyManagedSlotsFast()
        {
            List<PixelRect> rects = LayoutEngine.ComputeSlotRects(_mode, _workingArea, _splitX, _splitX2, _splitY, _gap);
            for (int i = 0; i < _slots.Count; i++)
            {
                ManagedSlot s = _slots[i];
                if (s.Index < 0 || s.Index >= rects.Count) continue;
                if (s.Handle == IntPtr.Zero || !Win32.IsWindow(s.Handle)) continue;
                Win32.PlaceWindowFast(s.Handle, rects[s.Index], s.PadLeft, s.PadTop, s.PadRight, s.PadBottom);
            }
        }
    }
}
