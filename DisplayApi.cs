using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace ScreenTray
{
    internal enum DisplayRotation : uint
    {
        Identity = 1,
        Rotate90 = 2,
        Rotate180 = 3,
        Rotate270 = 4
    }

    internal sealed class MonitorInfo
    {
        public int PathIndex;
        public string FriendlyName;
        public string GdiName;
        public string DevicePath;
        public DisplayRotation Rotation;
        public bool HdrSupported;
        public bool HdrEnabled;
        public bool HdrForceDisabled;
        public int X;
        public int Y;
        public int Width;
        public int Height;

        public string SafeName
        {
            get
            {
                if (!string.IsNullOrEmpty(FriendlyName)) return FriendlyName;
                if (!string.IsNullOrEmpty(GdiName))
                {
                    string n = GdiName;
                    int slash = n.LastIndexOf('\\');
                    if (slash >= 0 && slash + 1 < n.Length) n = n.Substring(slash + 1);
                    return "显示器 " + n;
                }
                return "显示器";
            }
        }
    }

    internal static class DisplayApi
    {
        private const uint QDC_ONLY_ACTIVE_PATHS = 0x00000002;
        private const uint SDC_USE_SUPPLIED_DISPLAY_CONFIG = 0x00000020;
        private const uint SDC_APPLY = 0x00000080;
        private const uint SDC_SAVE_TO_DATABASE = 0x00000200;
        private const uint SDC_ALLOW_CHANGES = 0x00000400;
        private const int ERROR_INSUFFICIENT_BUFFER = 122;
        private const int ERROR_ACCESS_DENIED = 5;
        private const int WTS_CLIENT_PROTOCOL_TYPE = 16;
        private const uint DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME = 1;
        private const uint DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME = 2;
        private const uint DISPLAYCONFIG_DEVICE_INFO_GET_ADVANCED_COLOR_INFO = 9;
        private const uint DISPLAYCONFIG_DEVICE_INFO_SET_ADVANCED_COLOR_STATE = 10;
        private const uint DISPLAYCONFIG_MODE_INFO_TYPE_SOURCE = 1;
        private const uint DISPLAYCONFIG_MODE_INFO_TYPE_TARGET = 2;
        private const uint INVALID_MODE_INDEX = 0xFFFFFFFF;

        [StructLayout(LayoutKind.Sequential)]
        private struct LUID
        {
            public uint LowPart;
            public int HighPart;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_PATH_SOURCE_INFO
        {
            public LUID adapterId;
            public uint id;
            public uint modeInfoIdx;
            public uint statusFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_RATIONAL
        {
            public uint Numerator;
            public uint Denominator;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_PATH_TARGET_INFO
        {
            public LUID adapterId;
            public uint id;
            public uint modeInfoIdx;
            public uint outputTechnology;
            public uint rotation;
            public uint scaling;
            public DISPLAYCONFIG_RATIONAL refreshRate;
            public uint scanLineOrdering;
            public int targetAvailable;
            public uint statusFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_PATH_INFO
        {
            public DISPLAYCONFIG_PATH_SOURCE_INFO sourceInfo;
            public DISPLAYCONFIG_PATH_TARGET_INFO targetInfo;
            public uint flags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_2DREGION
        {
            public uint cx;
            public uint cy;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_VIDEO_SIGNAL_INFO
        {
            public ulong pixelRate;
            public DISPLAYCONFIG_RATIONAL hSyncFreq;
            public DISPLAYCONFIG_RATIONAL vSyncFreq;
            public DISPLAYCONFIG_2DREGION activeSize;
            public DISPLAYCONFIG_2DREGION totalSize;
            public uint videoStandard;
            public uint scanLineOrdering;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_TARGET_MODE
        {
            public DISPLAYCONFIG_VIDEO_SIGNAL_INFO targetVideoSignalInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINTL
        {
            public int x;
            public int y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_SOURCE_MODE
        {
            public uint width;
            public uint height;
            public uint pixelFormat;
            public POINTL position;
        }

        [StructLayout(LayoutKind.Explicit, Size = 64)]
        private struct DISPLAYCONFIG_MODE_INFO
        {
            [FieldOffset(0)] public uint infoType;
            [FieldOffset(4)] public uint id;
            [FieldOffset(8)] public LUID adapterId;
            [FieldOffset(16)] public DISPLAYCONFIG_TARGET_MODE targetMode;
            [FieldOffset(16)] public DISPLAYCONFIG_SOURCE_MODE sourceMode;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_DEVICE_INFO_HEADER
        {
            public uint type;
            public uint size;
            public LUID adapterId;
            public uint id;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DISPLAYCONFIG_TARGET_DEVICE_NAME
        {
            public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
            public uint flags;
            public uint outputTechnology;
            public ushort edidManufactureId;
            public ushort edidProductCodeId;
            public uint connectorInstance;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
            public string monitorFriendlyDeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string monitorDevicePath;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DISPLAYCONFIG_SOURCE_DEVICE_NAME
        {
            public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string viewGdiDeviceName;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO
        {
            public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
            public uint value;
            public uint colorEncoding;
            public uint bitsPerColorChannel;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_SET_ADVANCED_COLOR_STATE
        {
            public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
            public uint value;
        }

        [DllImport("user32.dll")]
        private static extern int GetDisplayConfigBufferSizes(uint flags, out uint numPathArrayElements, out uint numModeInfoArrayElements);

        [DllImport("user32.dll")]
        private static extern int QueryDisplayConfig(uint flags, ref uint numPathArrayElements,
            [Out] DISPLAYCONFIG_PATH_INFO[] pathInfoArray, ref uint numModeInfoArrayElements,
            [Out] DISPLAYCONFIG_MODE_INFO[] modeInfoArray, IntPtr currentTopologyId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int SetDisplayConfig(uint numPathArrayElements,
            [In, Out] DISPLAYCONFIG_PATH_INFO[] pathArray, uint numModeInfoArrayElements,
            [In, Out] DISPLAYCONFIG_MODE_INFO[] modeInfoArray, uint flags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_TARGET_DEVICE_NAME requestPacket);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_SOURCE_DEVICE_NAME requestPacket);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO requestPacket);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int DisplayConfigSetDeviceInfo(ref DISPLAYCONFIG_SET_ADVANCED_COLOR_STATE packet);

        [DllImport("user32.dll")]
        private static extern IntPtr GetThreadDesktop(uint threadId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr OpenInputDesktop(uint flags, bool inherit, uint desiredAccess);

        [DllImport("user32.dll")]
        private static extern bool CloseDesktop(IntPtr desktop);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool GetUserObjectInformation(IntPtr handle, int index, StringBuilder info, uint length, out uint needed);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        [DllImport("kernel32.dll")]
        private static extern uint WTSGetActiveConsoleSessionId();

        [DllImport("wtsapi32.dll", CharSet = CharSet.Unicode)]
        private static extern bool WTSQuerySessionInformation(IntPtr server, int sessionId, int infoClass, out IntPtr buffer, out uint bytesReturned);

        [DllImport("wtsapi32.dll")]
        private static extern void WTSFreeMemory(IntPtr memory);

        public static List<MonitorInfo> GetMonitors()
        {
            DISPLAYCONFIG_PATH_INFO[] paths;
            DISPLAYCONFIG_MODE_INFO[] modes;
            QueryConfig(out paths, out modes);

            List<MonitorInfo> result = new List<MonitorInfo>();
            for (int i = 0; i < paths.Length; i++)
            {
                DISPLAYCONFIG_PATH_INFO p = paths[i];
                if (p.targetInfo.targetAvailable == 0) continue;

                MonitorInfo m = new MonitorInfo();
                m.PathIndex = i;
                m.FriendlyName = GetTargetName(p.targetInfo.adapterId, p.targetInfo.id);
                m.DevicePath = GetTargetDevicePath(p.targetInfo.adapterId, p.targetInfo.id);
                m.GdiName = GetSourceName(p.sourceInfo.adapterId, p.sourceInfo.id);
                m.Rotation = (DisplayRotation)p.targetInfo.rotation;

                bool supported;
                bool enabled;
                bool forceDisabled;
                GetAdvancedColor(p.targetInfo.adapterId, p.targetInfo.id, out supported, out enabled, out forceDisabled);
                m.HdrSupported = supported;
                m.HdrEnabled = enabled;
                m.HdrForceDisabled = forceDisabled;

                uint modeIdx = p.sourceInfo.modeInfoIdx;
                if (modeIdx != INVALID_MODE_INDEX && modeIdx < modes.Length && modes[modeIdx].infoType == DISPLAYCONFIG_MODE_INFO_TYPE_SOURCE)
                {
                    m.Width = (int)modes[modeIdx].sourceMode.width;
                    m.Height = (int)modes[modeIdx].sourceMode.height;
                    m.X = modes[modeIdx].sourceMode.position.x;
                    m.Y = modes[modeIdx].sourceMode.position.y;
                }
                else
                {
                    for (int j = 0; j < modes.Length; j++)
                    {
                        if (modes[j].infoType == DISPLAYCONFIG_MODE_INFO_TYPE_SOURCE &&
                            modes[j].id == p.sourceInfo.id &&
                            modes[j].adapterId.LowPart == p.sourceInfo.adapterId.LowPart &&
                            modes[j].adapterId.HighPart == p.sourceInfo.adapterId.HighPart)
                        {
                            m.Width = (int)modes[j].sourceMode.width;
                            m.Height = (int)modes[j].sourceMode.height;
                            m.X = modes[j].sourceMode.position.x;
                            m.Y = modes[j].sourceMode.position.y;
                            break;
                        }
                    }
                }

                if (m.Rotation == DisplayRotation.Rotate90 || m.Rotation == DisplayRotation.Rotate270)
                {
                    int width = m.Width;
                    m.Width = m.Height;
                    m.Height = width;
                }

                result.Add(m);
            }

            result.Sort(delegate(MonitorInfo a, MonitorInfo b)
            {
                int c = a.X.CompareTo(b.X);
                if (c != 0) return c;
                c = a.Y.CompareTo(b.Y);
                if (c != 0) return c;
                return string.Compare(a.GdiName, b.GdiName, StringComparison.OrdinalIgnoreCase);
            });

            return result;
        }

        public static void SetRotation(MonitorInfo monitor, DisplayRotation rotation)
        {
            if (monitor == null) throw new ArgumentNullException("monitor");

            int err;
            int attempt = 0;
            do
            {
                err = SetRotationOnce(monitor, rotation);
                if (err == 0)
                {
                    Thread.Sleep(400);
                    return;
                }
                // ERROR_ACCESS_DENIED can be transient while Windows switches the input desktop
                // (lock screen, UAC prompt, remote-control hand-over). Wait a moment and rebuild
                // the request from a fresh QueryDisplayConfig before giving up.
                if (err == ERROR_ACCESS_DENIED && attempt < 3)
                {
                    attempt++;
                    Thread.Sleep(250);
                }
                else
                {
                    break;
                }
            }
            while (true);

            if (err == ERROR_ACCESS_DENIED)
            {
                throw new Win32Exception(err,
                    "系统拒绝了屏幕方向更改。错误码：5（拒绝访问）。" + Environment.NewLine + Environment.NewLine +
                    "这不是显示器不支持旋转，而是 Windows 现在不允许这个程序修改显示设置。" + Environment.NewLine +
                    "常见情况：屏幕锁着或正在显示 UAC 授权框、正被远程桌面 / 远控接管、" +
                    "或睡眠唤醒 / 虚拟副屏之后的显示会话异常。" + Environment.NewLine + Environment.NewLine +
                    "请先回到本机桌面后重试；如果仍然失败，重启电脑一般可以恢复。" + Environment.NewLine + Environment.NewLine +
                    "诊断：" + GetDesktopDiagnostics());
            }

            throw new Win32Exception(err, "系统拒绝了屏幕方向更改。错误码：" + err);
        }

        private static int SetRotationOnce(MonitorInfo monitor, DisplayRotation rotation)
        {
            DISPLAYCONFIG_PATH_INFO[] paths;
            DISPLAYCONFIG_MODE_INFO[] modes;
            QueryConfig(out paths, out modes);

            int index = FindPath(paths, monitor);
            if (index < 0) throw new InvalidOperationException("找不到该显示器，请刷新后重试。");

            DISPLAYCONFIG_PATH_INFO path = paths[index];
            uint targetModeIdx = path.targetInfo.modeInfoIdx;
            if (targetModeIdx == INVALID_MODE_INDEX || targetModeIdx >= modes.Length ||
                modes[targetModeIdx].infoType != DISPLAYCONFIG_MODE_INFO_TYPE_TARGET)
            {
                throw new InvalidOperationException("无法读取显示器当前模式。");
            }

            uint activeWidth = modes[targetModeIdx].targetMode.targetVideoSignalInfo.activeSize.cx;
            uint activeHeight = modes[targetModeIdx].targetMode.targetVideoSignalInfo.activeSize.cy;
            if (activeWidth == 0 || activeHeight == 0)
            {
                throw new InvalidOperationException("显示器当前模式没有有效的分辨率。");
            }

            bool portrait = rotation == DisplayRotation.Rotate90 || rotation == DisplayRotation.Rotate270;
            uint sourceWidth = portrait ? activeHeight : activeWidth;
            uint sourceHeight = portrait ? activeWidth : activeHeight;

            uint sourceModeIdx = path.sourceInfo.modeInfoIdx;
            if (sourceModeIdx == INVALID_MODE_INDEX || sourceModeIdx >= modes.Length ||
                modes[sourceModeIdx].infoType != DISPLAYCONFIG_MODE_INFO_TYPE_SOURCE)
            {
                for (uint j = 0; j < modes.Length; j++)
                {
                    if (modes[j].infoType == DISPLAYCONFIG_MODE_INFO_TYPE_SOURCE &&
                        modes[j].id == path.sourceInfo.id &&
                        modes[j].adapterId.LowPart == path.sourceInfo.adapterId.LowPart &&
                        modes[j].adapterId.HighPart == path.sourceInfo.adapterId.HighPart)
                    {
                        sourceModeIdx = j;
                        path.sourceInfo.modeInfoIdx = j;
                        break;
                    }
                }
            }
            if (sourceModeIdx == INVALID_MODE_INDEX || sourceModeIdx >= modes.Length)
            {
                throw new InvalidOperationException("无法读取显示器源模式。");
            }

            path.targetInfo.rotation = (uint)rotation;
            paths[index] = path;
            modes[sourceModeIdx].sourceMode.width = sourceWidth;
            modes[sourceModeIdx].sourceMode.height = sourceHeight;

            uint flags = SDC_USE_SUPPLIED_DISPLAY_CONFIG | SDC_APPLY |
                         SDC_SAVE_TO_DATABASE | SDC_ALLOW_CHANGES;
            return SetDisplayConfig((uint)paths.Length, paths, (uint)modes.Length, modes, flags);
        }

        public static string GetDesktopDiagnostics()
        {
            try
            {
                string threadDesktop = GetDesktopName(GetThreadDesktop(GetCurrentThreadId()));
                IntPtr inputDesktop = OpenInputDesktop(0, false, 0x0001); // DESKTOP_READOBJECTS
                string inputName = GetDesktopName(inputDesktop);
                if (inputDesktop != IntPtr.Zero) CloseDesktop(inputDesktop);

                uint session = (uint)Process.GetCurrentProcess().SessionId;
                uint console = WTSGetActiveConsoleSessionId();
                string protocol;
                int protocolType = GetSessionProtocolType();
                if (protocolType == 0) protocol = "本机控制台";
                else if (protocolType == 2) protocol = "远程桌面";
                else if (protocolType == 1) protocol = "旧版远程";
                else protocol = "未知";

                string text = "会话 " + session + "（控制台会话 " + console + "，" + protocol + "）· 当前桌面 " +
                              (threadDesktop.Length == 0 ? "未知" : threadDesktop) + " · 输入桌面 " +
                              (inputName.Length == 0 ? "未知" : inputName);
                if (threadDesktop.Length > 0 && inputName.Length > 0 &&
                    !string.Equals(threadDesktop, inputName, StringComparison.OrdinalIgnoreCase))
                {
                    text += "（当前桌面不是正在接收输入的桌面，可能是锁屏或 UAC 授权框挡住了）";
                }
                return text;
            }
            catch
            {
                return "无法读取桌面诊断信息";
            }
        }

        private static string GetDesktopName(IntPtr handle)
        {
            if (handle == IntPtr.Zero) return string.Empty;
            StringBuilder name = new StringBuilder(256);
            uint needed;
            if (!GetUserObjectInformation(handle, 2, name, (uint)name.Capacity * 2, out needed)) return string.Empty;
            return name.ToString();
        }

        private static int GetSessionProtocolType()
        {
            IntPtr buffer;
            uint bytes;
            int sessionId = Process.GetCurrentProcess().SessionId;
            if (!WTSQuerySessionInformation(IntPtr.Zero, sessionId, WTS_CLIENT_PROTOCOL_TYPE, out buffer, out bytes))
                return -1;
            try
            {
                if (buffer == IntPtr.Zero || bytes < 2) return -1;
                // WTSClientProtocolType is returned as a WORD (2 bytes) on current Windows.
                return (int)Marshal.ReadInt16(buffer);
            }
            finally
            {
                WTSFreeMemory(buffer);
            }
        }

        public static bool SetHdr(MonitorInfo monitor, bool enable)
        {
            if (monitor == null) throw new ArgumentNullException("monitor");

            DISPLAYCONFIG_PATH_INFO[] paths;
            DISPLAYCONFIG_MODE_INFO[] modes;
            QueryConfig(out paths, out modes);

            int index = FindPath(paths, monitor);
            if (index < 0) throw new InvalidOperationException("找不到该显示器，请刷新后重试。");

            DISPLAYCONFIG_PATH_INFO path = paths[index];
            bool supported;
            bool enabled;
            bool forceDisabled;
            GetAdvancedColor(path.targetInfo.adapterId, path.targetInfo.id, out supported, out enabled, out forceDisabled);

            if (!supported)
            {
                throw new InvalidOperationException("该显示器不支持 HDR / 高级颜色。");
            }
            if (enable && forceDisabled)
            {
                throw new InvalidOperationException("该显示器的 HDR 已被系统或策略禁用。");
            }
            if (enabled == enable) return true;

            DISPLAYCONFIG_SET_ADVANCED_COLOR_STATE set = new DISPLAYCONFIG_SET_ADVANCED_COLOR_STATE();
            set.header.type = DISPLAYCONFIG_DEVICE_INFO_SET_ADVANCED_COLOR_STATE;
            set.header.size = (uint)Marshal.SizeOf(typeof(DISPLAYCONFIG_SET_ADVANCED_COLOR_STATE));
            set.header.adapterId = path.targetInfo.adapterId;
            set.header.id = path.targetInfo.id;
            set.value = enable ? 1u : 0u;

            int err = DisplayConfigSetDeviceInfo(ref set);
            if (err != 0)
            {
                throw new Win32Exception(err, "系统拒绝了 HDR 设置。错误码：" + err);
            }

            for (int i = 0; i < 15; i++)
            {
                Thread.Sleep(200);
                GetAdvancedColor(path.targetInfo.adapterId, path.targetInfo.id, out supported, out enabled, out forceDisabled);
                if (enabled == enable) return true;
            }

            throw new InvalidOperationException("HDR 设置已发送，但显示器状态没有在预期时间内改变。");
        }

        public static string RotationText(DisplayRotation rotation)
        {
            switch (rotation)
            {
                case DisplayRotation.Identity: return "0° 横向";
                case DisplayRotation.Rotate90: return "90° 纵向";
                case DisplayRotation.Rotate180: return "180° 倒置";
                case DisplayRotation.Rotate270: return "270° 纵向翻转";
                default: return "未知方向";
            }
        }

        public static DisplayRotation NextClockwise(DisplayRotation rotation)
        {
            switch (rotation)
            {
                case DisplayRotation.Identity: return DisplayRotation.Rotate90;
                case DisplayRotation.Rotate90: return DisplayRotation.Rotate180;
                case DisplayRotation.Rotate180: return DisplayRotation.Rotate270;
                default: return DisplayRotation.Identity;
            }
        }

        internal static int DebugApplyUnchanged(uint flags)
        {
            DISPLAYCONFIG_PATH_INFO[] paths;
            DISPLAYCONFIG_MODE_INFO[] modes;
            QueryConfig(out paths, out modes);
            Console.WriteLine("DebugApplyUnchanged paths={0} modes={1} flags=0x{2:X}", paths.Length, modes.Length, flags);
            for (int i = 0; i < paths.Length; i++)
            {
                Console.WriteLine("  path{0}: srcMode={1} tgtMode={2} rot={3} flags=0x{4:X}", i,
                    paths[i].sourceInfo.modeInfoIdx, paths[i].targetInfo.modeInfoIdx,
                    paths[i].targetInfo.rotation, paths[i].flags);
            }
            for (int i = 0; i < modes.Length; i++)
            {
                Console.WriteLine("  mode{0}: type={1} id={2} src={3}x{4} pos={5},{6} tgtActive={7}x{8}", i,
                    modes[i].infoType, modes[i].id, modes[i].sourceMode.width, modes[i].sourceMode.height,
                    modes[i].sourceMode.position.x, modes[i].sourceMode.position.y,
                    modes[i].targetMode.targetVideoSignalInfo.activeSize.cx,
                    modes[i].targetMode.targetVideoSignalInfo.activeSize.cy);
            }
            int err = SetDisplayConfig((uint)paths.Length, paths, (uint)modes.Length, modes, flags);
            Console.WriteLine("SetDisplayConfig err={0}", err);
            return err;
        }

        private static void QueryConfig(out DISPLAYCONFIG_PATH_INFO[] paths, out DISPLAYCONFIG_MODE_INFO[] modes)
        {
            for (int attempt = 0; attempt < 3; attempt++)
            {
                uint pathCount;
                uint modeCount;
                int err = GetDisplayConfigBufferSizes(QDC_ONLY_ACTIVE_PATHS, out pathCount, out modeCount);
                if (err != 0) throw new Win32Exception(err, "读取显示配置失败。错误码：" + err);

                paths = new DISPLAYCONFIG_PATH_INFO[pathCount];
                modes = new DISPLAYCONFIG_MODE_INFO[modeCount];
                uint actualPaths = pathCount;
                uint actualModes = modeCount;
                err = QueryDisplayConfig(QDC_ONLY_ACTIVE_PATHS, ref actualPaths, paths, ref actualModes, modes, IntPtr.Zero);
                if (err == 0)
                {
                    if (actualPaths < paths.Length) Array.Resize(ref paths, (int)actualPaths);
                    if (actualModes < modes.Length) Array.Resize(ref modes, (int)actualModes);
                    return;
                }
                if (err != ERROR_INSUFFICIENT_BUFFER)
                {
                    throw new Win32Exception(err, "读取显示配置失败。错误码：" + err);
                }
            }

            throw new InvalidOperationException("显示配置正在变化，请稍后再试。");
        }

        private static int FindPath(DISPLAYCONFIG_PATH_INFO[] paths, MonitorInfo monitor)
        {
            if (!string.IsNullOrEmpty(monitor.DevicePath))
            {
                for (int i = 0; i < paths.Length; i++)
                {
                    if (string.Equals(GetTargetDevicePath(paths[i].targetInfo.adapterId, paths[i].targetInfo.id),
                                      monitor.DevicePath, StringComparison.OrdinalIgnoreCase))
                    {
                        return i;
                    }
                }
            }
            if (!string.IsNullOrEmpty(monitor.GdiName))
            {
                for (int i = 0; i < paths.Length; i++)
                {
                    if (string.Equals(GetSourceName(paths[i].sourceInfo.adapterId, paths[i].sourceInfo.id),
                                      monitor.GdiName, StringComparison.OrdinalIgnoreCase))
                    {
                        return i;
                    }
                }
            }
            return -1;
        }

        private static string GetTargetName(LUID adapterId, uint targetId)
        {
            DISPLAYCONFIG_TARGET_DEVICE_NAME name = new DISPLAYCONFIG_TARGET_DEVICE_NAME();
            name.header.type = DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME;
            name.header.size = (uint)Marshal.SizeOf(typeof(DISPLAYCONFIG_TARGET_DEVICE_NAME));
            name.header.adapterId = adapterId;
            name.header.id = targetId;
            int err = DisplayConfigGetDeviceInfo(ref name);
            if (err != 0) return string.Empty;
            return name.monitorFriendlyDeviceName == null ? string.Empty : name.monitorFriendlyDeviceName.Trim();
        }

        private static string GetTargetDevicePath(LUID adapterId, uint targetId)
        {
            DISPLAYCONFIG_TARGET_DEVICE_NAME name = new DISPLAYCONFIG_TARGET_DEVICE_NAME();
            name.header.type = DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME;
            name.header.size = (uint)Marshal.SizeOf(typeof(DISPLAYCONFIG_TARGET_DEVICE_NAME));
            name.header.adapterId = adapterId;
            name.header.id = targetId;
            int err = DisplayConfigGetDeviceInfo(ref name);
            if (err != 0) return string.Empty;
            return name.monitorDevicePath == null ? string.Empty : name.monitorDevicePath.Trim();
        }

        private static string GetSourceName(LUID adapterId, uint sourceId)
        {
            DISPLAYCONFIG_SOURCE_DEVICE_NAME name = new DISPLAYCONFIG_SOURCE_DEVICE_NAME();
            name.header.type = DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME;
            name.header.size = (uint)Marshal.SizeOf(typeof(DISPLAYCONFIG_SOURCE_DEVICE_NAME));
            name.header.adapterId = adapterId;
            name.header.id = sourceId;
            int err = DisplayConfigGetDeviceInfo(ref name);
            if (err != 0) return string.Empty;
            return name.viewGdiDeviceName == null ? string.Empty : name.viewGdiDeviceName.Trim();
        }

        private static void GetAdvancedColor(LUID adapterId, uint targetId, out bool supported, out bool enabled, out bool forceDisabled)
        {
            DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO info = new DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO();
            info.header.type = DISPLAYCONFIG_DEVICE_INFO_GET_ADVANCED_COLOR_INFO;
            info.header.size = (uint)Marshal.SizeOf(typeof(DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO));
            info.header.adapterId = adapterId;
            info.header.id = targetId;
            int err = DisplayConfigGetDeviceInfo(ref info);
            if (err != 0)
            {
                supported = false;
                enabled = false;
                forceDisabled = false;
                return;
            }

            supported = (info.value & 0x1) != 0;
            enabled = (info.value & 0x2) != 0;
            forceDisabled = (info.value & 0x8) != 0;
        }
    }
}
