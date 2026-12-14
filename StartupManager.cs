using System;
using Microsoft.Win32;
using System.Windows.Forms;

namespace ScreenTray
{
    internal static class StartupManager
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValue = "ScreenTray";
        private const string SettingsKey = @"Software\ScreenTray";

        public static bool IsEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, false))
                {
                    if (key == null) return false;
                    string value = key.GetValue(RunValue) as string;
                    return !string.IsNullOrEmpty(value);
                }
            }
            catch (Exception ex)
            {
                AppLog.WriteException("读取开机自启设置失败", ex);
                return false;
            }
        }

        public static void SetEnabled(bool enabled)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (key == null) throw new InvalidOperationException("无法写入当前用户的开机启动项。");
                if (enabled)
                {
                    key.SetValue(RunValue, "\"" + Application.ExecutablePath + "\"", RegistryValueKind.String);
                }
                else
                {
                    key.DeleteValue(RunValue, false);
                }
            }
        }

        public static bool IsFirstRun()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(SettingsKey, false))
                {
                    if (key == null) return true;
                    object value = key.GetValue("WelcomeShown");
                    return !(value is int && (int)value != 0);
                }
            }
            catch
            {
                return false;
            }
        }

        public static void MarkWelcomeShown()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKey))
                {
                    if (key != null) key.SetValue("WelcomeShown", 1, RegistryValueKind.DWord);
                }
            }
            catch
            {
            }
        }
    }
}
