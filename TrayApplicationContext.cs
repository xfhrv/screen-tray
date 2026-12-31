using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace ScreenTray
{
    internal sealed class TrayApplicationContext : ApplicationContext
    {
        private readonly NotifyIcon notifyIcon;
        private readonly ContextMenuStrip menu;
        private readonly Icon appIcon;
        private readonly bool ownsIcon;
        private readonly Font boldFont;
        private readonly List<TrayFeature> features;
        private readonly Timer activateTimer;
        private readonly Timer startupMenuTimer;
        private readonly Timer taskbarTimer;
        private readonly TaskbarWatcher taskbarWatcher;
        private readonly EventWaitHandle activateEvent;

        internal TrayApplicationContext(EventWaitHandle activateEvent, bool isAutostart)
        {
            this.activateEvent = activateEvent;
            boldFont = new Font(SystemFonts.MenuFont, FontStyle.Bold);
            bool owns;
            appIcon = LoadAppIcon(out owns);
            ownsIcon = owns;

            menu = new ContextMenuStrip();
            menu.Font = SystemFonts.MenuFont;
            menu.ShowImageMargin = false;
            menu.ShowCheckMargin = false;
            menu.ShowItemToolTips = true;
            menu.Padding = new Padding(2, 4, 2, 4);
            menu.Opening += OnMenuOpening;

            notifyIcon = new NotifyIcon();
            notifyIcon.Icon = appIcon;
            notifyIcon.Text = "屏幕小管家 · 旋转屏幕 / HDR";
            notifyIcon.ContextMenuStrip = menu;
            notifyIcon.MouseClick += OnTrayMouseClick;
            notifyIcon.Visible = true;

            features = new List<TrayFeature>();
            features.Add(new RotateFeature());
            features.Add(new HdrFeature());

            RebuildMenu();

            taskbarWatcher = new TaskbarWatcher();
            taskbarWatcher.TaskbarCreated += OnTaskbarCreated;

            taskbarTimer = new Timer();
            taskbarTimer.Interval = 1000;
            taskbarTimer.Tick += OnTaskbarTimerTick;

            activateTimer = new Timer();
            activateTimer.Interval = 300;
            activateTimer.Tick += OnActivateTimer;
            activateTimer.Start();

            if (!isAutostart)
            {
                startupMenuTimer = new Timer();
                startupMenuTimer.Interval = 500;
                startupMenuTimer.Tick += OnStartupMenuTimer;
                startupMenuTimer.Start();
            }
        }

        internal Font BoldFont
        {
            get { return boldFont; }
        }

        private static Icon LoadAppIcon(out bool owns)
        {
            owns = false;
            try
            {
                Assembly assembly = Assembly.GetExecutingAssembly();
                using (Stream stream = assembly.GetManifestResourceStream("ScreenTray.app.ico"))
                {
                    if (stream != null)
                    {
                        Icon icon = new Icon(stream, SystemInformation.SmallIconSize);
                        owns = true;
                        return icon;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLog.WriteException("加载内置图标失败", ex);
            }
            return SystemIcons.Application;
        }

        private void OnStartupMenuTimer(object sender, EventArgs e)
        {
            if (startupMenuTimer != null) startupMenuTimer.Stop();
            ShowMenuAtCursor();
        }

        private void OnActivateTimer(object sender, EventArgs e)
        {
            if (activateEvent == null) return;

            bool signaled = false;
            while (activateEvent.WaitOne(0)) signaled = true;
            if (!signaled) return;

            RestoreTrayIcon();
            ShowMenuAtCursor();
        }

        private void OnTaskbarCreated(object sender, EventArgs e)
        {
            if (taskbarTimer != null)
            {
                taskbarTimer.Stop();
                taskbarTimer.Start();
            }
        }

        private void OnTaskbarTimerTick(object sender, EventArgs e)
        {
            if (taskbarTimer != null) taskbarTimer.Stop();
            RestoreTrayIcon();
        }

        private void RestoreTrayIcon()
        {
            try
            {
                notifyIcon.Visible = false;
                notifyIcon.Visible = true;
            }
            catch (Exception ex)
            {
                AppLog.WriteException("恢复托盘图标失败", ex);
            }
        }

        private void ShowMenuAtCursor()
        {
            if (menu == null || menu.IsDisposed) return;
            if (menu.Visible) menu.Close();
            menu.Show(Cursor.Position);
        }

        private void OnTrayMouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ShowMenuAtCursor();
            }
        }

        private void OnMenuOpening(object sender, CancelEventArgs e)
        {
            RebuildMenu();
        }

        private void RebuildMenu()
        {
            if (menu.IsDisposed) return;

            menu.SuspendLayout();
            ToolStripItem[] oldItems = new ToolStripItem[menu.Items.Count];
            menu.Items.CopyTo(oldItems, 0);
            menu.Items.Clear();
            foreach (ToolStripItem old in oldItems)
            {
                old.Dispose();
            }

            ToolStripLabel title = new ToolStripLabel("屏幕小管家");
            title.Font = boldFont;
            title.ForeColor = Color.FromArgb(18, 63, 120);
            title.Padding = new Padding(6, 2, 6, 0);
            menu.Items.Add(title);

            List<MonitorInfo> monitors = null;
            Exception displayError = null;
            try
            {
                monitors = DisplayApi.GetMonitors();
            }
            catch (Exception ex)
            {
                displayError = ex;
                AppLog.WriteException("读取显示配置失败", ex);
            }

            ToolStripLabel status = new ToolStripLabel(displayError == null ? BuildStatus(monitors) : "读取显示配置失败");
            status.ForeColor = SystemColors.GrayText;
            status.Padding = new Padding(6, 0, 6, 4);
            menu.Items.Add(status);
            menu.Items.Add(new ToolStripSeparator());

            if (displayError != null)
            {
                ToolStripMenuItem errorItem = new ToolStripMenuItem("无法读取显示器信息");
                errorItem.Enabled = false;
                errorItem.ToolTipText = displayError.Message;
                menu.Items.Add(errorItem);
            }
            else
            {
                foreach (TrayFeature feature in features)
                {
                    try
                    {
                        feature.Build(this, menu.Items, monitors);
                    }
                    catch (Exception ex)
                    {
                        AppLog.WriteException("构建菜单功能失败：" + feature.GetType().Name, ex);
                        ToolStripMenuItem failed = new ToolStripMenuItem("功能加载失败：" + feature.GetType().Name);
                        failed.Enabled = false;
                        menu.Items.Add(failed);
                    }
                }
            }

            menu.Items.Add(new ToolStripSeparator());

            bool startupEnabled = StartupManager.IsEnabled();
            ToolStripMenuItem startup = new ToolStripMenuItem(
                (startupEnabled ? "✓  " : "") + "开机自动启动");
            startup.AccessibleName = "开机自动启动，" + (startupEnabled ? "已开启" : "已关闭");
            startup.ToolTipText = "登录 Windows 时自动在托盘运行屏幕小管家";
            startup.Click += delegate { ToggleStartup(startup); };
            menu.Items.Add(startup);

            ToolStripMenuItem settings = new ToolStripMenuItem("打开 Windows 显示设置");
            settings.Click += delegate { OpenDisplaySettings(); };
            menu.Items.Add(settings);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem about = new ToolStripMenuItem("关于 / 使用说明");
            about.Click += delegate { ShowAbout(); };
            menu.Items.Add(about);

            ToolStripMenuItem exit = new ToolStripMenuItem("退出");
            exit.Click += delegate { ExitApplication(); };
            menu.Items.Add(exit);

            menu.ResumeLayout(true);
        }

        private static string BuildStatus(List<MonitorInfo> monitors)
        {
            if (monitors == null || monitors.Count == 0) return "未检测到活动显示器";
            MonitorInfo first = monitors[0];
            string text = first.SafeName + " · " + DisplayApi.RotationText(first.Rotation);
            text += first.HdrSupported ? " · HDR " + (first.HdrEnabled ? "开" : "关") : " · HDR 不支持";
            if (monitors.Count > 1) text = monitors.Count + " 台显示器 · " + text;
            return text;
        }

        internal void Rotate(MonitorInfo monitor, DisplayRotation rotation)
        {
            if (monitor == null) return;
            if (monitor.Rotation == rotation)
            {
                ShowBalloon("屏幕方向", "当前已经是 " + DisplayApi.RotationText(rotation) + "。", ToolTipIcon.Info);
                return;
            }

            CloseMenu();
            try
            {
                Cursor.Current = Cursors.WaitCursor;
                DisplayApi.SetRotation(monitor, rotation);
                ShowBalloon("屏幕方向已切换",
                    monitor.SafeName + " → " + DisplayApi.RotationText(rotation),
                    ToolTipIcon.Info);
            }
            catch (Exception ex)
            {
                ShowError("屏幕旋转失败", ex);
            }
            finally
            {
                Cursor.Current = Cursors.Default;
            }
        }

        internal void ToggleHdr(MonitorInfo monitor, bool enable)
        {
            if (monitor == null) return;
            CloseMenu();
            try
            {
                Cursor.Current = Cursors.WaitCursor;
                DisplayApi.SetHdr(monitor, enable);
                ShowBalloon(enable ? "HDR 已开启" : "HDR 已关闭", monitor.SafeName, ToolTipIcon.Info);
            }
            catch (Exception ex)
            {
                ShowError(enable ? "开启 HDR 失败" : "关闭 HDR 失败", ex);
            }
            finally
            {
                Cursor.Current = Cursors.Default;
            }
        }

        private void ToggleStartup(ToolStripMenuItem item)
        {
            try
            {
                bool enable = !StartupManager.IsEnabled();
                StartupManager.SetEnabled(enable);
                item.Text = (enable ? "✓  " : "") + "开机自动启动";
                item.AccessibleName = "开机自动启动，" + (enable ? "已开启" : "已关闭");
                ShowBalloon("开机自动启动", enable ? "已开启" : "已关闭", ToolTipIcon.Info);
            }
            catch (Exception ex)
            {
                ShowError("修改开机自启失败", ex);
            }
        }

        private void OpenDisplaySettings()
        {
            CloseMenu();
            try
            {
                Process.Start(new ProcessStartInfo("ms-settings:display") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                ShowError("打开显示设置失败", ex);
            }
        }

        private void ShowAbout()
        {
            CloseMenu();
            string version = Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
            string text =
                "屏幕小管家 " + version + Environment.NewLine + Environment.NewLine +
                "右键（或左键）点击托盘图标打开菜单。" + Environment.NewLine + Environment.NewLine +
                "· 旋转屏幕：0° / 90° / 180° / 270°，也可点“顺时针旋转 90°”一键旋转。" + Environment.NewLine +
                "· HDR：支持 HDR 的显示器可一键开启或关闭。" + Environment.NewLine +
                "· 开机自动启动：可选，默认关闭。" + Environment.NewLine + Environment.NewLine +
                "日志：" + AppLog.LogPath;
            MessageBox.Show(text, "关于屏幕小管家", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ShowError(string title, Exception ex)
        {
            AppLog.WriteException(title, ex);
            string message = ex == null ? "发生未知错误。" : ex.Message;
            Win32Exception win32 = ex as Win32Exception;
            if (win32 != null && win32.NativeErrorCode == 5)
            {
                string diagnostics = DisplayApi.GetDesktopDiagnostics();
                AppLog.Write("显示会话诊断：" + diagnostics);
                if (message.IndexOf("诊断：", StringComparison.Ordinal) < 0)
                {
                    message += Environment.NewLine + Environment.NewLine +
                        "Windows 现在不允许修改显示设置（错误码 5 / 拒绝访问）。" + Environment.NewLine +
                        "常见情况：屏幕锁着或正在显示 UAC 授权框、正被远程桌面 / 远控接管、" +
                        "或睡眠唤醒 / 虚拟副屏之后的显示会话异常。" + Environment.NewLine +
                        "请回到本机桌面后重试；仍然失败的话，重启电脑一般可以恢复。" + Environment.NewLine + Environment.NewLine +
                        "诊断：" + diagnostics;
                }
            }
            MessageBox.Show(message, "屏幕小管家 - " + title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void ShowBalloon(string title, string text, ToolTipIcon icon)
        {
            if (notifyIcon == null || !notifyIcon.Visible) return;
            notifyIcon.BalloonTipTitle = title;
            notifyIcon.BalloonTipText = text;
            notifyIcon.BalloonTipIcon = icon;
            notifyIcon.ShowBalloonTip(3000);
        }

        private void CloseMenu()
        {
            if (menu != null && menu.Visible) menu.Close();
        }

        private void ExitApplication()
        {
            notifyIcon.Visible = false;
            ExitThread();
        }

        protected override void ExitThreadCore()
        {
            if (notifyIcon != null) notifyIcon.Visible = false;
            base.ExitThreadCore();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (activateTimer != null) activateTimer.Dispose();
                if (startupMenuTimer != null) startupMenuTimer.Dispose();
                if (taskbarTimer != null) taskbarTimer.Dispose();
                if (taskbarWatcher != null) taskbarWatcher.Dispose();
                if (notifyIcon != null)
                {
                    notifyIcon.Visible = false;
                    notifyIcon.Dispose();
                }
                if (menu != null) menu.Dispose();
                if (boldFont != null) boldFont.Dispose();
                if (ownsIcon && appIcon != null) appIcon.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
