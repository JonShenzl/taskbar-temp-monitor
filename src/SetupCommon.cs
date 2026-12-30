// Copyright (c) 2026 Jon.Shen (Jon.Shen@Foxmail.com)
// 自由复制、修改；禁止商业使用；整合或再分发需注明出处。

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace TaskbarTempMonitorSetup
{
    internal static class SetupUtil
    {
        public const string AppName = "任务栏温度监控";
        public const string Version = "1.3.1";
        public const string DefaultDir = @"C:\Tools\TaskbarTempMonitor";
        public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string RunValue = "TaskbarTempMonitor";
        public const string UninstallKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\TaskbarTempMonitor";
        public const string TaskName = "TaskbarTempMonitor";
        public const string PawnIoKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\PawnIO";
        public const string PawnIoSetupFileName = "PawnIO_setup.exe";
        public const string AppExeName = "TaskbarTempMonitor.exe";
        public const string UninstallerName = "Uninstall.exe";

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
        [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hWnd, StringBuilder buffer, int capacity);
        [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        private static int CountRunning()
        {
            Process[] ps = Process.GetProcessesByName("TaskbarTempMonitor");
            int count = ps.Length;
            for (int i = 0; i < ps.Length; i++) ps[i].Dispose();
            return count;
        }

        // 关闭正在运行的控件：先发 WM_CLOSE 让宿主窗口正常清理退出，超时再强制结束
        public static void CloseRunningApp()
        {
            if (CountRunning() == 0) return;
            List<IntPtr> hosts = new List<IntPtr>();
            EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                StringBuilder sb = new StringBuilder(256);
                GetClassName(hWnd, sb, sb.Capacity);
                if (sb.ToString() == "TaskbarTempMonitor.Host") hosts.Add(hWnd);
                return true;
            }, IntPtr.Zero);
            for (int i = 0; i < hosts.Count; i++)
                PostMessage(hosts[i], 0x0010, IntPtr.Zero, IntPtr.Zero);

            for (int i = 0; i < 20; i++)
            {
                if (CountRunning() == 0) return;
                Thread.Sleep(300);
            }
            foreach (Process p in Process.GetProcessesByName("TaskbarTempMonitor"))
            {
                try { p.Kill(); p.WaitForExit(3000); }
                catch { }
                finally { p.Dispose(); }
            }
        }

        public static bool IsPawnIoInstalled()
        {
            using (RegistryKey k = Registry.LocalMachine.OpenSubKey(PawnIoKey))
            {
                if (k == null) return false;
                object v = k.GetValue("DisplayVersion");
                return v != null && !string.IsNullOrEmpty(v.ToString());
            }
        }

        public static int RunHidden(string fileName, string arguments, string workingDirectory, int timeoutMs)
        {
            ProcessStartInfo psi = new ProcessStartInfo(fileName, arguments);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            if (!string.IsNullOrEmpty(workingDirectory)) psi.WorkingDirectory = workingDirectory;
            using (Process p = Process.Start(psi))
            {
                if (!p.WaitForExit(timeoutMs))
                {
                    try { p.Kill(); }
                    catch { }
                    throw new InvalidOperationException(fileName + " 运行超时");
                }
                return p.ExitCode;
            }
        }
    }
}
