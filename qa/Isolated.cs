using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

internal static class Isolated
{
    // The caller retains this desktop handle for the whole lifetime of its child.
    // No switching permission, shared hooks, or inherited handles are requested.
    private const uint DesktopRights = 0x0001 | 0x0002 | 0x0004 | 0x0040 | 0x0080;
    private const uint NoConsole = 0x08000000, TimedOut = 258;
    private const int NameInfo = 2;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct StartupInfo
    {
        public int cb;
        public string reserved, desktop, title;
        public int x, y, width, height, cols, rows, fill, flags;
        public short show, reservedBytes;
        public IntPtr reservedData, input, output, error;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInfo
    {
        public IntPtr process, thread;
        public uint processId, threadId;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr GetProcessWindowStation();

    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern bool GetUserObjectInformationW(IntPtr obj, int index, StringBuilder value, int bytes, out int used);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern IntPtr CreateDesktopW(string name, IntPtr device, IntPtr devmode, uint flags, uint access, IntPtr security);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool CloseDesktop(IntPtr desktop);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern bool CreateProcessW(string app, StringBuilder command, IntPtr processSecurity,
        IntPtr threadSecurity, bool inherit, uint flags, IntPtr env, string cwd,
        ref StartupInfo startup, out ProcessInfo child);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint WaitForSingleObject(IntPtr process, uint milliseconds);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetExitCodeProcess(IntPtr process, out uint code);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool TerminateProcess(IntPtr process, uint code);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr handle);

    private static Exception Error(string operation)
    {
        int code = Marshal.GetLastWin32Error();
        return new Win32Exception(code, operation + " failed (Win32 " + code + ")");
    }

    private static int Run(string path, string arg, int seconds, string cwd)
    {
        // Use the current window station explicitly. Never fall back to a normal launch.
        IntPtr station = GetProcessWindowStation();
        if (station == IntPtr.Zero) throw Error("GetProcessWindowStation");
        var stationName = new StringBuilder(512);
        int used;
        if (!GetUserObjectInformationW(station, NameInfo, stationName, stationName.Capacity * 2, out used))
            throw Error("GetUserObjectInformationW");
        if (stationName.Length == 0) throw new InvalidOperationException("Window station has no name.");
        string name = "AyanQA_" + Guid.NewGuid().ToString("N");
        IntPtr desktop = CreateDesktopW(name, IntPtr.Zero, IntPtr.Zero, 0, DesktopRights, IntPtr.Zero);
        if (desktop == IntPtr.Zero) throw Error("CreateDesktopW");
        try
        {
            var startup = new StartupInfo();
            startup.cb = Marshal.SizeOf(typeof(StartupInfo));
            startup.desktop = stationName.ToString() + "\\" + name;
            var command = new StringBuilder("\"" + path + "\" " + arg);
            ProcessInfo child;
            if (!CreateProcessW(path, command, IntPtr.Zero, IntPtr.Zero, false, NoConsole,
                                IntPtr.Zero, cwd, ref startup, out child))
                throw Error("CreateProcessW");
            try
            {
                uint result = WaitForSingleObject(child.process, checked((uint)seconds * 1000));
                if (result == TimedOut)
                {
                    // Only use the original process handle, never PID lookup or a process tree.
                    if (!TerminateProcess(child.process, 124) && WaitForSingleObject(child.process, 0) != 0)
                        throw Error("TerminateProcess");
                    if (WaitForSingleObject(child.process, 5000) != 0)
                        throw new InvalidOperationException("Child did not finish after timeout.");
                    Console.Error.WriteLine("Isolated test timed out after {0}s (PID {1}).", seconds, child.processId);
                    return 124;
                }
                if (result != 0) throw Error("WaitForSingleObject");
                uint code;
                if (!GetExitCodeProcess(child.process, out code)) throw Error("GetExitCodeProcess");
                return unchecked((int)code);
            }
            finally
            {
                CloseHandle(child.thread);
                CloseHandle(child.process);
            }
        }
        finally
        {
            if (!CloseDesktop(desktop)) Console.Error.WriteLine(Error("CloseDesktop").Message);
        }
    }

    private static int Main(string[] args)
    {
        try
        {
            int timeout;
            if (args.Length != 4 || !Regex.IsMatch(args[1], @"\A[a-z]+\z") ||
                !int.TryParse(args[2], NumberStyles.None, CultureInfo.InvariantCulture, out timeout) ||
                timeout < 1 || timeout > 3600)
                throw new ArgumentException("Usage: isolated.exe <exe> <lowercase-word> <seconds:1-3600> <project-dir>");
            string cwd = Path.GetFullPath(args[3]);
            string path = Path.GetFullPath(Path.Combine(cwd, args[0]));
            if (!Directory.Exists(cwd) || !File.Exists(path) ||
                !string.Equals(Path.GetExtension(path), ".exe", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Expected an existing .exe and project directory.");
            return Run(path, args[1], timeout, cwd);
        }
        catch (Exception e)
        {
            Console.Error.WriteLine("Isolated test launcher: " + e.Message);
            return 125;
        }
    }
}
