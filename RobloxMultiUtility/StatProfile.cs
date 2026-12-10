namespace RobloxMultiUtility
{
    public class StatProfile
    {
        private string _name = "Fist";
        private string _current = "30B";
        private string _target = "100B";
        private string _gain = "8.335M";
        private double _fixedInterval = 0.71;
        private double _totalFarmedAmount = 0.0;

        public string Name { get => _name; set => _name = value; }
        public string Current { get => _current; set => _current = value; }
        public string Target { get => _target; set => _target = value; }
        public string Gain { get => _gain; set => _gain = value; }
        public double FixedInterval { get => _fixedInterval; set => _fixedInterval = value; }
        public double TotalFarmedAmount { get => _totalFarmedAmount; set => _totalFarmedAmount = value; }

        public StatProfile()
        {
        }

        public StatProfile(string name, string current, string target, string gain, double fixedInterval)
        {
            _name = name;
            _current = current;
            _target = target;
            _gain = gain;
            _fixedInterval = fixedInterval;
        }
    }
}
