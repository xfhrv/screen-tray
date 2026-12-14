using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace ScreenTray
{
    internal abstract class TrayFeature
    {
        public abstract void Build(TrayApplicationContext app, ToolStripItemCollection items, List<MonitorInfo> monitors);
    }

    internal sealed class RotateFeature : TrayFeature
    {
        private static readonly DisplayRotation[] Rotations = new DisplayRotation[]
        {
            DisplayRotation.Identity,
            DisplayRotation.Rotate90,
            DisplayRotation.Rotate180,
            DisplayRotation.Rotate270
        };

        public override void Build(TrayApplicationContext app, ToolStripItemCollection items, List<MonitorInfo> monitors)
        {
            ToolStripMenuItem rotate = new ToolStripMenuItem("旋转屏幕");
            if (monitors.Count == 0)
            {
                rotate.Enabled = false;
                items.Add(rotate);
                return;
            }

            foreach (MonitorInfo monitor in monitors)
            {
                MonitorInfo current = monitor;
                ToolStripMenuItem target;
                if (monitors.Count == 1)
                {
                    target = rotate;
                }
                else
                {
                    target = new ToolStripMenuItem(current.SafeName);
                    rotate.DropDownItems.Add(target);
                }

                ToolStripMenuItem quick = new ToolStripMenuItem("顺时针旋转 90°");
                quick.Font = app.BoldFont;
                quick.ToolTipText = "当前：" + DisplayApi.RotationText(current.Rotation);
                quick.Click += delegate { app.Rotate(current, DisplayApi.NextClockwise(current.Rotation)); };
                target.DropDownItems.Add(quick);
                target.DropDownItems.Add(new ToolStripSeparator());

                foreach (DisplayRotation rotation in Rotations)
                {
                    DisplayRotation selected = rotation;
                    bool isCurrent = current.Rotation == selected;
                    ToolStripMenuItem option = new ToolStripMenuItem(
                        (isCurrent ? "✓  " : "    ") + DisplayApi.RotationText(selected));
                    option.AccessibleName = (isCurrent ? "当前方向：" : "") + DisplayApi.RotationText(selected);
                    option.Click += delegate { app.Rotate(current, selected); };
                    target.DropDownItems.Add(option);
                }
            }

            items.Add(rotate);
        }
    }

    internal sealed class HdrFeature : TrayFeature
    {
        public override void Build(TrayApplicationContext app, ToolStripItemCollection items, List<MonitorInfo> monitors)
        {
            if (monitors.Count == 0)
            {
                ToolStripMenuItem none = new ToolStripMenuItem("HDR");
                none.Enabled = false;
                items.Add(none);
                return;
            }

            if (monitors.Count == 1)
            {
                MonitorInfo monitor = monitors[0];
                AddSingleMonitorItem(app, items, monitor);
                return;
            }

            ToolStripMenuItem hdr = new ToolStripMenuItem("HDR");
            foreach (MonitorInfo monitor in monitors)
            {
                MonitorInfo current = monitor;
                if (!current.HdrSupported || (current.HdrForceDisabled && !current.HdrEnabled))
                {
                    ToolStripMenuItem unsupported = new ToolStripMenuItem(
                        current.SafeName + (current.HdrForceDisabled ? "：HDR 已被系统禁用" : "：不支持 HDR"));
                    unsupported.Enabled = false;
                    hdr.DropDownItems.Add(unsupported);
                    continue;
                }

                ToolStripMenuItem toggle = new ToolStripMenuItem(
                    (current.HdrEnabled ? "✓  " : "    ") + current.SafeName + "：" +
                    (current.HdrEnabled ? "HDR 已开启" : "HDR 已关闭"));
                toggle.AccessibleName = current.SafeName + "，HDR " + (current.HdrEnabled ? "已开启" : "已关闭");
                toggle.ToolTipText = current.HdrEnabled ? "点击关闭 HDR" : "点击开启 HDR";
                toggle.Click += delegate { app.ToggleHdr(current, !current.HdrEnabled); };
                hdr.DropDownItems.Add(toggle);
            }
            items.Add(hdr);
        }

        private static void AddSingleMonitorItem(TrayApplicationContext app, ToolStripItemCollection items, MonitorInfo monitor)
        {
            if (!monitor.HdrSupported || (monitor.HdrForceDisabled && !monitor.HdrEnabled))
            {
                ToolStripMenuItem unsupported = new ToolStripMenuItem(
                    monitor.HdrForceDisabled ? "HDR 已被系统禁用" : "当前显示器不支持 HDR");
                unsupported.Enabled = false;
                items.Add(unsupported);
                return;
            }

            ToolStripMenuItem toggle = new ToolStripMenuItem(monitor.HdrEnabled ? "关闭 HDR" : "开启 HDR");
            toggle.ToolTipText = monitor.SafeName + " · 当前 HDR " + (monitor.HdrEnabled ? "已开启" : "已关闭");
            toggle.Click += delegate { app.ToggleHdr(monitor, !monitor.HdrEnabled); };
            items.Add(toggle);
        }
    }
}
