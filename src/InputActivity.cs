using System;
using System.Runtime.InteropServices;

namespace TappoHelper
{
    /// <summary>
    /// 键鼠空闲检测（安全连按）。
    ///
    /// 不安装任何全局钩子（旧版键盘钩子本身也可能和别的软件抢输入链路），
    /// 改为轮询系统级 GetLastInputInfo：
    ///   - 只要用户在最近 IdleThresholdMs 内动过键盘或鼠标，F15 连按就暂停；
    ///   - 完全空闲超过阈值后才恢复连按。
    /// 这样用户开始打字/操作游戏时，连按本来就不在进行，不会出现“第一下按键才暂停 /
    /// 按键被连按抢走”的情况。
    ///
    /// 注意：我们自己的 SendInput（F15）也会刷新系统“最后输入时间”，必须把它们排除掉，
    /// 否则连按会把自己当成用户输入而立刻暂停。调用方每次注入成功后调用
    /// <see cref="NoteSelfInjection"/> 记录本次注入时间，这里按时间窗口（±80ms）排除。
    /// </summary>
    internal sealed class InputActivity : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        [DllImport("user32.dll")]
        private static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

        /// <summary>是否启用“键鼠空闲时才连按”（安全连按）。</summary>
        public bool Enabled = true;

        /// <summary>用户最后一次真实键鼠输入后，至少安静多少毫秒才恢复连按。</summary>
        public int IdleThresholdMs = 1500;

        private const uint SelfWindowMs = 80;

        private readonly object _sync = new object();
        private readonly uint[] _selfTimes = new uint[16];
        private int _selfCount;
        private uint _lastRealTick;
        private bool _hasLastReal;

        /// <summary>系统最后一次输入事件的 tick（毫秒）。</summary>
        public static uint GetLastInputTick()
        {
            LASTINPUTINFO lii = new LASTINPUTINFO();
            lii.cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO));
            if (!GetLastInputInfo(ref lii)) return (uint)Environment.TickCount;
            return lii.dwTime;
        }

        /// <summary>系统最后一次输入（键盘或鼠标）距离现在多少毫秒。</summary>
        public static long GetIdleMs()
        {
            return (uint)Environment.TickCount - GetLastInputTick();
        }

        /// <summary>记录一次“自己注入”的输入，用于从用户输入里排除掉。</summary>
        public void NoteSelfInjection()
        {
            lock (_sync)
            {
                _selfTimes[_selfCount % _selfTimes.Length] = (uint)Environment.TickCount;
                _selfCount++;
            }
        }

        /// <summary>该输入事件是否落在我们自己注入的时间窗口内。</summary>
        private bool IsNearSelfInjection(uint inputTick)
        {
            lock (_sync)
            {
                int n = Math.Min(_selfCount, _selfTimes.Length);
                for (int i = 0; i < n; i++)
                {
                    // 同一时钟源（GetTickCount）；允许事件时间在注入时刻之后 80ms 内
                    uint diff = inputTick - _selfTimes[i];
                    if (diff <= SelfWindowMs) return true;
                }
            }
            return false;
        }

        /// <summary>当前是否处于“用户正在操作键鼠”的状态（此时应暂停连按）。</summary>
        public bool IsUserTyping
        {
            get
            {
                if (!Enabled) return false;
                uint now = (uint)Environment.TickCount;
                uint tick = GetLastInputTick();
                if (!IsNearSelfInjection(tick))
                {
                    _lastRealTick = tick;
                    _hasLastReal = true;
                }
                if (!_hasLastReal) return false;
                return (now - _lastRealTick) < (uint)IdleThresholdMs;
            }
        }

        public void Start()
        {
            // 无钩子、无线程：IsUserTyping 直接查询系统状态即可。
        }

        public void Dispose()
        {
        }
    }
}
