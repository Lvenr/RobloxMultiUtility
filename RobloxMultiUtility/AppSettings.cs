using System.Collections.Generic;

namespace RobloxMultiUtility
{
    public class AppSettings
    {
        private int _humanizeMs = 15; // По умолчанию 15 мс (разброс 0..15 мс)
        public int HumanizeMs { get => _humanizeMs; set => _humanizeMs = value; }
        private int _activeStat = 0;
        private int _lang = 1; // 1 = English по умолчанию
        private int _themeMode = 0;
        private bool _isTopMost = false;
        private int _alphaPercent = 100;
        private bool _autoUpdateStat = true;
        private bool _isRgbMode = false;
        private byte _accentR = 109;
        private byte _accentG = 12;
        private byte _accentB = 173;
        private int _afkIntervalSec = 60;
        private int _afkMode = 0;
        private int[] _laneX = new int[] { 740, 870, 1000, 1130 };
        private int _hitLineY = 820;
        private int _scanOffsetY = 55;
        private string _customSoundPath = "";
        private long _totalFarmedSeconds = 0;
        private double _totalFarmedTokens = 0.0;
        private List<StatProfile> _profiles = new List<StatProfile>();

        public int ActiveStat { get => _activeStat; set => _activeStat = value; }
        public int Lang { get => _lang; set => _lang = value; }
        public int ThemeMode { get => _themeMode; set => _themeMode = value; }
        public bool IsTopMost { get => _isTopMost; set => _isTopMost = value; }
        public int AlphaPercent { get => _alphaPercent; set => _alphaPercent = value; }
        public bool AutoUpdateStat { get => _autoUpdateStat; set => _autoUpdateStat = value; }
        public bool IsRgbMode { get => _isRgbMode; set => _isRgbMode = value; }
        public byte AccentR { get => _accentR; set => _accentR = value; }
        public byte AccentG { get => _accentG; set => _accentG = value; }
        public byte AccentB { get => _accentB; set => _accentB = value; }
        public int AfkIntervalSec { get => _afkIntervalSec; set => _afkIntervalSec = value; }
        public int AfkMode { get => _afkMode; set => _afkMode = value; }
        public int[] LaneX { get => _laneX; set => _laneX = value; }
        public int HitLineY { get => _hitLineY; set => _hitLineY = value; }
        public int ScanOffsetY { get => _scanOffsetY; set => _scanOffsetY = value; }
        public string CustomSoundPath { get => _customSoundPath; set => _customSoundPath = value; }
        public long TotalFarmedSeconds { get => _totalFarmedSeconds; set => _totalFarmedSeconds = value; }
        public double TotalFarmedTokens { get => _totalFarmedTokens; set => _totalFarmedTokens = value; }
        public List<StatProfile> Profiles { get => _profiles; set => _profiles = value; }

        public AppSettings()
        {
            _profiles = new List<StatProfile>
            {
                new StatProfile("Fist", "30B", "100B", "8.335M", 0.71),
                new StatProfile("Strength (Body)", "10B", "50B", "4.2M", 1.27),
                new StatProfile("Psychic", "5B", "25B", "2.5M", 1.51),
                new StatProfile("Speed", "100M", "1B", "500K", 1.55),
                new StatProfile("Jump", "100M", "1B", "500K", 1.03)
            };
        }

    }
}
