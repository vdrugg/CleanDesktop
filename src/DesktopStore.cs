using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace CleanDesktop
{
    internal enum ItemCategory
    {
        All,
        Apps,
        Folders,
        Files
    }

    internal class DesktopItem
    {
        public string FullPath;
        public string DisplayName;
        public ItemCategory Category;
        public Bitmap Icon;
        public bool IsDirectory;
    }

    internal class DesktopStore : IDisposable
    {
        private readonly Dictionary<string, Bitmap> _iconCache = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        private readonly List<FileSystemWatcher> _watchers = new List<FileSystemWatcher>();
        private readonly Timer _debounceTimer;
        private List<DesktopItem> _items = new List<DesktopItem>();

        public event EventHandler ItemsChanged;

        public IList<DesktopItem> Items
        {
            get { return _items; }
        }

        public DesktopStore()
        {
            _debounceTimer = new Timer();
            _debounceTimer.Interval = 350;
            _debounceTimer.Tick += delegate
            {
                _debounceTimer.Stop();
                Reload();
                EventHandler handler = ItemsChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            };

            SetupWatchers();
            Reload();
        }

        private void SetupWatchers()
        {
            string[] paths = new string[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory)
            };

            foreach (string p in paths)
            {
                if (string.IsNullOrEmpty(p) || !Directory.Exists(p)) continue;
                try
                {
                    FileSystemWatcher w = new FileSystemWatcher(p);
                    w.NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite;
                    w.Created += OnFsChanged;
                    w.Deleted += OnFsChanged;
                    w.Renamed += OnFsRenamed;
                    w.EnableRaisingEvents = true;
                    _watchers.Add(w);
                }
                catch { }
            }
        }

        private void OnFsChanged(object sender, FileSystemEventArgs e)
        {
            TriggerDebounce();
        }

        private void OnFsRenamed(object sender, RenamedEventArgs e)
        {
            TriggerDebounce();
        }

        private void TriggerDebounce()
        {
            // Marshal to UI thread via Form if needed; Timer.Start is handled safely on UI thread
            Form f = Application.OpenForms.Count > 0 ? Application.OpenForms[0] : null;
            if (f != null && f.InvokeRequired)
            {
                try
                {
                    f.BeginInvoke((MethodInvoker)delegate
                    {
                        _debounceTimer.Stop();
                        _debounceTimer.Start();
                    });
                }
                catch { }
            }
        }

        public void Reload()
        {
            List<DesktopItem> list = new List<DesktopItem>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> activeKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            string[] roots = new string[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory)
            };

            foreach (string root in roots)
            {
                if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) continue;

                try
                {
                    foreach (string dir in Directory.GetDirectories(root))
                    {
                        DirectoryInfo di = new DirectoryInfo(dir);
                        if ((di.Attributes & FileAttributes.Hidden) != 0 || (di.Attributes & FileAttributes.System) != 0)
                            continue;
                        if (!seen.Add(dir)) continue;

                        Bitmap icon = GetCachedIcon(dir);
                        activeKeys.Add(dir);

                        list.Add(new DesktopItem
                        {
                            FullPath = dir,
                            DisplayName = di.Name,
                            Category = ItemCategory.Folders,
                            Icon = icon,
                            IsDirectory = true
                        });
                    }
                }
                catch { }

                try
                {
                    foreach (string file in Directory.GetFiles(root))
                    {
                        FileInfo fi = new FileInfo(file);
                        if (string.Equals(fi.Name, "desktop.ini", StringComparison.OrdinalIgnoreCase))
                            continue;
                        if ((fi.Attributes & FileAttributes.Hidden) != 0 || (fi.Attributes & FileAttributes.System) != 0)
                            continue;
                        if (!seen.Add(file)) continue;

                        string ext = fi.Extension.ToLowerInvariant();
                        bool isShortcut = (ext == ".lnk" || ext == ".url" || ext == ".appref-ms");
                        bool isApp = isShortcut || ext == ".exe" || ext == ".bat" || ext == ".cmd" || ext == ".msi";

                        string display = isShortcut
                            ? Path.GetFileNameWithoutExtension(fi.Name)
                            : fi.Name;

                        Bitmap icon = GetCachedIcon(file);
                        activeKeys.Add(file);

                        list.Add(new DesktopItem
                        {
                            FullPath = file,
                            DisplayName = display,
                            Category = isApp ? ItemCategory.Apps : ItemCategory.Files,
                            Icon = icon,
                            IsDirectory = false
                        });
                    }
                }
                catch { }
            }

            // Cleanup removed icons from cache
            List<string> stale = new List<string>();
            foreach (string k in _iconCache.Keys)
            {
                if (!activeKeys.Contains(k)) stale.Add(k);
            }
            foreach (string k in stale)
            {
                Bitmap bmp = _iconCache[k];
                if (bmp != null) bmp.Dispose();
                _iconCache.Remove(k);
            }

            // Sort: Folders, then Apps, then Files; alphabetically within each
            list.Sort(delegate(DesktopItem a, DesktopItem b)
            {
                int ra = GetSortRank(a.Category);
                int rb = GetSortRank(b.Category);
                if (ra != rb) return ra.CompareTo(rb);
                return string.Compare(a.DisplayName, b.DisplayName, StringComparison.CurrentCultureIgnoreCase);
            });

            _items = list;
        }

        private static int GetSortRank(ItemCategory c)
        {
            if (c == ItemCategory.Apps) return 0;
            if (c == ItemCategory.Folders) return 1;
            return 2;
        }

        private Bitmap GetCachedIcon(string path)
        {
            Bitmap bmp;
            if (_iconCache.TryGetValue(path, out bmp) && bmp != null)
                return bmp;

            bmp = NativeMethods.GetFileIconBitmap(path);
            _iconCache[path] = bmp;
            return bmp;
        }

        public void Dispose()
        {
            _debounceTimer.Dispose();
            foreach (FileSystemWatcher w in _watchers)
            {
                w.EnableRaisingEvents = false;
                w.Dispose();
            }
            _watchers.Clear();
            foreach (Bitmap b in _iconCache.Values)
            {
                if (b != null) b.Dispose();
            }
            _iconCache.Clear();
        }
    }
}
