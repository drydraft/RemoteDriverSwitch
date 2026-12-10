using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Win32;

namespace RemoteDriverSwitch
{
    public sealed partial class MainForm
    {
        private const int WS_MINIMIZEBOX = 0x00020000;
        private const int WS_SYSMENU = 0x00080000;

        private static readonly Size DefaultClientDimensions = new Size(920, 560);
        private static readonly int[] BaseColumnWidths = { 168, 152, 114, 114, 122 };

        private sealed class ComponentRowData
        {
            public string ProductId;
            public string[] Columns;
            public bool Bad;
            public string ToolTip;
        }

        private UiTheme theme;
        private Panel sidebarPanel;
        private Label appTitleLabel;
        private Label appVersionLabel;
        private Label statusSectionLabel;
        private Label softwareSectionLabel;
        private Label clearFilterLabel;
        private readonly Dictionary<string, SoftwareCellCard> softwareCards = new Dictionary<string, SoftwareCellCard>();
        private Label backupTitle;
        private ActionButton exitButton;

        private Panel mainPane;
        private Panel mainTopBar;
        private SegmentedSwitch segmentSwitch;
        private WindowChromeButton minimizeButton;
        private WindowChromeButton closeButton;
        private Panel workspaceBody;
        private AppleListView appleList;
        private Label emptyFilterLabel;
        private Panel activityHost;
        private Panel mainFooter;

        private StatusTone currentTone = StatusTone.Neutral;
        private string rightBadgeText = string.Empty;
        private StatusTone rightBadgeTone = StatusTone.Neutral;
        private string selectedProductFilter;
        private readonly List<ComponentRowData> allComponentRows = new List<ComponentRowData>();
        private readonly List<string> allLogEntries = new List<string>();
        private bool themeSubscribed;

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style |= WS_MINIMIZEBOX | WS_SYSMENU;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeUi.ApplyModernWindowChrome(this);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (theme == null) return;
            using (Pen border = new Pen(theme.WindowBorder, 1f))
            {
                e.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
            }
        }

        private void InitializeLayout()
        {
            theme = new UiTheme(Font);
            Font = theme.BaseFont;

            SuspendLayout();
            DoubleBuffered = true;
            ClientSize = DefaultClientDimensions;
            FormBorderStyle = SystemInformation.HighContrast ? FormBorderStyle.FixedSingle : FormBorderStyle.None;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = theme.SurfaceBack;
            ForeColor = theme.TextPrimary;
            KeyPreview = true;

            BuildSidebar();
            BuildMainPane();

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ResumeLayout(false);
            PerformLayout();

            ApplyDpiColumnWidths();
            ApplyThemeToControls();

            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
            themeSubscribed = true;
        }

        private void UnsubscribeThemeEvents()
        {
            if (themeSubscribed)
            {
                SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
                themeSubscribed = false;
            }
        }

