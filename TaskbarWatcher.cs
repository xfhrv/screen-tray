using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ScreenTray
{
    /// <summary>
    /// Listens for the Explorer "TaskbarCreated" broadcast so the tray icon can be
    /// re-registered after Explorer restarts. A hidden top-level window is used
    /// because message-only windows do not receive broadcast messages.
    /// </summary>
    internal sealed class TaskbarWatcher : NativeWindow, IDisposable
    {
        private static readonly int TaskbarCreatedMessage = RegisterWindowMessage("TaskbarCreated");

        public event EventHandler TaskbarCreated;

        public TaskbarWatcher()
        {
            CreateParams cp = new CreateParams();
            cp.Caption = "ScreenTray.TaskbarWatcher";
            cp.ClassName = "STATIC";
            cp.Style = 0;
            cp.ExStyle = 0;
            cp.Parent = IntPtr.Zero;
            CreateHandle(cp);
        }

        protected override void WndProc(ref Message m)
        {
            if (TaskbarCreatedMessage != 0 && m.Msg == TaskbarCreatedMessage)
            {
                EventHandler handler = TaskbarCreated;
                if (handler != null) handler(this, EventArgs.Empty);
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (Handle != IntPtr.Zero) DestroyHandle();
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int RegisterWindowMessage(string message);
    }
}
