using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CleanDesktop
{
    internal class EdgeTriggerForm : Form
    {
        private readonly Timer _hoverTimer;
        private EdgeSide _edge = EdgeSide.Right;
        private bool _showHint = true;
        private bool _hovered = false;

        public event EventHandler Triggered;

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOPMOST;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        public EdgeTriggerForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.FromArgb(205, 208, 218);
            Cursor = Cursors.Hand;
            DoubleBuffered = true;

            _hoverTimer = new Timer();
            _hoverTimer.Interval = 90;
            _hoverTimer.Tick += delegate
            {
                _hoverTimer.Stop();
                if (_hovered)
                {
                    FireTrigger();
                }
            };

            MouseEnter += delegate
            {
                _hovered = true;
                if (_showHint) Opacity = 0.72;
                _hoverTimer.Stop();
                _hoverTimer.Start();
            };

            MouseLeave += delegate
            {
                _hovered = false;
                _hoverTimer.Stop();
                Opacity = _showHint ? 0.22 : 0.01;
            };

            MouseDown += delegate
            {
                _hoverTimer.Stop();
                FireTrigger();
            };
        }

        private void FireTrigger()
        {
            EventHandler h = Triggered;
            if (h != null) h(this, EventArgs.Empty);
        }

        public void ApplySettings(EdgeSide edge, bool showHint)
        {
            _edge = edge;
            _showHint = showHint;

            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            int thickness = UiScale.Px(5);
            int length = UiScale.Px(140);

            if (_edge == EdgeSide.Right)
            {
                Bounds = new Rectangle(area.Right - thickness, area.Top + (area.Height - length) / 2, thickness, length);
            }
            else if (_edge == EdgeSide.Left)
            {
                Bounds = new Rectangle(area.Left, area.Top + (area.Height - length) / 2, thickness, length);
            }
            else // Top
            {
                Bounds = new Rectangle(area.Left + (area.Width - length) / 2, area.Top, length, thickness);
            }

            IntPtr rgn = NativeMethods.CreateRoundRectRgn(0, 0, Width + 1, Height + 1, thickness, thickness);
            Region = Region.FromHrgn(rgn);
            NativeMethods.DeleteObject(rgn);

            Opacity = _showHint ? 0.22 : 0.01;
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _hoverTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal class DesktopDoubleClickHook : IDisposable
    {
        private IntPtr _hookId = IntPtr.Zero;
        private readonly NativeMethods.LowLevelMouseProc _proc;
        private readonly Control _syncControl;
        private uint _lastClickTime = 0;
        private NativeMethods.POINT _lastClickPt;

        public bool Enabled { get; set; }
        public event EventHandler DesktopDoubleClicked;

        public DesktopDoubleClickHook(Control syncControl)
        {
            _syncControl = syncControl;
            _proc = HookCallback;
            Enabled = true;

            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                _hookId = NativeMethods.SetWindowsHookEx(
                    NativeMethods.WH_MOUSE_LL,
                    _proc,
                    NativeMethods.GetModuleHandle(curModule.ModuleName),
                    0);
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && Enabled && wParam == (IntPtr)NativeMethods.WM_LBUTTONDOWN)
            {
                NativeMethods.MSLLHOOKSTRUCT info = (NativeMethods.MSLLHOOKSTRUCT)Marshal.PtrToStructure(
                    lParam, typeof(NativeMethods.MSLLHOOKSTRUCT));

                uint now = info.time;
                int dx = Math.Abs(info.pt.X - _lastClickPt.X);
                int dy = Math.Abs(info.pt.Y - _lastClickPt.Y);
                uint dt = now >= _lastClickTime ? (now - _lastClickTime) : uint.MaxValue;

                Size dblSize = SystemInformation.DoubleClickSize;
                int dblTime = SystemInformation.DoubleClickTime;

                if (dt <= (uint)dblTime && dx <= dblSize.Width && dy <= dblSize.Height)
                {
                    _lastClickTime = 0;
                    if (NativeMethods.IsPointOnDesktop(info.pt))
                    {
                        try
                        {
                            if (_syncControl != null && _syncControl.IsHandleCreated)
                            {
                                _syncControl.BeginInvoke((MethodInvoker)delegate
                                {
                                    EventHandler h = DesktopDoubleClicked;
                                    if (h != null) h(this, EventArgs.Empty);
                                });
                            }
                        }
                        catch { }
                    }
                }
                else
                {
                    _lastClickTime = now;
                    _lastClickPt = info.pt;
                }
            }

            return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        public void Dispose()
        {
            if (_hookId != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_hookId);
                _hookId = IntPtr.Zero;
            }
        }
    }
}
