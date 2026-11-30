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
        private static readonly Size DefaultClientDimensions = new Size(648, 418);
        private static readonly int[] BaseColumnWidths = { 172, 134, 76, 112, 154 };

        private UiTheme theme;
        private Panel headerBar;
        private Panel softwareStrip;
        private readonly Dictionary<string, SoftwareCellCard> softwareCards = new Dictionary<string, SoftwareCellCard>();
        private Panel workspaceBar;
        private SegmentedSwitch segmentSwitch;
        private Panel workspaceBody;
        private AppleListView appleList;
        private Panel activityHost;
        private Panel footerBar;
        private Label trayHint;
        private ActionButton exitButton;

        private StatusTone currentTone = StatusTone.Neutral;
        private int logEntryCount;
        private bool themeSubscribed;

        private void InitializeLayout()
        {
            theme = new UiTheme(Font);
            Font = theme.BaseFont;

            SuspendLayout();
            ClientSize = DefaultClientDimensions;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = theme.SurfaceBack;
            ForeColor = theme.TextPrimary;
            KeyPreview = true;

            BuildHeaderBar();
            BuildSoftwareStrip();
            BuildWorkspaceBar();
            BuildWorkspaceBody();
            BuildFooterBar();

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

        private void BuildHeaderBar()
        {
            headerBar = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(648, 90),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AccessibleName = "当前状态与操作"
            };
            NativeUi.EnableDoubleBuffering(headerBar);
            headerBar.Paint += (s, e) =>
            {
                if (theme == null) return;
                float scale = NativeUi.GetDpiScale(headerBar);
                using (Pen border = new Pen(theme.Border, 1f))
                {
                    e.Graphics.DrawLine(border, 0, headerBar.Height - 1, headerBar.Width, headerBar.Height - 1);
                }
                if (mode != null)
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    float dot = 7f * scale;
                    float dotX = 16f * scale;
                    float dotY = mode.Top + (mode.Height - dot) / 2f;
                    using (SolidBrush brush = new SolidBrush(theme.StatusDot(currentTone)))
                    {
                        e.Graphics.FillEllipse(brush, dotX, dotY, dot, dot);
                    }
                }
            };
            Controls.Add(headerBar);

            mode = new Label
            {
                Text = "正在扫描，请稍候…",
                Location = new Point(29, 11),
                Size = new Size(288, 21),
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AccessibleName = "模式状态"
            };
            headerBar.Controls.Add(mode);

            computer = new Label
            {
                Text = "扫描本机环境…",
                Location = new Point(322, 13),
                Size = new Size(310, 18),
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleRight,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                AccessibleName = "本机系统信息"
            };
            headerBar.Controls.Add(computer);

            summary = new Label
            {
                Text = "扫描完成后可切换。",
                Location = new Point(16, 34),
                Size = new Size(616, 17),
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AccessibleName = "状态说明"
            };
            headerBar.Controls.Add(summary);

            protect = CreateActionButton("禁用并重启（游戏）", ButtonKind.Primary, 16, 56, 146, 26, 0, AnchorStyles.Top | AnchorStyles.Left, headerBar);
            protect.Click += async (s, e) => await Switch(true);

            restore = CreateActionButton("恢复并重启（远控）", ButtonKind.Neutral, 170, 56, 146, 26, 1, AnchorStyles.Top | AnchorStyles.Left, headerBar);
            restore.Click += async (s, e) => await Switch(false);

            refresh = CreateActionButton("重新扫描", ButtonKind.Neutral, 466, 56, 78, 26, 2, AnchorStyles.Top | AnchorStyles.Right, headerBar);
            refresh.Click += async (s, e) => await RefreshAsync();
            tips.SetToolTip(refresh, "重新扫描本机远控软件、服务和驱动状态（F5）");

            logs = CreateActionButton("备份与日志", ButtonKind.Neutral, 550, 56, 82, 26, 3, AnchorStyles.Top | AnchorStyles.Right, headerBar);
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
        }

        private void BuildSoftwareStrip()
        {
            softwareStrip = new Panel
            {
                Location = new Point(0, 90),
                Size = new Size(648, 56),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AccessibleName = "远程软件状态"
            };
            softwareStrip.Paint += (s, e) =>
            {
                if (theme == null) return;
                using (Pen border = new Pen(theme.Border, 1f))
                {
                    e.Graphics.DrawLine(border, 0, softwareStrip.Height - 1, softwareStrip.Width, softwareStrip.Height - 1);
                }
            };
            Controls.Add(softwareStrip);

            string[] ids = { "uu", "td", "oray" };
            string[] names = { "UU远程", "ToDesk", "向日葵" };
            for (int i = 0; i < ids.Length; i++)
            {
                SoftwareCellCard card = new SoftwareCellCard
                {
                    Location = new Point(i * 216, 0),
                    Size = new Size(216, 55),
                    DrawRightDivider = i < ids.Length - 1,
                    AccessibleName = names[i] + "状态"
                };
                card.SetInitialName(names[i]);
                softwareCards[ids[i]] = card;
                softwareStrip.Controls.Add(card);
            }
        }

        private void BuildWorkspaceBar()
        {
            workspaceBar = new Panel
            {
                Location = new Point(0, 146),
                Size = new Size(648, 34),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            workspaceBar.Paint += (s, e) =>
            {
                if (theme == null) return;
                using (Pen border = new Pen(theme.Border, 1f))
                {
                    e.Graphics.DrawLine(border, 0, workspaceBar.Height - 1, workspaceBar.Width, workspaceBar.Height - 1);
                }
            };
            Controls.Add(workspaceBar);

            segmentSwitch = new SegmentedSwitch
            {
                Location = new Point(16, 5),
                Size = new Size(188, 24),
                TabIndex = 4,
                AccessibleName = "视图切换"
            };
            segmentSwitch.SelectedIndexChanged += (s, e) => ApplyWorkspaceTab();
            workspaceBar.Controls.Add(segmentSwitch);

            backupInfo = new Label
            {
                Text = "首次切换前保存本机原始配置。",
                Location = new Point(214, 8),
                Size = new Size(418, 17),
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleRight,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AccessibleName = "备份状态"
            };
            workspaceBar.Controls.Add(backupInfo);
        }

        private void BuildWorkspaceBody()
        {
            workspaceBody = new Panel
            {
                Location = new Point(0, 180),
                Size = new Size(648, 202),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            Controls.Add(workspaceBody);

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

            activityHost = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16, 10, 10, 10),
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
        }

        private void BuildFooterBar()
        {
            footerBar = new Panel
            {
                Location = new Point(0, 382),
                Size = new Size(648, 36),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            footerBar.Paint += (s, e) =>
            {
                if (theme == null) return;
                using (Pen border = new Pen(theme.Border, 1f))
                {
                    e.Graphics.DrawLine(border, 0, 0, footerBar.Width, 0);
                }
            };
            Controls.Add(footerBar);

            trayHint = new Label
            {
                Text = "关闭窗口后驻留托盘；右键托盘图标可退出。",
                Location = new Point(16, 10),
                Size = new Size(438, 16),
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            footerBar.Controls.Add(trayHint);

            updateButton = CreateActionButton("检查更新", ButtonKind.Neutral, 466, 6, 78, 24, 7, AnchorStyles.Top | AnchorStyles.Right, footerBar);
            updateButton.Click += async (s, e) =>
            {
                if (availableUpdate != null) await InstallUpdate();
                else await CheckUpdates(true);
            };

            exitButton = CreateActionButton("退出", ButtonKind.Neutral, 550, 6, 82, 24, 8, AnchorStyles.Top | AnchorStyles.Right, footerBar);
            exitButton.Click += (s, e) => ExitApplication();
        }

        private ActionButton CreateActionButton(string text, ButtonKind kind, int x, int y, int width, int height, int tabIndex, AnchorStyles anchor, Control parent = null)
        {
            ActionButton button = new ActionButton(kind)
            {
                Text = text,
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
            appleList.Visible = !showLog;
            activityHost.Visible = showLog;
            if (!showLog) AdjustLastColumnWidth();
        }

        private void NotifyActivityLogged()
        {
            logEntryCount++;
            if (segmentSwitch != null) segmentSwitch.SetLabel(1, "运行记录 (" + logEntryCount + ")");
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
            if (available >= 60) list.Columns[last].Width = available;
            if (segmentSwitch != null) segmentSwitch.SetLabel(0, "组件与驱动 (" + list.Items.Count + ")");
        }

        private void ApplyThemeToControls()
        {
            if (theme == null) return;

            BackColor = theme.SurfaceBack;
            ForeColor = theme.TextPrimary;

            headerBar.BackColor = theme.ChromeBack;
            mode.BackColor = theme.ChromeBack;
            mode.Font = theme.TitleFont;
            computer.BackColor = theme.ChromeBack;
            computer.Font = theme.SmallFont;
            computer.ForeColor = theme.TextMuted;
            summary.BackColor = theme.ChromeBack;
            summary.Font = theme.SmallFont;
            summary.ForeColor = theme.TextSecondary;
            ApplyStatusBannerStyle();

            softwareStrip.BackColor = theme.SurfaceBack;
            foreach (SoftwareCellCard card in softwareCards.Values) card.ApplyTheme(theme);

            workspaceBar.BackColor = theme.ChromeBack;
            segmentSwitch.ApplyTheme(theme);
            backupInfo.BackColor = theme.ChromeBack;
            backupInfo.Font = theme.SmallFont;
            backupInfo.ForeColor = theme.TextSecondary;

            workspaceBody.BackColor = theme.SurfaceBack;
            appleList.ApplyTheme(theme);
            for (int i = 0; i < list.Items.Count; i++) StyleComponentRow(list.Items[i], i);

            activityHost.BackColor = theme.SurfaceBack;
            activity.Font = theme.SmallFont;
            activity.BackColor = theme.SurfaceBack;
            activity.ForeColor = theme.TextSecondary;

            footerBar.BackColor = theme.ChromeBack;
            trayHint.BackColor = theme.ChromeBack;
            trayHint.Font = theme.SmallFont;
            trayHint.ForeColor = theme.TextMuted;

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
            headerBar.Invalidate();
        }

        private void RenderSoftwareRow(SoftwareInfo app)
        {
            if (app == null) return;
            SoftwareCellCard card;
            if (!softwareCards.TryGetValue(app.Id, out card)) return;

            card.UpdateSoftware(app);

            string statusSummary = app.Installed
                ? "程序进程" + (app.ProcessRunning ? "运行中" : "未发现") + " | 远控服务" + (app.ServiceDetected ? (app.ServiceRunning ? "运行中" : "已停止") : "未发现")
                : "未检测到";
            string tooltip = app.Name + "：" + statusSummary
                + (app.Version.Length > 0 ? "  v" + app.Version : "")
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
                row.SubItems[2].ForeColor = readOnlyExtra ? theme.TextMuted : theme.TextPrimary;
            }

            if (driver == "设备级切换" || driver == "只读展示")
            {
                row.SubItems[3].ForeColor = theme.TextMuted;
            }
            else if (driver.IndexOf("禁用·未加载", StringComparison.Ordinal) >= 0)
            {
                row.SubItems[3].ForeColor = theme.StatusText(StatusTone.Info);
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
                row.SubItems[4].Font = theme.BoldFont;
            }
            else if (check == "配置已写入，待重启" || check == "重启后继续恢复")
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
            styled.Kind = availableUpdate != null && !installingUpdate ? ButtonKind.Primary : ButtonKind.Neutral;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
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
