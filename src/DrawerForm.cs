using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

namespace CleanDesktop
{
    internal class DarkMenuColorTable : ProfessionalColorTable
    {
        public override Color MenuBorder { get { return Color.FromArgb(60, 62, 70); } }
        public override Color MenuItemBorder { get { return Color.FromArgb(145, 150, 165); } }
        public override Color MenuItemSelected { get { return Color.FromArgb(34, 35, 42); } }
        public override Color ToolStripDropDownBackground { get { return Color.FromArgb(14, 14, 17); } }
        public override Color ImageMarginGradientBegin { get { return Color.FromArgb(14, 14, 17); } }
        public override Color ImageMarginGradientMiddle { get { return Color.FromArgb(14, 14, 17); } }
        public override Color ImageMarginGradientEnd { get { return Color.FromArgb(14, 14, 17); } }
        public override Color SeparatorDark { get { return Color.FromArgb(36, 37, 44); } }
        public override Color SeparatorLight { get { return Color.FromArgb(36, 37, 44); } }
    }

    internal static class UiScale
    {
        public static float Factor = 1.0f;

        public static void Init()
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
            {
                Factor = g.DpiX / 96.0f;
                if (Factor < 1.0f) Factor = 1.0f;
            }
        }

        public static int Px(int logical)
        {
            return (int)Math.Round(logical * Factor);
        }

