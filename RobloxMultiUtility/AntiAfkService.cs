using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace RobloxMultiUtility
{
    public class AntiAfkService
    {
        private readonly IInputSimulator _simulator;
        private CancellationTokenSource? _cts;
        private volatile bool _isRunning = false;
        private int _totalClicks = 0;

        public event Action<int, int>? OnTickUpdated;
        public bool IsRunning => _isRunning;
        public int TotalClicks => _totalClicks;

        [DllImport("user32.dll")]
        private static extern void mouse_event(uint dwFlags, int dx, int dy, uint dwData, UIntPtr dwExtraInfo);

        private const uint MOUSEEVENTF_MOVE = 0x0001;
        private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP = 0x0004;

        public AntiAfkService(IInputSimulator simulator)
        {
            _simulator = simulator;
        }

        public void Start(int intervalSeconds, int mode)
        {
            if (_isRunning) return;
            _isRunning = true;
            _totalClicks = 0;
            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;

            int safeInterval = Math.Clamp(intervalSeconds, 1, 900);

            Task.Run(async () =>
            {
                int remaining = safeInterval;
                while (!token.IsCancellationRequested)
                {
                    OnTickUpdated?.Invoke(remaining, _totalClicks);
                    try
                    {
                        await Task.Delay(1000, token);
                    }
                    catch (TaskCanceledException)
                    {
                        break;
                    }

                    remaining--;
                    if (remaining <= 0)
                    {
                        if (mode == 0)
                        {
                            // Полноценный аппаратный клик с удержанием 45 мс (как у автокликера)
                            mouse_event(MOUSEEVENTF_MOVE, 1, 0, 0, UIntPtr.Zero);
                            mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, UIntPtr.Zero);
                            Thread.Sleep(45);
                            mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, UIntPtr.Zero);
                        }
                        else
                        {
                            _simulator.KeyDown(' ');
                            Thread.Sleep(50);
                            _simulator.KeyUp(' ');
                        }

                        _totalClicks++;
                        remaining = safeInterval;
                        OnTickUpdated?.Invoke(remaining, _totalClicks);
                    }
                }
                _isRunning = false;
            }, token);
        }

        public void Stop()
        {
            _isRunning = false;
            _cts?.Cancel();
        }
    }
}
