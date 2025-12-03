namespace AOC2023.Forms
{
    internal class DayListItem(DayBase day, bool visible = true)
    {
        public readonly DayBase Day = day;
        public readonly int Index = _nextIndex++;
        public bool Visible = visible;
        public bool Running = false;

        private static int _nextIndex = 0;

        public override string ToString() {
            string running = Running ? "* " : "";
            string version = Day.Version.HasValue
                ? $" (V{Day.Version})" : "";
            return $"{running}Day {Day.DayNumber}{version} - {Day.Title}";
        }
    }
}