        public static float PxF(float logical)
        {
            return logical * Factor;
        }
    }

    internal class IconGridPanel : Control
    {
        private List<DesktopItem> _items = new List<DesktopItem>();
        private int _hoverIndex = -1;
        private int _keyboardIndex = -1;
        private int _scrollOffset = 0;
        private int _maxScroll = 0;

        private readonly Font _labelFont;
        private readonly Font _emptyFont;

        public event Action<DesktopItem> ItemActivated;
        public event Action<DesktopItem, Point> ItemRightClicked;
        public event Action<Point> EmptyRightClicked;

        private int TileWidth { get { return UiScale.Px(108); } }
        private int TileHeight { get { return UiScale.Px(104); } }
        private int GapX { get { return UiScale.Px(10); } }
        private int GapY { get { return UiScale.Px(10); } }
        private int PadX { get { return UiScale.Px(16); } }
        private int PadY { get { return UiScale.Px(12); } }

        public IconGridPanel()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(11, 11, 14);
            ForeColor = Color.FromArgb(228, 230, 236);
            _labelFont = new Font("Segoe UI", UiScale.PxF(11.5f), FontStyle.Regular, GraphicsUnit.Pixel);
            _emptyFont = new Font("Segoe UI", UiScale.PxF(13f), FontStyle.Regular, GraphicsUnit.Pixel);
            Cursor = Cursors.Default;
        }

        public int CalcPreferredHeight(int itemCount, int availableWidth)
        {
            int cols = GetColumnsForWidth(availableWidth);
            int rows = Math.Max(1, (itemCount + cols - 1) / cols);
            return PadY * 2 + rows * TileHeight + Math.Max(0, rows - 1) * GapY + UiScale.Px(6);
        }

        public void SetItems(List<DesktopItem> items)
        {
            _items = items ?? new List<DesktopItem>();
            _hoverIndex = -1;
            _keyboardIndex = -1;
            _scrollOffset = 0;
            RecalcScroll();
            Invalidate();
        }

        public DesktopItem ActiveItem
        {
            get
            {
                if (_keyboardIndex >= 0 && _keyboardIndex < _items.Count)
                    return _items[_keyboardIndex];
                if (_hoverIndex >= 0 && _hoverIndex < _items.Count)
                    return _items[_hoverIndex];
                if (_items.Count > 0)
                    return _items[0];
                return null;
            }
        }

        private int GetColumnsForWidth(int w)
        {
            int usable = Math.Max(1, w - PadX * 2 - UiScale.Px(8));
            return Math.Max(1, (usable + GapX) / (TileWidth + GapX));
        }

        private int Columns
        {
            get { return GetColumnsForWidth(Width); }
        }

        private void RecalcScroll()
        {
            int cols = Columns;
            int rows = (_items.Count + cols - 1) / cols;
            int totalH = PadY * 2 + rows * TileHeight + Math.Max(0, rows - 1) * GapY;
            _maxScroll = Math.Max(0, totalH - Height);
            if (_scrollOffset > _maxScroll) _scrollOffset = _maxScroll;
            if (_scrollOffset < 0) _scrollOffset = 0;
        }

        public void MoveSelection(Keys key)
        {
            if (_items.Count == 0) return;
            int cols = Columns;
            if (_keyboardIndex < 0)
            {
                _keyboardIndex = 0;
            }
            else
            {
                if (key == Keys.Right) _keyboardIndex = Math.Min(_items.Count - 1, _keyboardIndex + 1);
                else if (key == Keys.Left) _keyboardIndex = Math.Max(0, _keyboardIndex - 1);
                else if (key == Keys.Down) _keyboardIndex = Math.Min(_items.Count - 1, _keyboardIndex + cols);
                else if (key == Keys.Up) _keyboardIndex = Math.Max(0, _keyboardIndex - cols);
            }

            EnsureVisible(_keyboardIndex);
            Invalidate();
        }

        private void EnsureVisible(int index)
        {
            if (index < 0 || index >= _items.Count) return;
            Rectangle r = GetTileRect(index);
            if (r.Top < PadY)
            {
                _scrollOffset = Math.Max(0, _scrollOffset + r.Top - PadY);
            }
            else if (r.Bottom > Height - PadY)
            {
                _scrollOffset = Math.Min(_maxScroll, _scrollOffset + (r.Bottom - (Height - PadY)));
            }
        }

        private Rectangle GetTileRect(int index)
        {
            int cols = Columns;
            int gridWidth = cols * TileWidth + (cols - 1) * GapX;
            int leftMargin = Math.Max(PadX, (Width - UiScale.Px(6) - gridWidth) / 2);

            int col = index % cols;
            int row = index / cols;

            int x = leftMargin + col * (TileWidth + GapX);
            int y = PadY + row * (TileHeight + GapY) - _scrollOffset;
            return new Rectangle(x, y, TileWidth, TileHeight);
        }

        private int HitTest(Point pt)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                Rectangle r = GetTileRect(i);
                if (r.Bottom < 0 || r.Top > Height) continue;
                if (r.Contains(pt)) return i;
            }
            return -1;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            RecalcScroll();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = HitTest(e.Location);
            if (idx != _hoverIndex)
            {
                _hoverIndex = idx;
                if (idx >= 0) _keyboardIndex = -1;
                Cursor = idx >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverIndex != -1)
            {
                _hoverIndex = -1;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (_maxScroll <= 0) return;
            int step = UiScale.Px(64);
            int delta = e.Delta > 0 ? -step : step;
            int next = Math.Max(0, Math.Min(_maxScroll, _scrollOffset + delta));
            if (next != _scrollOffset)
            {
                _scrollOffset = next;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int idx = HitTest(e.Location);
            if (idx < 0)
            {
                if (e.Button == MouseButtons.Right)
                {
                    Action<Point> er = EmptyRightClicked;
                    if (er != null) er(PointToScreen(e.Location));
                }
                return;
            }

            if (e.Button == MouseButtons.Left)
            {
                Action<DesktopItem> act = ItemActivated;
                if (act != null) act(_items[idx]);
            }
            else if (e.Button == MouseButtons.Right)
            {
                _hoverIndex = idx;
                Invalidate();
                Action<DesktopItem, Point> rc = ItemRightClicked;
                if (rc != null) rc(_items[idx], PointToScreen(e.Location));
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width <= UiScale.Px(40) || Height <= 4) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            if (_items.Count == 0)
            {
                using (SolidBrush br = new SolidBrush(Color.FromArgb(115, 118, 128)))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    g.DrawString("Ничего не найдено", _emptyFont, br, ClientRectangle, sf);
                }
                return;
            }

            int radius = UiScale.Px(12);
            int iconSize = UiScale.Px(40);
            int iconTop = UiScale.Px(12);
            int textTop = UiScale.Px(58);
            int textH = UiScale.Px(38);
            int textPad = UiScale.Px(6);

            using (SolidBrush textBrush = new SolidBrush(Color.FromArgb(228, 230, 236)))
            using (SolidBrush textHoverBrush = new SolidBrush(Color.White))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Near;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.LineLimit;

                for (int i = 0; i < _items.Count; i++)
                {
                    Rectangle r = GetTileRect(i);
                    if (r.Bottom < 0 || r.Top > Height) continue;

                    bool isHovered = (i == _hoverIndex);
                    bool isKeyboard = (i == _keyboardIndex);

                    if (isHovered || isKeyboard)
                    {
                        using (GraphicsPath path = RoundedRect(r, radius))
                        using (LinearGradientBrush cardFill = new LinearGradientBrush(
                            r,
                            Color.FromArgb(34, 35, 42),
                            Color.FromArgb(20, 21, 26),
                            LinearGradientMode.Vertical))
                        using (LinearGradientBrush borderBrush = new LinearGradientBrush(
                            r,
                            isKeyboard ? Color.FromArgb(220, 224, 235) : Color.FromArgb(130, 134, 148),
                            Color.FromArgb(42, 44, 52),
                            LinearGradientMode.Vertical))
                        using (Pen borderPen = new Pen(borderBrush, 1.1f))
                        {
                            g.FillPath(cardFill, path);
                            g.DrawPath(borderPen, path);
                        }
                    }

                    DesktopItem item = _items[i];
                    if (item.Icon != null)
                    {
                        int ix = r.X + (r.Width - iconSize) / 2;
                        int iy = r.Y + iconTop;
                        g.DrawImage(item.Icon, new Rectangle(ix, iy, iconSize, iconSize));
                    }

                    RectangleF textRect = new RectangleF(r.X + textPad, r.Y + textTop, r.Width - textPad * 2, textH);
                    g.DrawString(item.DisplayName, _labelFont, (isHovered || isKeyboard) ? textHoverBrush : textBrush, textRect, sf);
                }
            }

            // Sleek chrome scrollbar
            if (_maxScroll > 0)
            {
                int trackPad = UiScale.Px(10);
                int trackH = Height - trackPad * 2;
                int thumbW = UiScale.Px(4);
                int thumbH = Math.Max(UiScale.Px(30), (int)((float)Height / (Height + _maxScroll) * trackH));
                int thumbY = trackPad + (int)((float)_scrollOffset / _maxScroll * (trackH - thumbH));
                Rectangle thumbRect = new Rectangle(Width - thumbW - UiScale.Px(4), thumbY, thumbW, thumbH);
                using (GraphicsPath p = RoundedRect(thumbRect, thumbW / 2))
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(95, 98, 110)))
                {
                    g.FillPath(sb, p);
                }
            }
        }

        internal static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            int d = Math.Max(2, radius * 2);
            if (d > bounds.Width) d = bounds.Width;
            if (d > bounds.Height) d = bounds.Height;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _labelFont.Dispose();
                _emptyFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal class HeaderBar : Control
    {
        private readonly TextBox _searchBox;
        private readonly Font _tabFont;
        private readonly Font _countFont;
        private readonly Font _placeholderFont;

        private readonly string[] _tabLabels = new string[] { "Всё", "Программы", "Папки", "Файлы" };
        private readonly ItemCategory[] _tabCats = new ItemCategory[]
        {
            ItemCategory.All, ItemCategory.Apps, ItemCategory.Folders, ItemCategory.Files
        };
        private Rectangle[] _tabRects = new Rectangle[4];
        private Rectangle _searchRect;
        private Rectangle _pinRect;
        private Rectangle _closeRect;

        private int _hoverTab = -1;
        private bool _hoverPin = false;
        private bool _hoverClose = false;

        public ItemCategory ActiveCategory = ItemCategory.All;
        public bool IsPinned = false;
        public int ItemCount = 0;

        public event EventHandler SearchChanged;
        public event EventHandler CategoryChanged;
        public event EventHandler PinToggled;
        public event EventHandler CloseClicked;

        public string SearchText
        {
            get { return _searchBox.Text; }
            set { _searchBox.Text = value ?? ""; }
        }

        public bool SearchFocused
        {
            get { return _searchBox.Focused; }
        }

        public void FocusSearch()
        {
            _searchBox.Focus();
        }

        public HeaderBar()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(11, 11, 14);

            _tabFont = new Font("Segoe UI", UiScale.PxF(12f), FontStyle.Regular, GraphicsUnit.Pixel);
            _countFont = new Font("Segoe UI", UiScale.PxF(11.5f), FontStyle.Regular, GraphicsUnit.Pixel);
            _placeholderFont = new Font("Segoe UI", UiScale.PxF(13f), FontStyle.Regular, GraphicsUnit.Pixel);

            _searchBox = new TextBox();
            _searchBox.BorderStyle = BorderStyle.None;
            _searchBox.BackColor = Color.FromArgb(20, 20, 25);
            _searchBox.ForeColor = Color.FromArgb(242, 244, 248);
            _searchBox.Font = new Font("Segoe UI", UiScale.PxF(13f), FontStyle.Regular, GraphicsUnit.Pixel);
            _searchBox.TextChanged += delegate
            {
                Invalidate();
                EventHandler h = SearchChanged;
                if (h != null) h(this, EventArgs.Empty);
            };
            _searchBox.GotFocus += delegate { Invalidate(); };
            _searchBox.LostFocus += delegate { Invalidate(); };

            Controls.Add(_searchBox);
            Height = UiScale.Px(102);
            LayoutElements();
        }

        private void LayoutElements()
        {
            if (_searchBox == null || _tabFont == null) return;
            int pad = UiScale.Px(16);
            int top = UiScale.Px(14);
            int btnSize = UiScale.Px(34);
            int btnGap = UiScale.Px(8);

            _closeRect = new Rectangle(Width - pad - btnSize, top, btnSize, btnSize);
            _pinRect = new Rectangle(_closeRect.X - btnGap - btnSize, top, btnSize, btnSize);
            _searchRect = new Rectangle(pad, top, Math.Max(UiScale.Px(120), _pinRect.X - btnGap - pad), btnSize);

            int iconSpace = UiScale.Px(34);
            int tbH = _searchBox.PreferredHeight;
            _searchBox.Bounds = new Rectangle(
                _searchRect.X + iconSpace,
                _searchRect.Y + (_searchRect.Height - tbH) / 2,
                Math.Max(20, _searchRect.Width - iconSpace - UiScale.Px(12)),
                tbH);

            int tabY = UiScale.Px(60);
            int tabH = UiScale.Px(28);
            int tx = pad;

            using (Graphics g = CreateGraphics())
            {
                for (int i = 0; i < _tabLabels.Length; i++)
                {
                    SizeF sz = g.MeasureString(_tabLabels[i], _tabFont);
                    int tw = (int)Math.Ceiling(sz.Width) + UiScale.Px(22);
                    _tabRects[i] = new Rectangle(tx, tabY, tw, tabH);
                    tx += tw + UiScale.Px(8);
                }
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutElements();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int ht = -1;
            for (int i = 0; i < _tabRects.Length; i++)
            {
                if (_tabRects[i].Contains(e.Location)) { ht = i; break; }
            }
            bool hp = _pinRect.Contains(e.Location);
            bool hc = _closeRect.Contains(e.Location);
            bool overSearch = _searchRect.Contains(e.Location);

            if (ht != _hoverTab || hp != _hoverPin || hc != _hoverClose)
            {
                _hoverTab = ht;
                _hoverPin = hp;
                _hoverClose = hc;
                Invalidate();
            }

            if (ht >= 0 || hp || hc) Cursor = Cursors.Hand;
            else if (overSearch) Cursor = Cursors.IBeam;
            else Cursor = Cursors.Default;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverTab != -1 || _hoverPin || _hoverClose)
            {
                _hoverTab = -1;
                _hoverPin = false;
                _hoverClose = false;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            if (_searchRect.Contains(e.Location))
            {
                _searchBox.Focus();
                return;
            }
            if (_pinRect.Contains(e.Location))
            {
                IsPinned = !IsPinned;
                Invalidate();
                EventHandler h = PinToggled;
                if (h != null) h(this, EventArgs.Empty);
                return;
            }
            if (_closeRect.Contains(e.Location))
            {
                EventHandler h = CloseClicked;
                if (h != null) h(this, EventArgs.Empty);
                return;
            }
            for (int i = 0; i < _tabRects.Length; i++)
            {
                if (_tabRects[i].Contains(e.Location))
                {
                    if (ActiveCategory != _tabCats[i])
                    {
                        ActiveCategory = _tabCats[i];
                        Invalidate();
                        EventHandler h = CategoryChanged;
                        if (h != null) h(this, EventArgs.Empty);
                    }
                    return;
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width <= UiScale.Px(40) || Height <= 4) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            // Search bar pill
            int rSearch = UiScale.Px(10);
            using (GraphicsPath sp = IconGridPanel.RoundedRect(_searchRect, rSearch))
            using (SolidBrush sFill = new SolidBrush(Color.FromArgb(20, 20, 25)))
            using (Pen sPen = new Pen(_searchBox.Focused ? Color.FromArgb(185, 190, 204) : Color.FromArgb(46, 48, 56), 1.1f))
            {
                g.FillPath(sFill, sp);
                g.DrawPath(sPen, sp);
            }

            // Magnifier vector icon inside search bar
            int mx = _searchRect.X + UiScale.Px(12);
            int my = _searchRect.Y + (_searchRect.Height - UiScale.Px(12)) / 2;
            using (Pen magPen = new Pen(Color.FromArgb(135, 138, 150), 1.5f))
            {
                int d = UiScale.Px(9);
                g.DrawEllipse(magPen, mx, my, d, d);
                g.DrawLine(magPen, mx + d - 1, my + d - 1, mx + d + UiScale.Px(3), my + d + UiScale.Px(3));
            }

            // Placeholder text when search is empty
            if (string.IsNullOrEmpty(_searchBox.Text))
            {
                using (SolidBrush pb = new SolidBrush(Color.FromArgb(100, 103, 115)))
                using (StringFormat sf = new StringFormat { LineAlignment = StringAlignment.Center })
                {
                    Rectangle pr = new Rectangle(_searchBox.Left, _searchRect.Y, _searchBox.Width, _searchRect.Height);
                    g.DrawString("Поиск...", _placeholderFont, pb, pr, sf);
                }
            }

            // Pin button (clean vector dot/ring)
            DrawIconButton(g, _pinRect, _hoverPin, IsPinned);
            using (Pen p = new Pen(IsPinned ? Color.FromArgb(11, 11, 14) : Color.FromArgb(185, 188, 200), 1.6f))
            using (SolidBrush b = new SolidBrush(IsPinned ? Color.FromArgb(11, 11, 14) : Color.FromArgb(185, 188, 200)))
            {
                int cx = _pinRect.X + _pinRect.Width / 2;
                int cy = _pinRect.Y + _pinRect.Height / 2;
                int rad = UiScale.Px(4);
                if (IsPinned)
                    g.FillEllipse(b, cx - rad, cy - rad, rad * 2, rad * 2);
                else
                    g.DrawEllipse(p, cx - rad, cy - rad, rad * 2, rad * 2);
            }

            // Close button (clean vector X)
            DrawIconButton(g, _closeRect, _hoverClose, false);
            using (Pen xp = new Pen(_hoverClose ? Color.White : Color.FromArgb(175, 178, 190), 1.6f))
            {
                int cx = _closeRect.X + _closeRect.Width / 2;
                int cy = _closeRect.Y + _closeRect.Height / 2;
                int s = UiScale.Px(4);
                g.DrawLine(xp, cx - s, cy - s, cx + s, cy + s);
                g.DrawLine(xp, cx + s, cy - s, cx - s, cy + s);
            }

            // Category pill tabs (liquid chrome active style)
            using (StringFormat csf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                for (int i = 0; i < _tabLabels.Length; i++)
                {
                    bool active = (_tabCats[i] == ActiveCategory);
                    bool hover = (i == _hoverTab);
                    Rectangle tr = _tabRects[i];
                    int rr = tr.Height / 2;

                    using (GraphicsPath tp = IconGridPanel.RoundedRect(tr, rr))
                    {
                        if (active)
                        {
                            using (LinearGradientBrush chromeFill = new LinearGradientBrush(
                                tr,
                                Color.FromArgb(245, 246, 250),
                                Color.FromArgb(188, 192, 204),
                                LinearGradientMode.Vertical))
                            {
                                g.FillPath(chromeFill, tp);
                            }
                            using (SolidBrush tb = new SolidBrush(Color.FromArgb(12, 12, 16)))
                            {
                                g.DrawString(_tabLabels[i], _tabFont, tb, tr, csf);
                            }
                        }
                        else
                        {
                            using (SolidBrush fill = new SolidBrush(hover ? Color.FromArgb(30, 31, 38) : Color.FromArgb(19, 19, 24)))
                            using (Pen border = new Pen(hover ? Color.FromArgb(88, 92, 106) : Color.FromArgb(38, 40, 48), 1f))
                            {
                                g.FillPath(fill, tp);
                                g.DrawPath(border, tp);
                            }
                            using (SolidBrush tb = new SolidBrush(hover ? Color.White : Color.FromArgb(168, 172, 184)))
                            {
                                g.DrawString(_tabLabels[i], _tabFont, tb, tr, csf);
                            }
                        }
                    }
                }
            }

            // Item counter on the right (plenty of room, never clipped)
            int lastTabRight = _tabRects[_tabRects.Length - 1].Right + UiScale.Px(8);
            int rightEdge = Width - UiScale.Px(16);
            if (rightEdge - lastTabRight > UiScale.Px(36))
            {
                Rectangle cntRect = new Rectangle(lastTabRight, UiScale.Px(60), rightEdge - lastTabRight, UiScale.Px(28));
                using (SolidBrush cb = new SolidBrush(Color.FromArgb(110, 113, 125)))
                using (StringFormat rsf = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
                {
                    g.DrawString(ItemCount.ToString(), _countFont, cb, cntRect, rsf);
                }
            }

            // Subtle chrome hairline divider at bottom of header
            using (LinearGradientBrush divBrush = new LinearGradientBrush(
                new Point(UiScale.Px(16), Height - 1),
                new Point(Width - UiScale.Px(16), Height - 1),
                Color.FromArgb(20, 20, 25),
                Color.FromArgb(20, 20, 25)))
            {
                ColorBlend blend = new ColorBlend();
                blend.Positions = new float[] { 0.0f, 0.5f, 1.0f };
                blend.Colors = new Color[]
                {
                    Color.FromArgb(18, 18, 22),
                    Color.FromArgb(62, 64, 74),
                    Color.FromArgb(18, 18, 22)
                };
                divBrush.InterpolationColors = blend;
                using (Pen divPen = new Pen(divBrush, 1f))
                {
                    g.DrawLine(divPen, UiScale.Px(16), Height - 1, Width - UiScale.Px(16), Height - 1);
                }
            }
        }

        private void DrawIconButton(Graphics g, Rectangle r, bool hover, bool active)
        {
            using (GraphicsPath p = IconGridPanel.RoundedRect(r, UiScale.Px(10)))
            {
                if (active)
                {
                    using (LinearGradientBrush fill = new LinearGradientBrush(
                        r, Color.FromArgb(240, 242, 248), Color.FromArgb(180, 185, 198), LinearGradientMode.Vertical))
                    {
                        g.FillPath(fill, p);
                    }
                }
                else
                {
                    using (SolidBrush fill = new SolidBrush(hover ? Color.FromArgb(34, 35, 42) : Color.FromArgb(20, 20, 25)))
                    using (Pen pen = new Pen(hover ? Color.FromArgb(95, 98, 112) : Color.FromArgb(46, 48, 56), 1f))
                    {
                        g.FillPath(fill, p);
                        g.DrawPath(pen, p);
                    }
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _tabFont.Dispose();
                _countFont.Dispose();
                _placeholderFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal class DrawerForm : Form
    {
        private const int HOTKEY_ID = 0x51A1;

        private readonly DesktopStore _store;
        private readonly AppSettings _settings;

        private readonly HeaderBar _header;
        private readonly IconGridPanel _grid;
        private readonly ContextMenuStrip _itemMenu;

        private readonly Timer _animTimer;
        private bool _animShowing = false;
        private int _animStep = 0;
        private const int AnimTotalSteps = 7;
        private Point _targetLocation;
        private Point _startLocation;

        private DesktopItem _contextItem;
        private bool _suppressDeactivate = false;
        private bool _hotkeyRegistered = false;
        private DateTime _lastDeactivateHide = DateTime.MinValue;

        public ContextMenuStrip TrayMenuRef { get; set; }

        public DrawerForm(DesktopStore store, AppSettings settings)
        {
            _store = store;
            _settings = settings;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.FromArgb(11, 11, 14);
            ForeColor = Color.FromArgb(232, 234, 240);
            Padding = new Padding(2);
            Size = new Size(UiScale.Px(624), UiScale.Px(480));
            KeyPreview = true;
            AllowDrop = true;
            DoubleBuffered = true;

            _header = new HeaderBar();
            _header.Dock = DockStyle.Top;
            _header.SearchChanged += delegate { ApplyFilter(); };
            _header.CategoryChanged += delegate { ApplyFilter(); };
            _header.CloseClicked += delegate { HideAnimated(); };

            _grid = new IconGridPanel();
            _grid.Dock = DockStyle.Fill;
            _grid.ItemActivated += LaunchItem;
            _grid.ItemRightClicked += ShowItemContextMenu;
            _grid.EmptyRightClicked += delegate(Point pt)
            {
                if (TrayMenuRef != null)
                {
                    _suppressDeactivate = true;
                    TrayMenuRef.Show(pt);
                }
            };

            Controls.Add(_grid);
            Controls.Add(_header);

            // Context menu
            _itemMenu = new ContextMenuStrip();
            _itemMenu.Renderer = new ToolStripProfessionalRenderer(new DarkMenuColorTable());
            _itemMenu.ForeColor = Color.FromArgb(232, 234, 240);
            _itemMenu.BackColor = Color.FromArgb(14, 14, 17);
            _itemMenu.ShowImageMargin = false;
            _itemMenu.Opening += delegate { _suppressDeactivate = true; };
            _itemMenu.Closed += delegate { _suppressDeactivate = false; };

            AddMenuItem("Открыть", delegate { if (_contextItem != null) LaunchItem(_contextItem); });
            AddMenuItem("Открыть расположение", delegate
            {
                if (_contextItem != null)
                {
                    try { Process.Start("explorer.exe", "/select,\"" + _contextItem.FullPath + "\""); }
                    catch { }
                    if (!_header.IsPinned) HideAnimated();
                }
            });
            _itemMenu.Items.Add(new ToolStripSeparator());
            AddMenuItem("Переименовать...", delegate { RenameContextItem(); });
            AddMenuItem("Удалить в корзину", delegate { DeleteContextItem(); });

            // Animation timer
            _animTimer = new Timer();
            _animTimer.Interval = 14;
            _animTimer.Tick += OnAnimTick;

            // Events
            _store.ItemsChanged += delegate { ApplyFilter(); };
            Deactivate += delegate
            {
                if (!_header.IsPinned && !_suppressDeactivate && Visible)
                {
                    _lastDeactivateHide = DateTime.UtcNow;
                    HideAnimated();
                }
            };

            DragEnter += delegate(object s, DragEventArgs e)
            {
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                    e.Effect = DragDropEffects.Copy;
            };
            DragDrop += OnFilesDropped;

            ApplyRoundedRegion();
            ApplyFilter();
        }

        public void SetSuppressDeactivate(bool val)
        {
            _suppressDeactivate = val;
        }

        private void AddMenuItem(string text, EventHandler onClick)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text);
            item.ForeColor = Color.FromArgb(232, 234, 240);
            item.Click += onClick;
            _itemMenu.Items.Add(item);
        }

        private void ApplyRoundedRegion()
        {
            int r = UiScale.Px(18);
            IntPtr rgn = NativeMethods.CreateRoundRectRgn(0, 0, Width + 1, Height + 1, r, r);
            Region = Region.FromHrgn(rgn);
            NativeMethods.DeleteObject(rgn);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int r = UiScale.Px(17);
            Rectangle outer = new Rectangle(0, 0, Width - 1, Height - 1);

            // Liquid chrome gradient border (bright silver-chrome rim at top fading into dark obsidian)
            using (LinearGradientBrush rimBrush = new LinearGradientBrush(
                outer,
                Color.FromArgb(140, 144, 158),
                Color.FromArgb(36, 38, 44),
                LinearGradientMode.Vertical))
            using (Pen rimPen = new Pen(rimBrush, 1.5f))
            using (GraphicsPath p = IconGridPanel.RoundedRect(outer, r))
            {
                g.DrawPath(rimPen, p);
            }
        }

        public void RegisterGlobalHotkey()
        {
            UnregisterGlobalHotkey();
            if (_settings.EnableHotkey && IsHandleCreated)
            {
                _hotkeyRegistered = NativeMethods.RegisterHotKey(
                    Handle, HOTKEY_ID, NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT, 0x20);
            }
        }

        public void UnregisterGlobalHotkey()
        {
            if (_hotkeyRegistered && IsHandleCreated)
            {
                NativeMethods.UnregisterHotKey(Handle, HOTKEY_ID);
                _hotkeyRegistered = false;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            RegisterGlobalHotkey();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_ID)
            {
                ToggleDrawer(false);
                return;
            }
            base.WndProc(ref m);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                if (!string.IsNullOrEmpty(_header.SearchText))
                {
                    _header.SearchText = "";
                }
                else
                {
                    HideAnimated();
                }
                return true;
            }
            if (keyData == Keys.Enter)
            {
                DesktopItem sel = _grid.ActiveItem;
                if (sel != null) LaunchItem(sel);
                return true;
            }
            if (keyData == Keys.Up || keyData == Keys.Down || keyData == Keys.Left || keyData == Keys.Right)
            {
                if (!_header.SearchFocused || keyData == Keys.Up || keyData == Keys.Down)
                {
                    _grid.MoveSelection(keyData);
                    return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        public void ToggleDrawer(bool fromEdge)
        {
            if (Visible && _animShowing)
            {
                HideAnimated();
            }
            else if ((DateTime.UtcNow - _lastDeactivateHide).TotalMilliseconds > 220)
            {
                ShowAnimated(fromEdge);
            }
        }

        public void ShowAnimated(bool fromEdge)
        {
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            int margin = UiScale.Px(16);

            // Wide 5-column layout so desktop items fit comfortably with readable full names
            int desiredW = Math.Min(UiScale.Px(624), area.Width - margin * 2);
            int gridH = _grid.CalcPreferredHeight(_store.Items.Count, desiredW - 4);
            int minH = UiScale.Px(280);
            int maxH = Math.Min(UiScale.Px(640), (int)(area.Height * 0.78));
            int desiredH = Math.Max(minH, Math.Min(maxH, _header.Height + gridH + 6));

            if (Size.Width != desiredW || Size.Height != desiredH)
            {
                Size = new Size(desiredW, desiredH);
                ApplyRoundedRegion();
            }

            if (fromEdge)
            {
                if (_settings.Edge == EdgeSide.Right)
                {
                    _targetLocation = new Point(area.Right - Width - margin, area.Top + (area.Height - Height) / 2);
                    _startLocation = new Point(_targetLocation.X + UiScale.Px(22), _targetLocation.Y);
                }
                else if (_settings.Edge == EdgeSide.Left)
                {
                    _targetLocation = new Point(area.Left + margin, area.Top + (area.Height - Height) / 2);
                    _startLocation = new Point(_targetLocation.X - UiScale.Px(22), _targetLocation.Y);
                }
                else // Top
                {
                    _targetLocation = new Point(area.Left + (area.Width - Width) / 2, area.Top + margin);
                    _startLocation = new Point(_targetLocation.X, _targetLocation.Y - UiScale.Px(22));
                }
            }
            else
            {
                _targetLocation = new Point(area.Left + (area.Width - Width) / 2, area.Top + (area.Height - Height) / 2);
                _startLocation = new Point(_targetLocation.X, _targetLocation.Y + UiScale.Px(14));
            }

            _header.SearchText = "";
            ApplyFilter();

            Location = _startLocation;
            Opacity = 0.0;
            _animShowing = true;
            _animStep = 0;

            Show();
            NativeMethods.SetForegroundWindow(Handle);
            Activate();
            _header.FocusSearch();

            _animTimer.Start();
        }

        public void HideAnimated()
        {
            if (!Visible) return;
            _animShowing = false;
            _animStep = 0;
            _animTimer.Start();
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            _animStep++;
            double t = (double)_animStep / AnimTotalSteps;
            if (t >= 1.0) t = 1.0;

            double ease = 1.0 - Math.Pow(1.0 - t, 3.0);

            if (_animShowing)
            {
                Opacity = _settings.Opacity * ease;
                int x = _startLocation.X + (int)((_targetLocation.X - _startLocation.X) * ease);
                int y = _startLocation.Y + (int)((_targetLocation.Y - _startLocation.Y) * ease);
                Location = new Point(x, y);

                if (t >= 1.0)
                {
                    _animTimer.Stop();
                    Opacity = _settings.Opacity;
                    Location = _targetLocation;
                }
            }
            else
            {
                Opacity = _settings.Opacity * (1.0 - ease);
                if (t >= 1.0)
                {
                    _animTimer.Stop();
                    Hide();
                }
            }
        }

        public void ApplyFilter()
        {
            string q = (_header.SearchText ?? "").Trim();
            List<DesktopItem> filtered = new List<DesktopItem>();

            foreach (DesktopItem item in _store.Items)
            {
                if (_header.ActiveCategory != ItemCategory.All && item.Category != _header.ActiveCategory)
                    continue;
                if (q.Length > 0 && item.DisplayName.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) < 0)
                    continue;
                filtered.Add(item);
            }

            _grid.SetItems(filtered);
            _header.ItemCount = filtered.Count;
            _header.Invalidate();
        }

        private void LaunchItem(DesktopItem item)
        {
            if (item == null) return;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(item.FullPath);
                psi.UseShellExecute = true;
                Process.Start(psi);
                if (!_header.IsPinned) HideAnimated();
            }
            catch (Exception ex)
            {
                _suppressDeactivate = true;
                MessageBox.Show("Не удалось открыть:\n" + ex.Message, "CleanDesktop", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _suppressDeactivate = false;
            }
        }

        private void ShowItemContextMenu(DesktopItem item, Point screenPt)
        {
            _contextItem = item;
            _itemMenu.Show(screenPt);
        }

        private void RenameContextItem()
        {
            if (_contextItem == null) return;
            _suppressDeactivate = true;
            try
            {
                string oldPath = _contextItem.FullPath;
                string dir = Path.GetDirectoryName(oldPath);
                string ext = _contextItem.IsDirectory ? "" : Path.GetExtension(oldPath);
                string baseName = _contextItem.IsDirectory
                    ? Path.GetFileName(oldPath)
                    : Path.GetFileNameWithoutExtension(oldPath);

                string newBase = PromptRename(baseName);
                if (!string.IsNullOrWhiteSpace(newBase) && newBase != baseName)
                {
                    string newPath = Path.Combine(dir, newBase.Trim() + ext);
                    if (_contextItem.IsDirectory)
                        Directory.Move(oldPath, newPath);
                    else
                        File.Move(oldPath, newPath);

                    _store.Reload();
                    ApplyFilter();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка переименования:\n" + ex.Message, "CleanDesktop", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                _suppressDeactivate = false;
            }
        }

        private void DeleteContextItem()
        {
            if (_contextItem == null) return;
            _suppressDeactivate = true;
            try
            {
                DialogResult res = MessageBox.Show(
                    "Переместить \"" + _contextItem.DisplayName + "\" в корзину?",
                    "CleanDesktop",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (res == DialogResult.Yes)
                {
                    NativeMethods.MoveToRecycleBin(_contextItem.FullPath);
                    _store.Reload();
                    ApplyFilter();
                }
            }
            finally
            {
                _suppressDeactivate = false;
            }
        }

        private string PromptRename(string currentName)
        {
            using (Form dlg = new Form())
            {
                dlg.Text = "Переименовать";
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ClientSize = new Size(UiScale.Px(340), UiScale.Px(106));
                dlg.BackColor = Color.FromArgb(14, 14, 18);
                dlg.ForeColor = Color.FromArgb(232, 234, 240);

                TextBox tb = new TextBox();
                tb.Text = currentName;
                tb.Bounds = new Rectangle(UiScale.Px(14), UiScale.Px(16), UiScale.Px(312), UiScale.Px(28));
                tb.BackColor = Color.FromArgb(24, 25, 31);
                tb.ForeColor = Color.White;
                tb.BorderStyle = BorderStyle.FixedSingle;
                tb.Font = new Font("Segoe UI", UiScale.PxF(13f), FontStyle.Regular, GraphicsUnit.Pixel);

                Button ok = new Button();
                ok.Text = "OK";
                ok.DialogResult = DialogResult.OK;
                ok.Bounds = new Rectangle(UiScale.Px(166), UiScale.Px(60), UiScale.Px(76), UiScale.Px(30));
                ok.FlatStyle = FlatStyle.Flat;
                ok.FlatAppearance.BorderSize = 0;
                ok.BackColor = Color.FromArgb(228, 230, 238);
                ok.ForeColor = Color.FromArgb(12, 12, 16);

                Button cancel = new Button();
                cancel.Text = "Отмена";
                cancel.DialogResult = DialogResult.Cancel;
                cancel.Bounds = new Rectangle(UiScale.Px(250), UiScale.Px(60), UiScale.Px(76), UiScale.Px(30));
                cancel.FlatStyle = FlatStyle.Flat;
                cancel.FlatAppearance.BorderSize = 0;
                cancel.BackColor = Color.FromArgb(34, 35, 42);
                cancel.ForeColor = Color.White;

                dlg.Controls.Add(tb);
                dlg.Controls.Add(ok);
                dlg.Controls.Add(cancel);
                dlg.AcceptButton = ok;
                dlg.CancelButton = cancel;

                return dlg.ShowDialog(this) == DialogResult.OK ? tb.Text : null;
            }
        }

        private void OnFilesDropped(object sender, DragEventArgs e)
        {
            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files == null || files.Length == 0) return;

            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            foreach (string src in files)
            {
                try
                {
                    string name = Path.GetFileName(src);
                    string dst = Path.Combine(desktop, name);
                    if (string.Equals(src, dst, StringComparison.OrdinalIgnoreCase)) continue;
                    if (File.Exists(src) && !File.Exists(dst))
                    {
                        File.Copy(src, dst);
                    }
                }
                catch { }
            }
            _store.Reload();
            ApplyFilter();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                UnregisterGlobalHotkey();
                _animTimer.Dispose();
                _itemMenu.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
