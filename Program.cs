using System;
using System.Threading;
using System.Windows.Forms;

namespace ScreenTray
{
    internal static class Program
    {
        private static Mutex instanceMutex;

        [STAThread]
        private static void Main()
        {
            bool createdNew;
            instanceMutex = new Mutex(true, @"Local\ScreenTray.SingleInstance", out createdNew);
            if (!createdNew)
            {
                MessageBox.Show("屏幕小管家已经在运行，请在任务栏右下角的托盘区查看。",
                    "屏幕小管家", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
                Application.Run(new TrayApplicationContext());
            }
            catch (Exception ex)
            {
                AppLog.WriteException("程序启动失败", ex);
                MessageBox.Show(ex.Message, "屏幕小管家启动失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
