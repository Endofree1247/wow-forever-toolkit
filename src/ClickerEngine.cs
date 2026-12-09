using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace WowAddonCleanerSuite
{
    public struct SendResult
    {
        public bool Success;
        public int Win32Error;
        public string Message;

        public SendResult(bool success, int win32Error, string message)
        {
            Success = success;
            Win32Error = win32Error;
            Message = message ?? string.Empty;
        }
    }

    public sealed class WindowInfo
    {
        public IntPtr Hwnd { get; private set; }
        public int Pid { get; private set; }
        public string ProcessName { get; private set; }
        public string ClassName { get; private set; }
        public string Title { get; private set; }
        public bool IsWow { get; private set; }

        public WindowInfo(IntPtr hwnd, int pid, string processName, string className, string title, bool isWow)
        {
            Hwnd = hwnd;
            Pid = pid;
            ProcessName = processName ?? string.Empty;
            ClassName = className ?? string.Empty;
            Title = title ?? string.Empty;
            IsWow = isWow;
        }

        public override string ToString()
        {
            string prefix = IsWow ? "★ " : string.Empty;
            string displayTitle = Title;
            if (displayTitle.Length > 52)
            {
                displayTitle = displayTitle.Substring(0, 49) + "...";
            }
            string proc = string.IsNullOrEmpty(ProcessName) ? "?" : ProcessName;
            return string.Format("{0}{1} [{2}]", prefix, displayTitle, proc);
        }
    }

    public static class Win32
    {
        public const uint WM_KEYDOWN = 0x0100;
        public const uint WM_KEYUP = 0x0101;
        public const uint WM_CHAR = 0x0102;
        public const int VK_RETURN = 0x0D;
        public const int VK_PAUSE = 0x13;
        public const int VK_F8 = 0x77;
        public const int VK_F9 = 0x78;
        public const int VK_F10 = 0x79;
        public const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        public const int ERROR_ACCESS_DENIED = 5;
        public const int ERROR_INVALID_WINDOW_HANDLE = 1400;

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_OLD = 19;

        public delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool PostMessageW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowTextLengthW(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowTextW(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassNameW(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern uint MapVirtualKeyW(uint uCode, uint uMapType);

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr OpenProcess(uint dwDesiredAccess, [MarshalAs(UnmanagedType.Bool)] bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool QueryFullProcessImageNameW(IntPtr hProcess, uint dwFlags, StringBuilder lpExeName, ref uint lpdwSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool CloseHandle(IntPtr hObject);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hwnd, string pszSubAppName, string pszSubIdList);

        public static void EnableDarkScrollBar(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                SetWindowTheme(hwnd, "DarkMode_Explorer", null);
            }
            catch { }
        }

        public static void EnableDarkTitleBar(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                int useDark = 1;
                if (DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref useDark, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE_OLD, ref useDark, sizeof(int));
                }
            }
            catch { }
        }

        public static IntPtr MakeLParam(uint scanCode, bool isKeyUp)
        {
            uint val = 1u | (scanCode << 16);
            if (isKeyUp)
            {
                val |= (1u << 30) | (1u << 31);
            }
            return new IntPtr(unchecked((int)val));
        }

        public static bool IsWowWindow(string title, string className, string processName)
        {
            if (!string.IsNullOrEmpty(title) &&
                title.IndexOf("world of warcraft", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
            if (!string.IsNullOrEmpty(className) &&
                className.StartsWith("GxWindowClass", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if (!string.IsNullOrEmpty(processName) &&
                processName.StartsWith("wow", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            return false;
        }

        public static WindowInfo GetWindowInfo(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return null;

            uint pidRaw;
            GetWindowThreadProcessId(hwnd, out pidRaw);
            int pid = unchecked((int)pidRaw);

            string processName = string.Empty;
            if (pidRaw != 0)
            {
                IntPtr hProcess = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pidRaw);
                if (hProcess != IntPtr.Zero)
                {
                    try
                    {
                        var exeBuf = new StringBuilder(1024);
                        uint size = (uint)exeBuf.Capacity;
                        if (QueryFullProcessImageNameW(hProcess, 0, exeBuf, ref size))
                        {
                            processName = Path.GetFileName(exeBuf.ToString());
                        }
                    }
                    finally
                    {
                        CloseHandle(hProcess);
                    }
                }
            }

            var classBuf = new StringBuilder(256);
            GetClassNameW(hwnd, classBuf, classBuf.Capacity);
            string className = classBuf.ToString();

            int len = GetWindowTextLengthW(hwnd);
            string title;
            if (len > 0)
            {
                var titleBuf = new StringBuilder(len + 1);
                GetWindowTextW(hwnd, titleBuf, titleBuf.Capacity);
                title = titleBuf.ToString();
            }
            else
            {
                title = string.Format("Окно 0x{0:X}", hwnd.ToInt64());
            }

            bool isWow = IsWowWindow(title, className, processName);
            return new WindowInfo(hwnd, pid, processName, className, title, isWow);
        }

        public static List<WindowInfo> ListWindows(uint excludePid)
        {
            var windows = new List<WindowInfo>();
            int exPid = unchecked((int)excludePid);

            EnumWindowsProc callback = delegate(IntPtr hwnd, IntPtr lParam)
            {
                if (IsWindowVisible(hwnd) && GetWindowTextLengthW(hwnd) > 0)
                {
                    WindowInfo info = GetWindowInfo(hwnd);
                    if (info != null)
                    {
                        if (exPid > 0 && info.Pid == exPid)
                        {
                            return true;
                        }
                        windows.Add(info);
                    }
                }
                return true;
            };

            EnumWindows(callback, IntPtr.Zero);
            GC.KeepAlive(callback);

            windows.Sort(delegate(WindowInfo a, WindowInfo b)
            {
                if (a.IsWow != b.IsWow)
                {
                    return a.IsWow ? -1 : 1;
                }
                int cmpProc = string.Compare(a.ProcessName, b.ProcessName, StringComparison.OrdinalIgnoreCase);
                if (cmpProc != 0) return cmpProc;
                return string.Compare(a.Title, b.Title, StringComparison.CurrentCultureIgnoreCase);
            });

            return windows;
        }

        public static SendResult SendEnter(IntPtr hwnd, int holdMs, bool sendChar, ManualResetEventSlim stopEvent)
        {
            if (hwnd == IntPtr.Zero || !IsWindow(hwnd))
            {
                return new SendResult(false, ERROR_INVALID_WINDOW_HANDLE, "Целевое окно было закрыто.");
            }

            uint scanCode = MapVirtualKeyW(VK_RETURN, 0);
            if (scanCode == 0)
            {
                scanCode = 0x1C;
            }

            IntPtr lParamDown = MakeLParam(scanCode, false);
            IntPtr lParamUp = MakeLParam(scanCode, true);
            IntPtr wParam = new IntPtr(VK_RETURN);

            if (!PostMessageW(hwnd, WM_KEYDOWN, wParam, lParamDown))
            {
                return BuildErrorResult(Marshal.GetLastWin32Error());
            }

            if (sendChar)
            {
                if (!PostMessageW(hwnd, WM_CHAR, wParam, lParamDown))
                {
                    return BuildErrorResult(Marshal.GetLastWin32Error());
                }
            }

            if (holdMs > 0)
            {
                if (stopEvent != null)
                {
                    stopEvent.Wait(holdMs);
                }
                else
                {
                    Thread.Sleep(holdMs);
                }
            }

            if (!PostMessageW(hwnd, WM_KEYUP, wParam, lParamUp))
            {
                return BuildErrorResult(Marshal.GetLastWin32Error());
            }

            return new SendResult(true, 0, "OK");
        }

        private static SendResult BuildErrorResult(int err)
        {
            if (err == ERROR_ACCESS_DENIED)
            {
                return new SendResult(false, err,
                    "Нет доступа к окну (UIPI / код 5). Перезапустите программу от имени администратора.");
            }
            if (err == ERROR_INVALID_WINDOW_HANDLE)
            {
                return new SendResult(false, err, "Целевое окно было закрыто (код 1400).");
            }
            return new SendResult(false, err, string.Format("Ошибка Win32: код {0}.", err));
        }

        public static bool IsAdministrator()
        {
            try
            {
                using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                {
                    var principal = new WindowsPrincipal(identity);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool RelaunchAsAdministrator(string arguments)
        {
            if (IsAdministrator()) return false;
            try
            {
                var psi = new ProcessStartInfo();
                psi.FileName = Application.ExecutablePath;
                if (!string.IsNullOrEmpty(arguments)) psi.Arguments = arguments;
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                Process.Start(psi);
                return true;
            }
            catch (Win32Exception)
            {
                return false;
            }
            catch
            {
                return false;
            }
        }
    }
}
