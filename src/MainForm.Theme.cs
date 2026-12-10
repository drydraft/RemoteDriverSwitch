using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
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
        SecondarySoft,
        SecondaryAccent,
        Ghost,
        GhostDanger,
        Neutral
    }

    internal enum ActionGlyph
    {
        None,
        Power,
        Restore,
        Refresh,
        Folder,
        Update,
        Exit
    }

    internal sealed class UiTheme : IDisposable
    {
        public bool HighContrast { get; private set; }
        public readonly Font BaseFont;
        public readonly Font BoldFont;
        public readonly Font TitleFont;
        public readonly Font AppTitleFont;
        public readonly Font SmallFont;
        public readonly Font SmallBoldFont;
        public readonly Font MicroFont;
        private readonly bool ownsBaseFont;

        public Color SidebarBack { get; private set; }
        public Color SidebarHover { get; private set; }
        public Color ChromeBack { get; private set; }
        public Color SurfaceBack { get; private set; }
        public Color Border { get; private set; }
        public Color WindowBorder { get; private set; }
        public Color RowDivider { get; private set; }
        public Color TextPrimary { get; private set; }
        public Color TextSecondary { get; private set; }
        public Color TextMuted { get; private set; }
        public Color RowHoverBack { get; private set; }
        public Color RowSelectBack { get; private set; }

        public Color BrandAccent { get; private set; }
        public Color BrandEmerald { get; private set; }

        public Color PrimaryBack { get; private set; }
        public Color PrimaryHover { get; private set; }
        public Color PrimaryPressed { get; private set; }
        public Color PrimaryText { get; private set; }

        public Color SoftBtnBack { get; private set; }
        public Color SoftBtnHover { get; private set; }
        public Color SoftBtnPressed { get; private set; }
        public Color SoftBtnText { get; private set; }

        public Color AccentBack { get; private set; }
        public Color AccentHover { get; private set; }
        public Color AccentPressed { get; private set; }
        public Color AccentText { get; private set; }

        public Color GhostHover { get; private set; }
        public Color GhostPressed { get; private set; }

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
            BaseFont = ResolveUiFont(fallbackFont, out ownsBaseFont);
            FontFamily family = BaseFont.FontFamily;
            float basePt = BaseFont.SizeInPoints;
            BoldFont = new Font(family, basePt, FontStyle.Bold);
            TitleFont = new Font(family, basePt + 2.2f, FontStyle.Bold);
            AppTitleFont = new Font(family, basePt + 1.4f, FontStyle.Bold);
            float smallPt = basePt > 8.5f ? basePt - 0.55f : basePt;
            SmallFont = new Font(family, smallPt, FontStyle.Regular);
            SmallBoldFont = new Font(family, smallPt, FontStyle.Bold);
            float microPt = Math.Max(7.75f, basePt - 0.9f);
            MicroFont = new Font(family, microPt, FontStyle.Regular);
            RefreshColors();
        }

        public void RefreshColors()
        {
            HighContrast = SystemInformation.HighContrast;
            if (HighContrast)
            {
                SidebarBack = SystemColors.Control;
                SidebarHover = SystemColors.Highlight;
                ChromeBack = SystemColors.Control;
                SurfaceBack = SystemColors.Window;
                Border = SystemColors.WindowFrame;
                WindowBorder = SystemColors.WindowFrame;
                RowDivider = SystemColors.GrayText;
                TextPrimary = SystemColors.WindowText;
                TextSecondary = SystemColors.WindowText;
                TextMuted = SystemColors.GrayText;
                RowHoverBack = SystemColors.Window;
                RowSelectBack = SystemColors.Highlight;

                BrandAccent = SystemColors.Highlight;
                BrandEmerald = SystemColors.Highlight;

                PrimaryBack = SystemColors.Highlight;
                PrimaryHover = SystemColors.Highlight;
                PrimaryPressed = SystemColors.Highlight;
                PrimaryText = SystemColors.HighlightText;

                SoftBtnBack = SystemColors.Control;
                SoftBtnHover = SystemColors.Highlight;
                SoftBtnPressed = SystemColors.Highlight;
                SoftBtnText = SystemColors.ControlText;

                AccentBack = SystemColors.Highlight;
                AccentHover = SystemColors.Highlight;
                AccentPressed = SystemColors.Highlight;
                AccentText = SystemColors.HighlightText;

                GhostHover = SystemColors.Control;
                GhostPressed = SystemColors.Control;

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
                // Seamless big-tech desktop split-shell palette (Feishu / Linear / Apple inspired)
                SidebarBack = Color.FromArgb(246, 247, 249);
                SidebarHover = Color.FromArgb(236, 238, 243);
                ChromeBack = Color.White;
                SurfaceBack = Color.White;
                Border = Color.FromArgb(234, 236, 240);
                WindowBorder = Color.FromArgb(212, 216, 224);
                RowDivider = Color.FromArgb(242, 244, 247);

                TextPrimary = Color.FromArgb(20, 23, 28);
                TextSecondary = Color.FromArgb(82, 89, 102);
                TextMuted = Color.FromArgb(142, 150, 163);
                RowHoverBack = Color.FromArgb(248, 249, 251);
                RowSelectBack = Color.FromArgb(241, 243, 247);

                BrandAccent = Color.FromArgb(22, 25, 31);
                BrandEmerald = Color.FromArgb(16, 178, 118);

                PrimaryBack = Color.FromArgb(24, 27, 34);
                PrimaryHover = Color.FromArgb(42, 46, 56);
                PrimaryPressed = Color.FromArgb(14, 16, 20);
                PrimaryText = Color.White;

                SoftBtnBack = Color.FromArgb(234, 237, 242);
                SoftBtnHover = Color.FromArgb(224, 228, 235);
                SoftBtnPressed = Color.FromArgb(214, 219, 227);
                SoftBtnText = Color.FromArgb(30, 34, 42);

                AccentBack = Color.FromArgb(15, 164, 108);
                AccentHover = Color.FromArgb(13, 148, 97);
                AccentPressed = Color.FromArgb(11, 130, 85);
                AccentText = Color.White;

                GhostHover = Color.FromArgb(241, 243, 246);
                GhostPressed = Color.FromArgb(232, 235, 240);

                NeutralBtnBack = Color.White;
                NeutralBtnHover = Color.FromArgb(247, 248, 250);
                NeutralBtnPressed = Color.FromArgb(238, 240, 244);
                NeutralBtnBorder = Color.FromArgb(220, 224, 231);
                NeutralBtnText = Color.FromArgb(30, 34, 42);

                DisabledBtnBack = Color.FromArgb(239, 241, 244);
                DisabledBtnBorder = Color.FromArgb(232, 235, 239);
                DisabledBtnText = Color.FromArgb(168, 174, 184);
                FocusRing = Color.FromArgb(52, 58, 70);
            }
        }

        private static Font ResolveUiFont(Font fallback, out bool created)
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
            float size = fallback != null ? fallback.SizeInPoints : 9.25f;
            if (size < 9.25f) size = 9.25f;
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
            catch { }
            created = false;
            return fallback ?? SystemFonts.MessageBoxFont;
        }

        public Color StatusDot(StatusTone tone)
        {
            if (HighContrast) return tone == StatusTone.Neutral ? SystemColors.GrayText : SystemColors.Highlight;
            switch (tone)
            {
                case StatusTone.Info: return Color.FromArgb(74, 82, 96);
                case StatusTone.Success: return Color.FromArgb(16, 178, 118);
                case StatusTone.Warning: return Color.FromArgb(217, 134, 34);
                case StatusTone.Error: return Color.FromArgb(217, 68, 68);
                default: return Color.FromArgb(164, 171, 182);
            }
        }

        public Color StatusText(StatusTone tone)
        {
            if (HighContrast) return SystemColors.WindowText;
            switch (tone)
            {
                case StatusTone.Info: return Color.FromArgb(46, 52, 64);
                case StatusTone.Success: return Color.FromArgb(13, 138, 92);
                case StatusTone.Warning: return Color.FromArgb(166, 96, 18);
                case StatusTone.Error: return Color.FromArgb(186, 46, 46);
                default: return Color.FromArgb(116, 124, 138);
            }
        }

        public Color StatusPillBack(StatusTone tone)
        {
            if (HighContrast) return SystemColors.Control;
            switch (tone)
            {
                case StatusTone.Info: return Color.FromArgb(241, 243, 246);
                case StatusTone.Success: return Color.FromArgb(234, 248, 242);
                case StatusTone.Warning: return Color.FromArgb(254, 246, 232);
                case StatusTone.Error: return Color.FromArgb(254, 240, 240);
                default: return Color.FromArgb(244, 245, 248);
            }
        }

        public Color StatusPillBorder(StatusTone tone)
        {
            if (HighContrast) return SystemColors.WindowFrame;
            switch (tone)
            {
                case StatusTone.Info: return Color.FromArgb(224, 228, 234);
                case StatusTone.Success: return Color.FromArgb(204, 237, 222);
                case StatusTone.Warning: return Color.FromArgb(245, 222, 184);
                case StatusTone.Error: return Color.FromArgb(246, 208, 208);
                default: return Color.FromArgb(232, 235, 240);
            }
        }

        public Color ErrorRowBack()
        {
            return HighContrast ? SystemColors.Window : Color.FromArgb(254, 248, 248);
        }

        public void Dispose()
        {
            BoldFont.Dispose();
            TitleFont.Dispose();
            AppTitleFont.Dispose();
            SmallFont.Dispose();
            SmallBoldFont.Dispose();
            MicroFont.Dispose();
            if (ownsBaseFont) BaseFont.Dispose();
        }
    }

    internal static class NativeUi
    {
        private const int WM_NCLBUTTONDOWN = 0x00A1;
        private const int HT_CAPTION = 0x0002;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWCP_ROUND = 2;

        [StructLayout(LayoutKind.Sequential)]
        private struct MARGINS
        {
            public int Left;
            public int Right;
            public int Top;
            public int Bottom;
        }

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("dwmapi.dll")]
        private static extern int DwmExtendFrameIntoClientArea(IntPtr hWnd, ref MARGINS pMarInset);

        private static readonly Dictionary<string, Bitmap> BrandIconCache = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);

        public static void ApplyModernWindowChrome(Form form)
        {
            if (form == null || !form.IsHandleCreated || SystemInformation.HighContrast) return;
            try
            {
                int pref = DWMWCP_ROUND;
                DwmSetWindowAttribute(form.Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref pref, sizeof(int));
            }
            catch { }
            try
            {
                MARGINS margins = new MARGINS { Left = 1, Right = 1, Top = 1, Bottom = 1 };
                DwmExtendFrameIntoClientArea(form.Handle, ref margins);
            }
            catch { }
        }

        public static void DragWindow(Form form)
        {
            if (form == null || !form.IsHandleCreated) return;
            try
            {
                ReleaseCapture();
                SendMessage(form.Handle, WM_NCLBUTTONDOWN, (IntPtr)HT_CAPTION, IntPtr.Zero);
            }
            catch { }
        }

        public static Bitmap GetOfficialBrandIcon(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            Bitmap cached;
            if (BrandIconCache.TryGetValue(id, out cached)) return cached;
            string resourceName = "RemoteDriverSwitch.Icons." + id + ".png";
            try
            {
                Assembly asm = typeof(NativeUi).Assembly;
                using (Stream stream = asm.GetManifestResourceStream(resourceName))
                {
                    if (stream != null)
                    {
                        using (Image loaded = Image.FromStream(stream))
                        {
                            Bitmap copy = new Bitmap(loaded);
                            BrandIconCache[id] = copy;
                            return copy;
                        }
                    }
                }
            }
            catch { }
            return null;
        }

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

        public static float GetDpiScale(Graphics g)
        {
            if (g != null && g.DpiX > 0f) return g.DpiX / 96f;
            return 1f;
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

        public static void DrawGlyph(Graphics g, ActionGlyph glyph, float cx, float cy, float size, Color color, float scale)
        {
            if (glyph == ActionGlyph.None) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float r = size / 2f;
            using (Pen pen = new Pen(color, 1.35f * scale))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;

                if (glyph == ActionGlyph.Power)
                {
                    g.DrawArc(pen, cx - r * 0.85f, cy - r * 0.8f, r * 1.7f, r * 1.7f, -52f, 284f);
                    g.DrawLine(pen, cx, cy - r * 0.95f, cx, cy - r * 0.05f);
                }
                else if (glyph == ActionGlyph.Restore)
                {
                    g.DrawArc(pen, cx - r * 0.82f, cy - r * 0.82f, r * 1.64f, r * 1.64f, -145f, 295f);
                    float ax = cx - r * 0.68f;
                    float ay = cy - r * 0.48f;
                    g.DrawLine(pen, ax, ay, ax - r * 0.12f, ay - r * 0.42f);
                    g.DrawLine(pen, ax, ay, ax + r * 0.42f, ay + r * 0.02f);
                }
                else if (glyph == ActionGlyph.Refresh)
                {
                    g.DrawArc(pen, cx - r * 0.8f, cy - r * 0.8f, r * 1.6f, r * 1.6f, 25f, 290f);
                    float ax = cx + r * 0.72f;
                    float ay = cy - r * 0.36f;
                    g.DrawLine(pen, ax, ay, ax + r * 0.08f, ay - r * 0.42f);
                    g.DrawLine(pen, ax, ay, ax - r * 0.38f, ay + r * 0.05f);
                }
                else if (glyph == ActionGlyph.Folder)
                {
                    float w = size * 0.96f;
                    float h = size * 0.74f;
                    float x0 = cx - w / 2f;
                    float y0 = cy - h / 2f;
                    PointF[] pts = new PointF[] {
                        new PointF(x0, y0 + h * 0.22f),
                        new PointF(x0, y0 + h),
                        new PointF(x0 + w, y0 + h),
                        new PointF(x0 + w, y0 + h * 0.22f),
                        new PointF(x0 + w * 0.48f, y0 + h * 0.22f),
                        new PointF(x0 + w * 0.36f, y0),
                        new PointF(x0, y0),
                        new PointF(x0, y0 + h * 0.22f)
                    };
                    g.DrawLines(pen, pts);
                }
                else if (glyph == ActionGlyph.Update)
                {
                    g.DrawLine(pen, cx, cy + r * 0.65f, cx, cy - r * 0.65f);
                    g.DrawLine(pen, cx, cy - r * 0.65f, cx - r * 0.48f, cy - r * 0.16f);
                    g.DrawLine(pen, cx, cy - r * 0.65f, cx + r * 0.48f, cy - r * 0.16f);
                    g.DrawLine(pen, cx - r * 0.62f, cy + r * 0.82f, cx + r * 0.62f, cy + r * 0.82f);
                }
                else if (glyph == ActionGlyph.Exit)
                {
                    float x0 = cx - r * 0.78f;
                    float y0 = cy - r * 0.72f;
                    float y1 = cy + r * 0.72f;
                    g.DrawLines(pen, new PointF[] {
                        new PointF(cx - r * 0.05f, y0),
                        new PointF(x0, y0),
                        new PointF(x0, y1),
                        new PointF(cx - r * 0.05f, y1)
                    });
                    g.DrawLine(pen, cx - r * 0.18f, cy, cx + r * 0.82f, cy);
                    g.DrawLine(pen, cx + r * 0.82f, cy, cx + r * 0.42f, cy - r * 0.38f);
                    g.DrawLine(pen, cx + r * 0.82f, cy, cx + r * 0.42f, cy + r * 0.38f);
                }
            }
        }

        public static void DrawCheckmark(Graphics g, float x, float cy, float size, Color color, float scale)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen pen = new Pen(color, 1.45f * scale))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                g.DrawLines(pen, new PointF[] {
                    new PointF(x, cy + size * 0.04f),
                    new PointF(x + size * 0.34f, cy + size * 0.36f),
                    new PointF(x + size * 0.92f, cy - size * 0.32f)
                });
            }
        }

        public static void DrawPill(Graphics g, Rectangle bounds, Color fill, Color border, string text, Font font, Color textColor, float scale)
        {
            if (bounds.Width <= 4 || bounds.Height <= 4) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(bounds.X + 0.5f, bounds.Y + 0.5f, bounds.Width - 1f, bounds.Height - 1f);
            float radius = rect.Height / 2f;
            using (GraphicsPath path = CreateRoundedRect(rect, radius))
            using (SolidBrush fillBrush = new SolidBrush(fill))
            using (Pen borderPen = new Pen(border, 1f))
            {
                g.FillPath(fillBrush, path);
                g.DrawPath(borderPen, path);
            }
            Rectangle textRect = new Rectangle(bounds.X + 4, bounds.Y, Math.Max(1, bounds.Width - 8), bounds.Height);
            TextRenderer.DrawText(g, text, font, textRect, textColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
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

        private int HitTestIndex(int x)
        {
            float scale = NativeUi.GetDpiScale(this);
            int tab0W = GetTabWidth(0, scale);
            return x < tab0W + (int)Math.Round(10f * scale) ? 0 : 1;
        }

        private int GetTabWidth(int index, float scale)
        {
            Font measureFont = theme != null ? theme.BoldFont : Font;
            Size sz = TextRenderer.MeasureText(labels[index], measureFont, new Size(260, Height), TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            return sz.Width + (int)Math.Round(16f * scale);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int idx = HitTestIndex(e.X);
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
                SelectedIndex = HitTestIndex(e.X);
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

            float scale = NativeUi.GetDpiScale(g);
            int gap = (int)Math.Round(12f * scale);
            int x = 0;
            for (int i = 0; i < labels.Length; i++)
            {
                int w = GetTabWidth(i, scale);
                Rectangle tabRect = new Rectangle(x, 0, w, Height - 2);
                bool active = i == selectedIndex;

                Color textColor = active
                    ? (theme.HighContrast ? SystemColors.Highlight : theme.TextPrimary)
                    : (hoveredIndex == i && !theme.HighContrast ? theme.TextPrimary : theme.TextMuted);
                Font font = active ? theme.BoldFont : theme.BaseFont;
                TextRenderer.DrawText(g, labels[i], font, tabRect, textColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                if (active)
                {
                    int barH = Math.Max(2, (int)Math.Round(2f * scale));
                    using (SolidBrush bar = new SolidBrush(theme.HighContrast ? SystemColors.Highlight : theme.BrandAccent))
                    {
                        g.FillRectangle(bar, x + 6, Height - barH, Math.Max(4, w - 12), barH);
                    }
                }
                x += w + gap;
            }

            if (Focused && ShowFocusCues)
            {
                ControlPaint.DrawFocusRectangle(g, new Rectangle(0, 4, Width - 1, Height - 8));
            }
        }
    }

    internal sealed class SoftwareCellCard : Control
    {
        private UiTheme theme;
        private string appId = string.Empty;
        private string appName = string.Empty;
        private string subText = string.Empty;
        private string statusText = "扫描中";
        private bool installed;
        private bool running;
        private bool hovered;
        private bool selected;

        public bool Selected
        {
            get { return selected; }
            set
            {
                if (selected == value) return;
                selected = value;
                Invalidate();
            }
        }

        public SoftwareCellCard()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public void ApplyTheme(UiTheme currentTheme)
        {
            theme = currentTheme;
            BackColor = currentTheme != null ? currentTheme.SidebarBack : Color.FromArgb(246, 247, 249);
            Invalidate();
        }

        public void SetInitialName(string id, string name)
        {
            appId = id ?? string.Empty;
            appName = name ?? string.Empty;
            Invalidate();
        }

        public void UpdateSoftware(SoftwareInfo app)
        {
            if (app == null) return;
            appId = app.Id ?? appId;
            appName = app.Name ?? string.Empty;
            installed = app.Installed;
            bool svcActive = app.ServiceDetected && app.ServiceRunning;
            running = installed && (app.ProcessRunning || svcActive);

            if (!installed)
            {
                statusText = "未安装";
                subText = string.Empty;
            }
            else if (running)
            {
                statusText = "运行中";
                subText = (app.ProcessRunning && svcActive) ? "进程与服务" : (app.ProcessRunning ? "客户端" : "后台服务");
            }
            else
            {
                statusText = "已停止";
                subText = app.Version.Length > 0 ? "v" + app.Version : string.Empty;
            }
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Color outer = theme != null ? theme.SidebarBack : Color.FromArgb(246, 247, 249);
            using (SolidBrush bg = new SolidBrush(outer)) g.FillRectangle(bg, ClientRectangle);
            if (theme == null || Width <= 10 || Height <= 10) return;

            float scale = NativeUi.GetDpiScale(g);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            RectangleF cardRect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            float radius = theme.HighContrast ? 0f : 8f * scale;
            if (selected)
            {
                using (GraphicsPath sp = NativeUi.CreateRoundedRect(cardRect, radius))
                using (SolidBrush sb = new SolidBrush(theme.HighContrast ? SystemColors.Highlight : theme.SurfaceBack))
                using (Pen borderPen = new Pen(theme.HighContrast ? SystemColors.WindowFrame : Color.FromArgb(222, 226, 234), 1f))
                {
                    g.FillPath(sb, sp);
                    g.DrawPath(borderPen, sp);
                }
                if (!theme.HighContrast)
                {
                    float barW = 3f * scale;
                    float barH = 18f * scale;
                    RectangleF barRect = new RectangleF(2.5f * scale, (Height - barH) / 2f, barW, barH);
                    using (GraphicsPath bp = NativeUi.CreateRoundedRect(barRect, barW / 2f))
                    using (SolidBrush bb = new SolidBrush(theme.BrandAccent))
                    {
                        g.FillPath(bb, bp);
                    }
                }
            }
            else if (hovered && !theme.HighContrast)
            {
                using (GraphicsPath hp = NativeUi.CreateRoundedRect(cardRect, radius))
                using (SolidBrush hb = new SolidBrush(theme.SidebarHover))
                {
                    g.FillPath(hb, hp);
                }
            }

            int padX = (int)Math.Round(12f * scale);
            int iconSize = (int)Math.Round(22f * scale);
            int iconY = (Height - iconSize) / 2;
            if (!theme.HighContrast)
            {
                Rectangle iconBounds = new Rectangle(padX, iconY, iconSize, iconSize);
                Bitmap officialIcon = NativeUi.GetOfficialBrandIcon(appId);
                if (officialIcon != null)
                {
                    InterpolationMode prevMode = g.InterpolationMode;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    if (installed)
                    {
                        g.DrawImage(officialIcon, iconBounds);
                    }
                    else
                    {
                        ColorMatrix cm = new ColorMatrix(new float[][] {
                            new float[] { 0.30f, 0.30f, 0.30f, 0f, 0f },
                            new float[] { 0.59f, 0.59f, 0.59f, 0f, 0f },
                            new float[] { 0.11f, 0.11f, 0.11f, 0f, 0f },
                            new float[] { 0f,    0f,    0f,    0.45f, 0f },
                            new float[] { 0f,    0f,    0f,    0f,    1f }
                        });
                        using (ImageAttributes attrs = new ImageAttributes())
                        {
                            attrs.SetColorMatrix(cm);
                            g.DrawImage(officialIcon, iconBounds, 0, 0, officialIcon.Width, officialIcon.Height, GraphicsUnit.Pixel, attrs);
                        }
                    }
                    g.InterpolationMode = prevMode;
                }
            }

            Font statusFont = theme.MicroFont;
            Color statusColor = !installed ? theme.TextMuted : (running ? theme.StatusText(StatusTone.Success) : theme.TextMuted);
            Size statusSize = TextRenderer.MeasureText(g, statusText, statusFont, new Size(90, Height), TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            int statusRight = Width - padX;
            int statusX = statusRight - statusSize.Width;

            if (running && !theme.HighContrast)
            {
                float dotSize = 6f * scale;
                float dotX = statusX - dotSize - 5f * scale;
                float dotY = (Height - dotSize) / 2f;
                using (SolidBrush db = new SolidBrush(theme.StatusDot(StatusTone.Success)))
                {
                    g.FillEllipse(db, dotX, dotY, dotSize, dotSize);
                }
            }

            TextRenderer.DrawText(g, statusText, statusFont, new Rectangle(statusX - 2, 0, statusSize.Width + 4, Height), statusColor, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            int textX = padX + (!theme.HighContrast ? iconSize + (int)Math.Round(10f * scale) : 0);
            int rightReserve = statusSize.Width + (running ? (int)Math.Round(16f * scale) : (int)Math.Round(8f * scale));
            int textW = Math.Max(20, statusRight - rightReserve - textX);
            Color nameColor = (selected && theme.HighContrast) ? SystemColors.HighlightText : (installed || selected ? theme.TextPrimary : theme.TextMuted);
            Font nameFont = selected ? theme.BoldFont : theme.BaseFont;

            if (string.IsNullOrEmpty(subText))
            {
                TextRenderer.DrawText(g, appName, nameFont, new Rectangle(textX, 0, textW, Height), nameColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
            else
            {
                int topY = (int)Math.Round(6f * scale);
                int nameH = (int)Math.Round(18f * scale);
                int subY = topY + nameH - 1;
                int subH = Math.Max(12, Height - subY - (int)Math.Round(5f * scale));
                TextRenderer.DrawText(g, appName, nameFont, new Rectangle(textX, topY, textW, nameH), nameColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                Color subColor = (selected && theme.HighContrast) ? SystemColors.HighlightText : (running ? theme.StatusText(StatusTone.Success) : theme.TextMuted);
                TextRenderer.DrawText(g, subText, theme.MicroFont, new Rectangle(textX, subY, textW, subH), subColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            if (Focused && ShowFocusCues)
            {
                using (GraphicsPath fp = NativeUi.CreateRoundedRect(cardRect, radius))
                using (Pen focusPen = new Pen(theme.FocusRing, 1.5f))
                {
                    g.DrawPath(focusPen, fp);
                }
            }
        }
    }

    internal sealed class AppleListView : ListView
    {
        private UiTheme theme;
        private ImageList rowHeightSpacer;
        private int hoveredIndex = -1;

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
            EnsureRowHeight();
            Invalidate();
        }

        private void EnsureRowHeight()
        {
            float scale = NativeUi.GetDpiScale(this);
            int desiredH = Math.Max(38, (int)Math.Round(42f * scale));
            if (rowHeightSpacer != null && rowHeightSpacer.ImageSize.Height == desiredH) return;
            ImageList old = rowHeightSpacer;
            rowHeightSpacer = new ImageList { ColorDepth = ColorDepth.Depth32Bit, ImageSize = new Size(1, desiredH) };
            SmallImageList = rowHeightSpacer;
            if (old != null) old.Dispose();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && rowHeightSpacer != null)
            {
                SmallImageList = null;
                rowHeightSpacer.Dispose();
                rowHeightSpacer = null;
            }
            base.Dispose(disposing);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (!OwnerDraw) NativeUi.ApplyExplorerTheme(this);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!OwnerDraw) return;
            ListViewHitTestInfo hit = HitTest(e.Location);
            int next = hit.Item != null ? hit.Item.Index : -1;
            if (next != hoveredIndex)
            {
                int prev = hoveredIndex;
                hoveredIndex = next;
                if (prev >= 0 && prev < Items.Count) Invalidate(Items[prev].Bounds);
                if (next >= 0 && next < Items.Count) Invalidate(Items[next].Bounds);
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoveredIndex >= 0 && hoveredIndex < Items.Count)
            {
                int prev = hoveredIndex;
                hoveredIndex = -1;
                Invalidate(Items[prev].Bounds);
            }
            else
            {
                hoveredIndex = -1;
            }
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
            float scale = NativeUi.GetDpiScale(g);
            int outerInset = (int)Math.Round(24f * scale);
            int lineLeft = e.ColumnIndex == 0 ? e.Bounds.Left + outerInset : e.Bounds.Left;
            int lineRight = e.ColumnIndex == Columns.Count - 1 ? e.Bounds.Right - outerInset : e.Bounds.Right;
            if (lineRight > lineLeft)
            {
                using (Pen bottom = new Pen(theme.Border, 1f))
                {
                    g.DrawLine(bottom, lineLeft, e.Bounds.Bottom - 1, lineRight, e.Bounds.Bottom - 1);
                }
            }
            int padLeft = e.ColumnIndex == 0 ? outerInset : (int)Math.Round(8f * scale);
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
            bool hovered = e.ItemIndex == hoveredIndex;
            Color baseBack = e.SubItem.BackColor.IsEmpty ? theme.SurfaceBack : e.SubItem.BackColor;
            Color back = selected ? theme.RowSelectBack : (hovered && baseBack == theme.SurfaceBack ? theme.RowHoverBack : baseBack);

            using (SolidBrush bg = new SolidBrush(back))
            {
                g.FillRectangle(bg, e.Bounds);
            }

            float scale = NativeUi.GetDpiScale(g);
            int outerInset = (int)Math.Round(24f * scale);
            int lineLeft = e.ColumnIndex == 0 ? e.Bounds.Left + outerInset : e.Bounds.Left;
            int lineRight = e.ColumnIndex == Columns.Count - 1 ? e.Bounds.Right - outerInset : e.Bounds.Right;
            if (lineRight > lineLeft)
            {
                using (Pen rowLine = new Pen(theme.RowDivider, 1f))
                {
                    g.DrawLine(rowLine, lineLeft, e.Bounds.Bottom - 1, lineRight, e.Bounds.Bottom - 1);
                }
            }

            string text = e.SubItem.Text ?? string.Empty;
            int padLeft = e.ColumnIndex == 0 ? outerInset : (int)Math.Round(8f * scale);
            int padRight = e.ColumnIndex == Columns.Count - 1 ? outerInset : (int)Math.Round(8f * scale);
            bool bad = e.Item.Tag is bool && (bool)e.Item.Tag;

            if (e.ColumnIndex == 2)
            {
                // Crisp minimal status dot + clean text (zero pill clutter!)
                StatusTone tone = ResolveDeviceTone(text, bad);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float dotSize = 6f * scale;
                float dotX = e.Bounds.X + padLeft;
                float dotY = e.Bounds.Y + (e.Bounds.Height - dotSize) / 2f;
                using (SolidBrush db = new SolidBrush(theme.StatusDot(tone)))
                {
                    g.FillEllipse(db, dotX, dotY, dotSize, dotSize);
                }
                int tx = (int)Math.Round(dotX + dotSize + 7f * scale);
                Color fore = tone == StatusTone.Neutral ? theme.TextSecondary : theme.StatusText(tone);
                Font f = tone == StatusTone.Error ? theme.BoldFont : theme.BaseFont;
                TextRenderer.DrawText(g, text, f, new Rectangle(tx, e.Bounds.Y, Math.Max(1, e.Bounds.Right - tx - padRight), e.Bounds.Height - 1), fore, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
            else if (e.ColumnIndex == 4 && (text == "符合目标" || text == "已恢复"))
            {
                // Clean calm emerald checkmark + text (zero noisy green boxes!)
                float checkSize = 10f * scale;
                float cx = e.Bounds.X + padLeft;
                float cy = e.Bounds.Y + e.Bounds.Height / 2f;
                Color okColor = theme.StatusText(StatusTone.Success);
                NativeUi.DrawCheckmark(g, cx, cy, checkSize, okColor, scale);
                int tx = (int)Math.Round(cx + checkSize + 6f * scale);
                TextRenderer.DrawText(g, text, theme.BaseFont, new Rectangle(tx, e.Bounds.Y, Math.Max(1, e.Bounds.Right - tx - padRight), e.Bounds.Height - 1), okColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
            else if (e.ColumnIndex == 4 && (text == "与目标不一致" || text == "待重启" || text == "配置已写入，待重启" || text == "重启后继续恢复"))
            {
                // Reserve subtle tinted pill strictly for real alerts/pending actions
                StatusTone tone = text == "与目标不一致" ? StatusTone.Error : StatusTone.Warning;
                int pillH = (int)Math.Round(22f * scale);
                Size measured = TextRenderer.MeasureText(g, text, theme.SmallFont, new Size(e.Bounds.Width, pillH), TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
                int maxW = Math.Max(24, e.Bounds.Width - padLeft - padRight);
                int pillW = Math.Min(maxW, measured.Width + (int)Math.Round(18f * scale));
                int pillY = e.Bounds.Y + (e.Bounds.Height - pillH) / 2;
                NativeUi.DrawPill(
                    g,
                    new Rectangle(e.Bounds.X + padLeft, pillY, pillW, pillH),
                    theme.StatusPillBack(tone),
                    theme.StatusPillBorder(tone),
                    text,
                    theme.SmallFont,
                    theme.StatusText(tone),
                    scale
                );
            }
            else
            {
                Color fore = e.SubItem.ForeColor;
                Font font = e.SubItem.Font ?? theme.BaseFont;
                Rectangle textRect = new Rectangle(e.Bounds.X + padLeft, e.Bounds.Y, Math.Max(1, e.Bounds.Width - padLeft - padRight), e.Bounds.Height - 1);
                TextRenderer.DrawText(g, text, font, textRect, fore, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            if (selected && Focused && ShowFocusCues && e.ColumnIndex == 0)
            {
                Rectangle focusRect = new Rectangle(e.Bounds.X + 2, e.Bounds.Y + 1, Math.Max(1, e.Bounds.Width - 4), Math.Max(1, e.Bounds.Height - 3));
                ControlPaint.DrawFocusRectangle(g, focusRect);
            }
        }

        private static StatusTone ResolveDeviceTone(string text, bool bad)
        {
            if (bad || text == "仍在运行") return StatusTone.Error;
            if (text == "已禁用" || text == "驱动已停用") return StatusTone.Info;
            if (text == "部分禁用" || text == "重启后停用" || text == "未枚举") return StatusTone.Warning;
            return StatusTone.Neutral;
        }
    }

    internal sealed class ActionButton : Button
    {
        private UiTheme theme;
        private ButtonKind kind;
        private ActionGlyph glyph = ActionGlyph.None;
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

        public ActionGlyph Glyph
        {
            get { return glyph; }
            set
            {
                if (glyph == value) return;
                glyph = value;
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
                BackColor = Parent != null ? Parent.BackColor : theme.SurfaceBack;
                // Clean un-bloated BaseFont on primary buttons avoids muddy GDI bold bloom on dark fills
                Font = (kind == ButtonKind.Ghost || kind == ButtonKind.GhostDanger) ? theme.SmallFont : theme.BaseFont;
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
            Color outerBack = Parent != null ? Parent.BackColor : theme.SurfaceBack;
            using (SolidBrush bg = new SolidBrush(outerBack))
            {
                g.FillRectangle(bg, ClientRectangle);
            }
            if (Width <= 4 || Height <= 4) return;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = NativeUi.GetDpiScale(g);
            float radius = (kind == ButtonKind.Ghost || kind == ButtonKind.GhostDanger ? 6f : 8f) * scale;
            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);

            Color fill = outerBack;
            Color border = Color.Transparent;
            Color text = theme.TextPrimary;
            bool drawFill = true;
            bool drawBorder = false;

            if (!Enabled)
            {
                if (kind == ButtonKind.Ghost || kind == ButtonKind.GhostDanger)
                {
                    drawFill = false;
                }
                else
                {
                    fill = theme.DisabledBtnBack;
                }
                text = theme.DisabledBtnText;
            }
            else if (kind == ButtonKind.Primary)
            {
                fill = pressed ? theme.PrimaryPressed : hovered ? theme.PrimaryHover : theme.PrimaryBack;
                text = theme.PrimaryText;
            }
            else if (kind == ButtonKind.SecondaryAccent)
            {
                fill = pressed ? theme.AccentPressed : hovered ? theme.AccentHover : theme.AccentBack;
                text = theme.AccentText;
            }
            else if (kind == ButtonKind.SecondarySoft)
            {
                fill = pressed ? theme.SoftBtnPressed : hovered ? theme.SoftBtnHover : theme.SoftBtnBack;
                text = theme.SoftBtnText;
            }
            else if (kind == ButtonKind.Ghost)
            {
                drawFill = hovered || pressed;
                fill = pressed ? theme.GhostPressed : theme.GhostHover;
                text = hovered || pressed ? theme.TextPrimary : theme.TextSecondary;
            }
            else if (kind == ButtonKind.GhostDanger)
            {
                drawFill = hovered || pressed;
                fill = pressed ? Color.FromArgb(250, 224, 224) : Color.FromArgb(254, 238, 238);
                text = hovered || pressed ? theme.StatusText(StatusTone.Error) : theme.TextSecondary;
            }
            else
            {
                fill = pressed ? theme.NeutralBtnPressed : hovered ? theme.NeutralBtnHover : theme.NeutralBtnBack;
                border = theme.NeutralBtnBorder;
                drawBorder = true;
                text = theme.NeutralBtnText;
            }

            bool showFocus = Focused && Enabled && ShowFocusCues;
            using (GraphicsPath path = NativeUi.CreateRoundedRect(rect, radius))
            {
                if (drawFill)
                {
                    using (SolidBrush fillBrush = new SolidBrush(fill)) g.FillPath(fillBrush, path);
                }
                if (drawBorder || showFocus)
                {
                    using (Pen borderPen = new Pen(showFocus ? theme.FocusRing : border, showFocus ? 1.5f : 1f))
                    {
                        g.DrawPath(borderPen, path);
                    }
                }
            }

            if (glyph != ActionGlyph.None)
            {
                float glyphSize = (kind == ButtonKind.Ghost || kind == ButtonKind.GhostDanger ? 12.5f : 13.5f) * scale;
                float gap = 6.5f * scale;
                Size textSize = TextRenderer.MeasureText(g, Text, Font, new Size(Width, Height), TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
                float totalW = glyphSize + gap + textSize.Width;
                float startX = Math.Max(8f * scale, (Width - totalW) / 2f);
                NativeUi.DrawGlyph(g, glyph, startX + glyphSize / 2f, Height / 2f, glyphSize, text, scale);
                int tx = (int)Math.Round(startX + glyphSize + gap);
                Rectangle textRect = new Rectangle(tx, 0, Math.Max(1, Width - tx - (int)Math.Round(6f * scale)), Height);
                TextRenderer.DrawText(g, Text, Font, textRect, text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }
            else
            {
                Rectangle textRect = new Rectangle(6, 0, Math.Max(1, Width - 12), Height);
                TextRenderer.DrawText(g, Text, Font, textRect, text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }

    internal sealed class WindowChromeButton : Control
    {
        private UiTheme theme;
        private readonly bool isClose;
        private bool hovered;
        private bool pressed;

        public WindowChromeButton(bool isClose)
        {
            this.isClose = isClose;
            DoubleBuffered = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        public void ApplyTheme(UiTheme currentTheme)
        {
            theme = currentTheme;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Color baseBg = theme != null ? theme.ChromeBack : Color.White;
            Color fill = baseBg;
            Color glyph = theme != null ? theme.TextSecondary : Color.FromArgb(82, 89, 102);

            if (hovered || pressed)
            {
                if (isClose)
                {
                    fill = pressed ? Color.FromArgb(248, 212, 212) : Color.FromArgb(254, 236, 236);
                    glyph = Color.FromArgb(185, 48, 48);
                }
                else
                {
                    fill = pressed ? Color.FromArgb(232, 235, 240) : Color.FromArgb(241, 243, 246);
                    glyph = theme != null ? theme.TextPrimary : Color.Black;
                }
            }

            using (SolidBrush outer = new SolidBrush(baseBg)) g.FillRectangle(outer, ClientRectangle);

            float scale = NativeUi.GetDpiScale(g);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (hovered || pressed)
            {
                RectangleF rect = new RectangleF(2f, 2f, Width - 4f, Height - 4f);
                using (GraphicsPath path = NativeUi.CreateRoundedRect(rect, 6f * scale))
                using (SolidBrush bg = new SolidBrush(fill))
                {
                    g.FillPath(bg, path);
                }
            }

            float cx = Width / 2f;
            float cy = Height / 2f;
            float half = 4.5f * scale;
            using (Pen pen = new Pen(glyph, 1.35f * scale))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                if (isClose)
                {
                    g.DrawLine(pen, cx - half, cy - half, cx + half, cy + half);
                    g.DrawLine(pen, cx + half, cy - half, cx - half, cy + half);
                }
                else
                {
                    g.DrawLine(pen, cx - half, cy, cx + half, cy);
                }
            }
        }
    }
}
