using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace CleanDesktop
{
    internal static class NativeMethods
    {
        public const int WM_COMMAND = 0x0111;
        public const int WM_HOTKEY = 0x0312;
        public const int WM_LBUTTONDOWN = 0x0201;
        public const int WH_MOUSE_LL = 14;

        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_SHIFT = 0x0004;
        public const uint MOD_NOREPEAT = 0x4000;

        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const int WS_EX_TOPMOST = 0x00000008;

        public const int GWL_EXSTYLE = -20;

        public const uint SHGFI_ICON = 0x000000100;
        public const uint SHGFI_LARGEICON = 0x000000000;
        public const uint SHGFI_SYSICONINDEX = 0x000004000;
        public const int SHIL_EXTRALARGE = 0x2; // 48x48

        public const uint FO_DELETE = 0x0003;
        public const ushort FOF_ALLOWUNDO = 0x0040;
        public const ushort FOF_NOCONFIRMATION = 0x0010;
        public const ushort FOF_SILENT = 0x0004;

        public delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);
        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct SHFILEINFO
        {
            public IntPtr hIcon;
            public int iIcon;
            public uint dwAttributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szDisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            public string szTypeName;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct SHFILEOPSTRUCT
        {
            public IntPtr hwnd;
            public uint wFunc;
            public string pFrom;
            public string pTo;
            public ushort fFlags;
            public bool fAnyOperationsAborted;
            public IntPtr hNameMappings;
            public string lpszProgressTitle;
        }

        [ComImport]
        [Guid("46EB5926-582E-4017-9FDF-E8998DAA0950")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IImageList
        {
            [PreserveSig] int Add(IntPtr hbmImage, IntPtr hbmMask, ref int pi);
            [PreserveSig] int ReplaceIcon(int i, IntPtr hicon, ref int pi);
            [PreserveSig] int SetOverlayImage(int iImage, int iOverlay);
            [PreserveSig] int Replace(int i, IntPtr hbmImage, IntPtr hbmMask);
            [PreserveSig] int AddMasked(IntPtr hbmImage, int crMask, ref int pi);
            [PreserveSig] int Draw(IntPtr pimldp);
            [PreserveSig] int Remove(int i);
            [PreserveSig] int GetIcon(int i, int flags, ref IntPtr picon);
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindowEx(IntPtr parentHandle, IntPtr childAfter, string className, string windowTitle);

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr WindowFromPoint(POINT Point);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern IntPtr GetParent(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateRoundRectRgn(int nLeftRect, int nTopRect, int nRightRect, int nBottomRect, int nWidthEllipse, int nHeightEllipse);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteObject(IntPtr hObject);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbSizeFileInfo, uint uFlags);

        [DllImport("shell32.dll", EntryPoint = "#727")]
        public static extern int SHGetImageList(int iImageList, ref Guid riid, out IImageList ppv);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern int SHFileOperation(ref SHFILEOPSTRUCT FileOp);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        public static IntPtr GetDesktopDefView()
        {
            IntPtr progman = FindWindow("Progman", null);
            IntPtr defView = FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (defView != IntPtr.Zero) return defView;

            IntPtr found = IntPtr.Zero;
            EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                IntPtr dv = FindWindowEx(hWnd, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (dv != IntPtr.Zero)
                {
                    found = dv;
                    return false;
                }
                return true;
            }, IntPtr.Zero);

            return found;
        }

        public static bool AreDesktopIconsVisible()
        {
            IntPtr defView = GetDesktopDefView();
            if (defView == IntPtr.Zero) return true;
            IntPtr listView = FindWindowEx(defView, IntPtr.Zero, "SysListView32", null);
            if (listView == IntPtr.Zero) return true;
            return IsWindowVisible(listView);
        }

        public static void SetDesktopIconsVisible(bool visible)
        {
            IntPtr defView = GetDesktopDefView();
            if (defView == IntPtr.Zero) return;
            bool current = AreDesktopIconsVisible();
            if (current != visible)
            {
                SendMessage(defView, WM_COMMAND, (IntPtr)0x7402, IntPtr.Zero);
            }
        }

        public static bool IsPointOnDesktop(POINT pt)
        {
            IntPtr hWnd = WindowFromPoint(pt);
            if (hWnd == IntPtr.Zero) return false;

            StringBuilder sb = new StringBuilder(64);
            GetClassName(hWnd, sb, sb.Capacity);
            string cls = sb.ToString();

            if (cls == "Progman" || cls == "WorkerW" || cls == "SHELLDLL_DefView")
                return true;

            if (cls == "SysListView32")
            {
                IntPtr parent = GetParent(hWnd);
                if (parent != IntPtr.Zero)
                {
                    sb.Clear();
                    GetClassName(parent, sb, sb.Capacity);
                    if (sb.ToString() == "SHELLDLL_DefView")
                        return true;
                }
            }
            return false;
        }

        public static Bitmap GetFileIconBitmap(string path)
        {
            try
            {
                SHFILEINFO shinfo = new SHFILEINFO();
                IntPtr res = SHGetFileInfo(path, 0, ref shinfo, (uint)Marshal.SizeOf(shinfo), SHGFI_SYSICONINDEX);
                if (res != IntPtr.Zero)
                {
                    Guid iidImageList = new Guid("46EB5926-582E-4017-9FDF-E8998DAA0950");
                    IImageList imgList;
                    if (SHGetImageList(SHIL_EXTRALARGE, ref iidImageList, out imgList) == 0 && imgList != null)
                    {
                        IntPtr hIcon = IntPtr.Zero;
                        if (imgList.GetIcon(shinfo.iIcon, 1 /* ILD_TRANSPARENT */, ref hIcon) == 0 && hIcon != IntPtr.Zero)
                        {
                            try
                            {
                                using (Icon ic = Icon.FromHandle(hIcon))
                                {
                                    return new Bitmap(ic.ToBitmap());
                                }
                            }
                            finally
                            {
                                DestroyIcon(hIcon);
                            }
                        }
                    }
                }
            }
            catch
            {
                // Fallback below
            }

            try
            {
                SHFILEINFO shinfo = new SHFILEINFO();
                IntPtr res = SHGetFileInfo(path, 0, ref shinfo, (uint)Marshal.SizeOf(shinfo), SHGFI_ICON | SHGFI_LARGEICON);
                if (res != IntPtr.Zero && shinfo.hIcon != IntPtr.Zero)
                {
                    try
                    {
                        using (Icon ic = Icon.FromHandle(shinfo.hIcon))
                        {
                            return new Bitmap(ic.ToBitmap());
                        }
                    }
                    finally
                    {
                        DestroyIcon(shinfo.hIcon);
                    }
                }
            }
            catch
            {
            }

            return SystemIcons.Application.ToBitmap();
        }

        public static bool MoveToRecycleBin(string path)
        {
            SHFILEOPSTRUCT op = new SHFILEOPSTRUCT();
            op.wFunc = FO_DELETE;
            op.pFrom = path + "\0\0";
            op.fFlags = FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_SILENT;
            return SHFileOperation(ref op) == 0;
        }
    }

    internal enum EdgeSide
    {
        Right,
        Left,
        Top
    }

    internal class AppSettings
    {
        public EdgeSide Edge = EdgeSide.Right;
        public bool HideDesktopIconsOnStart = true;
        public bool ShowEdgeHint = true;
        public bool EnableDoubleClickDesktop = true;
        public bool EnableHotkey = true;
        public double Opacity = 0.94;

        private static string SettingsPath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "CleanDesktop");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return Path.Combine(dir, "settings.ini");
            }
        }

        public static AppSettings Load()
        {
            AppSettings s = new AppSettings();
            try
            {
                if (!File.Exists(SettingsPath)) return s;
                foreach (string line in File.ReadAllLines(SettingsPath))
                {
                    int idx = line.IndexOf('=');
                    if (idx <= 0) continue;
                    string key = line.Substring(0, idx).Trim();
                    string val = line.Substring(idx + 1).Trim();
                    if (key == "Edge")
                    {
                        EdgeSide parsed;
                        if (Enum.TryParse<EdgeSide>(val, true, out parsed)) s.Edge = parsed;
                    }
                    else if (key == "HideDesktopIconsOnStart")
                    {
                        bool b; if (bool.TryParse(val, out b)) s.HideDesktopIconsOnStart = b;
                    }
                    else if (key == "ShowEdgeHint")
                    {
                        bool b; if (bool.TryParse(val, out b)) s.ShowEdgeHint = b;
                    }
                    else if (key == "EnableDoubleClickDesktop")
                    {
                        bool b; if (bool.TryParse(val, out b)) s.EnableDoubleClickDesktop = b;
                    }
                    else if (key == "EnableHotkey")
                    {
                        bool b; if (bool.TryParse(val, out b)) s.EnableHotkey = b;
                    }
                }
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("Edge=" + Edge.ToString());
                sb.AppendLine("HideDesktopIconsOnStart=" + HideDesktopIconsOnStart.ToString());
                sb.AppendLine("ShowEdgeHint=" + ShowEdgeHint.ToString());
                sb.AppendLine("EnableDoubleClickDesktop=" + EnableDoubleClickDesktop.ToString());
                sb.AppendLine("EnableHotkey=" + EnableHotkey.ToString());
                File.WriteAllText(SettingsPath, sb.ToString());
            }
            catch { }
        }

        public static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    if (key == null) return false;
                    object val = key.GetValue("CleanDesktop");
                    return val != null && !string.IsNullOrEmpty(val.ToString());
                }
            }
            catch { return false; }
        }

        public static void SetAutoStart(bool enable, string exePath)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key == null) return;
                    if (enable)
                        key.SetValue("CleanDesktop", "\"" + exePath + "\"");
                    else
                        key.DeleteValue("CleanDesktop", false);
                }
            }
            catch { }
        }
    }
}
