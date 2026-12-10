using System;
using System.Threading;
using System.Threading.Tasks;

namespace RobloxMultiUtility
{
    public class AntiAfkService
    {
        private readonly IInputSimulator _simulator;
        private CancellationTokenSource? _cts;
        private bool _isRunning = false;
        private int _totalClicks = 0;

        public event Action<int, int>? OnTickUpdated;

        public bool IsRunning => _isRunning;
        public int TotalClicks => _totalClicks;

        public AntiAfkService(IInputSimulator simulator)
        {
            _simulator = simulator;
        }

        public void Start(int intervalSec, int mode)
        {
            if (_isRunning) return;
            _isRunning = true;
            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;

            Task.Run(async () =>
            {
                int countdown = intervalSec;
                while (!token.IsCancellationRequested)
                {
                    OnTickUpdated?.Invoke(countdown, _totalClicks);
                    await Task.Delay(1000, token);
                    countdown--;

                    if (countdown <= 0)
                    {
                        if (mode == 0) _simulator.SendMouseClick();
                        else _simulator.SendSpaceJump();

                        _totalClicks++;
                        countdown = intervalSec;
                    }
                }
            }, token);
        }

        public void Stop()
        {
            if (!_isRunning) return;
            _isRunning = false;
            _cts?.Cancel();
        }
    }
}
