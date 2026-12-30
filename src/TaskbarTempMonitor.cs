// Copyright (c) 2026 Jon.Shen (Jon.Shen@Foxmail.com)
// 自由复制、修改；禁止商业使用；整合或再分发需注明出处。

using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using LibreHardwareMonitor.Hardware;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("TaskbarTempMonitor")]
[assembly: System.Reflection.AssemblyProduct("TaskbarTempMonitor")]
[assembly: System.Reflection.AssemblyCompany("Jon.Shen")]
[assembly: System.Reflection.AssemblyCopyright("Copyright \u00A9 2026 Jon.Shen (Jon.Shen@Foxmail.com). Non-commercial use only; attribution required.")]
[assembly: System.Reflection.AssemblyDescription("Taskbar CPU/GPU temperature and usage monitor | Jon.Shen")]
[assembly: System.Reflection.AssemblyVersion("1.3.1.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.3.1.0")]

namespace TaskbarTempMonitor
{
    internal static class Native
    {
        public const uint WS_POPUP = 0x80000000;
        public const uint WS_EX_TOOLWINDOW = 0x00000080;
        public const uint WS_EX_LAYERED = 0x00080000;
        public const uint WS_EX_NOACTIVATE = 0x08000000;

        public const int GWL_EXSTYLE = -20;
        public const uint GW_OWNER = 4;

        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_NOOWNERZORDER = 0x0200;

        public const int SW_HIDE = 0;
        public const int SW_SHOWNOACTIVATE = 4;

        public const uint WM_DESTROY = 0x0002;
        public const uint WM_PAINT = 0x000F;
        public const uint WM_CLOSE = 0x0010;
        public const uint WM_QUERYENDSESSION = 0x0011;
        public const uint WM_ENDSESSION = 0x0016;
        public const uint WM_SETTINGCHANGE = 0x001A;
        public const uint WM_CONTEXTMENU = 0x007B;
        public const uint WM_NCHITTEST = 0x0084;
        public const uint WM_MOUSEACTIVATE = 0x0021;
        public const uint WM_TIMER = 0x0113;
        public const uint WM_POWERBROADCAST = 0x0218;
        public const uint WM_DPICHANGED = 0x02E0;
        public const uint WM_THEMECHANGED = 0x031A;

        public const uint WM_LBUTTONDOWN = 0x0201;
        public const uint WM_LBUTTONUP = 0x0202;
        public const uint WM_LBUTTONDBLCLK = 0x0203;
        public const uint WM_RBUTTONDOWN = 0x0204;
        public const uint WM_RBUTTONUP = 0x0205;
        public const uint WM_RBUTTONDBLCLK = 0x0206;
        public const uint WM_MBUTTONDOWN = 0x0207;
        public const uint WM_MBUTTONUP = 0x0208;
        public const uint WM_MBUTTONDBLCLK = 0x0209;

        public const uint PBT_APMRESUMESUSPEND = 0x0007;
        public const uint PBT_APMRESUMEAUTOMATIC = 0x0012;

        public const int MA_NOACTIVATE = 3;
        public const int HTCLIENT = 1;

