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
        public event Action<bool>? OnTakingDamage;    // true = очень мало HP (красный), false = урон (жёлтый)
        public event Action? OnHpRecovered;           // HP восстановилось
        public event Action<int>? OnHpPercentUpdated;
        public bool IsRunning => _isRunning;

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BitmapInfoHeader
        {
            public uint biSize;
            public int biWidth;
            public int biHeight;
            public ushort biPlanes;
            public ushort biBitCount;
            public uint biCompression;
            public uint biSizeImage;
            public int biXPelsPerMeter;
            public int biYPelsPerMeter;
            public uint biClrUsed;
            public uint biClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BitmapInfo
        {
            public BitmapInfoHeader bmiHeader;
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
        private static extern int GetDIBits(IntPtr hdc, IntPtr hbmp, uint uStartScan, uint cScanLines, byte[] lpvBits, ref BitmapInfo lpbi, uint uUsage);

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
                long lastLogCheckMs = 0;

                while (!token.IsCancellationRequested)
                {
                    long nowMs = Environment.TickCount64;

                    // 1. Проверка логов Roblox на дисконнект / кик (раз в 600 мс)
                    if (nowMs - lastLogCheckMs >= 600)
                    {
                        lastLogCheckMs = nowMs;
                        if (CheckDisconnectInLogs(ref activeLogFile, ref lastLogPosition))
                        {
                            _isRunning = false;
                            OnAlertTriggered?.Invoke("DISCONNECT");
                            break;
                        }
                    }

                    // 2. Захват буфера самого окна Roblox через PrintWindow (работает в фоне под Alt+Tab / YouTube!)
                    IntPtr robloxHwnd = GetRobloxWindowHandle();
                    if (robloxHwnd != IntPtr.Zero && !IsIconic(robloxHwnd) && GetWindowRect(robloxHwnd, out Rect winRect))
                    {
                        int winW = winRect.Right - winRect.Left;
                        int winH = winRect.Bottom - winRect.Top;

                        if (winW > 250 && winH > 180)
                        {
                            byte[]? windowPixels = CaptureWindowDirectBgra(robloxHwnd, winW, winH);

                            // Если буфер не чёрный (DWM отдал картинку окна Roblox из фона)
                            if (windowPixels != null && !IsBufferAllBlack(windowPixels, winW, winH))
                            {
                                uint dpi = GetDpiForWindow(robloxHwnd);
                                double dpiScale = (dpi > 0) ? (dpi / 96.0) : 1.0;
                                int stride = winW * 4;

                                // 3. Проверка HP в правом верхнем углу (локальные координаты окна: 0..winW, 0..winH)
                                int scanW = Math.Clamp((int)(winW * 0.17), 135, (int)(280 * dpiScale));
                                int scanH = Math.Clamp((int)(winH * 0.09), 45, (int)(90 * dpiScale));
                                int scanX = Math.Max(0, winW - scanW - (int)(4 * dpiScale));
                                int scanY = 2;

                                int hpAlertState = ScanHpInWindowBuffer(windowPixels, stride, scanX, scanY, scanW, scanH, dpiScale);

                                if (hpAlertState == 2)
                                {
                                    isCurrentlyInWarning = true;
                                    if ((nowMs - lastDamageBeepMs) > 700)
                                    {
                                        lastDamageBeepMs = nowMs;
                                        OnTakingDamage?.Invoke(true);
                                    }
                                }
                                else if (hpAlertState == 1)
                                {
                                    isCurrentlyInWarning = true;
                                    if ((nowMs - lastDamageBeepMs) > 2000)
                                    {
                                        lastDamageBeepMs = nowMs;
                                        OnTakingDamage?.Invoke(false);
                                    }
                                }

                                else if (isCurrentlyInWarning)
                                {
                                    isCurrentlyInWarning = false;
                                    OnHpRecovered?.Invoke();
                                }

                                // 4. Проверка смерти в фоне по правому нижнему углу (MENU + череп/кристалл)
                                int hudAreaW = Math.Clamp((int)(winW * 0.30), 190, (int)(440 * dpiScale));
                                int hudAreaH = Math.Clamp((int)(winH * 0.11), 45, (int)(115 * dpiScale));
                                int hudAreaX = Math.Max(0, winW - hudAreaW - (int)(4 * dpiScale));
                                int hudAreaY = Math.Max(0, winH - hudAreaH - (int)(4 * dpiScale));

                                bool isHudAlive = CheckBottomRightHudInBuffer(windowPixels, stride, hudAreaX, hudAreaY, hudAreaW, hudAreaH);

                                if (isHudAlive)
                                {
                                    wasHudVisible = true;
                                    missingBothAnchorsFrames = 0;
                                }
                                else if (wasHudVisible)
                                {
                                    missingBothAnchorsFrames++;
                                    if (missingBothAnchorsFrames >= 4)
                                    {
                                        _isRunning = false;
                                        OnAlertTriggered?.Invoke("DEATH");
                                        break;
                                    }
                                }
                            }
                        }
                    }

                    try
                    {
                        await Task.Delay(200, token);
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

        /// <summary>
        /// /// Считывает пиксели напрямую из буфера окна Roblox через PrintWindow (работает даже под YouTube по Alt+Tab)
        /// 
        private byte[]? CaptureWindowDirectBgra(IntPtr hwnd, int width, int height)
        {
            IntPtr hdcScreen = GetDC(IntPtr.Zero);
            IntPtr hdcMem = CreateCompatibleDC(hdcScreen);
            IntPtr hbm = CreateCompatibleBitmap(hdcScreen, width, height);
            IntPtr oldBm = SelectObject(hdcMem, hbm);
            try
            {
                // PW_RENDERFULLCONTENT (2) захватывает DirectX-окно в фоне
                if (!PrintWindow(hwnd, hdcMem, 2))
                    return null;
                BitmapInfo bmi = new BitmapInfo();
                bmi.bmiHeader.biSize = (uint)Marshal.SizeOf(typeof(BitmapInfoHeader));
                bmi.bmiHeader.biWidth = width;
                bmi.bmiHeader.biHeight = -height;
                bmi.bmiHeader.biPlanes = 1;
                bmi.bmiHeader.biBitCount = 32;
                bmi.bmiHeader.biCompression = 0;
                byte[] buffer = new byte[width * height * 4];
                int lines = GetDIBits(hdcMem, hbm, 0, (uint)height, buffer, ref bmi, 0);
                return lines > 0 ? buffer : null;
            }
            finally
            {
                SelectObject(hdcMem, oldBm);
                DeleteObject(hbm);
                DeleteDC(hdcMem);
                ReleaseDC(IntPtr.Zero, hdcScreen);
            }
        }
        private bool IsBufferAllBlack(byte[] pixels, int width, int height)
        {
            int stride = width * 4;
            int[] sampleY = { height / 2, 35, height - 40 };
            int[] sampleX = { width / 2, width - 60, width - 60 };
            for (int i = 0; i < 3; i++)
            {
                int idx = sampleY[i] * stride + sampleX[i] * 4;
                if (idx >= 0 && idx + 2 < pixels.Length)
                {
                    if (pixels[idx] > 0 || pixels[idx + 1] > 0 || pixels[idx + 2] > 0)
                        return false;
                }
            }
            return true;
        }
        private int ScanHpInWindowBuffer(byte[] pixels, int stride, int areaX, int areaY, int areaW, int areaH, double dpiScale)
        {
            int vertCheckOffset = Math.Max(9, (int)(11 * dpiScale));
            int endY = areaY + areaH - 2;
            int endX = areaX + areaW - 10;

            for (int y = areaY + vertCheckOffset; y < endY; y++)
            {
                int rowOffset = y * stride;
                int topRowOffset = (y - vertCheckOffset) * stride;

                // Начинаем с areaX + 2, чтобы всегда можно было проверить 1-2 пикселя левее (рамку HUD)
                for (int x = areaX + 2; x < endX; x++)
                {
                    int idx = rowOffset + x * 4;
                    byte b = pixels[idx];
                    byte g = pixels[idx + 1];
                    byte r = pixels[idx + 2];

                    // Проверяем, есть ли тёмная рамка HUD слева (на 1 или 2 пикселя левее, учитывая anti-aliasing)
                    bool hasDarkFrameLeft = IsDarkHudBorder(pixels, rowOffset + (x - 1) * 4) ||
                                            IsDarkHudBorder(pixels, rowOffset + (x - 2) * 4);

                    if (!hasDarkFrameLeft) continue;

                    int idxAbove = topRowOffset + x * 4;
                    byte bTop = pixels[idxAbove];
                    byte gTop = pixels[idxAbove + 1];
                    byte rTop = pixels[idxAbove + 2];

                    // 1. КРАСНЫЙ (критически мало HP): тёмная рамка слева + 3 красных пикселя подряд
                    if (IsRedHpInterval(r, g, b) && !IsRedHpInterval(rTop, gTop, bTop))
                    {
                        bool all3Red = true;
                        for (int k = 1; k < 3; k++)
                        {
                            int idxK = rowOffset + (x + k) * 4;
                            if (!IsRedHpInterval(pixels[idxK + 2], pixels[idxK + 1], pixels[idxK]))
                            {
                                all3Red = false;
                                break;
                            }
                        }
                        if (all3Red) return 2;
                    }

                    // 2. ЖЁЛТЫЙ (получение урона): тёмная рамка слева + 6 жёлтых пикселей подряд
                    if (IsYellowHpInterval(r, g, b) && !IsYellowHpInterval(rTop, gTop, bTop))
                    {
                        bool all6Yellow = true;
                        for (int k = 1; k < 6; k++)
                        {
                            int idxK = rowOffset + (x + k) * 4;
                            if (!IsYellowHpInterval(pixels[idxK + 2], pixels[idxK + 1], pixels[idxK]))
                            {
                                all6Yellow = false;
                                break;
                            }
                        }
                        if (all6Yellow) return 1;
                    }
                }
            }
            return 0;
        }

        private bool IsDarkHudBorder(byte[] pixels, int idx)
        {
            byte b = pixels[idx];
            byte g = pixels[idx + 1];
            byte r = pixels[idx + 2];

            // Тёмный или полупрозрачный серый контур капсулы HP (отсекает жёлтые стены и солнце)
            return r <= 115 && g <= 115 && b <= 115 &&
                   Math.Abs(r - g) <= 25 && Math.Abs(r - b) <= 25;
        }


        // Ярко-красная «капля» низкого HP (R > 205 — легко отделяется от тёмно-красной стены за спиной, где R ~ 110)
        private bool IsRedHpInterval(byte r, byte g, byte b)
        {
            return (r >= 205 && r <= 255) &&
                   (g >= 0 && g <= 75) &&
                   (b >= 0 && b <= 65) &&
                   (r - g) > 140;
        }

        private bool IsYellowHpInterval(byte r, byte g, byte b)
        {
            return (r >= 150 && r <= 255) &&
                   (g >= 120 && g <= 255) &&
                   (b >= 0 && b <= 115) &&
                   (r - b) > 85 &&
                   (g - b) > 65;
        }

        private bool CheckBottomRightHudInBuffer(byte[] pixels, int stride, int areaX, int areaY, int areaW, int areaH)
        {
            int hudMarkers = 0;
            int endY = areaY + areaH;
            int endX = areaX + areaW;
            for (int y = areaY; y < endY; y += 2)
            {
                int rowOffset = y * stride;
                for (int x = areaX; x < endX; x += 2)
                {
                    int idx = rowOffset + x * 4;
                    byte b = pixels[idx];
                    byte g = pixels[idx + 1];
                    byte r = pixels[idx + 2];
                    if ((r > 195 && g >= 125 && b < 140 && (r - b) > 95) ||
                    (b > 200 && g > 130 && r < 95 && (b - r) > 115))
                    {
                        hudMarkers++;
                        if (hudMarkers >= 10) return true;
                    }
                }
            }
            return false;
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
