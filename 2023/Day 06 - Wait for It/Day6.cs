namespace AOC2023.Day6
{
    internal class Day6(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 6;
        public override string Title => "Wait for It";

        private readonly string timeHeader = "Time:";
        private readonly string distHeader = "Distance:";

        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");

            var lines = ReadLines(inputPath);
            string timeLine = lines.Where(l => l.StartsWith(timeHeader)).First().Substring(timeHeader.Length);
            string distLine = lines.Where(l => l.StartsWith(distHeader)).First().Substring(distHeader.Length);

            var times = timeLine.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(int.Parse);
            var distances = distLine.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(int.Parse);

            // Part 1: find and multiply the number of ways to win each race
            int race = 1;
            long winsProduct = 1;
            foreach ((int time, int recordDist) in times.Zip(distances)) {
                long numWins = WaysToWinRace(time, recordDist);
                winsProduct *= numWins;

                writer.WriteLine($"Race {race} - time {time}, record {recordDist}, ways to win: {numWins}");
                race++;
            }
            writer.WriteLine();
            writer.WriteLine($"Product of ways to win races: {winsProduct}");

            // Part 2: find number of ways to win the big race
            long time2 = long.Parse(timeLine.Replace(" ", ""));
            long distance2 = long.Parse(distLine.Replace(" ", ""));
            long numWins2 = WaysToWinRace(time2, distance2);

            writer.WriteLine();
            writer.WriteLine($"Ways to win big race: {numWins2}");
        }

        private static long WaysToWinRace(long time, long record)
        {
            // Boat distance with respect to button hold time (x) is
            //   d(x) = x*(time-x) = -x^2 + time*x
            // Number of ways to win = integer solutions of d(x) > record

            // Find determinant of quadratic equation d(x) - record = 0
            long det = time * time - 4 * record;
            if (det > 0)
            {
                // Distance of the two solutions from the extremum x = time/2
                double peakDist = Math.Sqrt(det) / 2;
                // Winning options must lie between solutions of the equation;
                // the number of integers between solutions depends on whether
                // the extremum is at an integer x (i.e., the parity of time)
                if (time % 2 == 0)
                {
                    return 2 * ((long)Math.Ceiling(peakDist) - 1) + 1;
                }
                else
                {
                    return 2 * ((long)Math.Ceiling(peakDist + 0.5) - 1);
                }
            }
            // No or only one solution; no way to beat record
            return 0;
        }
    }
}