        public const uint ULW_ALPHA = 2;
        public const byte AC_SRC_OVER = 0;
        public const byte AC_SRC_ALPHA = 1;

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SIZE
        {
            public int cx;
            public int cy;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSG
        {
            public IntPtr hwnd;
            public uint message;
            public IntPtr wParam;
            public IntPtr lParam;
            public uint time;
            public POINT pt;
            public uint lPrivate;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct PAINTSTRUCT
        {
            public IntPtr hdc;
            public int fErase;
            public RECT rcPaint;
            public int fRestore;
            public int fIncUpdate;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
            public byte[] rgbReserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFOHEADER
        {
            public uint biSize;
            public int biWidth;
            public int biHeight;
            public ushort biPlanes;
            public ushort biBitCount;
            public uint biCompression;
            public uint biSizeImage;
            public int biXPelsPerMeter;
            public int biYPelsPerMeter;
            public uint biClrUsed;
            public uint biClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFO
        {
            public BITMAPINFOHEADER bmiHeader;
            public uint bmiColors;
        }

        public delegate IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct WNDCLASSEX
        {
            public uint cbSize;
            public uint style;
            [MarshalAs(UnmanagedType.FunctionPtr)]
            public WndProc lpfnWndProc;
            public int cbClsExtra;
            public int cbWndExtra;
            public IntPtr hInstance;
            public IntPtr hIcon;
            public IntPtr hCursor;
            public IntPtr hbrBackground;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string lpszMenuName;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string lpszClassName;
            public IntPtr hIconSm;
        }

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern ushort RegisterClassEx(ref WNDCLASSEX lpwcx);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern IntPtr CreateWindowEx(uint dwExStyle, string lpClassName, string lpWindowName,
            uint dwStyle, int x, int y, int nWidth, int nHeight, IntPtr hWndParent, IntPtr hMenu,
            IntPtr hInstance, IntPtr lpParam);

        [DllImport("user32.dll")]
        public static extern bool DestroyWindow(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr DefWindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern int GetMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

        [DllImport("user32.dll")]
        public static extern bool TranslateMessage(ref MSG lpMsg);

        [DllImport("user32.dll")]
        public static extern IntPtr DispatchMessage(ref MSG lpMsg);

        [DllImport("user32.dll")]
        public static extern void PostQuitMessage(int nExitCode);

        [DllImport("user32.dll")]
        public static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindowEx(IntPtr hWndParent, IntPtr hWndChildAfter, string lpszClass, string lpszWindow);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern IntPtr SetTimer(IntPtr hWnd, IntPtr nIDEvent, uint uElapse, IntPtr lpTimerFunc);

        [DllImport("user32.dll")]
        public static extern bool KillTimer(IntPtr hWnd, IntPtr uIDEvent);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern uint RegisterWindowMessage(string lpString);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize,
            IntPtr hdcSrc, ref POINT pptSrc, uint crKey, ref BLENDFUNCTION pblend, uint dwFlags);

        [DllImport("user32.dll")]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("user32.dll")]
        public static extern uint GetDpiForWindow(IntPtr hwnd);

        [DllImport("user32.dll")]
        public static extern IntPtr BeginPaint(IntPtr hWnd, out PAINTSTRUCT lpPaint);

        [DllImport("user32.dll")]
        public static extern bool EndPaint(IntPtr hWnd, ref PAINTSTRUCT lpPaint);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern IntPtr SelectObject(IntPtr hdc, IntPtr h);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFO pbmi, uint usage,
            out IntPtr ppvBits, IntPtr hSection, uint offset);

        [DllImport("gdi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern IntPtr CreateFontW(int cHeight, int cWidth, int cEscapement, int cOrientation, int cWeight,
            uint bItalic, uint bUnderline, uint bStrikeOut, uint iCharSet, uint iOutPrecision, uint iClipPrecision,
            uint iQuality, uint iPitchAndFamily, string pszFaceName);

        [DllImport("gdi32.dll")]
        public static extern uint SetTextColor(IntPtr hdc, uint crColor);

        [DllImport("gdi32.dll")]
        public static extern int SetBkMode(IntPtr hdc, int iBkMode);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int DrawTextW(IntPtr hdc, string lpchText, int cchText, ref RECT lprc, uint uFormat);

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
        public static extern bool GetTextExtentPoint32W(IntPtr hdc, string lpString, int c, out SIZE psizl);

        public const int TRANSPARENT_BK = 1;
        public const uint DT_LEFT = 0x0000;
        public const uint DT_RIGHT = 0x0002;
        public const uint DT_VCENTER = 0x0004;
        public const uint DT_SINGLELINE = 0x0020;
        public const uint DT_NOCLIP = 0x0100;
        public const uint CLEARTYPE_NATURAL_QUALITY = 6;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        public static WNDCLASSEX CreateWindowClass(string className, WndProc proc, IntPtr hInstance)
        {
            WNDCLASSEX wc = new WNDCLASSEX();
            wc.cbSize = (uint)Marshal.SizeOf(typeof(WNDCLASSEX));
            wc.style = 0;
            wc.lpfnWndProc = proc;
            wc.cbClsExtra = 0;
            wc.cbWndExtra = 0;
            wc.hInstance = hInstance;
            wc.hIcon = IntPtr.Zero;
            wc.hCursor = IntPtr.Zero;
            wc.hbrBackground = IntPtr.Zero;
            wc.lpszMenuName = null;
            wc.lpszClassName = className;
            wc.hIconSm = IntPtr.Zero;
            return wc;
        }
    }

    internal sealed class SensorSnapshot
    {
        public double? CpuTemp;
        public double? CpuLoad;
        public double? GpuTemp;
        public double? GpuLoad;
        public long Version;
    }

    internal sealed class SensorService : IDisposable
    {
        private const int UpdateIntervalMs = 1000;

        private readonly object _sync = new object();
        private readonly ManualResetEvent _stopEvent = new ManualResetEvent(false);
        private readonly Action<string> _log;
        private volatile SensorSnapshot _snapshot = new SensorSnapshot();
        private Thread _thread;
        private volatile bool _stop;
        private int _resetRequested;
        private long _version;

        public SensorService(Action<string> log)
        {
            _log = log;
        }

        public SensorSnapshot Current
        {
            get { lock (_sync) { return _snapshot; } }
        }

        public void Start()
        {
            _thread = new Thread(ThreadMain);
            _thread.IsBackground = true;
            _thread.Name = "TaskbarTempMonitor.Sensors";
            _thread.Start();
        }

        public void RequestReset()
        {
            Interlocked.Exchange(ref _resetRequested, 1);
        }

        public void Dispose()
        {
            _stop = true;
            _stopEvent.Set();
            Thread t = _thread;
            if (t != null && t.IsAlive && t != Thread.CurrentThread)
            {
                try { t.Join(1500); }
                catch { }
            }
        }

        private void ThreadMain()
        {
            // 睡眠唤醒或驱动异常后重新初始化，避免 NVML / MSR 句柄失效
            string lastError = null;
            while (!_stop)
            {
                Computer computer = null;
                try
                {
                    computer = new Computer();
                    computer.IsCpuEnabled = true;
                    computer.IsGpuEnabled = true;
                    computer.IsMotherboardEnabled = false;
                    computer.IsControllerEnabled = false;
                    computer.IsStorageEnabled = false;
                    computer.IsNetworkEnabled = false;
                    computer.IsMemoryEnabled = false;
                    computer.Open();

                    while (!_stop)
                    {
                        if (Interlocked.Exchange(ref _resetRequested, 0) == 1)
                            break;

                        DateTime started = DateTime.UtcNow;
                        try
                        {
                            ReadAndPublish(computer);
                            lastError = null;
                        }
                        catch (Exception ex)
                        {
                            string msg = ex.GetType().Name + ": " + ex.Message;
                            if (msg != lastError)
                            {
                                lastError = msg;
                                _log("sensor read failed: " + msg);
                            }
                        }

                        int elapsed = (int)(DateTime.UtcNow - started).TotalMilliseconds;
                        int wait = UpdateIntervalMs - elapsed;
                        if (wait < 50) wait = 50;
                        if (_stopEvent.WaitOne(wait))
                            break;
                    }
                }
                catch (Exception ex)
                {
                    string msg = ex.GetType().Name + ": " + ex.Message;
                    if (msg != lastError)
                    {
                        lastError = msg;
                        _log("sensor init failed: " + msg);
                    }
                    _stopEvent.WaitOne(3000);
                }
                finally
                {
                    if (computer != null)
                    {
                        try { computer.Close(); }
                        catch { }
                    }
                }
            }
        }

        private void ReadAndPublish(Computer computer)
        {
            foreach (Hardware hw in computer.Hardware)
            {
                try { hw.Update(); }
                catch { }
                foreach (Hardware sub in hw.SubHardware)
                {
                    try { sub.Update(); }
                    catch { }
                }
            }

            Hardware cpu = null;
            Hardware gpu = null;
            int gpuScore = -1;

            foreach (Hardware hw in computer.Hardware)
            {
                if (hw.HardwareType == HardwareType.Cpu)
                {
                    if (cpu == null) cpu = hw;
                }
                else if (hw.HardwareType == HardwareType.GpuNvidia || hw.HardwareType == HardwareType.GpuAmd || hw.HardwareType == HardwareType.GpuIntel)
                {
                    int score;
                    if (hw.HardwareType == HardwareType.GpuNvidia) score = 300;
                    else if (hw.HardwareType == HardwareType.GpuAmd) score = 200;
                    else score = 100;
                    if (PickGpuTemperature(hw).HasValue) score += 30;
                    if (PickGpuLoad(hw).HasValue) score += 10;
                    if (score > gpuScore)
                    {
                        gpuScore = score;
                        gpu = hw;
                    }
                }
            }

            SensorSnapshot next = new SensorSnapshot();
            if (cpu != null)
            {
                next.CpuTemp = PickCpuTemperature(cpu);
                next.CpuLoad = ClampPercent(PickCpuLoad(cpu));
            }
            if (gpu != null)
            {
                next.GpuTemp = PickGpuTemperature(gpu);
                next.GpuLoad = ClampPercent(PickGpuLoad(gpu));
            }

            lock (_sync)
            {
                next.Version = ++_version;
                _snapshot = next;
            }
        }

        private static bool HasValue(ISensor s)
        {
            if (s == null || !s.Value.HasValue) return false;
            double v = s.Value.Value;
            return !double.IsNaN(v) && !double.IsInfinity(v);
        }

        private static double? ValueOf(ISensor s)
        {
            return HasValue(s) ? (double?)s.Value.Value : null;
        }

        private static double? ClampPercent(double? value)
        {
            if (!value.HasValue) return null;
            double v = value.Value;
            if (v < 0) v = 0;
            if (v > 100) v = 100;
            return v;
        }

        private static ISensor FindByIdentity(Hardware hw, SensorType type, string name)
        {
            if (hw == null) return null;
            foreach (ISensor s in hw.Sensors)
            {
                if (s.SensorType == type && string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase))
                    return s;
            }
            return null;
        }

        private static double? PickCpuTemperature(Hardware cpu)
        {
            string[] preferred = { "Core Average", "Core Max", "CPU Cores", "Core (Tctl/Tdie)", "Core (Tdie)", "CCD1 (Tdie)", "CPU Package" };
            for (int i = 0; i < preferred.Length; i++)
            {
                double? v = ValueOf(FindByIdentity(cpu, SensorType.Temperature, preferred[i]));
                if (v.HasValue) return v;
            }

            double sum = 0;
            int count = 0;
            foreach (ISensor s in cpu.Sensors)
            {
                if (s.SensorType != SensorType.Temperature) continue;
                if (!s.Name.StartsWith("CPU Core #", StringComparison.OrdinalIgnoreCase)) continue;
                double? v = ValueOf(s);
                if (v.HasValue)
                {
                    sum += v.Value;
                    count++;
                }
            }
            if (count > 0) return sum / count;

            foreach (ISensor s in cpu.Sensors)
            {
                if (s.SensorType != SensorType.Temperature) continue;
                if (s.Name.IndexOf("Distance", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                double? v = ValueOf(s);
                if (v.HasValue) return v;
            }
            return null;
        }

        private static double? PickCpuLoad(Hardware cpu)
        {
            double? v = ValueOf(FindByIdentity(cpu, SensorType.Load, "CPU Total"));
            if (v.HasValue) return v;

            foreach (ISensor s in cpu.Sensors)
            {
                if (s.SensorType != SensorType.Load) continue;
                string id = s.Identifier.ToString();
                if (id.EndsWith("/load/0", StringComparison.OrdinalIgnoreCase))
                {
                    v = ValueOf(s);
                    if (v.HasValue) return v;
                }
            }
            return null;
        }

        private static double? PickGpuTemperature(Hardware gpu)
        {
            string[] preferred = { "GPU Core", "GPU Temperature", "GPU VR SoC", "Edge Temperature", "GPU Die" };
            for (int i = 0; i < preferred.Length; i++)
            {
                double? v = ValueOf(FindByIdentity(gpu, SensorType.Temperature, preferred[i]));
                if (v.HasValue) return v;
            }

            foreach (ISensor s in gpu.Sensors)
            {
                if (s.SensorType != SensorType.Temperature) continue;
                string n = s.Name;
                if (n.IndexOf("Hot Spot", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (n.IndexOf("Memory", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (n.IndexOf("VRAM", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (n.IndexOf("Core", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("GPU", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    double? v = ValueOf(s);
                    if (v.HasValue) return v;
                }
            }
            return null;
        }

        private static double? PickGpuLoad(Hardware gpu)
        {
            string[] preferred = { "GPU Core", "GPU Core Load", "GPU Total", "D3D 3D" };
            for (int i = 0; i < preferred.Length; i++)
            {
                double? v = ValueOf(FindByIdentity(gpu, SensorType.Load, preferred[i]));
                if (v.HasValue) return v;
            }

            foreach (ISensor s in gpu.Sensors)
            {
                if (s.SensorType != SensorType.Load) continue;
                string n = s.Name;
                if (n.IndexOf("Memory", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (n.IndexOf("Controller", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (n.IndexOf("Bus", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (n.IndexOf("D3D", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    double? v = ValueOf(s);
                    if (v.HasValue) return v;
                }
            }
            return null;
        }
    }

    internal enum MetricLevel
    {
        Normal,
        Warn,
        Danger
    }

    internal sealed class DisplayText
    {
        public string CpuTemp;
        public string CpuLoad;
        public string GpuTemp;
        public string GpuLoad;
        public MetricLevel CpuTempLevel;
        public MetricLevel CpuLoadLevel;
        public MetricLevel GpuTempLevel;
        public MetricLevel GpuLoadLevel;
    }

    internal sealed class RenderMetrics : IDisposable
    {
        public enum TextRole { Label, Temp, Usage }

        private const string FontFace = "Segoe UI";
        private const int FontWeight = 600;
        private const int FontSizeLogical = 13;
        private const int PadLeftLogical = 5;
        private const int PadRightLogical = 5;
        private const int GapLogical = 4;
        private const int RowHeightLogical = 16;

        public uint Dpi;
        public bool Light;
        public float Scale;
        public int Width;
        public int Height;
        public int LabelX;
        public int TempRight;
        public int UsageRight;
        public int RowHeight;
        public Color CpuColor;
        public Color GpuColor;
        public Color NormalColor;
        public Color WarnColor;
        public Color DangerColor;

        private IntPtr _dc;
        private IntPtr _fontLabel;
        private IntPtr _fontTemp;
        private IntPtr _fontUsage;
        private IntPtr _maskBmp;
        private IntPtr _maskOld;
        private IntPtr _maskBits;

        public Color ColorFor(MetricLevel level)
        {
            switch (level)
            {
                case MetricLevel.Danger: return DangerColor;
                case MetricLevel.Warn: return WarnColor;
                default: return NormalColor;
            }
        }

        public static RenderMetrics Create(uint dpi, bool light)
        {
            RenderMetrics m = new RenderMetrics();
            m.Dpi = dpi;
            m.Light = light;
            m.Scale = dpi / 96f;

            float s = m.Scale;
            int fontPx = Math.Max(9, (int)Math.Round(FontSizeLogical * s));
            m.RowHeight = Math.Max(fontPx + 2, (int)Math.Round(RowHeightLogical * s));

            if (light)
            {
                m.CpuColor = Color.FromArgb(255, 0, 103, 192);
                m.GpuColor = Color.FromArgb(255, 15, 123, 15);
                // 浅色任务栏：正常深灰、偏高暗琥珀、过高深红，保证白底可读
                m.NormalColor = Color.FromArgb(255, 26, 26, 26);
                m.WarnColor = Color.FromArgb(255, 158, 92, 0);
                m.DangerColor = Color.FromArgb(255, 196, 28, 28);
            }
            else
            {
                m.CpuColor = Color.FromArgb(255, 96, 205, 255);
                m.GpuColor = Color.FromArgb(255, 116, 214, 132);
                // 深色任务栏：正常白、偏高亮黄、过高亮红，保证黑底可读
                m.NormalColor = Color.FromArgb(255, 255, 255, 255);
                m.WarnColor = Color.FromArgb(255, 255, 200, 64);
                m.DangerColor = Color.FromArgb(255, 255, 99, 99);
            }

            try
            {
                // GDI+ 绘制西文字体不做 TrueType 微调，小字号下笔画发虚；
                // 改用 GDI 渲染黑字白底掩码，按亮度换算成逐像素 Alpha，笔画与系统界面一致
                m._dc = Native.CreateCompatibleDC(IntPtr.Zero);
                if (m._dc == IntPtr.Zero) throw new InvalidOperationException("CreateCompatibleDC failed");
                m._fontLabel = Native.CreateFontW(-fontPx, 0, 0, 0, FontWeight, 0, 0, 0, 1, 0, 0, Native.CLEARTYPE_NATURAL_QUALITY, 0, FontFace);
                m._fontTemp = Native.CreateFontW(-fontPx, 0, 0, 0, FontWeight, 0, 0, 0, 1, 0, 0, Native.CLEARTYPE_NATURAL_QUALITY, 0, FontFace);
                m._fontUsage = Native.CreateFontW(-fontPx, 0, 0, 0, FontWeight, 0, 0, 0, 1, 0, 0, Native.CLEARTYPE_NATURAL_QUALITY, 0, FontFace);
                if (m._fontLabel == IntPtr.Zero || m._fontTemp == IntPtr.Zero || m._fontUsage == IntPtr.Zero)
                    throw new InvalidOperationException("CreateFont failed");
                Native.SetBkMode(m._dc, Native.TRANSPARENT_BK);
                Native.SetTextColor(m._dc, 0);

                int padL = (int)Math.Round(PadLeftLogical * s);
                int padR = (int)Math.Round(PadRightLogical * s);
                int gap = (int)Math.Round(GapLogical * s);
                int labelW = Math.Max(m.Measure(m._fontLabel, "CPU"), m.Measure(m._fontLabel, "GPU"));
                int tempW = Math.Max(m.Measure(m._fontTemp, "100.0°C"), m.Measure(m._fontTemp, "100°C"));
                int usageW = m.Measure(m._fontUsage, "100%");

                m.Width = padL + labelW + gap + tempW + gap + usageW + padR;
                m.Height = m.RowHeight * 2;
                m.LabelX = padL;
                m.TempRight = padL + labelW + gap + tempW;
                m.UsageRight = m.Width - padR;

                Native.BITMAPINFO bmi = new Native.BITMAPINFO();
                bmi.bmiHeader.biSize = (uint)Marshal.SizeOf(typeof(Native.BITMAPINFOHEADER));
                bmi.bmiHeader.biWidth = m.Width;
                bmi.bmiHeader.biHeight = -m.Height;
                bmi.bmiHeader.biPlanes = 1;
                bmi.bmiHeader.biBitCount = 32;
                bmi.bmiHeader.biCompression = 0;
                m._maskBmp = Native.CreateDIBSection(m._dc, ref bmi, 0, out m._maskBits, IntPtr.Zero, 0);
                if (m._maskBmp == IntPtr.Zero) throw new InvalidOperationException("CreateDIBSection failed");
                m._maskOld = Native.SelectObject(m._dc, m._maskBmp);
                return m;
            }
            catch
            {
                m.Dispose();
                throw;
            }
        }

        private int Measure(IntPtr font, string text)
        {
            IntPtr old = Native.SelectObject(_dc, font);
            Native.SIZE size;
            int width = Native.GetTextExtentPoint32W(_dc, text, text.Length, out size) ? size.cx : 0;
            Native.SelectObject(_dc, old);
            return width;
        }

        private IntPtr FontFor(TextRole role)
        {
            return role == TextRole.Label ? _fontLabel : (role == TextRole.Temp ? _fontTemp : _fontUsage);
        }

        public void DrawText(int[] pixels, string text, TextRole role, Color color, int rectLeft, int rowTop, int rectRight, bool rightAlign)
        {
            IntPtr font = FontFor(role);
            int w = Width;
            int h = Height;
            int total = w * h;
            for (int i = 0; i < total; i++) Marshal.WriteInt32(_maskBits, i * 4, -1);

            Native.RECT rc;
            rc.Left = rectLeft;
            rc.Top = rowTop;
            rc.Right = rectRight;
            rc.Bottom = rowTop + RowHeight;
            IntPtr oldFont = Native.SelectObject(_dc, font);
            Native.DrawTextW(_dc, text, text.Length, ref rc,
                Native.DT_SINGLELINE | Native.DT_VCENTER | Native.DT_NOCLIP | (rightAlign ? Native.DT_RIGHT : Native.DT_LEFT));
            Native.SelectObject(_dc, oldFont);

            int x0 = rightAlign ? 0 : rectLeft;
            int x1 = rectRight;
            if (x0 < 0) x0 = 0;
            if (x1 > w) x1 = w;
            int y0 = Math.Max(0, rowTop);
            int y1 = Math.Min(h, rowTop + RowHeight);
            for (int row = y0; row < y1; row++)
            {
                int p = row * w + x0;
                int pEnd = row * w + x1;
                int byteOffset = p * 4;
                for (; p < pEnd; p++, byteOffset += 4)
                {
                    int bgra = Marshal.ReadInt32(_maskBits, byteOffset);
                    int b = bgra & 0xFF;
                    int g = (bgra >> 8) & 0xFF;
                    int r = (bgra >> 16) & 0xFF;
                    int lum = (r * 299 + g * 587 + b * 114 + 500) / 1000;
                    int cov = 255 - lum;
                    if (cov <= 0) continue;
                    if (cov > 255) cov = 255;
                    int pr = (color.R * cov + 127) / 255;
                    int pg = (color.G * cov + 127) / 255;
                    int pb = (color.B * cov + 127) / 255;
                    pixels[p] = (cov << 24) | (pr << 16) | (pg << 8) | pb;
                }
            }
        }

        public void Dispose()
        {
            if (_dc != IntPtr.Zero)
            {
                if (_maskOld != IntPtr.Zero) Native.SelectObject(_dc, _maskOld);
                if (_maskBmp != IntPtr.Zero) Native.DeleteObject(_maskBmp);
                if (_fontLabel != IntPtr.Zero) Native.DeleteObject(_fontLabel);
                if (_fontTemp != IntPtr.Zero) Native.DeleteObject(_fontTemp);
                if (_fontUsage != IntPtr.Zero) Native.DeleteObject(_fontUsage);
                Native.DeleteDC(_dc);
                _dc = IntPtr.Zero;
                _maskOld = IntPtr.Zero;
                _maskBmp = IntPtr.Zero;
                _fontLabel = IntPtr.Zero;
                _fontTemp = IntPtr.Zero;
                _fontUsage = IntPtr.Zero;
                _maskBits = IntPtr.Zero;
            }
        }
    }

    internal static class WidgetRenderer
    {
        public static bool Render(IntPtr hwnd, RenderMetrics m, DisplayText text, int x, int y)
        {
            int w = m.Width;
            int h = m.Height;
            try
            {
                // 背景 alpha 用 1 而非 0：肉眼仍为全透明，但分层窗口的透明像素会让鼠标穿透到任务栏，
                // 保留 1/255 让整个控件矩形都能接收并吞掉点击，避免误弹出任务栏右键菜单。
                int[] pixels = new int[w * h];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = 0x01000000;

                int y1 = 0;
                int y2 = m.RowHeight;
                m.DrawText(pixels, "CPU", RenderMetrics.TextRole.Label, m.CpuColor, m.LabelX, y1, w, false);
                m.DrawText(pixels, text.CpuTemp, RenderMetrics.TextRole.Temp, m.ColorFor(text.CpuTempLevel), 0, y1, m.TempRight, true);
                m.DrawText(pixels, text.CpuLoad, RenderMetrics.TextRole.Usage, m.ColorFor(text.CpuLoadLevel), 0, y1, m.UsageRight, true);
                m.DrawText(pixels, "GPU", RenderMetrics.TextRole.Label, m.GpuColor, m.LabelX, y2, w, false);
                m.DrawText(pixels, text.GpuTemp, RenderMetrics.TextRole.Temp, m.ColorFor(text.GpuTempLevel), 0, y2, m.TempRight, true);
                m.DrawText(pixels, text.GpuLoad, RenderMetrics.TextRole.Usage, m.ColorFor(text.GpuLoadLevel), 0, y2, m.UsageRight, true);

                return Present(hwnd, pixels, w, h, x, y);
            }
            catch
            {
                return false;
            }
        }

        private static bool Present(IntPtr hwnd, int[] pixels, int w, int h, int x, int y)
        {
            IntPtr screenDc = Native.GetDC(IntPtr.Zero);
            IntPtr memDc = Native.CreateCompatibleDC(screenDc);
            IntPtr hBmp = IntPtr.Zero;
            IntPtr oldObj = IntPtr.Zero;
            IntPtr bits = IntPtr.Zero;
            try
            {
                Native.BITMAPINFO bmi = new Native.BITMAPINFO();
                bmi.bmiHeader.biSize = (uint)Marshal.SizeOf(typeof(Native.BITMAPINFOHEADER));
                bmi.bmiHeader.biWidth = w;
                bmi.bmiHeader.biHeight = -h;
                bmi.bmiHeader.biPlanes = 1;
                bmi.bmiHeader.biBitCount = 32;
                bmi.bmiHeader.biCompression = 0;

                hBmp = Native.CreateDIBSection(memDc, ref bmi, 0, out bits, IntPtr.Zero, 0);
                if (hBmp == IntPtr.Zero) return false;

                int rowBytes = w * 4;
                for (int row = 0; row < h; row++)
                {
                    Marshal.Copy(pixels, row * w, IntPtr.Add(bits, row * rowBytes), w);
                }

                oldObj = Native.SelectObject(memDc, hBmp);

                Native.POINT dst = new Native.POINT();
                dst.X = x;
                dst.Y = y;
                Native.SIZE size = new Native.SIZE();
                size.cx = w;
                size.cy = h;
                Native.POINT src = new Native.POINT();
                Native.BLENDFUNCTION blend = new Native.BLENDFUNCTION();
                blend.BlendOp = Native.AC_SRC_OVER;
                blend.BlendFlags = 0;
                blend.SourceConstantAlpha = 255;
                blend.AlphaFormat = Native.AC_SRC_ALPHA;

                return Native.UpdateLayeredWindow(hwnd, screenDc, ref dst, ref size, memDc, ref src, 0, ref blend, Native.ULW_ALPHA);
            }
            finally
            {
                if (hBmp != IntPtr.Zero)
                {
                    if (oldObj != IntPtr.Zero) Native.SelectObject(memDc, oldObj);
                    Native.DeleteObject(hBmp);
                }
                if (memDc != IntPtr.Zero) Native.DeleteDC(memDc);
                if (screenDc != IntPtr.Zero) Native.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }
    }

    internal sealed class MonitorApplication
    {
        private const string HostClass = "TaskbarTempMonitor.Host";
        private const string TrafficMonitorWidgetTitle = "TrafficMonitorTaskbarWindow";
        private const double TempWarnC = 70.0;
        private const double TempDangerC = 85.0;
        private const int LoadWarnPercent = 60;
        private const int LoadDangerPercent = 85;
        private const string WidgetClass = "TaskbarTempMonitor.Widget";
        private const string MutexName = "Local\\TaskbarTempMonitor.SingleInstance";
        private const string AutoStartRegPath = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AutoStartValueName = "TaskbarTempMonitor";
        private const string LogonTaskName = "TaskbarTempMonitor";
        private const string LogonTaskMarker = "TaskbarTempMonitor autostart task v1";
        private const string PawnIoUninstallKey = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\PawnIO";
        private const string PawnIoSetupFileName = "PawnIO_setup.exe";
        private const float TrayGapLogical = 6f;

        private static readonly IntPtr TimerId = new IntPtr(1);
        private static MonitorApplication _current;
        private static Native.WndProc _hostProc;
        private static Native.WndProc _widgetProc;

        private Mutex _mutex;
        private IntPtr _host;
        private IntPtr _widget;
        private IntPtr _shell;
        private IntPtr _tray;
        private IntPtr _otherWidget;
        private IntPtr _hInstance;
        private uint _wmTaskbarCreated;
        private SensorService _sensors;
        private RenderMetrics _metrics;
        private string _lastKey;
        private bool _lightTaskbar;
        private bool _forceLayout = true;
        private bool _needRender = true;
        private bool _widgetVisible;
        private bool _cleaned;
        private int _widgetX;
        private int _widgetY;
        private int _widgetW;
        private int _widgetH;
        private int _ticks;
        private string _lastErrorKey;

        public static int Main(string[] args)
        {
            // 计划任务以 --boot 参数在登录时拉起；此时仅当注册表 Run 开关值存在才常驻，
            // 这样 .reg 文件仍然是开机自启的唯一开关
            bool launchedAtLogon = false;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--boot", StringComparison.OrdinalIgnoreCase))
                    {
                        launchedAtLogon = true;
                        break;
                    }
                }
            }
            if (launchedAtLogon && !IsAutoStartEnabled())
                return 0;

            MonitorApplication app = new MonitorApplication();
            return app.Run();
        }

        private static bool IsAutoStartEnabled()
        {
            try
            {
                object v = Registry.GetValue(AutoStartRegPath, AutoStartValueName, null);
                string s = v as string;
                return !string.IsNullOrEmpty(s);
            }
            catch
            {
                return false;
            }
        }

        // Windows 登录时不会启动 Run 项中要求管理员权限的程序（静默跳过），
        // 因此用最高权限的登录计划任务负责启动，Run 值只作为开关由 .reg 文件读写
        private static void EnsureLogonTask()
        {
            string exePath = System.Reflection.Assembly.GetEntryAssembly().Location;
            string user = WindowsIdentity.GetCurrent().Name;

            string queryOut;
            int queryCode = RunSchtasks("/Query /TN \"" + LogonTaskName + "\" /XML", out queryOut);
            if (queryCode == 0 && queryOut.IndexOf(exePath, StringComparison.OrdinalIgnoreCase) >= 0
                && queryOut.IndexOf("--boot", StringComparison.Ordinal) >= 0
                && queryOut.IndexOf(LogonTaskMarker, StringComparison.Ordinal) >= 0)
                return;

            string tmp = Path.Combine(Path.GetTempPath(), "TaskbarTempMonitor.LogonTask.xml");
            File.WriteAllText(tmp, BuildLogonTaskXml(exePath, user), Encoding.Unicode);
            try
            {
                string createOut;
                int createCode = RunSchtasks("/Create /TN \"" + LogonTaskName + "\" /XML \"" + tmp + "\" /F", out createOut);
                if (createCode != 0)
                    throw new InvalidOperationException("schtasks /Create exited " + createCode + ": " + createOut.Trim());
            }
            finally
            {
                try { File.Delete(tmp); }
                catch { }
            }
        }

        private static int RunSchtasks(string arguments, out string output)
        {
            ProcessStartInfo psi = new ProcessStartInfo("schtasks.exe", arguments);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            using (Process p = Process.Start(psi))
            {
                string stdout = p.StandardOutput.ReadToEnd();
                string stderr = p.StandardError.ReadToEnd();
                p.WaitForExit();
                // 输出可能是 UTF-16 被按单字节解码，去掉 NUL 后纯 ASCII 内容仍可匹配
                output = (stdout + stderr).Replace("\0", "");
                return p.ExitCode;
            }
        }

        private static string BuildLogonTaskXml(string exePath, string user)
        {
            string u = System.Security.SecurityElement.Escape(user);
            string e = System.Security.SecurityElement.Escape(exePath);
            StringBuilder sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n");
            sb.Append("<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">\r\n");
            sb.Append("  <RegistrationInfo>\r\n");
            sb.Append("    <Author>TaskbarTempMonitor</Author>\r\n");
            sb.Append("    <Description>").Append(LogonTaskMarker).Append("</Description>\r\n");
            sb.Append("  </RegistrationInfo>\r\n");
            sb.Append("  <Triggers>\r\n");
            sb.Append("    <LogonTrigger>\r\n");
            sb.Append("      <Enabled>true</Enabled>\r\n");
            sb.Append("      <UserId>").Append(u).Append("</UserId>\r\n");
            sb.Append("      <Delay>PT5S</Delay>\r\n");
            sb.Append("    </LogonTrigger>\r\n");
            sb.Append("  </Triggers>\r\n");
            sb.Append("  <Principals>\r\n");
            sb.Append("    <Principal id=\"Author\">\r\n");
            sb.Append("      <UserId>").Append(u).Append("</UserId>\r\n");
            sb.Append("      <LogonType>InteractiveToken</LogonType>\r\n");
            sb.Append("      <RunLevel>HighestAvailable</RunLevel>\r\n");
            sb.Append("    </Principal>\r\n");
            sb.Append("  </Principals>\r\n");
            sb.Append("  <Settings>\r\n");
            sb.Append("    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>\r\n");
            sb.Append("    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>\r\n");
            sb.Append("    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>\r\n");
            sb.Append("    <AllowHardTerminate>true</AllowHardTerminate>\r\n");
            sb.Append("    <StartWhenAvailable>false</StartWhenAvailable>\r\n");
            sb.Append("    <RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>\r\n");
            sb.Append("    <IdleSettings>\r\n");
            sb.Append("      <StopOnIdleEnd>false</StopOnIdleEnd>\r\n");
            sb.Append("      <RestartOnIdle>false</RestartOnIdle>\r\n");
            sb.Append("    </IdleSettings>\r\n");
            sb.Append("    <AllowStartOnDemand>true</AllowStartOnDemand>\r\n");
            sb.Append("    <Enabled>true</Enabled>\r\n");
            sb.Append("    <Hidden>false</Hidden>\r\n");
            sb.Append("    <RunOnlyIfIdle>false</RunOnlyIfIdle>\r\n");
            sb.Append("    <WakeToRun>false</WakeToRun>\r\n");
            sb.Append("    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>\r\n");
            sb.Append("    <Priority>7</Priority>\r\n");
            sb.Append("  </Settings>\r\n");
            sb.Append("  <Actions Context=\"Author\">\r\n");
            sb.Append("    <Exec>\r\n");
            sb.Append("      <Command>\"").Append(e).Append("\"</Command>\r\n");
            sb.Append("      <Arguments>--boot</Arguments>\r\n");
            sb.Append("    </Exec>\r\n");
            sb.Append("  </Actions>\r\n");
            sb.Append("</Task>\r\n");
            return sb.ToString();
        }

        // LibreHardwareMonitor 0.9.6 通过 PawnIO 内核驱动读取 CPU 温度；
        // 旧的 WinRing0 驱动会被 Defender 判定为易受攻击驱动并拦截，因此缺失时静默安装随程序附带的 PawnIO
        private static bool IsPawnIoInstalled()
        {
            try
            {
                object v = Registry.GetValue(PawnIoUninstallKey, "DisplayVersion", null);
                string s = v as string;
                return !string.IsNullOrEmpty(s);
            }
            catch
            {
                return false;
            }
        }

        private static void EnsurePawnIo()
        {
            if (IsPawnIoInstalled())
                return;
            string dir = Path.GetDirectoryName(System.Reflection.Assembly.GetEntryAssembly().Location);
            string setup = Path.Combine(dir, PawnIoSetupFileName);
            if (!File.Exists(setup))
                throw new FileNotFoundException("PawnIO is not installed and " + PawnIoSetupFileName + " was not found next to the program; CPU temperature is unavailable");
            ProcessStartInfo psi = new ProcessStartInfo(setup, "-install -silent");
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.WorkingDirectory = dir;
            using (Process p = Process.Start(psi))
            {
                if (!p.WaitForExit(120000))
                {
                    try { p.Kill(); }
                    catch { }
                    throw new InvalidOperationException("PawnIO setup timed out");
                }
                if (p.ExitCode != 0)
                    throw new InvalidOperationException("PawnIO setup exited " + p.ExitCode);
            }
            if (!IsPawnIoInstalled())
                throw new InvalidOperationException("PawnIO setup reported success but PawnIO is still not installed");
        }

        private int Run()
        {
            bool createdNew;
            _mutex = new Mutex(true, MutexName, out createdNew);
            if (!createdNew)
            {
                _mutex.Dispose();
                _mutex = null;
                return 0;
            }

            try { EnsureLogonTask(); }
            catch (Exception ex) { LogErrorOnce("autostart task", "EnsureLogonTask failed: " + ex.Message); }
            try { EnsurePawnIo(); }
            catch (Exception ex) { LogErrorOnce("pawnio", "EnsurePawnIo failed: " + ex.Message); }

            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            AppDomain.CurrentDomain.ProcessExit += OnProcessExit;

            _current = this;
            _hostProc = HostProc;
            _widgetProc = WidgetProc;
            _hInstance = Native.GetModuleHandle(null);

            Native.WNDCLASSEX hostClass = Native.CreateWindowClass(HostClass, _hostProc, _hInstance);
            if (Native.RegisterClassEx(ref hostClass) == 0)
            {
                LogError("RegisterClassEx(host) failed: " + Marshal.GetLastWin32Error());
                return 1;
            }
            Native.WNDCLASSEX widgetClass = Native.CreateWindowClass(WidgetClass, _widgetProc, _hInstance);
            if (Native.RegisterClassEx(ref widgetClass) == 0)
            {
                LogError("RegisterClassEx(widget) failed: " + Marshal.GetLastWin32Error());
                return 1;
            }

            _wmTaskbarCreated = Native.RegisterWindowMessage("TaskbarCreated");
            _lightTaskbar = ReadLightTaskbar();

            _host = Native.CreateWindowEx(Native.WS_EX_TOOLWINDOW, HostClass, HostClass, Native.WS_POPUP,
                0, 0, 0, 0, IntPtr.Zero, IntPtr.Zero, _hInstance, IntPtr.Zero);
            if (_host == IntPtr.Zero)
            {
                LogError("CreateWindowEx(host) failed: " + Marshal.GetLastWin32Error());
                return 1;
            }

            _sensors = new SensorService(LogError);
            _sensors.Start();

            Native.SetTimer(_host, TimerId, 200, IntPtr.Zero);
            Relayout(true);
            RenderIfNeeded();

            Native.MSG msg;
            while (Native.GetMessage(out msg, IntPtr.Zero, 0, 0) > 0)
            {
                Native.TranslateMessage(ref msg);
                Native.DispatchMessage(ref msg);
            }

            Cleanup();
            if (_mutex != null)
            {
                try { _mutex.ReleaseMutex(); }
                catch { }
                _mutex.Dispose();
                _mutex = null;
            }
            return 0;
        }

        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            LogError("unhandled: " + e.ExceptionObject);
        }

        private void OnProcessExit(object sender, EventArgs e)
        {
            SensorService sensors = _sensors;
            if (sensors != null)
            {
                try { sensors.Dispose(); }
                catch { }
            }
        }

        private IntPtr HostProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                if (_wmTaskbarCreated != 0 && msg == _wmTaskbarCreated)
                {
                    _shell = IntPtr.Zero;
                    _tray = IntPtr.Zero;
                    _forceLayout = true;
                    Tick();
                    return IntPtr.Zero;
                }

                switch (msg)
                {
                    case Native.WM_TIMER:
                        if (wParam == TimerId)
                            Tick();
                        return IntPtr.Zero;

                    case Native.WM_SETTINGCHANGE:
                    case Native.WM_THEMECHANGED:
                    case Native.WM_DPICHANGED:
                        _forceLayout = true;
                        Tick();
                        return IntPtr.Zero;

                    case Native.WM_POWERBROADCAST:
                        if (wParam == (IntPtr)Native.PBT_APMRESUMEAUTOMATIC || wParam == (IntPtr)Native.PBT_APMRESUMESUSPEND)
                        {
                            SensorService s = _sensors;
                            if (s != null) s.RequestReset();
                        }
                        return (IntPtr)1;

                    case Native.WM_QUERYENDSESSION:
                        return (IntPtr)1;

                    case Native.WM_ENDSESSION:
                        if (wParam != IntPtr.Zero)
                            Shutdown();
                        return IntPtr.Zero;

                    case Native.WM_CLOSE:
                        Shutdown();
                        return IntPtr.Zero;

                    case Native.WM_DESTROY:
                        _host = IntPtr.Zero;
                        Cleanup();
                        Native.PostQuitMessage(0);
                        return IntPtr.Zero;
                }
                return Native.DefWindowProc(hWnd, msg, wParam, lParam);
            }
            catch (Exception ex)
            {
                LogError("HostProc: " + ex);
                return IntPtr.Zero;
            }
        }

        private IntPtr WidgetProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                switch (msg)
                {
                    case Native.WM_NCHITTEST:
                        return (IntPtr)Native.HTCLIENT;

                    case Native.WM_MOUSEACTIVATE:
                        return (IntPtr)Native.MA_NOACTIVATE;

                    case Native.WM_LBUTTONDOWN:
                    case Native.WM_LBUTTONUP:
                    case Native.WM_LBUTTONDBLCLK:
                    case Native.WM_RBUTTONDOWN:
                    case Native.WM_RBUTTONUP:
                    case Native.WM_RBUTTONDBLCLK:
                    case Native.WM_MBUTTONDOWN:
                    case Native.WM_MBUTTONUP:
                    case Native.WM_MBUTTONDBLCLK:
                    case Native.WM_CONTEXTMENU:
                        return IntPtr.Zero;

                    case 0x0005: // WM_SIZE（避免 DefWindowProc 做多余处理）
                        return IntPtr.Zero;

                    case Native.WM_PAINT:
                        {
                            Native.PAINTSTRUCT ps;
                            Native.BeginPaint(hWnd, out ps);
                            Native.EndPaint(hWnd, ref ps);
                            return IntPtr.Zero;
                        }
                }
                return Native.DefWindowProc(hWnd, msg, wParam, lParam);
            }
            catch (Exception ex)
            {
                LogError("WidgetProc: " + ex);
                return IntPtr.Zero;
            }
        }

        private void Tick()
        {
            if (_cleaned) return;
            _ticks++;
            if ((_ticks % 25) == 0)
            {
                // 每 5 秒兜底检查一次任务栏主题
                bool light = ReadLightTaskbar();
                if (light != _lightTaskbar)
                {
                    _lightTaskbar = light;
                    _forceLayout = true;
                }
            }
            Relayout(false);
            RenderIfNeeded();
        }

        private void Relayout(bool force)
        {
            if (_shell == IntPtr.Zero || !Native.IsWindow(_shell))
            {
                _shell = Native.FindWindow("Shell_TrayWnd", null);
                _tray = IntPtr.Zero;
                _forceLayout = true;
                DestroyWidget();
                if (_shell == IntPtr.Zero)
                    return;
            }

            if (_tray == IntPtr.Zero || !Native.IsWindow(_tray))
                _tray = Native.FindWindowEx(_shell, IntPtr.Zero, "TrayNotifyWnd", null);
            if (_otherWidget == IntPtr.Zero || !Native.IsWindow(_otherWidget))
            {
                // TrafficMonitor 的任务栏窗口挂在 Shell_TrayWnd 下，不属于顶层窗口，FindWindow 找不到
                _otherWidget = Native.FindWindowEx(_shell, IntPtr.Zero, null, TrafficMonitorWidgetTitle);
                if (_otherWidget == IntPtr.Zero)
                    _otherWidget = Native.FindWindow(null, TrafficMonitorWidgetTitle);
            }

            uint dpi = 96;
            try
            {
                uint d = Native.GetDpiForWindow(_shell);
                if (d >= 72 && d <= 960) dpi = d;
            }
            catch { }

            if (force || _forceLayout)
            {
                _forceLayout = false;
                bool light = ReadLightTaskbar();
                if (light != _lightTaskbar)
                {
                    _lightTaskbar = light;
                }
            }

            if (_metrics == null || _metrics.Dpi != dpi || _metrics.Light != _lightTaskbar)
            {
                try
                {
                    RenderMetrics created = RenderMetrics.Create(dpi, _lightTaskbar);
                    RenderMetrics old = _metrics;
                    _metrics = created;
                    if (old != null) old.Dispose();
                    _needRender = true;
                }
                catch (Exception ex)
                {
                    LogErrorOnce("render metrics", "RenderMetrics.Create failed: " + ex.Message);
                    return;
                }
            }

            if (_tray == IntPtr.Zero || !Native.IsWindowVisible(_shell) || !Native.IsWindowVisible(_tray))
            {
                HideWidget();
                return;
            }

            Native.RECT tb;
            Native.RECT tray;
            if (!Native.GetWindowRect(_shell, out tb) || !Native.GetWindowRect(_tray, out tray))
            {
                HideWidget();
                return;
            }
            int tbW = tb.Right - tb.Left;
            int tbH = tb.Bottom - tb.Top;
            if (tbW < 16 || tbH < 16)
            {
                HideWidget();
                return;
            }

            int w = _metrics.Width;
            int h = _metrics.Height;
            int gap = (int)Math.Round(TrayGapLogical * _metrics.Scale);
            int x;
            int y;
            if (tbW >= tbH)
            {
                // 若 TrafficMonitor 正在显示任务栏窗口，停靠到它左侧，避免两者重叠
                int anchor = tray.Left;
                Native.RECT other;
                if (_otherWidget != IntPtr.Zero && Native.IsWindowVisible(_otherWidget)
                    && Native.GetWindowRect(_otherWidget, out other)
                    && other.Right - other.Left >= 8 && other.Bottom > tb.Top && other.Top < tb.Bottom
                    && other.Left > tb.Left + 4 && other.Left < anchor)
                {
                    anchor = other.Left;
                }
                x = anchor - gap - w;
                int minX = tb.Left + 4;
                if (x < minX) x = minX;
                y = tb.Top + (tbH - h) / 2;
            }
            else
            {
                x = tb.Left + (tbW - w) / 2;
                y = tray.Top - gap - h;
                int minY = tb.Top + 4;
                if (y < minY) y = minY;
            }

            if (_widget != IntPtr.Zero)
            {
                if (!Native.IsWindow(_widget) || Native.GetWindow(_widget, Native.GW_OWNER) != _shell)
                    DestroyWidget();
            }

            if (_widget == IntPtr.Zero)
            {
                _widget = Native.CreateWindowEx(Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE,
                    WidgetClass, "TaskbarTempMonitor.Widget", Native.WS_POPUP, x, y, w, h, _shell, IntPtr.Zero, _hInstance, IntPtr.Zero);
                if (_widget == IntPtr.Zero)
                {
                    LogErrorOnce("create widget", "CreateWindowEx(widget) failed: " + Marshal.GetLastWin32Error());
                    return;
                }
                _widgetX = x;
                _widgetY = y;
                _widgetW = w;
                _widgetH = h;
                _widgetVisible = false;
                _needRender = true;
                return;
            }

            if (x != _widgetX || y != _widgetY || w != _widgetW || h != _widgetH)
            {
                uint flags = Native.SWP_NOZORDER | Native.SWP_NOACTIVATE | Native.SWP_NOOWNERZORDER;
                Native.SetWindowPos(_widget, IntPtr.Zero, x, y, w, h, flags);
                if (w != _widgetW || h != _widgetH) _needRender = true;
                _widgetX = x;
                _widgetY = y;
                _widgetW = w;
                _widgetH = h;
            }
        }

        private void RenderIfNeeded()
        {
            if (_widget == IntPtr.Zero || !Native.IsWindow(_widget) || _metrics == null || _sensors == null)
                return;

            SensorSnapshot s = _sensors.Current;
            DisplayText text = new DisplayText();
            double temp;
            int percent;
            if (TryFormatTemperature(s.CpuTemp, 1, out text.CpuTemp, out temp)) text.CpuTempLevel = TempLevel(temp);
            if (TryFormatPercent(s.CpuLoad, out text.CpuLoad, out percent)) text.CpuLoadLevel = LoadLevel(percent);
            if (TryFormatTemperature(s.GpuTemp, 0, out text.GpuTemp, out temp)) text.GpuTempLevel = TempLevel(temp);
            if (TryFormatPercent(s.GpuLoad, out text.GpuLoad, out percent)) text.GpuLoadLevel = LoadLevel(percent);

            string key = string.Concat(text.CpuTemp, "|", text.CpuLoad, "|", text.GpuTemp, "|", text.GpuLoad, "|",
                (int)text.CpuTempLevel, (int)text.CpuLoadLevel, (int)text.GpuTempLevel, (int)text.GpuLoadLevel, "|",
                _metrics.Dpi.ToString(CultureInfo.InvariantCulture), "|", _metrics.Light ? "1" : "0");

            if (!_needRender && key == _lastKey)
            {
                if (!_widgetVisible)
                {
                    Native.ShowWindow(_widget, Native.SW_SHOWNOACTIVATE);
                    _widgetVisible = true;
                }
                return;
            }

            bool ok = WidgetRenderer.Render(_widget, _metrics, text, _widgetX, _widgetY);
            if (!ok)
            {
                LogErrorOnce("render widget", "UpdateLayeredWindow failed: " + Marshal.GetLastWin32Error());
                return;
            }
            _lastKey = key;
            _needRender = false;
            if (!_widgetVisible)
            {
                Native.ShowWindow(_widget, Native.SW_SHOWNOACTIVATE);
                _widgetVisible = true;
            }
        }

        private void HideWidget()
        {
            if (_widget != IntPtr.Zero && Native.IsWindow(_widget) && _widgetVisible)
            {
                Native.ShowWindow(_widget, Native.SW_HIDE);
                _widgetVisible = false;
            }
        }

        private void DestroyWidget()
        {
            if (_widget != IntPtr.Zero)
            {
                IntPtr w = _widget;
                _widget = IntPtr.Zero;
                if (Native.IsWindow(w))
                {
                    try { Native.DestroyWindow(w); }
                    catch { }
                }
                _widgetVisible = false;
                _needRender = true;
                _lastKey = null;
            }
        }

        private void Shutdown()
        {
            IntPtr host = _host;
            Cleanup();
            if (host != IntPtr.Zero)
            {
                _host = IntPtr.Zero;
                if (Native.IsWindow(host))
                    Native.DestroyWindow(host); // WM_DESTROY -> PostQuitMessage
                else
                    Native.PostQuitMessage(0);
            }
        }

        private void Cleanup()
        {
            if (_cleaned) return;
            _cleaned = true;
            if (_host != IntPtr.Zero)
            {
                try { Native.KillTimer(_host, TimerId); }
                catch { }
            }
            SensorService sensors = _sensors;
            _sensors = null;
            if (sensors != null)
            {
                try { sensors.Dispose(); }
                catch { }
            }
            DestroyWidget();
            RenderMetrics m = _metrics;
            _metrics = null;
            if (m != null)
            {
                try { m.Dispose(); }
                catch { }
            }
        }

        private static MetricLevel TempLevel(double value)
        {
            if (value >= TempDangerC) return MetricLevel.Danger;
            if (value >= TempWarnC) return MetricLevel.Warn;
            return MetricLevel.Normal;
        }

        private static MetricLevel LoadLevel(int value)
        {
            if (value >= LoadDangerPercent) return MetricLevel.Danger;
            if (value >= LoadWarnPercent) return MetricLevel.Warn;
            return MetricLevel.Normal;
        }

        private static bool TryFormatTemperature(double? value, int decimals, out string text, out double shown)
        {
            text = "--°C";
            shown = 0;
            if (!value.HasValue) return false;
            double v = value.Value;
            if (double.IsNaN(v) || double.IsInfinity(v) || v < -50 || v > 200) return false;
            shown = Math.Round(v, decimals, MidpointRounding.AwayFromZero);
            text = shown.ToString(decimals == 0 ? "0" : "0.0", CultureInfo.InvariantCulture) + "°C";
            return true;
        }

        private static bool TryFormatPercent(double? value, out string text, out int shown)
        {
            text = "--%";
            shown = 0;
            if (!value.HasValue) return false;
            double v = value.Value;
            if (double.IsNaN(v) || double.IsInfinity(v)) return false;
            if (v < 0) v = 0;
            if (v > 100) v = 100;
            shown = (int)Math.Round(v, MidpointRounding.AwayFromZero);
            text = shown.ToString(CultureInfo.InvariantCulture) + "%";
            return true;
        }

        private static bool ReadLightTaskbar()
        {
            try
            {
                object v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 0);
                if (v is int) return ((int)v) != 0;
                if (v is long) return ((long)v) != 0;
            }
            catch { }
            return false;
        }

        private void LogErrorOnce(string key, string message)
        {
            if (_lastErrorKey == message) return;
            _lastErrorKey = message;
            LogError(message);
        }

        private static void LogError(string message)
        {
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "error.log");
                FileInfo fi = new FileInfo(path);
                if (fi.Exists && fi.Length > 256 * 1024)
                    fi.Delete();
                File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "  " + message + Environment.NewLine, Encoding.UTF8);
            }
            catch { }
        }
    }
}
