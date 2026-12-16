using System;
using System.Threading;
using System.Windows.Forms;

namespace ScreenTray
{
    internal static class Program
    {
        private const string InstanceMutexName = @"Local\ScreenTray.SingleInstance";
        private const string ActivateEventName = @"Local\ScreenTray.Activate";

        private static Mutex instanceMutex;
        private static EventWaitHandle activateEvent;

        [STAThread]
        private static void Main(string[] args)
        {
            bool isAutostart = false;
            if (args != null)
            {
                foreach (string arg in args)
                {
                    if (string.Equals(arg, "--autostart", StringComparison.OrdinalIgnoreCase))
                    {
                        isAutostart = true;
                    }
                }
            }

            try
            {
                activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivateEventName);
            }
            catch (Exception ex)
            {
                AppLog.WriteException("创建激活事件失败", ex);
            }

            bool createdNew;
            instanceMutex = new Mutex(true, InstanceMutexName, out createdNew);
            if (!createdNew)
            {
                ActivateRunningInstance();
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
            {
                AppLog.WriteException("未处理的界面线程异常", e.Exception);
                MessageBox.Show(e.Exception == null ? "发生未知错误。" : e.Exception.Message,
                    "屏幕小管家", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
            {
                AppLog.WriteException("未处理的异常", e.ExceptionObject as Exception);
            };

            try
            {
                Application.Run(new TrayApplicationContext(activateEvent, isAutostart));
            }
            catch (Exception ex)
            {
                AppLog.WriteException("程序启动失败", ex);
                MessageBox.Show(ex.Message, "屏幕小管家启动失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void ActivateRunningInstance()
        {
            try
            {
                using (EventWaitHandle existing = EventWaitHandle.OpenExisting(ActivateEventName))
                {
                    existing.Set();
                }
                return;
            }
            catch (WaitHandleCannotBeOpenedException)
            {
                // An older ScreenTray version is running and cannot receive the signal.
            }
            catch (Exception ex)
            {
                AppLog.WriteException("唤醒已运行实例失败", ex);
            }

            MessageBox.Show(
                "屏幕小管家已经在运行，但托盘图标可能没有显示。\r\n\r\n" +
                "请先在任务管理器中结束 ScreenTray.exe，然后重新运行。",
                "屏幕小管家", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
