using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace TappoHelper
{
    /// <summary>
    /// Watches for *real* (non-injected) keyboard input so the F15 auto-presser can pause
    /// while the user is actually typing / playing, avoiding any interference with
    /// other applications or with the pet app's own low-level keyboard hook.
    /// </summary>
    internal sealed class InputActivity : IDisposable
    {
        private const int WH_KEYBOARD_LL = 13;
        private const uint WM_QUIT = 0x0012;
        private const uint LLKHF_INJECTED = 0x10;

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MSG
        {
            public IntPtr hwnd;
            public uint message;
            public IntPtr wParam;
            public IntPtr lParam;
            public uint time;
            public int ptX;
            public int ptY;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        private static extern bool GetMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

        [DllImport("user32.dll")]
        private static extern bool TranslateMessage(ref MSG lpMsg);

        [DllImport("user32.dll")]
        private static extern IntPtr DispatchMessage(ref MSG lpMsg);

        [DllImport("user32.dll")]
        private static extern bool PostThreadMessage(uint idThread, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        private static readonly double TickScale = 1000.0 / Stopwatch.Frequency;

        private readonly LowLevelKeyboardProc _proc;
        private Thread _thread;
        private uint _threadId;
        private volatile bool _stop;
        private long _lastPhysicalMs;

        public bool Enabled = true;
        public int IdleMs = 650;
        private readonly bool _includeInjected;

        public InputActivity()
        {
            _proc = HookProc;
            _includeInjected = Environment.GetEnvironmentVariable("TAPPO_HELPER_DEBUG_INJECTED") == "1";
        }

        public bool IsUserTyping
        {
            get
            {
                if (!Enabled) return false;
                long last = Interlocked.Read(ref _lastPhysicalMs);
                if (last <= 0) return false;
                return NowMs() - last < IdleMs;
            }
        }

        private static long NowMs()
        {
            return (long)(Stopwatch.GetTimestamp() * TickScale);
        }

        public void Start()
        {
            lock (_proc)
            {
                if (_thread != null) return;
                _stop = false;
                _thread = new Thread(Loop);
                _thread.IsBackground = true;
                _thread.Name = "InputActivity";
                _thread.Priority = ThreadPriority.BelowNormal;
                _thread.Start();
            }
        }

        private void Loop()
        {
            _threadId = GetCurrentThreadId();
            IntPtr hook = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(null), 0);
            if (hook == IntPtr.Zero)
            {
                Log.Warn("无法安装键盘活动检测钩子，智能暂停功能不可用");
                return;
            }
            try
            {
                MSG msg;
                while (!_stop && GetMessage(out msg, IntPtr.Zero, 0, 0))
                {
                    TranslateMessage(ref msg);
                    DispatchMessage(ref msg);
                }
            }
            finally
            {
                UnhookWindowsHookEx(hook);
            }
        }

        private IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                if (nCode >= 0)
                {
                    KBDLLHOOKSTRUCT info = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
                    if ((info.flags & LLKHF_INJECTED) == 0 || _includeInjected)
                        Interlocked.Exchange(ref _lastPhysicalMs, NowMs());
                }
            }
            catch { }
            return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
        }

        public void Dispose()
        {
            _stop = true;
            if (_threadId != 0)
            {
                try { PostThreadMessage(_threadId, WM_QUIT, IntPtr.Zero, IntPtr.Zero); } catch { }
            }
            Thread thread = _thread;
            _thread = null;
            if (thread != null)
            {
                try { thread.Join(1500); } catch { }
            }
        }
    }
}
