using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RemoteDriverSwitch
{
    internal enum StatusTone
    {
        Neutral,
        Info,
        Success,
        Warning,
        Error
    }

    internal enum ButtonKind
    {
        Primary,
        SecondaryAccent,
        Neutral
    }

    internal sealed class UiTheme : IDisposable
    {
        public bool HighContrast { get; private set; }
        public readonly Font BaseFont;
        public readonly Font BoldFont;
        public readonly Font TitleFont;
        public readonly Font SmallFont;
        public readonly Font SmallBoldFont;
        private readonly bool ownsBaseFont;

        public Color ChromeBack { get; private set; }
        public Color SurfaceBack { get; private set; }
        public Color SegmentTrack { get; private set; }
        public Color Border { get; private set; }
        public Color RowDivider { get; private set; }
        public Color TextPrimary { get; private set; }
        public Color TextSecondary { get; private set; }
        public Color TextMuted { get; private set; }
        public Color RowHoverBack { get; private set; }
        public Color RowSelectBack { get; private set; }

        public Color PrimaryBack { get; private set; }
        public Color PrimaryHover { get; private set; }
        public Color PrimaryPressed { get; private set; }
        public Color PrimaryBorder { get; private set; }
        public Color PrimaryText { get; private set; }

        public Color NeutralBtnBack { get; private set; }
        public Color NeutralBtnHover { get; private set; }
        public Color NeutralBtnPressed { get; private set; }
        public Color NeutralBtnBorder { get; private set; }
        public Color NeutralBtnText { get; private set; }

        public Color DisabledBtnBack { get; private set; }
        public Color DisabledBtnBorder { get; private set; }
        public Color DisabledBtnText { get; private set; }

        public Color FocusRing { get; private set; }

        public UiTheme(Font fallbackFont)
        {
            BaseFont = ResolveAppleStyleFont(fallbackFont, out ownsBaseFont);
            FontFamily family = BaseFont.FontFamily;
            BoldFont = new Font(family, BaseFont.SizeInPoints, FontStyle.Bold);
            TitleFont = new Font(family, BaseFont.SizeInPoints + 1.5f, FontStyle.Bold);
            float smallSize = BaseFont.SizeInPoints > 8.5f ? BaseFont.SizeInPoints - 0.65f : BaseFont.SizeInPoints;
            SmallFont = new Font(family, smallSize, FontStyle.Regular);
            SmallBoldFont = new Font(family, smallSize, FontStyle.Bold);
            RefreshColors();
        }

        public void RefreshColors()
        {
            HighContrast = SystemInformation.HighContrast;
            if (HighContrast)
            {
                ChromeBack = SystemColors.Control;
                SurfaceBack = SystemColors.Window;
                SegmentTrack = SystemColors.Control;
                Border = SystemColors.WindowFrame;
                RowDivider = SystemColors.GrayText;
                TextPrimary = SystemColors.WindowText;
                TextSecondary = SystemColors.WindowText;
                TextMuted = SystemColors.GrayText;
                RowHoverBack = SystemColors.Window;
                RowSelectBack = SystemColors.Highlight;

                PrimaryBack = SystemColors.Highlight;
                PrimaryHover = SystemColors.Highlight;
                PrimaryPressed = SystemColors.Highlight;
                PrimaryBorder = SystemColors.WindowFrame;
                PrimaryText = SystemColors.HighlightText;

                NeutralBtnBack = SystemColors.Control;
                NeutralBtnHover = SystemColors.Highlight;
                NeutralBtnPressed = SystemColors.Highlight;
                NeutralBtnBorder = SystemColors.WindowFrame;
                NeutralBtnText = SystemColors.ControlText;

                DisabledBtnBack = SystemColors.Control;
                DisabledBtnBorder = SystemColors.GrayText;
                DisabledBtnText = SystemColors.GrayText;
                FocusRing = SystemColors.Highlight;
            }
            else
            {
                ChromeBack = Color.FromArgb(246, 246, 247);
                SurfaceBack = Color.White;
                SegmentTrack = Color.FromArgb(235, 235, 238);
                Border = Color.FromArgb(228, 228, 231);
                RowDivider = Color.FromArgb(241, 241, 244);
                TextPrimary = Color.FromArgb(29, 29, 31);
                TextSecondary = Color.FromArgb(110, 110, 115);
                TextMuted = Color.FromArgb(142, 142, 147);
                RowHoverBack = Color.FromArgb(250, 250, 251);
                RowSelectBack = Color.FromArgb(237, 244, 255);

                PrimaryBack = Color.FromArgb(29, 29, 31);
                PrimaryHover = Color.FromArgb(52, 52, 56);
                PrimaryPressed = Color.FromArgb(12, 12, 14);
                PrimaryBorder = Color.FromArgb(29, 29, 31);
                PrimaryText = Color.White;

                NeutralBtnBack = Color.White;
                NeutralBtnHover = Color.FromArgb(244, 244, 246);
                NeutralBtnPressed = Color.FromArgb(234, 234, 238);
                NeutralBtnBorder = Color.FromArgb(210, 210, 215);
                NeutralBtnText = Color.FromArgb(29, 29, 31);

                DisabledBtnBack = Color.FromArgb(242, 242, 244);
                DisabledBtnBorder = Color.FromArgb(228, 228, 231);
                DisabledBtnText = Color.FromArgb(174, 174, 178);
                FocusRing = Color.FromArgb(0, 122, 255);
            }
        }

        private static Font ResolveAppleStyleFont(Font fallback, out bool created)
        {
            string[] preferred = {
                "PingFang SC",
                "苹方-简",
                "SF Pro Text",
                "HarmonyOS Sans SC",
                "MiSans",
                "Noto Sans SC",
                "Microsoft YaHei UI"
            };
            float size = fallback != null ? fallback.SizeInPoints : 9f;
            if (size < 8.75f) size = 9f;
            try
            {
                using (InstalledFontCollection fonts = new InstalledFontCollection())
                {
                    FontFamily[] families = fonts.Families;
                    try
                    {
                        foreach (string name in preferred)
                        {
                            foreach (FontFamily family in families)
                            {
                                if (string.Equals(family.Name, name, StringComparison.OrdinalIgnoreCase))
                                {
                                    Font match = new Font(family.Name, size, FontStyle.Regular);
                                    created = true;
                                    return match;
                                }
                            }
                        }
                    }
                    finally { foreach (FontFamily family in families) family.Dispose(); }
                }
            }
            catch
            {
            }
            created = false;
            return fallback ?? SystemFonts.MessageBoxFont;
        }

        public Color StatusDot(StatusTone tone)
        {
            if (HighContrast) return tone == StatusTone.Neutral ? SystemColors.GrayText : SystemColors.Highlight;
            switch (tone)
            {
                case StatusTone.Info: return Color.FromArgb(0, 122, 255);
                case StatusTone.Success: return Color.FromArgb(40, 167, 69);
                case StatusTone.Warning: return Color.FromArgb(217, 119, 6);
                case StatusTone.Error: return Color.FromArgb(220, 38, 38);
                default: return Color.FromArgb(142, 142, 147);
            }
        }

        public Color StatusText(StatusTone tone)
        {
            if (HighContrast) return SystemColors.WindowText;
            switch (tone)
            {
                case StatusTone.Info: return Color.FromArgb(0, 102, 204);
                case StatusTone.Success: return Color.FromArgb(26, 127, 55);
                case StatusTone.Warning: return Color.FromArgb(178, 80, 0);
                case StatusTone.Error: return Color.FromArgb(198, 40, 40);
                default: return Color.FromArgb(110, 110, 115);
            }
        }

        public Color ErrorRowBack()
        {
            return HighContrast ? SystemColors.Window : Color.FromArgb(255, 245, 245);
        }

        public void Dispose()
        {
            BoldFont.Dispose();
            TitleFont.Dispose();
            SmallFont.Dispose();
            SmallBoldFont.Dispose();
            if (ownsBaseFont) BaseFont.Dispose();
        }
    }

    internal static class NativeUi
    {
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

        public static void ApplyExplorerTheme(Control control)
        {
            if (control == null || !control.IsHandleCreated || SystemInformation.HighContrast) return;
            try { SetWindowTheme(control.Handle, "Explorer", null); }
            catch { }
        }

        public static void EnableDoubleBuffering(Control control)
        {
            if (control == null) return;
            try
            {
                PropertyInfo prop = typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);
                if (prop != null) prop.SetValue(control, true, null);
            }
            catch { }
        }

        public static float GetDpiScale(Control control)
        {
            try
            {
                using (Graphics g = control != null && control.IsHandleCreated ? control.CreateGraphics() : Graphics.FromHwnd(IntPtr.Zero))
                {
                    if (g.DpiX > 0f) return g.DpiX / 96f;
                }
            }
            catch { }
            return 1f;
        }

        public static GraphicsPath CreateRoundedRect(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float r = Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2f);
            if (r <= 0.5f)
            {
                path.AddRectangle(rect);
                return path;
            }
            float d = r * 2f;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal sealed class SegmentedSwitch : Control
    {
        private UiTheme theme;
        private readonly string[] labels = { "组件与驱动", "运行记录" };
        private int selectedIndex;
        private int hoveredIndex = -1;

        public event EventHandler SelectedIndexChanged;

        public SegmentedSwitch()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public int SelectedIndex
        {
            get { return selectedIndex; }
            set
            {
                int next = value < 0 ? 0 : (value >= labels.Length ? labels.Length - 1 : value);
                if (selectedIndex == next) return;
                selectedIndex = next;
                Invalidate();
                EventHandler handler = SelectedIndexChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        public void SetLabel(int index, string text)
        {
            if (index < 0 || index >= labels.Length) return;
            if (labels[index] == text) return;
            labels[index] = text;
            Invalidate();
        }

        public void ApplyTheme(UiTheme currentTheme)
        {
            theme = currentTheme;
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int idx = e.X < Width / 2 ? 0 : 1;
            if (hoveredIndex != idx)
            {
                hoveredIndex = idx;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hoveredIndex = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Focus();
                SelectedIndex = e.X < Width / 2 ? 0 : 1;
            }
            base.OnMouseDown(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Left || keyData == Keys.Right) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left) { SelectedIndex = 0; e.Handled = true; }
            else if (e.KeyCode == Keys.Right) { SelectedIndex = 1; e.Handled = true; }
            else if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { SelectedIndex = selectedIndex == 0 ? 1 : 0; e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Color outer = Parent != null ? Parent.BackColor : Color.White;
            using (SolidBrush bg = new SolidBrush(outer)) g.FillRectangle(bg, ClientRectangle);
            if (theme == null || Width <= 8 || Height <= 6) return;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = NativeUi.GetDpiScale(this);
            float radius = theme.HighContrast ? 0f : 5.5f * scale;
            RectangleF trackRect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);

            using (GraphicsPath trackPath = NativeUi.CreateRoundedRect(trackRect, radius))
            using (SolidBrush trackFill = new SolidBrush(theme.SegmentTrack))
            {
                g.FillPath(trackFill, trackPath);
                if (theme.HighContrast)
                {
                    using (Pen pen = new Pen(SystemColors.WindowFrame)) g.DrawPath(pen, trackPath);
                }
            }

            int pad = Math.Max(2, (int)Math.Round(2f * scale));
            int half = (Width - pad * 2) / 2;
            for (int i = 0; i < 2; i++)
            {
                Rectangle segBounds = i == 0
                    ? new Rectangle(pad, pad, half, Height - pad * 2)
                    : new Rectangle(pad + half, pad, Width - pad * 2 - half, Height - pad * 2);

                bool active = i == selectedIndex;
                if (active)
                {
                    RectangleF pillRect = new RectangleF(segBounds.X, segBounds.Y, segBounds.Width - 0.5f, segBounds.Height - 0.5f);
                    float pillRadius = theme.HighContrast ? 0f : 4f * scale;
                    using (GraphicsPath pillPath = NativeUi.CreateRoundedRect(pillRect, pillRadius))
                    using (SolidBrush pillFill = new SolidBrush(theme.HighContrast ? SystemColors.Highlight : theme.SurfaceBack))
                    using (Pen pillBorder = new Pen(theme.HighContrast ? SystemColors.WindowFrame : Color.FromArgb(216, 216, 222), 1f))
                    {
                        g.FillPath(pillFill, pillPath);
                        g.DrawPath(pillBorder, pillPath);
                    }
                }

                Color textColor = active
                    ? (theme.HighContrast ? SystemColors.HighlightText : theme.TextPrimary)
                    : (hoveredIndex == i && !theme.HighContrast ? theme.TextPrimary : theme.TextSecondary);
                Font font = active ? theme.SmallBoldFont : theme.SmallFont;
                TextRenderer.DrawText(g, labels[i], font, segBounds, textColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }

            if (Focused && ShowFocusCues)
            {
                using (GraphicsPath focusPath = NativeUi.CreateRoundedRect(trackRect, radius))
                using (Pen focusPen = new Pen(theme.FocusRing, 1.5f))
                {
                    g.DrawPath(focusPen, focusPath);
                }
            }
        }
    }

    internal sealed class SoftwareCellCard : Control
    {
        private UiTheme theme;
        private string appName = string.Empty;
        private string versionText = string.Empty;
        private string processLabel = "扫描中…";
        private string serviceLabel = "—";
        private bool installed;
        private bool processRunning;
        private bool serviceDetected;
        private bool serviceRunning;
        public bool DrawRightDivider;

        public SoftwareCellCard()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            TabStop = false;
        }

        public void ApplyTheme(UiTheme currentTheme)
        {
            theme = currentTheme;
            BackColor = currentTheme != null ? currentTheme.SurfaceBack : Color.White;
            Invalidate();
        }

        public void SetInitialName(string name)
        {
            appName = name ?? string.Empty;
            Invalidate();
        }

        public void UpdateSoftware(SoftwareInfo app)
        {
            if (app == null) return;
            appName = app.Name ?? string.Empty;
            installed = app.Installed;
            processRunning = app.ProcessRunning;
            serviceDetected = app.ServiceDetected;
            serviceRunning = app.ServiceRunning;
            versionText = installed && app.Version.Length > 0 ? "v" + app.Version : string.Empty;
            if (!installed)
            {
                processLabel = "未检测到";
                serviceLabel = string.Empty;
            }
            else
            {
                processLabel = processRunning ? "运行中" : "未发现";
                serviceLabel = !serviceDetected ? "未发现" : (serviceRunning ? "运行中" : "已停止");
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (SolidBrush bg = new SolidBrush(BackColor)) g.FillRectangle(bg, ClientRectangle);
            if (theme == null) return;

            float scale = NativeUi.GetDpiScale(this);
            int padX = (int)Math.Round(16f * scale);
            int topY = (int)Math.Round(9f * scale);
            int row1H = (int)Math.Round(18f * scale);
            int row2Y = (int)Math.Round(30f * scale);
            int row2H = (int)Math.Round(17f * scale);
            int innerW = Math.Max(10, Width - padX * 2);

            Color nameColor = installed ? theme.TextPrimary : theme.TextMuted;
            Size ns = TextRenderer.MeasureText(g, appName, theme.BoldFont, new Size(innerW, row1H), TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            int nameW = Math.Min(innerW, ns.Width + 6);
            int versionW = 0;
            if (versionText.Length > 0 && innerW - nameW > 24)
            {
                versionW = innerW - nameW - 4;
                Rectangle verRect = new Rectangle(Width - padX - versionW, topY + 1, versionW, row1H);
                TextRenderer.DrawText(g, versionText, theme.SmallFont, verRect, theme.TextMuted, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }

            Rectangle nameRect = new Rectangle(padX, topY, Math.Max(10, innerW - versionW), row1H);
            TextRenderer.DrawText(g, appName, theme.BoldFont, nameRect, nameColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            if (!installed)
            {
                Rectangle emptyRect = new Rectangle(padX, row2Y, innerW, row2H);
                TextRenderer.DrawText(g, processLabel, theme.SmallFont, emptyRect, theme.TextMuted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                return;
            }

            int halfW = innerW / 2;
            DrawMiniStatus(g, padX, row2Y, halfW, row2H, "进程", processLabel, processRunning, scale);
            DrawMiniStatus(g, padX + halfW, row2Y, innerW - halfW, row2H, "服务", serviceLabel, serviceDetected && serviceRunning, scale);

            if (DrawRightDivider)
            {
                int vInset = (int)Math.Round(10f * scale);
                using (Pen div = new Pen(theme.RowDivider, 1f))
                {
                    g.DrawLine(div, Width - 1, vInset, Width - 1, Height - vInset);
                }
            }
        }

        private void DrawMiniStatus(Graphics g, int x, int y, int width, int height, string prefix, string value, bool active, float scale)
        {
            Size prefixSize = TextRenderer.MeasureText(g, prefix, theme.SmallFont, new Size(width, height), TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            Rectangle prefixRect = new Rectangle(x, y, prefixSize.Width + 2, height);
            TextRenderer.DrawText(g, prefix, theme.SmallFont, prefixRect, theme.TextMuted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

            int valX = x + prefixSize.Width + (int)Math.Round(5f * scale);
            if (active && !theme.HighContrast)
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float dot = 5f * scale;
                using (SolidBrush b = new SolidBrush(theme.StatusDot(StatusTone.Success)))
                {
                    g.FillEllipse(b, valX, y + (height - dot) / 2f, dot, dot);
                }
                valX += (int)Math.Round(dot + 4f * scale);
            }

            Color valColor = active ? theme.StatusText(StatusTone.Success) : (value == "已停止" ? theme.TextSecondary : theme.TextMuted);
            Font valFont = active ? theme.SmallBoldFont : theme.SmallFont;
            Rectangle valRect = new Rectangle(valX, y, Math.Max(1, x + width - valX), height);
            TextRenderer.DrawText(g, value, valFont, valRect, valColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    internal sealed class AppleListView : ListView
    {
        private UiTheme theme;

        public AppleListView()
        {
            DoubleBuffered = true;
        }

        public void ApplyTheme(UiTheme currentTheme)
        {
            theme = currentTheme;
            if (theme == null) return;
            Font = theme.BaseFont;
            BackColor = theme.SurfaceBack;
            ForeColor = theme.TextPrimary;
            GridLines = theme.HighContrast;
            OwnerDraw = !theme.HighContrast;
            Invalidate();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (!OwnerDraw) NativeUi.ApplyExplorerTheme(this);
        }

        protected override void OnDrawColumnHeader(DrawListViewColumnHeaderEventArgs e)
        {
            if (theme == null || theme.HighContrast)
            {
                e.DrawDefault = true;
                return;
            }
            Graphics g = e.Graphics;
            using (SolidBrush bg = new SolidBrush(theme.SurfaceBack))
            {
                g.FillRectangle(bg, e.Bounds);
            }
            using (Pen bottom = new Pen(theme.Border, 1f))
            {
                g.DrawLine(bottom, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            }
            int padLeft = e.ColumnIndex == 0 ? (int)Math.Round(16f * NativeUi.GetDpiScale(this)) : 6;
            Rectangle textRect = new Rectangle(e.Bounds.X + padLeft, e.Bounds.Y, Math.Max(1, e.Bounds.Width - padLeft - 6), e.Bounds.Height - 1);
            TextRenderer.DrawText(g, e.Header.Text, theme.SmallFont, textRect, theme.TextMuted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        protected override void OnDrawItem(DrawListViewItemEventArgs e)
        {
            if (theme == null || theme.HighContrast)
            {
                e.DrawDefault = true;
            }
        }

        protected override void OnDrawSubItem(DrawListViewSubItemEventArgs e)
        {
            if (theme == null || theme.HighContrast)
            {
                e.DrawDefault = true;
                return;
            }

            Graphics g = e.Graphics;
            bool selected = e.Item.Selected;
            Color back = selected ? theme.RowSelectBack : e.SubItem.BackColor;
            if (back.IsEmpty) back = theme.SurfaceBack;

            using (SolidBrush bg = new SolidBrush(back))
            {
                g.FillRectangle(bg, e.Bounds);
            }

            float scale = NativeUi.GetDpiScale(this);
            int outerInset = (int)Math.Round(16f * scale);
            int lineLeft = e.ColumnIndex == 0 ? e.Bounds.Left + outerInset : e.Bounds.Left;
            int lineRight = e.ColumnIndex == Columns.Count - 1 ? e.Bounds.Right - outerInset : e.Bounds.Right;
            if (lineRight > lineLeft)
            {
                using (Pen rowLine = new Pen(theme.RowDivider, 1f))
                {
                    g.DrawLine(rowLine, lineLeft, e.Bounds.Bottom - 1, lineRight, e.Bounds.Bottom - 1);
                }
            }

            int padLeft = e.ColumnIndex == 0 ? outerInset : 6;
            int padRight = e.ColumnIndex == Columns.Count - 1 ? outerInset : 6;
            string text = e.SubItem.Text ?? string.Empty;
            Color fore = e.SubItem.ForeColor;
            Font font = e.SubItem.Font ?? theme.BaseFont;

            Rectangle textRect = new Rectangle(e.Bounds.X + padLeft, e.Bounds.Y, Math.Max(1, e.Bounds.Width - padLeft - padRight), e.Bounds.Height - 1);
            TextRenderer.DrawText(g, text, font, textRect, fore, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            if (selected && Focused && ShowFocusCues && e.ColumnIndex == 0)
            {
                Rectangle focusRect = new Rectangle(e.Bounds.X + 2, e.Bounds.Y + 1, Math.Max(1, e.Bounds.Width - 4), Math.Max(1, e.Bounds.Height - 3));
                ControlPaint.DrawFocusRectangle(g, focusRect);
            }
        }
    }

    internal sealed class ActionButton : Button
    {
        private UiTheme theme;
        private ButtonKind kind;
        private bool hovered;
        private bool pressed;

        public ActionButton(ButtonKind kind)
        {
            this.kind = kind;
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            UseMnemonic = false;
        }

        public ButtonKind Kind
        {
            get { return kind; }
            set
            {
                if (kind == value) return;
                kind = value;
                SyncNativeStyle();
                Invalidate();
            }
        }

        public void ApplyTheme(UiTheme value)
        {
            theme = value;
            SyncNativeStyle();
            Invalidate();
        }

        private void SyncNativeStyle()
        {
            if (theme == null) return;
            if (theme.HighContrast)
            {
                FlatStyle = FlatStyle.System;
                UseVisualStyleBackColor = true;
                Font = kind == ButtonKind.Primary ? theme.BoldFont : theme.BaseFont;
            }
            else
            {
                FlatStyle = FlatStyle.Standard;
                UseVisualStyleBackColor = false;
                BackColor = Parent != null ? Parent.BackColor : theme.ChromeBack;
                Font = kind == ButtonKind.Primary ? theme.SmallBoldFont : theme.SmallFont;
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hovered = true;
            base.OnMouseEnter(e);
            if (theme != null && !theme.HighContrast) Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hovered = false;
            pressed = false;
            base.OnMouseLeave(e);
            if (theme != null && !theme.HighContrast) Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            if (mevent.Button == MouseButtons.Left) pressed = true;
            base.OnMouseDown(mevent);
            if (theme != null && !theme.HighContrast) Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            pressed = false;
            base.OnMouseUp(mevent);
            if (theme != null && !theme.HighContrast) Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!Enabled)
            {
                hovered = false;
                pressed = false;
            }
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            if (theme != null && !theme.HighContrast) Invalidate();
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            if (theme == null || theme.HighContrast)
            {
                base.OnPaint(pevent);
                return;
            }

            Graphics g = pevent.Graphics;
            Color outerBack = Parent != null ? Parent.BackColor : theme.ChromeBack;
            using (SolidBrush bg = new SolidBrush(outerBack))
            {
                g.FillRectangle(bg, ClientRectangle);
            }
            if (Width <= 4 || Height <= 4) return;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = NativeUi.GetDpiScale(this);
            float radius = 5f * scale;
            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);

            Color fill;
            Color border;
            Color text;
            if (!Enabled)
            {
                fill = theme.DisabledBtnBack;
                border = theme.DisabledBtnBorder;
                text = theme.DisabledBtnText;
            }
            else if (kind == ButtonKind.Primary)
            {
                fill = pressed ? theme.PrimaryPressed : hovered ? theme.PrimaryHover : theme.PrimaryBack;
                border = theme.PrimaryBorder;
                text = theme.PrimaryText;
            }
            else
            {
                fill = pressed ? theme.NeutralBtnPressed : hovered ? theme.NeutralBtnHover : theme.NeutralBtnBack;
                border = theme.NeutralBtnBorder;
                text = theme.NeutralBtnText;
            }

            bool showFocus = Focused && Enabled && ShowFocusCues;
            using (GraphicsPath path = NativeUi.CreateRoundedRect(rect, radius))
            using (SolidBrush fillBrush = new SolidBrush(fill))
            using (Pen borderPen = new Pen(showFocus ? theme.FocusRing : border, showFocus ? 1.5f : 1f))
            {
                g.FillPath(fillBrush, path);
                g.DrawPath(borderPen, path);
            }

            Rectangle textRect = new Rectangle(6, 0, Math.Max(1, Width - 12), Height);
            TextRenderer.DrawText(g, Text, Font, textRect, text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }
}
