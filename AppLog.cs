using System;
using System.IO;

namespace ScreenTray
{
    internal static class AppLog
    {
        private static readonly object Sync = new object();

        public static string LogPath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "ScreenTray");
                return Path.Combine(dir, "ScreenTray.log");
            }
        }

        public static void Write(string message)
        {
            try
            {
                lock (Sync)
                {
                    string path = LogPath;
                    string dir = Path.GetDirectoryName(path);
                    if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + message + Environment.NewLine);
                }
            }
            catch
            {
                // Logging must never break the tray application.
            }
        }

        public static void WriteException(string context, Exception ex)
        {
            if (ex == null)
            {
                Write(context);
                return;
            }
            Write(context + Environment.NewLine + ex);
        }
    }
}
