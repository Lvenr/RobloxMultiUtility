using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace RobloxMultiUtility
{
    public class SessionGuardService
    {
        private CancellationTokenSource? _cts;
        private volatile bool _isRunning = false;

        public event Action<string>? OnAlertTriggered; // "DEATH" или "DISCONNECT"
        public event Action<bool>? OnTakingDamage;    // true = мало HP (красное), false = обычный урон
        public event Action? OnHpRecovered;           // HP восстановилось
        public bool IsRunning => _isRunning;

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out Rect lpRect);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hwnd);

        [DllImport("user32.dll")]
        private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, uint nFlags);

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
        private static extern uint GetPixel(IntPtr hdc, int nXPos, int nYPos);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr hdc);

        public void Start(int activeStatIndex)
        {
            if (_isRunning) return;
            _isRunning = true;
            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;

            bool isBodyTraining = (activeStatIndex == 1);

            Task.Run(async () =>
            {
            string? activeLogFile = GetLatestRobloxLog();
            long lastLogPosition = 0;

            if (activeLogFile != null && File.Exists(activeLogFile))
            {
                try
                {
                    using FileStream fs = new FileStream(activeLogFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    lastLogPosition = fs.Length;
                }
                catch { }
            }

            bool wasHudVisible = false;
            int missingBothAnchorsFrames = 0;

            bool isCurrentlyInWarning = false;
            long lastDamageBeepMs = 0;

            while (!token.IsCancellationRequested)
            {
                long nowMs = Environment.TickCount64;

                // 1. Проверка логов Roblox на дисконнект / кик (работает в любом состоянии окна)
                if (CheckDisconnectInLogs(ref activeLogFile, ref lastLogPosition))
                {
                    _isRunning = false;
                    OnAlertTriggered?.Invoke("DISCONNECT");
                    break;
                }

                // 2. Прямой захват буфера окна Roblox через PrintWindow (работает, даже если Roblox перекрыт другими окнами)
                IntPtr robloxHwnd = GetRobloxWindowHandle();
                if (robloxHwnd != IntPtr.Zero && !IsIconic(robloxHwnd) && GetWindowRect(robloxHwnd, out Rect winRect))
                {
                    int winW = winRect.Right - winRect.Left;
                    int winH = winRect.Bottom - winRect.Top;

                    if (winW > 250 && winH > 180)
                    {
                        IntPtr hdcScreen = GetDC(IntPtr.Zero);
                        IntPtr hdcMem = CreateCompatibleDC(hdcScreen);
                        IntPtr hbm = CreateCompatibleBitmap(hdcScreen, winW, winH);
                        IntPtr oldBm = SelectObject(hdcMem, hbm);

                        try
                        {
                            // Флаг 2 (PW_RENDERFULLCONTENT) считывает DirectX-содержимое окна напрямую из DWM
                            if (PrintWindow(robloxHwnd, hdcMem, 2))
                            {
                                uint dpi = GetDpiForWindow(robloxHwnd);
                                double dpiScale = (dpi > 0) ? (dpi / 96.0) : 1.0;

                                // Координаты теперь локальные (от 0, 0 внутри самого окна Roblox)
                                int menuW = Math.Clamp((int)(winW * 0.13), 80, (int)(190 * dpiScale));
                                int menuH = Math.Clamp((int)(winH * 0.11), 45, (int)(120 * dpiScale));
                                int menuX = Math.Max(0, winW - menuW - (int)(4 * dpiScale));
                                int menuY = Math.Max(0, winH - menuH - (int)(4 * dpiScale));
                                bool isMenuVisible = IsMenuButtonPresent(hdcMem, menuX, menuY, menuW, menuH);

                                int currencyW = Math.Clamp((int)(winW * 0.18), 110, (int)(260 * dpiScale));
                                int currencyH = Math.Clamp((int)(winH * 0.08), 35, (int)(85 * dpiScale));
                                int currencyX = Math.Max(0, menuX - currencyW);
                                int currencyY = Math.Max(0, winH - currencyH - (int)(4 * dpiScale));
                                bool isCurrencyHudVisible = IsBottomCurrencyHudPresent(hdcMem, currencyX, currencyY, currencyW, currencyH);

                                if (isMenuVisible || isCurrencyHudVisible)
                                {
                                    wasHudVisible = true;
                                    missingBothAnchorsFrames = 0;
                                }
                                else if (wasHudVisible)
                                {
                                    missingBothAnchorsFrames++;
                                    if (missingBothAnchorsFrames >= 2)
                                    {
                                        _isRunning = false;
                                        OnAlertTriggered?.Invoke("DEATH");
                                        break;
                                    }
                                }

                                // Проверка полоски HP в правом верхнем углу окна Roblox
                                int topBarOffset = (int)(10 * dpiScale);
                                int scanW = Math.Clamp((int)(winW * 0.18), 110, (int)(280 * dpiScale));
                                int scanH = Math.Clamp((int)(winH * 0.11), 40, (int)(90 * dpiScale));
                                int scanX = Math.Max(0, winW - scanW - (int)(10 * dpiScale));
                                int scanY = Math.Max(0, topBarOffset);

                                int hpStatus = ScanHpBarStatus(hdcMem, scanX, scanY, scanW, scanH);

                                if (hpStatus == 2)
                                {
                                    isCurrentlyInWarning = true;
                                    if ((nowMs - lastDamageBeepMs) > 700)
                                    {
                                        lastDamageBeepMs = nowMs;
                                        OnTakingDamage?.Invoke(true);
                                    }
                                }
                                else if (hpStatus == 1)
                                {
                                    if (isCurrentlyInWarning && isBodyTraining)
                                    {
                                        isCurrentlyInWarning = false;
                                        OnHpRecovered?.Invoke();
                                    }
                                    else if (!isBodyTraining)
                                    {
                                        isCurrentlyInWarning = true;
                                        if ((nowMs - lastDamageBeepMs) > 3000)
                                        {
                                            lastDamageBeepMs = nowMs;
                                            OnTakingDamage?.Invoke(false);
                                        }
                                    }
                                }
                                else if (isCurrentlyInWarning)
                                {
                                    isCurrentlyInWarning = false;
                                    OnHpRecovered?.Invoke();
                                }
                            }
                        }
                        finally
                        {
                            SelectObject(hdcMem, oldBm);
                            DeleteObject(hbm);
                            DeleteDC(hdcMem);
                            ReleaseDC(IntPtr.Zero, hdcScreen);
                        }
                    }
                }

                try
                {
                        await Task.Delay(450, token);
                    }
                    catch (TaskCanceledException)
                    {
                        break;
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
        private bool IsMenuButtonPresent(IntPtr hdcMem, int x, int y, int width, int height)
        {
            int yellowOrangePixels = 0;
            for (int py = y; py < y + height; py += 2)
            {
                for (int px = x; px < x + width; px += 2)
                {
                    uint pixel = GetPixel(hdcMem, px, py);
                    byte r = (byte)(pixel & 0xFF);
                    byte g = (byte)((pixel >> 8) & 0xFF);
                    byte b = (byte)((pixel >> 16) & 0xFF);
                    if (r > 195 && g >= 125 && b < 140 && (r - b) > 95)
                    {
                        yellowOrangePixels++;
                        if (yellowOrangePixels >= 10) return true;
                    }
                }
            }
            return false;
        }
        private bool IsBottomCurrencyHudPresent(IntPtr hdcMem, int x, int y, int width, int height)
        {
            int skullGoldPixels = 0;
            int crystalBluePixels = 0;
            for (int py = y; py < y + height; py += 2)
            {
                for (int px = x; px < x + width; px += 2)
                {
                    uint pixel = GetPixel(hdcMem, px, py);
                    byte r = (byte)(pixel & 0xFF);
                    byte g = (byte)((pixel >> 8) & 0xFF);
                    byte b = (byte)((pixel >> 16) & 0xFF);
                    if (r > 205 && g > 150 && b < 80 && (r - b) > 135)
                    {
                        skullGoldPixels++;
                    }
                    else if (b > 200 && g > 130 && r < 95 && (b - r) > 115)
                    {
                        crystalBluePixels++;
                    }
                    if (skullGoldPixels >= 6 || crystalBluePixels >= 5) return true;
                }
            }
            return false;
        }
        private int ScanHpBarStatus(IntPtr hdcMem, int x, int y, int width, int height)
        {
            int greenPixels = 0;
            int totalRedPixels = 0;
            int maxRedStreakInRow = 0;
            for (int py = y; py < y + height; py += 2)
            {
                int currentRowRedStreak = 0;
                for (int px = x; px < x + width; px += 2)
                {
                    uint pixel = GetPixel(hdcMem, px, py);
                    byte r = (byte)(pixel & 0xFF);
                    byte g = (byte)((pixel >> 8) & 0xFF);
                    byte b = (byte)((pixel >> 16) & 0xFF);
                    if (g > 145 && (g - b) > 55)
                    {
                        greenPixels++;
                        currentRowRedStreak = 0;
                    }
                    else if (r > 195 && g < 130 && b < 90 && (r - g) > 80 && (r - b) > 115)
                    {
                        totalRedPixels++;
                        currentRowRedStreak++;
                        if (currentRowRedStreak > maxRedStreakInRow)
                        {
                            maxRedStreakInRow = currentRowRedStreak;
                        }
                    }
                    else
                    {
                        currentRowRedStreak = 0;
                    }
                }
            }
            int totalSampled = (width / 2) * (height / 2);
            if (totalRedPixels > totalSampled * 0.25)
            {
                return greenPixels >= 4 ? 1 : 0;
            }
            if (greenPixels < 4 && maxRedStreakInRow >= 6 && maxRedStreakInRow <= 45)
            {
                return 2;
            }
            if (greenPixels >= 4) return 1;
            return 0;
        }
        private IntPtr GetRobloxWindowHandle()
        {
            try
            {
                Process[] procs = Process.GetProcessesByName("RobloxPlayerBeta");
                foreach (Process p in procs)
                {
                    if (p.MainWindowHandle != IntPtr.Zero) return p.MainWindowHandle;
                }
            }
            catch { }
            return IntPtr.Zero;
        }
        private string? GetLatestRobloxLog()
        {
            try
            {
                string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string logDir = Path.Combine(localApp, "Roblox", "logs");
                if (!Directory.Exists(logDir)) return null;
                return Directory.GetFiles(logDir, "*.log")
                .OrderByDescending(f => File.GetLastWriteTime(f))
                .FirstOrDefault();
            }
            catch { return null; }
        }
        private bool CheckDisconnectInLogs(ref string? logPath, ref long lastPos)
        {
            try
            {
                string? latest = GetLatestRobloxLog();
                if (latest == null) return false;
                if (latest != logPath)
                {
                    logPath = latest;
                    lastPos = 0;
                }
                using FileStream fs = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                if (fs.Length <= lastPos) return false;
                fs.Seek(lastPos, SeekOrigin.Begin);
                using StreamReader reader = new StreamReader(fs, Encoding.UTF8);
                string newText = reader.ReadToEnd();
                lastPos = fs.Position;
                string[] lines = newText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string line in lines)
                {
                    if (line.Contains("Http", StringComparison.OrdinalIgnoreCase) ||
                    line.Contains("WebSocket", StringComparison.OrdinalIgnoreCase) ||
                    line.Contains("Voice", StringComparison.OrdinalIgnoreCase) ||
                    line.Contains("Analytics", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    if (line.Contains("Time to disconnect", StringComparison.OrdinalIgnoreCase) ||
                    line.Contains("Disconnect from server", StringComparison.OrdinalIgnoreCase) ||
                    line.Contains("ErrorPrompt", StringComparison.OrdinalIgnoreCase) ||
                    line.Contains("kicked from this experience", StringComparison.OrdinalIgnoreCase) ||
                    line.Contains("Same account launched", StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
            catch { }
            return false;
        }
    }
}

