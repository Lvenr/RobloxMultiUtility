using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace RobloxMultiUtility
{
    public class OrchestraPlayerService
    {
        private readonly IInputSimulator _simulator;
        private readonly char[] _laneKeys = new char[] { 'd', 'f', 'j', 'k' };
        private readonly bool[] _isKeyHeld = new bool[] { false, false, false, false };
        private readonly long[] _holdStartMs = new long[] { 0, 0, 0, 0 };
        private readonly long[] _lastSeenMs = new long[] { 0, 0, 0, 0 };
        private readonly long[] _lastReleaseMs = new long[] { 0, 0, 0, 0 };
        private readonly long[] _pressAtMs = new long[] { 0, 0, 0, 0 };

        private volatile bool _isPlaying = false;
        private int _notesHit = 0;

        public event Action<int>? OnNoteHit;
        public event Action? OnStopped;

        public bool IsPlaying => _isPlaying;
        public int NotesHit => _notesHit;

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hwnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int nWidth, int nHeight);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

        [DllImport("gdi32.dll")]
        private static extern bool BitBlt(IntPtr hdcDest, int nXDest, int nYDest, int nWidth, int nHeight, IntPtr hdcSrc, int nXSrc, int nYSrc, uint dwRop);

        [DllImport("gdi32.dll")]
        private static extern uint GetPixel(IntPtr hdc, int nXPos, int nYPos);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr hdc);

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out PointStruct lpPoint);

        [StructLayout(LayoutKind.Sequential)]
        public struct PointStruct
        {
            public int X;
            public int Y;
        }

        public OrchestraPlayerService(IInputSimulator simulator)
        {
            _simulator = simulator;
        }

        public static PointStruct GetCurrentMousePosition()
        {
            GetCursorPos(out PointStruct pt);
            return pt;
        }

        public void StartBot(int[] laneX, int hitLineY, int scanOffsetY, int humanizeMs)
        {
            if (_isPlaying) return;
            _isPlaying = true;
            _notesHit = 0;

            int scanWidth = 13;
            int scanHeight = 18;
            int safeOffset = Math.Clamp(scanOffsetY, 0, 120);
            int topY = Math.Max(10, hitLineY - safeOffset - (scanHeight / 2));

            Task.Run(() =>
            {
                IntPtr hdcScreen = GetDC(IntPtr.Zero);
                IntPtr hdcMem = CreateCompatibleDC(hdcScreen);
                IntPtr hbm = CreateCompatibleBitmap(hdcScreen, scanWidth, scanHeight);
                IntPtr oldBm = SelectObject(hdcMem, hbm);
                Random rng = new Random();
                long lastUiUpdateMs = 0;

                try
                {
                    while (_isPlaying)
                    {
                        long nowMs = Environment.TickCount64;
                        bool[] laneHead = new bool[4];
                        bool[] laneGold = new bool[4];
                        bool[] laneTail = new bool[4];
                        int activeHeadsCount = 0;

                        int[] checkCols = new int[] { 0, scanWidth / 2, scanWidth - 1 };

                        for (int i = 0; i < 4; i++)
                        {
                            if (!_isPlaying) break;

                            int leftX = Math.Max(0, laneX[i] - (scanWidth / 2));
                            BitBlt(hdcMem, 0, 0, scanWidth, scanHeight, hdcScreen, leftX, topY, 0x00CC0020);

                            for (int y = 0; y < scanHeight; y += 2)
                            {
                                foreach (int x in checkCols)
                                {
                                    uint pixel = GetPixel(hdcMem, x, y);
                                    byte r = (byte)(pixel & 0xFF);
                                    byte g = (byte)((pixel >> 8) & 0xFF);
                                    byte b = (byte)((pixel >> 16) & 0xFF);

                                    if (IsGoldNote(r, g, b))
                                    {
                                        laneHead[i] = true;
                                        laneGold[i] = true;
                                        break;
                                    }
                                    if (IsNormalNote(r, g, b))
                                    {
                                        laneHead[i] = true;
                                        break;
                                    }
                                    if (_isKeyHeld[i] && IsHoldTail(r, g, b))
                                    {
                                        laneTail[i] = true;
                                    }
                                }
                                if (laneHead[i]) break;
                            }

                            if (laneHead[i]) activeHeadsCount++;
                        }

                        if (activeHeadsCount >= 4)
                        {
                            Thread.Sleep(5);
                            continue;
                        }

                        for (int i = 0; i < 4; i++)
                        {
                            if (laneHead[i] || laneTail[i])
                            {
                                _lastSeenMs[i] = nowMs;

                                if (!_isKeyHeld[i] && laneHead[i] && (nowMs - _lastReleaseMs[i]) >= 40)
                                {
                                    if (laneGold[i] || humanizeMs <= 0)
                                    {
                                        _pressAtMs[i] = 0;
                                        _simulator.KeyDown(_laneKeys[i]);
                                        _isKeyHeld[i] = true;
                                        _holdStartMs[i] = nowMs;
                                        _notesHit++;
                                    }
                                    else if (_pressAtMs[i] == 0)
                                    {
                                        _pressAtMs[i] = nowMs + rng.Next(1, humanizeMs + 1);
                                    }
                                }
                            }
                            else if (_isKeyHeld[i] && _pressAtMs[i] == 0)
                            {
                                long holdDuration = nowMs - _holdStartMs[i];
                                int releaseWait = (holdDuration > 110) ? 28 : 8;

                                if ((nowMs - _lastSeenMs[i]) >= releaseWait)
                                {
                                    _simulator.KeyUp(_laneKeys[i]);
                                    _isKeyHeld[i] = false;
                                    _lastReleaseMs[i] = nowMs;
                                }
                            }

                            if (!_isKeyHeld[i] && _pressAtMs[i] > 0 && nowMs >= _pressAtMs[i])
                            {
                                _simulator.KeyDown(_laneKeys[i]);
                                _isKeyHeld[i] = true;
                                _holdStartMs[i] = nowMs;
                                _pressAtMs[i] = 0;
                                _notesHit++;
                            }

                            if (_isKeyHeld[i] && (nowMs - _holdStartMs[i]) > 4000)
                            {
                                _simulator.KeyUp(_laneKeys[i]);
                                _isKeyHeld[i] = false;
                                _lastReleaseMs[i] = nowMs;
                            }
                        }

                        if (nowMs - lastUiUpdateMs > 150)
                        {
                            lastUiUpdateMs = nowMs;
                            OnNoteHit?.Invoke(_notesHit);
                        }

                        Thread.Sleep(4);
                    }
                }
                finally
                {
                    for (int i = 0; i < 4; i++)
                    {
                        if (_isKeyHeld[i])
                        {
                            _simulator.KeyUp(_laneKeys[i]);
                            _isKeyHeld[i] = false;
                        }
                        _pressAtMs[i] = 0;
                    }
                    SelectObject(hdcMem, oldBm);
                    DeleteObject(hbm);
                    DeleteDC(hdcMem);
                    ReleaseDC(IntPtr.Zero, hdcScreen);
                    _isPlaying = false;
                    OnStopped?.Invoke();
                }
            });
        }

        public void Stop()
        {
            _isPlaying = false;
        }

        private bool IsGoldNote(byte r, byte g, byte b)
        {
            int maxC = Math.Max(r, Math.Max(g, b));
            int minC = Math.Min(r, Math.Min(g, b));
            if ((maxC - minC) < 38) return false;

            return (r > 180 && g > 145 && b < 170 && (r - b) > 50);
        }

        private bool IsNormalNote(byte r, byte g, byte b)
        {
            int maxC = Math.Max(r, Math.Max(g, b));
            int minC = Math.Min(r, Math.Min(g, b));
            if ((maxC - minC) < 38) return false;

            bool isBlueCyan = (b > 145 && g > 105 && (b - r) > 38) || (g > 155 && b > 150 && (g - r) > 40);
            bool isPinkRed = (r > 175 && g < 160 && (r - g) > 42);
            bool isPurple = (r > 130 && b > 160 && (b - g) > 20 && (r - g) > 12);
            return isBlueCyan || isPinkRed || isPurple;
        }
        private bool IsHoldTail(byte r, byte g, byte b)
        {
            int maxC = Math.Max(r, Math.Max(g, b));
            int minC = Math.Min(r, Math.Min(g, b));
            if ((maxC - minC) < 30) return false;
            bool isBlueTail = (b > 135 && r < 140 && (b - r) > 30);
            bool isPinkTail = (r > 155 && g < 140 && (r - g) > 35);
            bool isPurpleTail = (b > 140 && g < 140 && (b - g) > 20);
            bool isGoldTail = (r > 165 && g > 135 && b < 155 && (r - b) > 40);
            return isBlueTail || isPinkTail || isPurpleTail || isGoldTail;
        }
    }
}
