using System;
using System.Diagnostics;
using System.Threading;

namespace TappoHelper
{
    /// <summary>
    /// Dedicated high resolution timer thread that injects F15 key presses at the configured
    /// interval (supports up to 100 presses / second precisely).
    /// </summary>
    internal sealed class KeyScheduler : IDisposable
    {
        private readonly object _sync = new object();
        private readonly Action<long> _progress;
        private readonly InputActivity _activity;
        private Thread _thread;
        private bool _pausedLogged;
        private volatile bool _stop;
        private volatile bool _enabled;
        private int _intervalMs = 1000;
        private long _count;

        public KeyScheduler(Action<long> progress, InputActivity activity)
        {
            _progress = progress;
            _activity = activity;
        }

        public bool Enabled
        {
            get { return _enabled; }
            set { _enabled = value; }
        }

        public int IntervalMs
        {
            get { return _intervalMs; }
            set { _intervalMs = value < 10 ? 10 : (value > 60000 ? 60000 : value); }
        }

        public long Count
        {
            get { return Interlocked.Read(ref _count); }
        }

        public void Start()
        {
            lock (_sync)
            {
                if (_thread != null) return;
                _stop = false;
                _thread = new Thread(Loop);
                _thread.IsBackground = true;
                _thread.Name = "F15Injector";
                _thread.Priority = ThreadPriority.AboveNormal;
                _thread.Start();
            }
        }

        public void Stop()
        {
            _stop = true;
            Thread thread;
            lock (_sync)
            {
                thread = _thread;
                _thread = null;
            }
            if (thread != null)
            {
                try { thread.Join(1500); } catch { }
            }
        }

        public void Dispose()
        {
            Stop();
        }

        private void Loop()
        {
            NativeMethods.TimeBeginPeriod(1);
            try
            {
                Stopwatch watch = Stopwatch.StartNew();
                double next = 0;
                while (!_stop)
                {
                    int interval = _intervalMs;
                    if (_enabled && interval > 0)
                    {
                        if (_activity != null && _activity.IsUserTyping)
                        {
                            if (!_pausedLogged)
                            {
                                _pausedLogged = true;
                                Log.Info("检测到键鼠操作，安全连按已暂停");
                            }
                            Thread.Sleep(40);
                            next = watch.Elapsed.TotalMilliseconds;
                            continue;
                        }
                        if (_pausedLogged)
                        {
                            _pausedLogged = false;
                            Log.Info("键鼠已空闲，安全连按已恢复");
                        }
                        bool sent;
                        try { sent = NativeMethods.PressF15(); }
                        catch { sent = false; }
                        if (sent && _activity != null) _activity.NoteSelfInjection();
                        long count = Interlocked.Increment(ref _count);
                        if (count % 200 == 0 && _progress != null)
                        {
                            try { _progress(count); } catch { }
                        }
                        if (!sent)
                        {
                            // SendInput failure - back off a bit instead of spinning
                            Thread.Sleep(200);
                            next = watch.Elapsed.TotalMilliseconds;
                            continue;
                        }

                        next += interval;
                        double now = watch.Elapsed.TotalMilliseconds;
                        if (next < now - interval) next = now; // fell behind, resync

                        while (!_stop)
                        {
                            double remain = next - watch.Elapsed.TotalMilliseconds;
                            if (remain <= 0) break;
                            if (remain > 4) Thread.Sleep((int)(remain - 3));
                            else if (remain > 1.5) Thread.Sleep(1);
                            else Thread.SpinWait(120);
                        }
                    }
                    else
                    {
                        Thread.Sleep(25);
                        next = watch.Elapsed.TotalMilliseconds;
                    }
                }
            }
            finally
            {
                NativeMethods.TimeEndPeriod(1);
            }
        }
    }
}
