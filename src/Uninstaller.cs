// Copyright (c) 2026 Jon.Shen (Jon.Shen@Foxmail.com)
// 自由复制、修改；禁止商业使用；整合或再分发需注明出处。

using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace TaskbarTempMonitorSetup
{
    internal static class Program
    {
        private const int MoveFileDelayUntilReboot = 0x4;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool MoveFileEx(string existingFileName, string newFileName, int flags);

        // 安装包释放的全部程序文件；卸载只删这些，安装目录里用户的其它文件保留
        private static readonly string[] ProgramFiles = new string[]
        {
            "TaskbarTempMonitor.exe",
            "Uninstall.exe",
            "error.log",
            "LibreHardwareMonitorLib.dll",
            "BlackSharp.Core.dll",
            "DiskInfoToolkit.dll",
            "HidSharp.dll",
            "RAMSPDToolkit-NDD.dll",
            "System.Buffers.dll",
            "System.Memory.dll",
            "System.Numerics.Vectors.dll",
            "System.Runtime.CompilerServices.Unsafe.dll",
            "PawnIO_setup.exe",
            "LICENSE",
            "LICENSE-LibreHardwareMonitor.txt",
            "LICENSE-PawnIO.txt",
            "README.md",
            "TaskbarTempMonitor_AutoStart_Enable.reg",
            "TaskbarTempMonitor_AutoStart_Disable.reg"
        };

        [STAThread]
        private static int Main(string[] args)
        {
            if (args != null && args.Length >= 2 && args[0] == "--cleanup")
                return Cleanup(args[1]);

            bool silent = false;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string a = args[i];
                    if (a.Equals("/S", StringComparison.OrdinalIgnoreCase) || a.Equals("/silent", StringComparison.OrdinalIgnoreCase) || a.Equals("--silent", StringComparison.OrdinalIgnoreCase))
                        silent = true;
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (!silent)
            {
                DialogResult answer = MessageBox.Show(
                    "确定要卸载“任务栏温度监控”吗？\r\n\r\n将移除程序文件、开机自启动和登录计划任务。\r\nPawnIO 内核驱动会保留（可供其他程序共用）。",
                    "卸载 任务栏温度监控", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
                if (answer != DialogResult.Yes)
                    return 0;
            }

            string dir = Path.GetDirectoryName(Assembly.GetEntryAssembly().Location);
            try
            {
                SetupUtil.CloseRunningApp();
                RemoveRegistration();
                RemoveProgramFiles(dir, SetupUtil.UninstallerName);
                bool leftover = HasOtherFiles(dir);
                if (!silent)
                {
                    string msg = "已卸载任务栏温度监控。";
                    if (leftover)
                        msg += "\r\n\r\n安装目录中还有不属于本程序的文件，已保留：\r\n" + dir;
                    MessageBox.Show(msg, "卸载 任务栏温度监控", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    LogSilent("uninstalled " + dir + (leftover ? " (directory kept: contains other files)" : ""));
                }
                StartCleanupCopy(dir);
                return 0;
            }
            catch (Exception ex)
            {
                if (!silent)
                    MessageBox.Show("卸载失败：\r\n" + ex.Message, "卸载 任务栏温度监控", MessageBoxButtons.OK, MessageBoxIcon.Error);
                else
                    LogSilent("uninstall failed: " + ex);
                return 1;
            }
        }

        private static void RemoveRegistration()
        {
            try { SetupUtil.RunHidden("schtasks.exe", "/Delete /TN \"" + SetupUtil.TaskName + "\" /F", null, 15000); }
            catch { }
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(SetupUtil.RunKey, true))
                {
                    if (k != null) k.DeleteValue(SetupUtil.RunValue, false);
                }
            }
            catch { }
            try { Registry.LocalMachine.DeleteSubKeyTree(SetupUtil.UninstallKey, false); }
            catch { }
        }

        // 删除程序文件，全部删完后尝试移除空目录；skipName 为当前正在运行、无法删除的自身
        private static void RemoveProgramFiles(string dir, string skipName)
        {
            for (int attempt = 0; attempt < 20; attempt++)
            {
                int remaining = 0;
                foreach (string name in ProgramFiles)
                {
                    if (skipName != null && name.Equals(skipName, StringComparison.OrdinalIgnoreCase)) continue;
                    string file = Path.Combine(dir, name);
                    if (!File.Exists(file)) continue;
                    try
                    {
                        File.SetAttributes(file, FileAttributes.Normal);
                        File.Delete(file);
                    }
                    catch { }
                    if (File.Exists(file)) remaining++;
                }
                if (remaining == 0)
                {
                    try
                    {
                        if (Directory.Exists(dir) && Directory.GetFileSystemEntries(dir).Length == 0)
                            Directory.Delete(dir, false);
                    }
                    catch { }
                    return;
                }
                Thread.Sleep(250);
            }
        }

        private static bool HasOtherFiles(string dir)
        {
            try
            {
                if (!Directory.Exists(dir)) return false;
                if (Directory.GetDirectories(dir).Length > 0) return true;
                foreach (string file in Directory.GetFiles(dir))
                {
                    if (!Path.GetFileName(file).Equals(SetupUtil.UninstallerName, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
            catch { }
            return false;
        }

        // 把自身复制到临时目录再启动清理副本，避免运行中的 Uninstall.exe 锁住安装目录
        private static void StartCleanupCopy(string dir)
        {
            string tmp = Path.Combine(Path.GetTempPath(), "TaskbarTempMonitor_uninstall_tmp.exe");
            try { File.Delete(tmp); }
            catch { }
            File.Copy(Assembly.GetEntryAssembly().Location, tmp, true);
            ProcessStartInfo psi = new ProcessStartInfo(tmp, "--cleanup \"" + dir + "\"");
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.WorkingDirectory = Path.GetTempPath();
            Process.Start(psi);
        }

        private static int Cleanup(string dir)
        {
            RemoveProgramFiles(dir, null);

            string self = Assembly.GetEntryAssembly().Location;
            try
            {
                File.SetAttributes(self, FileAttributes.Normal);
                File.Delete(self);
            }
            catch
            {
                // 正在运行的临时副本无法直接删除，交给隐藏的 cmd 延时删除
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul & del /f /q \"" + self + "\"");
                    psi.UseShellExecute = false;
                    psi.CreateNoWindow = true;
                    psi.WorkingDirectory = Path.GetTempPath();
                    Process.Start(psi);
                }
                catch
                {
                    try { MoveFileEx(self, null, MoveFileDelayUntilReboot); }
                    catch { }
                }
            }
            return 0;
        }

        private static void LogSilent(string message)
        {
            try
            {
                File.AppendAllText(Path.Combine(Path.GetTempPath(), "TaskbarTempMonitor_uninstall.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + message + Environment.NewLine, Encoding.UTF8);
            }
            catch { }
        }
    }
}
