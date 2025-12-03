using System.Text.RegularExpressions;

namespace AOC2023.Day2
{
    internal class Day2(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 2;
        public override string Title => "Cube Conundrum";

        private readonly Dictionary<string, int> cubeAmounts = new()
        {
            { "red", 12 },
            { "green", 13 },
            { "blue", 14 }
        };
        private readonly Regex gamePtn = new(@"^Game (\d+): (.+)$");
        private readonly Regex cubePtn = new(@"\b(\d+) (red|blue|green)\b");

        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");

            // Part 1: Calculate sum of numbers of possible games
            int possibleSum = 0;
            // Part 2: Sum the products of minimum possible numbers of cubes
            int powerSum = 0;

            foreach (string line in ReadLines(inputPath)) {
                Match game = gamePtn.Match(line);
                int gameNumber = int.Parse(game.Groups[1].Value);
                var grabs = game.Groups[2].Value.Split(';');

                bool possibleGame = true;
                Dictionary<string, int> minCubeAmounts = new() {
                    { "red", 0 }, { "green", 0 }, { "blue", 0 }
                };

                foreach (string grab in grabs)
                {
                    foreach (Match match in cubePtn.Matches(grab))
                    {
                        int numCubes = int.Parse(match.Groups[1].Value);
                        string color = match.Groups[2].Value;

                        if (numCubes > cubeAmounts[color])
                        {
                            // Too many cubes grabbed; impossible game
                            possibleGame = false;
                        }

                        minCubeAmounts[color] = Math.Max(minCubeAmounts[color], numCubes);
                    }
                }

                // Add to the sum of possible game numbers
                if (possibleGame)
                {
                    possibleSum += gameNumber;
                }

                // Calculate game power by multiplying minimum numbers of cubes
                powerSum += minCubeAmounts.Values.Aggregate(1,
                    (product, x) => product * x);
            }

            writer.WriteLine($"Sum of possible games: {possibleSum}");
            writer.WriteLine($"Sum of powers: {powerSum}");
        }
    }
}