        private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category != UserPreferenceCategory.Accessibility &&
                e.Category != UserPreferenceCategory.Color &&
                e.Category != UserPreferenceCategory.VisualStyle)
            {
                return;
            }
            if (IsDisposed || Disposing || !IsHandleCreated) return;
            try
            {
                BeginInvoke((Action)RefreshTheme);
            }
            catch (InvalidOperationException)
            {
            }
        }

        private void RefreshTheme()
        {
            if (IsDisposed || Disposing) return;
            theme.RefreshColors();
            ApplyThemeToControls();
        }

        private void WireWindowDrag(Control control)
        {
            if (control == null) return;
            control.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left && FormBorderStyle == FormBorderStyle.None)
                {
                    NativeUi.DragWindow(this);
                }
            };
        }

        private void BuildSidebar()
        {
            sidebarPanel = new Panel
            {
                Location = new Point(1, 1),
                Size = new Size(248, 558),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left,
                AccessibleName = "导航与状态侧栏"
            };
            NativeUi.EnableDoubleBuffering(sidebarPanel);
            sidebarPanel.Paint += (s, e) =>
            {
                if (theme == null) return;
                Graphics g = e.Graphics;
                float scale = NativeUi.GetDpiScale(g);

                // Clean right hairline separating sidebar from pure-white workspace
                using (Pen rightEdge = new Pen(theme.Border, 1f))
                {
                    g.DrawLine(rightEdge, sidebarPanel.Width - 1, 0, sidebarPanel.Width - 1, sidebarPanel.Height);
                }

                // Floating transparent vector brand logo (no box, no border!)
                if (!theme.HighContrast)
                {
                    Bitmap brand = NativeUi.GetOfficialBrandIcon("brand");
                    if (brand != null)
                    {
                        int logoSize = (int)Math.Round(26f * scale);
                        int logoX = (int)Math.Round(20f * scale);
                        int logoY = (int)Math.Round(15f * scale);
                        InterpolationMode prev = g.InterpolationMode;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(brand, new Rectangle(logoX, logoY, logoSize, logoSize));
                        g.InterpolationMode = prev;
                    }
                }

                // Glowing LED status dot beside mode title
                if (mode != null)
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    float dot = 8f * scale;
                    float dotX = (int)Math.Round(20f * scale);
                    float dotY = mode.Top + (mode.Height - dot) / 2f + 0.5f * scale;
                    Color dotColor = theme.StatusDot(currentTone);
                    if (!theme.HighContrast)
                    {
                        float halo = dot + 5f * scale;
                        using (SolidBrush haloBrush = new SolidBrush(Color.FromArgb(38, dotColor)))
                        {
                            g.FillEllipse(haloBrush, dotX - (halo - dot) / 2f, dotY - (halo - dot) / 2f, halo, halo);
                        }
                    }
                    using (SolidBrush b = new SolidBrush(dotColor))
                    {
                        g.FillEllipse(b, dotX, dotY, dot, dot);
                    }
                }

                // Subtle section hairlines (zero card boxes!)
                int padX = (int)Math.Round(20f * scale);
                using (Pen div = new Pen(theme.Border, 1f))
                {
                    int div1Y = (int)Math.Round(236f * scale);
                    g.DrawLine(div, padX, div1Y, sidebarPanel.Width - padX, div1Y);

                    int div2Y = sidebarPanel.Height - (int)Math.Round(88f * scale);
                    g.DrawLine(div, padX, div2Y, sidebarPanel.Width - padX, div2Y);
                }
            };
            WireWindowDrag(sidebarPanel);
            Controls.Add(sidebarPanel);

            appTitleLabel = new Label
            {
                Text = "远控驱动开关",
                Location = new Point(52, 16),
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                AccessibleName = "应用名称"
            };
            WireWindowDrag(appTitleLabel);
            sidebarPanel.Controls.Add(appTitleLabel);

            appVersionLabel = new Label
            {
                Text = AppVersion + (preview ? " 预览" : ""),
                Location = new Point(156, 19),
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                AccessibleName = "应用版本"
            };
            WireWindowDrag(appVersionLabel);
            sidebarPanel.Controls.Add(appVersionLabel);

            statusSectionLabel = new Label
            {
                Text = "当前状态",
                Location = new Point(20, 64),
                Size = new Size(208, 16),
                TextAlign = ContentAlignment.MiddleLeft
            };
            sidebarPanel.Controls.Add(statusSectionLabel);

            mode = new Label
            {
                Text = "扫描中…",
                Location = new Point(35, 84),
                Size = new Size(195, 24),
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft,
                AccessibleName = "模式状态"
            };
            sidebarPanel.Controls.Add(mode);

            summary = new Label
            {
                Text = "正在检测远控组件",
                Location = new Point(20, 111),
                Size = new Size(208, 18),
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft,
                AccessibleName = "状态摘要"
            };
            sidebarPanel.Controls.Add(summary);

            protect = CreateActionButton("禁用并重启（游戏）", ButtonKind.Primary, ActionGlyph.Power, 20, 140, 208, 36, 0, AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, sidebarPanel);
            protect.Click += async (s, e) => await Switch(true);

            restore = CreateActionButton("恢复并重启（远控）", ButtonKind.SecondarySoft, ActionGlyph.Restore, 20, 184, 208, 34, 1, AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, sidebarPanel);
            restore.Click += async (s, e) => await Switch(false);

            softwareSectionLabel = new Label
            {
                Text = "远控软件",
                Location = new Point(20, 252),
                Size = new Size(140, 16),
                TextAlign = ContentAlignment.MiddleLeft
            };
            sidebarPanel.Controls.Add(softwareSectionLabel);

            clearFilterLabel = new Label
            {
                Text = "全部",
                Location = new Point(178, 252),
                Size = new Size(50, 16),
                TextAlign = ContentAlignment.MiddleRight,
                Cursor = Cursors.Hand,
                Visible = false,
                AccessibleName = "清除软件筛选"
            };
            clearFilterLabel.Click += (s, e) => SetProductFilter(null);
            clearFilterLabel.MouseEnter += (s, e) => { if (theme != null && !theme.HighContrast) clearFilterLabel.ForeColor = theme.TextPrimary; };
            clearFilterLabel.MouseLeave += (s, e) => { if (theme != null && !theme.HighContrast) clearFilterLabel.ForeColor = theme.TextSecondary; };
            tips.SetToolTip(clearFilterLabel, "显示全部远控软件的组件与记录（Esc）");
            sidebarPanel.Controls.Add(clearFilterLabel);

            string[] ids = { "uu", "td", "oray" };
            string[] names = { "UU远程", "ToDesk", "向日葵" };
            for (int i = 0; i < ids.Length; i++)
            {
                string productId = ids[i];
                SoftwareCellCard card = new SoftwareCellCard
                {
                    Location = new Point(10, 276 + i * 48),
                    Size = new Size(228, 44),
                    AccessibleName = names[i] + "状态（点击筛选右侧记录）"
                };
                card.SetInitialName(productId, names[i]);
                card.Click += (s, e) => ToggleProductFilter(productId);
                softwareCards[productId] = card;
                sidebarPanel.Controls.Add(card);
            }

            backupTitle = new Label
            {
                Text = "本机备份",
                Location = new Point(20, 482),
                Size = new Size(62, 18),
                TextAlign = ContentAlignment.MiddleLeft,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            sidebarPanel.Controls.Add(backupTitle);

            backupInfo = new Label
            {
                Text = "未备份",
                Location = new Point(84, 482),
                Size = new Size(144, 18),
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleRight,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                AccessibleName = "备份状态"
            };
            sidebarPanel.Controls.Add(backupInfo);

            updateButton = CreateActionButton("检查更新", ButtonKind.Ghost, ActionGlyph.Update, 12, 512, 108, 30, 7, AnchorStyles.Bottom | AnchorStyles.Left, sidebarPanel);
            updateButton.Click += async (s, e) =>
            {
                if (availableUpdate != null) await InstallUpdate();
                else await CheckUpdates(true);
            };

            exitButton = CreateActionButton("退出", ButtonKind.GhostDanger, ActionGlyph.Exit, 128, 512, 108, 30, 8, AnchorStyles.Bottom | AnchorStyles.Right, sidebarPanel);
            exitButton.Click += (s, e) => ExitApplication();
        }

        private void BuildMainPane()
        {
            mainPane = new Panel
            {
                Location = new Point(249, 1),
                Size = new Size(670, 558),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                AccessibleName = "主工作区"
            };
            Controls.Add(mainPane);

            mainTopBar = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(670, 54),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            NativeUi.EnableDoubleBuffering(mainTopBar);
            mainTopBar.Paint += (s, e) =>
            {
                if (theme == null) return;
                Graphics g = e.Graphics;
                float scale = NativeUi.GetDpiScale(g);
                using (Pen border = new Pen(theme.RowDivider, 1f))
                {
                    g.DrawLine(border, 0, mainTopBar.Height - 1, mainTopBar.Width, mainTopBar.Height - 1);
                }
                if (minimizeButton != null && minimizeButton.Visible && !theme.HighContrast)
                {
                    int divX = minimizeButton.Left - (int)Math.Round(8f * scale);
                    int pad = (int)Math.Round(18f * scale);
                    using (Pen div = new Pen(theme.Border, 1f))
                    {
                        g.DrawLine(div, divX, pad, divX, mainTopBar.Height - pad);
                    }
                }
            };
            WireWindowDrag(mainTopBar);
            mainPane.Controls.Add(mainTopBar);

            segmentSwitch = new SegmentedSwitch
            {
                Location = new Point(20, 4),
                Size = new Size(260, 49),
                TabIndex = 4,
                AccessibleName = "视图切换"
            };
            segmentSwitch.SelectedIndexChanged += (s, e) => ApplyWorkspaceTab();
            mainTopBar.Controls.Add(segmentSwitch);

            refresh = CreateActionButton("重新扫描", ButtonKind.Ghost, ActionGlyph.Refresh, 386, 12, 90, 30, 2, AnchorStyles.Top | AnchorStyles.Right, mainTopBar);
            refresh.Click += async (s, e) => await RefreshAsync();
            tips.SetToolTip(refresh, "重新扫描远控软件、服务和驱动状态（F5）");

            logs = CreateActionButton("备份与日志", ButtonKind.Ghost, ActionGlyph.Folder, 480, 12, 98, 30, 3, AnchorStyles.Top | AnchorStyles.Right, mainTopBar);
            logs.Click += (s, e) =>
            {
                if (!preview)
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "explorer.exe",
                        Arguments = WindowsPlatform.Quote(dataPath),
                        UseShellExecute = true
                    });
                }
            };
            tips.SetToolTip(logs, preview ? "预览模式下不打开本机目录" : "打开本机备份与日志目录：" + dataPath);

            minimizeButton = new WindowChromeButton(false)
            {
                Location = new Point(592, 11),
                Size = new Size(34, 32),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                AccessibleName = "最小化到托盘"
            };
            minimizeButton.Click += (s, e) => { WindowState = FormWindowState.Minimized; };
            tips.SetToolTip(minimizeButton, "最小化到托盘");
            mainTopBar.Controls.Add(minimizeButton);

            closeButton = new WindowChromeButton(true)
            {
                Location = new Point(628, 11),
                Size = new Size(34, 32),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                AccessibleName = "关闭窗口"
            };
            closeButton.Click += (s, e) => Close();
            tips.SetToolTip(closeButton, "隐藏到系统托盘");
            mainTopBar.Controls.Add(closeButton);

            workspaceBody = new Panel
            {
                Location = new Point(0, 54),
                Size = new Size(670, 468),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            mainPane.Controls.Add(workspaceBody);

            appleList = new AppleListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = false,
                HideSelection = false,
                BorderStyle = BorderStyle.None,
                HeaderStyle = ColumnHeaderStyle.Nonclickable,
                ShowItemToolTips = true,
                TabIndex = 5,
                AccessibleName = "远控组件与驱动列表"
            };
            appleList.Columns.Add("远控组件", BaseColumnWidths[0]);
            appleList.Columns.Add("用途", BaseColumnWidths[1]);
            appleList.Columns.Add("设备状态", BaseColumnWidths[2]);
            appleList.Columns.Add("专用驱动", BaseColumnWidths[3]);
            appleList.Columns.Add("本次核验", BaseColumnWidths[4]);
            appleList.SizeChanged += (s, e) => AdjustLastColumnWidth();
            list = appleList;
            workspaceBody.Controls.Add(appleList);

            emptyFilterLabel = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false,
                AccessibleName = "筛选空状态提示"
            };
            workspaceBody.Controls.Add(emptyFilterLabel);

            activityHost = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(24, 14, 20, 14),
                Visible = false
            };
            workspaceBody.Controls.Add(activityHost);

            activity = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BorderStyle = BorderStyle.None,
                TabIndex = 6,
                TabStop = true,
                AccessibleName = "运行记录"
            };
            activityHost.Controls.Add(activity);

            mainFooter = new Panel
            {
                Location = new Point(0, 522),
                Size = new Size(670, 36),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            NativeUi.EnableDoubleBuffering(mainFooter);
            mainFooter.Paint += (s, e) =>
            {
                if (theme == null) return;
                Graphics g = e.Graphics;
                float scale = NativeUi.GetDpiScale(g);
                using (Pen topLine = new Pen(theme.RowDivider, 1f))
                {
                    g.DrawLine(topLine, 0, 0, mainFooter.Width, 0);
                }
                if (!string.IsNullOrEmpty(rightBadgeText))
                {
                    int padRight = (int)Math.Round(24f * scale);
                    Font f = theme.SmallFont;
                    Color color = theme.StatusText(rightBadgeTone);
                    Size sz = TextRenderer.MeasureText(g, rightBadgeText, f, new Size(260, mainFooter.Height), TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
                    int textX = mainFooter.Width - padRight - sz.Width;
                    if (!theme.HighContrast)
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        float dot = 6.5f * scale;
                        float dotX = textX - dot - 6f * scale;
                        float dotY = (mainFooter.Height - dot) / 2f;
                        using (SolidBrush db = new SolidBrush(theme.StatusDot(rightBadgeTone)))
                        {
                            g.FillEllipse(db, dotX, dotY, dot, dot);
                        }
                    }
                    TextRenderer.DrawText(g, rightBadgeText, f, new Rectangle(textX - 2, 0, sz.Width + 4, mainFooter.Height), color, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                }
            };
            mainPane.Controls.Add(mainFooter);

            computer = new Label
            {
                Text = "扫描本机环境…",
                Location = new Point(24, 9),
                Size = new Size(380, 18),
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AccessibleName = "本机系统信息"
            };
            mainFooter.Controls.Add(computer);
        }

        private ActionButton CreateActionButton(string text, ButtonKind kind, ActionGlyph glyph, int x, int y, int width, int height, int tabIndex, AnchorStyles anchor, Control parent = null)
        {
            ActionButton button = new ActionButton(kind)
            {
                Text = text,
                Glyph = glyph,
                Location = new Point(x, y),
                Size = new Size(width, height),
                TabIndex = tabIndex,
                Anchor = anchor
            };
            (parent ?? this).Controls.Add(button);
            return button;
        }

        private void ApplyWorkspaceTab()
        {
            bool showLog = segmentSwitch != null && segmentSwitch.SelectedIndex == 1;
            bool showEmpty = !showLog && selectedProductFilter != null && list != null && list.Items.Count == 0;
            appleList.Visible = !showLog && !showEmpty;
            if (emptyFilterLabel != null) emptyFilterLabel.Visible = showEmpty;
            activityHost.Visible = showLog;
            if (!showLog && !showEmpty) AdjustLastColumnWidth();
        }

        public void ToggleProductFilter(string productId)
        {
            if (string.IsNullOrEmpty(productId))
            {
                SetProductFilter(null);
                return;
            }
            SetProductFilter(string.Equals(selectedProductFilter, productId, StringComparison.OrdinalIgnoreCase) ? null : productId);
        }

        public void SetProductFilter(string productId)
        {
            string normalized = string.IsNullOrEmpty(productId) ? null : productId;
            if (string.Equals(selectedProductFilter, normalized, StringComparison.OrdinalIgnoreCase)) return;
            selectedProductFilter = normalized;
            foreach (KeyValuePair<string, SoftwareCellCard> pair in softwareCards)
            {
                pair.Value.Selected = normalized != null && string.Equals(pair.Key, normalized, StringComparison.OrdinalIgnoreCase);
            }
            if (clearFilterLabel != null) clearFilterLabel.Visible = normalized != null;
            RenderFilteredComponents();
            RenderFilteredLogs();
        }

        private void RenderFilteredComponents()
        {
            if (list == null) return;
            list.BeginUpdate();
            list.Items.Clear();
            foreach (ComponentRowData data in allComponentRows)
            {
                if (selectedProductFilter != null && !string.Equals(data.ProductId, selectedProductFilter, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                ListViewItem row = new ListViewItem(data.Columns) { Tag = data.Bad, ToolTipText = data.ToolTip };
                StyleComponentRow(row, list.Items.Count);
                list.Items.Add(row);
            }
            list.EndUpdate();
            if (emptyFilterLabel != null && selectedProductFilter != null)
            {
                emptyFilterLabel.Text = "未检测到 " + ProductDisplayName(selectedProductFilter) + " 的可切换组件";
            }
            ApplyWorkspaceTab();
            UpdateTabCounts();
        }

        private static bool MatchesProductLog(string entry, string productId)
        {
            if (string.IsNullOrEmpty(productId)) return true;
            if (string.IsNullOrEmpty(entry)) return false;
            if (string.Equals(productId, "uu", StringComparison.OrdinalIgnoreCase))
            {
                return ContainsToken(entry, "UU远程") || ContainsToken(entry, "GameViewer") || ContainsToken(entry, "uuyc") || ContainsToken(entry, "uu-") || ContainsToken(entry, "UU ");
            }
            if (string.Equals(productId, "td", StringComparison.OrdinalIgnoreCase))
            {
                return ContainsToken(entry, "ToDesk") || ContainsToken(entry, "TdAudio") || ContainsToken(entry, "TdGamepad") || ContainsToken(entry, "tdIdd") || ContainsToken(entry, "td-");
            }
            if (string.Equals(productId, "oray", StringComparison.OrdinalIgnoreCase))
            {
                return ContainsToken(entry, "向日葵") || ContainsToken(entry, "Oray") || ContainsToken(entry, "AweSun") || ContainsToken(entry, "Sunlogin") || ContainsToken(entry, "oray-");
            }
            return true;
        }

        private static bool ContainsToken(string source, string token)
        {
            return source.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void RenderFilteredLogs()
        {
            if (activity == null) return;
            List<string> visible = new List<string>();
            foreach (string entry in allLogEntries)
            {
                if (selectedProductFilter == null || MatchesProductLog(entry, selectedProductFilter))
                {
                    visible.Add(entry);
                }
            }
            if (selectedProductFilter != null && visible.Count == 0)
            {
                activity.Text = "暂无 " + ProductDisplayName(selectedProductFilter) + " 相关运行记录。";
            }
            else
            {
                activity.Text = visible.Count == 0 ? string.Empty : (string.Join(Environment.NewLine, visible.ToArray()) + Environment.NewLine);
                activity.SelectionStart = activity.TextLength;
                activity.ScrollToCaret();
            }
            UpdateTabCounts();
        }

        private void UpdateTabCounts()
        {
            if (segmentSwitch == null) return;
            int totalComponents = allComponentRows.Count;
            int shownComponents = list != null ? list.Items.Count : totalComponents;
            string compLabel = selectedProductFilter == null
                ? "组件与驱动 (" + totalComponents + ")"
                : "组件与驱动 (" + shownComponents + "/" + totalComponents + ")";
            segmentSwitch.SetLabel(0, compLabel);

            int totalLogs = allLogEntries.Count;
            int shownLogs = 0;
            if (selectedProductFilter == null)
            {
                shownLogs = totalLogs;
            }
            else
            {
                foreach (string entry in allLogEntries)
                {
                    if (MatchesProductLog(entry, selectedProductFilter)) shownLogs++;
                }
            }
            string logLabel = selectedProductFilter == null
                ? "运行记录 (" + totalLogs + ")"
                : "运行记录 (" + shownLogs + "/" + totalLogs + ")";
            segmentSwitch.SetLabel(1, logLabel);
        }

        private void ApplyDpiColumnWidths()
        {
            if (list == null || list.Columns.Count != BaseColumnWidths.Length) return;
            float scale = NativeUi.GetDpiScale(this);
            for (int i = 0; i < BaseColumnWidths.Length; i++)
            {
                list.Columns[i].Width = (int)Math.Round(BaseColumnWidths[i] * scale);
            }
            AdjustLastColumnWidth();
        }

        private void AdjustLastColumnWidth()
        {
            if (list == null || list.Columns.Count != BaseColumnWidths.Length) return;
            int last = list.Columns.Count - 1;
            int used = 0;
            for (int i = 0; i < last; i++) used += list.Columns[i].Width;
            int available = list.ClientSize.Width - used;
            if (available >= 80) list.Columns[last].Width = available;
            UpdateTabCounts();
        }

        private void ApplyThemeToControls()
        {
            if (theme == null) return;

            BackColor = theme.SurfaceBack;
            ForeColor = theme.TextPrimary;

            sidebarPanel.BackColor = theme.SidebarBack;
            appTitleLabel.BackColor = theme.SidebarBack;
            appTitleLabel.Font = theme.AppTitleFont;
            appTitleLabel.ForeColor = theme.TextPrimary;
            appVersionLabel.BackColor = theme.SidebarBack;
            appVersionLabel.Font = theme.MicroFont;
            appVersionLabel.ForeColor = theme.TextMuted;
            appVersionLabel.Left = appTitleLabel.Right + 5;
            appVersionLabel.Top = appTitleLabel.Top + Math.Max(0, (appTitleLabel.Height - appVersionLabel.Height) / 2) + 1;

            statusSectionLabel.BackColor = theme.SidebarBack;
            statusSectionLabel.Font = theme.MicroFont;
            statusSectionLabel.ForeColor = theme.TextMuted;
            mode.BackColor = theme.SidebarBack;
            mode.Font = theme.TitleFont;
            summary.BackColor = theme.SidebarBack;
            summary.Font = theme.SmallFont;
            ApplyStatusBannerStyle();

            softwareSectionLabel.BackColor = theme.SidebarBack;
            softwareSectionLabel.Font = theme.MicroFont;
            softwareSectionLabel.ForeColor = theme.TextMuted;
            clearFilterLabel.BackColor = theme.SidebarBack;
            clearFilterLabel.Font = theme.MicroFont;
            clearFilterLabel.ForeColor = theme.TextSecondary;
            foreach (SoftwareCellCard card in softwareCards.Values) card.ApplyTheme(theme);

            backupTitle.BackColor = theme.SidebarBack;
            backupTitle.Font = theme.MicroFont;
            backupTitle.ForeColor = theme.TextMuted;
            backupInfo.BackColor = theme.SidebarBack;
            backupInfo.Font = theme.MicroFont;
            backupInfo.ForeColor = theme.TextSecondary;

            mainPane.BackColor = theme.SurfaceBack;
            mainTopBar.BackColor = theme.ChromeBack;
            segmentSwitch.ApplyTheme(theme);
            bool customChrome = FormBorderStyle == FormBorderStyle.None && !theme.HighContrast;
            minimizeButton.Visible = customChrome;
            closeButton.Visible = customChrome;
            minimizeButton.ApplyTheme(theme);
            closeButton.ApplyTheme(theme);

            workspaceBody.BackColor = theme.SurfaceBack;
            appleList.ApplyTheme(theme);
            for (int i = 0; i < list.Items.Count; i++) StyleComponentRow(list.Items[i], i);
            if (emptyFilterLabel != null)
            {
                emptyFilterLabel.BackColor = theme.SurfaceBack;
                emptyFilterLabel.Font = theme.BaseFont;
                emptyFilterLabel.ForeColor = theme.TextMuted;
            }

            activityHost.BackColor = theme.SurfaceBack;
            activity.Font = theme.SmallFont;
            activity.BackColor = theme.SurfaceBack;
            activity.ForeColor = theme.TextSecondary;

            mainFooter.BackColor = theme.SurfaceBack;
            computer.BackColor = theme.SurfaceBack;
            computer.Font = theme.SmallFont;
            computer.ForeColor = theme.TextMuted;

            ApplyActionButtonTheme(protect);
            ApplyActionButtonTheme(restore);
            ApplyActionButtonTheme(refresh);
            ApplyActionButtonTheme(logs);
            ApplyActionButtonTheme(updateButton);
            ApplyActionButtonTheme(exitButton);

            Invalidate(true);
        }

        private void ApplyActionButtonTheme(Button button)
        {
            ActionButton styled = button as ActionButton;
            if (styled != null) styled.ApplyTheme(theme);
        }

        private void UpdateSwitchActionEmphasis(bool preferRestore)
        {
            ActionButton protectBtn = protect as ActionButton;
            ActionButton restoreBtn = restore as ActionButton;
            if (protectBtn != null) protectBtn.Kind = preferRestore ? ButtonKind.SecondarySoft : ButtonKind.Primary;
            if (restoreBtn != null) restoreBtn.Kind = preferRestore ? ButtonKind.Primary : ButtonKind.SecondarySoft;
        }

        private void SetWorkspaceSummaryBadge(string text, StatusTone tone)
        {
            rightBadgeText = text ?? string.Empty;
            rightBadgeTone = tone;
            if (mainFooter != null) mainFooter.Invalidate();
        }

        private void SetStatusBanner(string title, string detail, StatusTone tone, string badge)
        {
            currentTone = tone;
            mode.Text = title;
            if (detail != null) summary.Text = detail;
            ApplyStatusBannerStyle();
        }

        private void ApplyStatusBannerStyle()
        {
            if (theme == null) return;
            mode.ForeColor = theme.HighContrast ? theme.TextPrimary : (currentTone == StatusTone.Error ? theme.StatusText(StatusTone.Error) : theme.TextPrimary);
            summary.ForeColor = theme.HighContrast ? theme.TextSecondary : (currentTone == StatusTone.Error ? theme.StatusText(StatusTone.Error) : theme.TextMuted);
            if (sidebarPanel != null) sidebarPanel.Invalidate();
        }

        private void RenderSoftwareRow(SoftwareInfo app)
        {
            if (app == null) return;
            SoftwareCellCard card;
            if (!softwareCards.TryGetValue(app.Id, out card)) return;

            card.UpdateSoftware(app);

            string statusSummary = app.Installed
                ? "进程：" + (app.ProcessRunning ? "运行中" : "未发现") + " | 服务：" + (app.ServiceDetected ? (app.ServiceRunning ? "运行中" : "已停止") : "未发现")
                : "未检测到";
            string tooltip = app.Name + (app.Version.Length > 0 ? " v" + app.Version : "")
                + Environment.NewLine + statusSummary
                + Environment.NewLine + "点击筛选右侧组件与运行记录（再次点击恢复全部）"
                + (app.InstallPath.Length > 0 ? Environment.NewLine + "路径：" + app.InstallPath : "")
                + (app.Evidence != null && app.Evidence.Count > 0 ? Environment.NewLine + string.Join(Environment.NewLine, app.Evidence) : "");
            tips.SetToolTip(card, tooltip);
        }

        private void StyleComponentRow(ListViewItem row, int index)
        {
            if (theme == null || row == null || row.SubItems.Count < 5) return;
            string state = row.SubItems[2].Text;
            string driver = row.SubItems[3].Text;
            string check = row.SubItems[4].Text;
            bool bad = row.Tag is bool && (bool)row.Tag;
            bool readOnlyExtra = driver == "只读展示";
            row.UseItemStyleForSubItems = false;

            Color rowBack = bad ? theme.ErrorRowBack() : theme.SurfaceBack;
            row.BackColor = rowBack;
            row.ForeColor = bad ? theme.StatusText(StatusTone.Error) : (readOnlyExtra ? theme.TextMuted : theme.TextPrimary);

            for (int i = 0; i < row.SubItems.Count; i++)
            {
                row.SubItems[i].BackColor = rowBack;
                row.SubItems[i].Font = theme.BaseFont;
            }

            row.SubItems[1].ForeColor = bad ? theme.StatusText(StatusTone.Error) : theme.TextSecondary;

            if (bad || state == "仍在运行")
            {
                row.SubItems[2].ForeColor = theme.StatusText(StatusTone.Error);
            }
            else if (state == "已禁用" || state == "驱动已停用")
            {
                row.SubItems[2].ForeColor = theme.StatusText(StatusTone.Info);
            }
            else if (state == "部分禁用" || state == "重启后停用" || state == "未枚举")
            {
                row.SubItems[2].ForeColor = theme.StatusText(StatusTone.Warning);
            }
            else
            {
                row.SubItems[2].ForeColor = readOnlyExtra ? theme.TextMuted : theme.TextSecondary;
            }

            if (driver == "设备级切换" || driver == "只读展示")
            {
                row.SubItems[3].ForeColor = theme.TextMuted;
            }
            else if (driver.IndexOf("禁用·未加载", StringComparison.Ordinal) >= 0)
            {
                row.SubItems[3].ForeColor = theme.TextSecondary;
            }
            else
            {
                row.SubItems[3].ForeColor = bad ? theme.StatusText(StatusTone.Error) : theme.TextSecondary;
            }

            if (check == "与目标不一致")
            {
                row.SubItems[4].ForeColor = theme.StatusText(StatusTone.Error);
                row.SubItems[4].Font = theme.BoldFont;
            }
            else if (check == "符合目标" || check == "已恢复")
            {
                row.SubItems[4].ForeColor = theme.StatusText(StatusTone.Success);
            }
            else if (check == "待重启" || check == "配置已写入，待重启" || check == "重启后继续恢复")
            {
                row.SubItems[4].ForeColor = theme.StatusText(StatusTone.Warning);
            }
            else
            {
                row.SubItems[4].ForeColor = theme.TextMuted;
            }
        }

        private void UpdateUpdateButtonAppearance()
        {
            ActionButton styled = updateButton as ActionButton;
            if (styled == null) return;
            styled.Kind = availableUpdate != null && !installingUpdate ? ButtonKind.SecondaryAccent : ButtonKind.Ghost;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape && selectedProductFilter != null)
            {
                SetProductFilter(null);
                return true;
            }
            if (keyData == Keys.F5 && !busy)
            {
                var unused = RefreshAsync();
                return true;
            }
            if (keyData == (Keys.Control | Keys.D1) && segmentSwitch != null)
            {
                segmentSwitch.SelectedIndex = 0;
                return true;
            }
            if (keyData == (Keys.Control | Keys.D2) && segmentSwitch != null)
            {
                segmentSwitch.SelectedIndex = 1;
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
