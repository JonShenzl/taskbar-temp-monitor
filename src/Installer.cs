// Copyright (c) 2026 Jon.Shen (Jon.Shen@Foxmail.com)
// 自由复制、修改；禁止商业使用；整合或再分发需注明出处。

using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace TaskbarTempMonitorSetup
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            bool silent = false;
            bool autoStart = true;
            bool launch = true;
            string dir = SetupUtil.DefaultDir;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string a = args[i];
                    if (a.Equals("/S", StringComparison.OrdinalIgnoreCase) || a.Equals("/silent", StringComparison.OrdinalIgnoreCase) || a.Equals("--silent", StringComparison.OrdinalIgnoreCase))
                        silent = true;
                    else if (a.StartsWith("/D=", StringComparison.OrdinalIgnoreCase))
                        dir = a.Substring(3).Trim('"');
                    else if (a.Equals("/NOAUTOSTART", StringComparison.OrdinalIgnoreCase))
                        autoStart = false;
                    else if (a.Equals("/NOLAUNCH", StringComparison.OrdinalIgnoreCase))
                        launch = false;
                }
            }

            if (silent)
            {
                try
                {
                    InstallerEngine.Install(dir, autoStart, launch, null);
                    return 0;
                }
                catch (Exception ex)
                {
                    try
                    {
                        File.AppendAllText(Path.Combine(Path.GetTempPath(), "TaskbarTempMonitor_setup.log"),
                            DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + ex + Environment.NewLine, Encoding.UTF8);
                    }
                    catch { }
                    return 1;
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(dir, autoStart, launch));
            return 0;
        }
    }

    internal static class InstallerEngine
    {
        public static void Install(string dir, bool autoStart, bool launch, Action<string> status)
        {
            if (string.IsNullOrEmpty(dir)) throw new InvalidOperationException("安装目录为空");

            Report(status, "正在关闭已运行的实例...");
            SetupUtil.CloseRunningApp();

            Report(status, "正在复制文件...");
            long totalBytes;
            ExtractPayload(dir, out totalBytes);

            Report(status, "正在检查 PawnIO 内核驱动...");
            EnsurePawnIo(dir, status);

            Report(status, "正在配置开机自启动...");
            ConfigureAutoStart(dir, autoStart);

            Report(status, "正在注册卸载信息...");
            RegisterUninstall(dir, totalBytes);

            if (launch)
            {
                Report(status, "正在启动程序...");
                StartApp(dir);
            }
        }

        private static void Report(Action<string> status, string message)
        {
            if (status != null) status(message);
        }

        private static void ExtractPayload(string dir, out long totalBytes)
        {
            totalBytes = 0;
            Directory.CreateDirectory(dir);
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream stream = asm.GetManifestResourceStream("payload.zip"))
            {
                if (stream == null) throw new InvalidOperationException("安装包内缺少程序数据");
                using (ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Read))
                {
                    foreach (ZipArchiveEntry entry in zip.Entries)
                    {
                        string name = entry.FullName;
                        if (string.IsNullOrEmpty(name) || name.EndsWith("/") || name.EndsWith("\\")) continue;
                        if (name.IndexOf("..", StringComparison.Ordinal) >= 0) continue;
                        string dest = Path.Combine(dir, name.Replace('/', Path.DirectorySeparatorChar));
                        string parent = Path.GetDirectoryName(dest);
                        if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
                        using (Stream src = entry.Open())
                        using (FileStream dst = CreateFileWithRetry(dest))
                        {
                            byte[] buffer = new byte[81920];
                            int read;
                            while ((read = src.Read(buffer, 0, buffer.Length)) > 0)
                            {
                                dst.Write(buffer, 0, read);
                                totalBytes += read;
                            }
                        }
                    }
                }
            }
        }

        private static FileStream CreateFileWithRetry(string path)
        {
            Exception last = null;
            for (int i = 0; i < 10; i++)
            {
                try
                {
                    return new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
                }
                catch (IOException ex) { last = ex; Thread.Sleep(250); }
                catch (UnauthorizedAccessException ex) { last = ex; Thread.Sleep(250); }
            }
            throw new IOException("无法写入文件 " + path + "：" + last.Message, last);
        }

        private static void EnsurePawnIo(string dir, Action<string> status)
        {
            if (SetupUtil.IsPawnIoInstalled()) return;
            Report(status, "正在安装 PawnIO 内核驱动...");
            string setup = Path.Combine(dir, SetupUtil.PawnIoSetupFileName);
            if (!File.Exists(setup))
                throw new FileNotFoundException("未找到 " + SetupUtil.PawnIoSetupFileName + "，无法安装 PawnIO 驱动");
            int exitCode = SetupUtil.RunHidden(setup, "-install -silent", dir, 120000);
            if (exitCode != 0)
                throw new InvalidOperationException("PawnIO 驱动安装失败（退出码 " + exitCode + "）");
            if (!SetupUtil.IsPawnIoInstalled())
                throw new InvalidOperationException("PawnIO 驱动安装未完成，请重新运行安装程序");
        }

        private static void ConfigureAutoStart(string dir, bool enable)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(SetupUtil.RunKey, true) ?? Registry.CurrentUser.CreateSubKey(SetupUtil.RunKey))
            {
                if (enable)
                    key.SetValue(SetupUtil.RunValue, "\"" + Path.Combine(dir, SetupUtil.AppExeName) + "\"", RegistryValueKind.String);
                else
                    key.DeleteValue(SetupUtil.RunValue, false);
            }
        }

        private static void RegisterUninstall(string dir, long totalBytes)
        {
            using (RegistryKey key = Registry.LocalMachine.CreateSubKey(SetupUtil.UninstallKey))
            {
                key.SetValue("DisplayName", "任务栏温度监控 (TaskbarTempMonitor)", RegistryValueKind.String);
                key.SetValue("DisplayVersion", SetupUtil.Version, RegistryValueKind.String);
                key.SetValue("Publisher", "Jon.Shen", RegistryValueKind.String);
                key.SetValue("InstallLocation", dir, RegistryValueKind.String);
                key.SetValue("DisplayIcon", Path.Combine(dir, SetupUtil.AppExeName) + ",0", RegistryValueKind.String);
                key.SetValue("UninstallString", "\"" + Path.Combine(dir, SetupUtil.UninstallerName) + "\"", RegistryValueKind.String);
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                int sizeKb = (int)(totalBytes / 1024);
                if (sizeKb < 1) sizeKb = 1;
                key.SetValue("EstimatedSize", sizeKb, RegistryValueKind.DWord);
            }
        }

        private static void StartApp(string dir)
        {
            ProcessStartInfo psi = new ProcessStartInfo(Path.Combine(dir, SetupUtil.AppExeName));
            psi.UseShellExecute = false;
            psi.WorkingDirectory = dir;
            Process.Start(psi);
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly TextBox _dirBox;
        private readonly Button _browseButton;
        private readonly CheckBox _autoCheck;
        private readonly CheckBox _launchCheck;
        private readonly Label _statusLabel;
        private readonly Button _installButton;
        private readonly Button _cancelButton;
        private readonly bool _launch;
        private bool _busy;
        private bool _installed;

        public MainForm(string defaultDir, bool autoStart, bool launch)
        {
            _launch = launch;
            Text = "任务栏温度监控 安装程序";
            Font = new Font("Microsoft YaHei UI", 9f);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(480, 306);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { }

            Label title = new Label();
            title.Text = SetupUtil.AppName;
            title.Font = new Font("Microsoft YaHei UI", 15f, FontStyle.Bold);
            title.AutoSize = true;
            title.Location = new Point(24, 18);

            Label subtitle = new Label();
            subtitle.Text = "版本 " + SetupUtil.Version + "  ·  在任务栏实时显示 CPU / GPU 温度与占用率";
            subtitle.ForeColor = Color.FromArgb(110, 110, 110);
            subtitle.AutoSize = true;
            subtitle.Location = new Point(26, 54);

            Panel line = new Panel();
            line.BackColor = Color.FromArgb(224, 224, 224);
            line.Location = new Point(24, 86);
            line.Size = new Size(432, 1);

            Label dirLabel = new Label();
            dirLabel.Text = "安装目录";
            dirLabel.AutoSize = true;
            dirLabel.Location = new Point(24, 102);

            _dirBox = new TextBox();
            _dirBox.Location = new Point(24, 124);
            _dirBox.Size = new Size(352, 24);
            _dirBox.Text = defaultDir;

            _browseButton = new Button();
            _browseButton.Text = "浏览...";
            _browseButton.Location = new Point(384, 122);
            _browseButton.Size = new Size(72, 27);
            _browseButton.Click += BrowseClick;

            _autoCheck = new CheckBox();
            _autoCheck.Text = "开机自动启动（登录后自动运行）";
            _autoCheck.Checked = autoStart;
            _autoCheck.AutoSize = true;
            _autoCheck.Location = new Point(24, 164);

            _launchCheck = new CheckBox();
            _launchCheck.Text = "安装完成后立即运行";
            _launchCheck.Checked = launch;
            _launchCheck.AutoSize = true;
            _launchCheck.Location = new Point(24, 192);

            _statusLabel = new Label();
            _statusLabel.Text = "";
            _statusLabel.ForeColor = Color.FromArgb(70, 70, 70);
            _statusLabel.AutoEllipsis = true;
            _statusLabel.Location = new Point(24, 224);
            _statusLabel.Size = new Size(432, 20);

            _installButton = new Button();
            _installButton.Text = "安装";
            _installButton.Location = new Point(328, 258);
            _installButton.Size = new Size(128, 32);
            _installButton.Click += InstallClick;

            _cancelButton = new Button();
            _cancelButton.Text = "取消";
            _cancelButton.Location = new Point(236, 258);
            _cancelButton.Size = new Size(84, 32);
            _cancelButton.Click += delegate { Close(); };

            AcceptButton = _installButton;
            CancelButton = _cancelButton;
            FormClosing += OnFormClosing;

            Controls.Add(title);
            Controls.Add(subtitle);
            Controls.Add(line);
            Controls.Add(dirLabel);
            Controls.Add(_dirBox);
            Controls.Add(_browseButton);
            Controls.Add(_autoCheck);
            Controls.Add(_launchCheck);
            Controls.Add(_statusLabel);
            Controls.Add(_installButton);
            Controls.Add(_cancelButton);
        }

        private void BrowseClick(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.Description = "选择安装目录";
                dlg.ShowNewFolderButton = true;
                string current = _dirBox.Text.Trim();
                if (current.Length > 0)
                {
                    try
                    {
                        if (Directory.Exists(current)) dlg.SelectedPath = current;
                        else
                        {
                            string parent = Path.GetDirectoryName(current);
                            if (!string.IsNullOrEmpty(parent) && Directory.Exists(parent)) dlg.SelectedPath = parent;
                        }
                    }
                    catch { }
                }
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    _dirBox.Text = dlg.SelectedPath;
            }
        }

        private void InstallClick(object sender, EventArgs e)
        {
            if (_installed) { Close(); return; }
            if (_busy) return;

            string dir = _dirBox.Text.Trim();
            if (dir.Length == 0)
            {
                MessageBox.Show(this, "请填写安装目录。", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try { dir = Path.GetFullPath(dir); }
            catch
            {
                MessageBox.Show(this, "安装目录无效。", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            _dirBox.Text = dir;

            bool autoStart = _autoCheck.Checked;
            bool launch = _launchCheck.Checked;
            SetBusy(true);
            _statusLabel.Text = "准备安装...";

            Thread worker = new Thread(delegate()
            {
                Exception error = null;
                try { InstallerEngine.Install(dir, autoStart, launch, Report); }
                catch (Exception ex) { error = ex; }
                try { BeginInvoke((Action)delegate { InstallFinished(error); }); }
                catch { }
            });
            worker.IsBackground = true;
            worker.Start();
        }

        private void Report(string message)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke((Action)delegate { Report(message); }); }
                catch { }
                return;
            }
            _statusLabel.Text = message;
        }

        private void InstallFinished(Exception error)
        {
            if (error != null)
            {
                SetBusy(false);
                _statusLabel.Text = "安装失败";
                MessageBox.Show(this, "安装失败：\r\n" + error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            _busy = false;
            _installed = true;
            _statusLabel.Text = _launch ? "安装完成，已启动任务栏温度监控。" : "安装完成。";
            _installButton.Enabled = true;
            _installButton.Text = "完成";
            _cancelButton.Visible = false;
            _dirBox.Enabled = false;
            _browseButton.Enabled = false;
            _autoCheck.Enabled = false;
            _launchCheck.Enabled = false;
            AcceptButton = _installButton;
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            _dirBox.Enabled = !busy;
            _browseButton.Enabled = !busy;
            _autoCheck.Enabled = !busy;
            _launchCheck.Enabled = !busy;
            _installButton.Enabled = !busy;
            _cancelButton.Enabled = !busy;
            UseWaitCursor = busy;
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (_busy) e.Cancel = true;
        }
    }
}
