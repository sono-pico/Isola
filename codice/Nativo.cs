// Isola - funzioni di Windows usate dal programma.
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Isola
{
    static class N
    {
        public delegate IntPtr WndProc(IntPtr h, uint m, IntPtr w, IntPtr l);
        public delegate bool EnumProc(IntPtr h, IntPtr l);
        public delegate void WinEvent(IntPtr hook, uint ev, IntPtr h, int ogg, int figlio, uint thr, uint ms);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct WNDCLASSEX { public int cbSize; public uint style; public WndProc proc; public int a, b; public IntPtr inst, icon, cursor, bg; public string menu, name; public IntPtr sm; }
        [StructLayout(LayoutKind.Sequential)] public struct MSG { public IntPtr h; public uint m; public IntPtr w, l; public uint t; public int x, y; }
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int l, t, r, b; }
        [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int w, h; }
        [StructLayout(LayoutKind.Sequential)] public struct MONITORINFO { public int cb; public RECT mon, lav; public uint f; }
        [StructLayout(LayoutKind.Sequential)] public struct TRACKMOUSEEVENT { public int cb; public uint f; public IntPtr h; public uint ms; }
        [StructLayout(LayoutKind.Sequential)] public struct COPYDATA { public IntPtr tipo; public int cb; public IntPtr dati; }
        [StructLayout(LayoutKind.Sequential)] public struct BITMAP { public int tipo, w, h, passo; public short piani, bpp; public IntPtr bit; }
        [StructLayout(LayoutKind.Sequential)] public struct PROCESSENTRY32 { public uint size, usage, pid; public IntPtr heap; public uint mod, threads, padre; public int pri; public uint flags; [MarshalAs(UnmanagedType.ByValArray, SizeConst = 520)] public byte[] nome; }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern ushort RegisterClassEx(ref WNDCLASSEX c);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr CreateWindowEx(uint ex, string c, string t, uint s, int x, int y, int w, int h, IntPtr p, IntPtr m, IntPtr i, IntPtr l);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr DefWindowProc(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] public static extern bool DestroyWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int n);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int w, int z, uint f);
        [DllImport("user32.dll")] public static extern bool SetWindowDisplayAffinity(IntPtr h, uint a);
        [DllImport("user32.dll")] public static extern bool SetLayeredWindowAttributes(IntPtr h, uint k, byte a, uint f);
        [DllImport("user32.dll")] public static extern bool PeekMessage(out MSG m, IntPtr h, uint a, uint b, uint r);
        [DllImport("user32.dll")] public static extern bool TranslateMessage(ref MSG m);
        [DllImport("user32.dll")] public static extern IntPtr DispatchMessage(ref MSG m);
        [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] public static extern void PostQuitMessage(int c);
        [DllImport("user32.dll")] public static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, ref COPYDATA l, uint f, uint ms, out IntPtr r);
        [DllImport("user32.dll")] public static extern uint MsgWaitForMultipleObjectsEx(uint n, IntPtr[] h, uint ms, uint mask, uint flags);
        [DllImport("user32.dll")] public static extern int SetWindowRgn(IntPtr h, IntPtr r, bool ridisegna);
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int k);
        [DllImport("user32.dll")] public static extern bool TrackMouseEvent(ref TRACKMOUSEEVENT t);
        [DllImport("user32.dll")] public static extern IntPtr SetCapture(IntPtr h);
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] public static extern IntPtr LoadCursor(IntPtr i, IntPtr n);
        [DllImport("user32.dll")] public static extern IntPtr SetCursor(IntPtr c);
        [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(POINT p, uint f);
        [DllImport("user32.dll")] public static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO i);
        public delegate bool MonitorProc(IntPtr m, IntPtr dc, IntPtr r, IntPtr l); [DllImport("user32.dll")] public static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr r, MonitorProc f, IntPtr l);
        [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr m, int t, out uint x, out uint y);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc e, IntPtr l);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint c);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref LASTINPUT l); [StructLayout(LayoutKind.Sequential)] public struct LASTINPUT { public uint cb, t; }
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(int pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr p, IntPtr dopo, string c, string t);
        [DllImport("user32.dll")] public static extern IntPtr CreatePopupMenu();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool AppendMenu(IntPtr m, uint f, IntPtr id, string t);
        [DllImport("user32.dll")] public static extern int TrackPopupMenuEx(IntPtr m, uint f, int x, int y, IntPtr h, IntPtr p);
        [DllImport("user32.dll")] public static extern bool DestroyMenu(IntPtr m);
        [DllImport("user32.dll")] public static extern IntPtr SetTimer(IntPtr h, IntPtr id, uint ms, IntPtr f);
        [DllImport("user32.dll")] public static extern bool KillTimer(IntPtr h, IntPtr id);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint tasto);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr mod, WinEvent f, uint pid, uint thr, uint fl);
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] public static extern int GetDeviceCaps(IntPtr dc, int i);
        [DllImport("gdi32.dll")] public static extern IntPtr GetStockObject(int i);
        [DllImport("wtsapi32.dll")] public static extern bool WTSRegisterSessionNotification(IntPtr h, int f);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateRoundRectRgn(int l, int t, int r, int b, int w, int h);
        [DllImport("gdi32.dll")] public static extern int CombineRgn(IntPtr d, IntPtr a, IntPtr b, int m);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] public static extern int GetObject(IntPtr o, int n, out BITMAP b);
        [DllImport("gdi32.dll")] public static extern int GetBitmapBits(IntPtr b, int n, byte[] d);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n);
        [DllImport("kernel32.dll")] public static extern uint WaitForSingleObject(IntPtr h, uint ms);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string n);
        [DllImport("kernel32.dll")] public static extern bool SetProcessWorkingSetSize(IntPtr p, IntPtr a, IntPtr b);
        [DllImport("kernel32.dll")] public static extern IntPtr CreateToolhelp32Snapshot(uint f, uint p);
        [DllImport("kernel32.dll", EntryPoint = "Process32FirstW")] public static extern bool Process32First(IntPtr s, ref PROCESSENTRY32 e);
        [DllImport("kernel32.dll", EntryPoint = "Process32NextW")] public static extern bool Process32Next(IntPtr s, ref PROCESSENTRY32 e);
        [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
        [DllImport("uxtheme.dll", EntryPoint = "#135")] public static extern int SetPreferredAppMode(int m);
        [DllImport("uxtheme.dll", EntryPoint = "#136")] public static extern void FlushMenuThemes();
        [DllImport("winmm.dll", CharSet = CharSet.Unicode)] public static extern bool PlaySound(string f, IntPtr m, uint fl);
        [DllImport("ntdll.dll")] public static extern int NtQueryWnfStateData(ref ulong nome, IntPtr t, IntPtr s, out uint cambio, byte[] buf, ref uint n);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)] public static extern void SHCreateItemFromParsingName(string p, IntPtr b, ref Guid i, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory o);

        [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IShellItemImageFactory { [PreserveSig] int GetImage(SIZE s, int f, out IntPtr hbm); }

        public const uint WS_POPUP = 0x80000000;
        public const uint EX_TOPMOST = 0x8, EX_TRASPARENTE = 0x20, EX_TOOL = 0x80, EX_STRATI = 0x80000, EX_NOATTIVA = 0x8000000, EX_NOREDIR = 0x200000;
        public const uint WM_APP = 0x8000, WM_COPYDATA = 0x4A;
        public static readonly IntPtr IN_CIMA = new IntPtr(-1);

        public static string Classe(IntPtr h) { var s = new StringBuilder(128); GetClassName(h, s, 128); return s.ToString(); }
        public static string Titolo(IntPtr h) { var s = new StringBuilder(256); GetWindowText(h, s, 256); return s.ToString(); }
        public static bool Velata(IntPtr h) { int c; return DwmGetWindowAttribute(h, 14, out c, 4) == 0 && c != 0; }

        // Risale dai processi figli ai padri: serve a sapere da quale programma arriva un avviso di Claude.
        public static string Antenati(int pid)
        {
            var padri = new System.Collections.Generic.Dictionary<uint, uint>(); IntPtr s = CreateToolhelp32Snapshot(2, 0); if (s == new IntPtr(-1)) return "";
            var e = new PROCESSENTRY32(); e.size = (uint)Marshal.SizeOf(typeof(PROCESSENTRY32));
            if (Process32First(s, ref e)) do { padri[e.pid] = e.padre; } while (Process32Next(s, ref e));
            CloseHandle(s); var r = new StringBuilder(); uint p = (uint)pid; int giri = 0;
            while (giri++ < 12 && padri.TryGetValue(p, out p) && p != 0) { if (r.Length > 0) r.Append(','); r.Append(p); }
            return r.ToString();
        }
    }
}
