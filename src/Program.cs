using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace CleanDesktop
{
    internal class TrayAppContext : ApplicationContext
    {
        private readonly AppSettings _settings;
        private readonly DesktopStore _store;
        private readonly DrawerForm _drawer;
        private readonly EdgeTriggerForm _edgeTrigger;
        private readonly DesktopDoubleClickHook _dblClickHook;
        private readonly NotifyIcon _trayIcon;
        private readonly Icon _generatedIcon;
        private bool _iconsWereVisibleBeforeStart;

        public TrayAppContext()
        {
            _settings = AppSettings.Load();
            _store = new DesktopStore();

            _drawer = new DrawerForm(_store, _settings);
            // Force handle creation so global hotkey and BeginInvoke work immediately
            IntPtr h = _drawer.Handle;

            _edgeTrigger = new EdgeTriggerForm();
            _edgeTrigger.ApplySettings(_settings.Edge, _settings.ShowEdgeHint);
            _edgeTrigger.Triggered += delegate { _drawer.ShowAnimated(true); };
            _edgeTrigger.Show();

            _dblClickHook = new DesktopDoubleClickHook(_drawer);
            _dblClickHook.Enabled = _settings.EnableDoubleClickDesktop;
            _dblClickHook.DesktopDoubleClicked += delegate { _drawer.ToggleDrawer(false); };

            _generatedIcon = CreateTrayIcon();
            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = _generatedIcon;
            _trayIcon.Text = "CleanDesktop — Чистый рабочий стол";
            _trayIcon.Visible = true;
            ContextMenuStrip trayMenu = BuildTrayMenu();
            trayMenu.Closed += delegate { _drawer.SetSuppressDeactivate(false); };
            _trayIcon.ContextMenuStrip = trayMenu;
            _drawer.TrayMenuRef = trayMenu;
            _trayIcon.MouseClick += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                    _drawer.ToggleDrawer(false);
            };

            // Safely hide Windows desktop icons if enabled
            _iconsWereVisibleBeforeStart = NativeMethods.AreDesktopIconsVisible();
            if (_settings.HideDesktopIconsOnStart && _iconsWereVisibleBeforeStart)
            {
                NativeMethods.SetDesktopIconsVisible(false);
            }

            SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
            SystemEvents.SessionEnding += OnSessionEnding;

            // Show subtle welcome balloon on first start
            _trayIcon.ShowBalloonTip(
                2500,
                "CleanDesktop запущен",
                "Наведите на край экрана, сделайте двойной клик по обоям или нажмите Alt + Space.",
                ToolTipIcon.None);
        }

        private ContextMenuStrip BuildTrayMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Renderer = new ToolStripProfessionalRenderer(new DarkMenuColorTable());
            menu.BackColor = Color.FromArgb(14, 14, 17);
            menu.ForeColor = Color.FromArgb(232, 234, 240);

            ToolStripMenuItem openItem = MakeItem("Открыть панель (Alt+Space)");
            openItem.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            openItem.Click += delegate { _drawer.ToggleDrawer(false); };
            menu.Items.Add(openItem);

            ToolStripMenuItem refreshItem = MakeItem("Обновить список ярлыков");
            refreshItem.Click += delegate
            {
                _store.Reload();
                _drawer.ApplyFilter();
            };
            menu.Items.Add(refreshItem);

            menu.Items.Add(new ToolStripSeparator());

            // Edge side submenu
            ToolStripMenuItem edgeMenu = MakeItem("Край выдвижения");
            ToolStripMenuItem edgeRight = MakeCheckItem("Справа", _settings.Edge == EdgeSide.Right);
            ToolStripMenuItem edgeLeft = MakeCheckItem("Слева", _settings.Edge == EdgeSide.Left);
            ToolStripMenuItem edgeTop = MakeCheckItem("Сверху", _settings.Edge == EdgeSide.Top);

            Action<EdgeSide> setEdge = delegate(EdgeSide side)
            {
                _settings.Edge = side;
                _settings.Save();
                edgeRight.Checked = (side == EdgeSide.Right);
                edgeLeft.Checked = (side == EdgeSide.Left);
                edgeTop.Checked = (side == EdgeSide.Top);
                _edgeTrigger.ApplySettings(_settings.Edge, _settings.ShowEdgeHint);
            };

            edgeRight.Click += delegate { setEdge(EdgeSide.Right); };
            edgeLeft.Click += delegate { setEdge(EdgeSide.Left); };
            edgeTop.Click += delegate { setEdge(EdgeSide.Top); };

            edgeMenu.DropDownItems.Add(edgeRight);
            edgeMenu.DropDownItems.Add(edgeLeft);
            edgeMenu.DropDownItems.Add(edgeTop);
            menu.Items.Add(edgeMenu);

            ToolStripMenuItem showHintItem = MakeCheckItem("Показывать тонкую полоску у края", _settings.ShowEdgeHint);
            showHintItem.Click += delegate
            {
                _settings.ShowEdgeHint = !_settings.ShowEdgeHint;
                showHintItem.Checked = _settings.ShowEdgeHint;
                _settings.Save();
                _edgeTrigger.ApplySettings(_settings.Edge, _settings.ShowEdgeHint);
            };
            menu.Items.Add(showHintItem);

            ToolStripMenuItem dblClickItem = MakeCheckItem("Двойной клик по обоям", _settings.EnableDoubleClickDesktop);
            dblClickItem.Click += delegate
            {
                _settings.EnableDoubleClickDesktop = !_settings.EnableDoubleClickDesktop;
                dblClickItem.Checked = _settings.EnableDoubleClickDesktop;
                _dblClickHook.Enabled = _settings.EnableDoubleClickDesktop;
                _settings.Save();
            };
            menu.Items.Add(dblClickItem);

            ToolStripMenuItem hotkeyItem = MakeCheckItem("Горячая клавиша Alt + Space", _settings.EnableHotkey);
            hotkeyItem.Click += delegate
            {
                _settings.EnableHotkey = !_settings.EnableHotkey;
                hotkeyItem.Checked = _settings.EnableHotkey;
                _drawer.RegisterGlobalHotkey();
                _settings.Save();
            };
            menu.Items.Add(hotkeyItem);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem hideIconsItem = MakeCheckItem("Скрывать значки Windows", _settings.HideDesktopIconsOnStart);
            hideIconsItem.Click += delegate
            {
                _settings.HideDesktopIconsOnStart = !_settings.HideDesktopIconsOnStart;
                hideIconsItem.Checked = _settings.HideDesktopIconsOnStart;
                _settings.Save();
                NativeMethods.SetDesktopIconsVisible(!_settings.HideDesktopIconsOnStart);
            };
            menu.Items.Add(hideIconsItem);

            ToolStripMenuItem autoStartItem = MakeCheckItem("Автозагрузка с Windows", AppSettings.IsAutoStartEnabled());
            autoStartItem.Click += delegate
            {
                bool next = !autoStartItem.Checked;
                AppSettings.SetAutoStart(next, Application.ExecutablePath);
                autoStartItem.Checked = AppSettings.IsAutoStartEnabled();
            };
            menu.Items.Add(autoStartItem);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem exitItem = MakeItem("Выход (вернуть значки)");
            exitItem.Click += delegate { ExitApp(); };
            menu.Items.Add(exitItem);

            return menu;
        }

        private static ToolStripMenuItem MakeItem(string text)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text);
            item.ForeColor = Color.FromArgb(232, 234, 240);
            item.BackColor = Color.FromArgb(14, 14, 17);
            return item;
        }

        private static ToolStripMenuItem MakeCheckItem(string text, bool isChecked)
        {
            ToolStripMenuItem item = MakeItem(text);
            item.Checked = isChecked;
            return item;
        }

        private static Icon CreateTrayIcon()
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                using (GraphicsPath bg = IconGridPanel.RoundedRect(new Rectangle(2, 2, 28, 28), 7))
                using (SolidBrush br = new SolidBrush(Color.FromArgb(12, 12, 15)))
                using (Pen pen = new Pen(Color.FromArgb(195, 198, 210), 2f))
                {
                    g.FillPath(br, bg);
                    g.DrawPath(pen, bg);
                }

                // 4 minimalist chrome grid dots
                using (SolidBrush dot = new SolidBrush(Color.FromArgb(236, 238, 244)))
                {
                    g.FillEllipse(dot, 9, 9, 5, 5);
                    g.FillEllipse(dot, 18, 9, 5, 5);
                    g.FillEllipse(dot, 9, 18, 5, 5);
                    g.FillEllipse(dot, 18, 18, 5, 5);
                }

                IntPtr hIcon = bmp.GetHicon();
                Icon ic = (Icon)Icon.FromHandle(hIcon).Clone();
                NativeMethods.DestroyIcon(hIcon);
                return ic;
            }
        }

        private void OnDisplayChanged(object sender, EventArgs e)
        {
            _edgeTrigger.ApplySettings(_settings.Edge, _settings.ShowEdgeHint);
        }

        private void OnSessionEnding(object sender, SessionEndingEventArgs e)
        {
            RestoreDesktopIcons();
        }

        private void RestoreDesktopIcons()
        {
            if (_iconsWereVisibleBeforeStart)
            {
                NativeMethods.SetDesktopIconsVisible(true);
            }
        }

        private void ExitApp()
        {
            SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
            SystemEvents.SessionEnding -= OnSessionEnding;
            RestoreDesktopIcons();

            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            _generatedIcon.Dispose();
            _dblClickHook.Dispose();
            _edgeTrigger.Close();
            _edgeTrigger.Dispose();
            _drawer.Close();
            _drawer.Dispose();
            _store.Dispose();

            ExitThread();
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, "Global\\CleanDesktop_SingleInstance_Mutex", out createdNew))
            {
                if (!createdNew)
                {
                    return;
                }

                NativeMethods.SetProcessDPIAware();
                UiScale.Init();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayAppContext());
            }
        }
    }
}
