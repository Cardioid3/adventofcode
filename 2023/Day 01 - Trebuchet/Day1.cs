using System.Text.RegularExpressions;

namespace AOC2023.Day1
{
    internal class Day1(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 1;
        public override string Title => "Trebuchet?!";

        private readonly Dictionary<string, int> spelledDigits = new()
        {
            { "one", 1 },
            { "two", 2 },
            { "three", 3 },
            { "four", 4 },
            { "five", 5 },
            { "six", 6 },
            { "seven", 7 },
            { "eight", 8 },
            { "nine", 9 },
        };

        private int ParseDigit(Match match)
        {
            if (spelledDigits.TryGetValue(match.Value, out int value))
            {
                return value;
            }
            return int.Parse(match.Value);
        }
        
        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");

            // [0-9]|one|two|three|...
            string numberPtn = "[0-9]|" + string.Join('|', spelledDigits.Keys);
            Regex firstNumberPtn = new(numberPtn);
            Regex lastNumberPtn = new(numberPtn, RegexOptions.RightToLeft);

            int valueSum1 = 0;
            int valueSum2 = 0;
            int numRead = 0;
            foreach (string line in ReadLines(inputPath))
            {
                if (numRead % 100 == 0)
                {
                    writer.WriteLine($"Parsing line {numRead}...");
                }

                // Part 1: Find the first and last characters that are digits
                char firstDigit1 = line.First(char.IsAsciiDigit);
                char lastDigit1 = line.Last(char.IsAsciiDigit);
                // Concatenate the two digits and add to the sum
                valueSum1 += 10 * (firstDigit1 - '0') + (lastDigit1 - '0');

                // Part 2: Include spelled-out digits
                int firstDigit2 = ParseDigit(firstNumberPtn.Match(line));
                int lastDigit2 = ParseDigit(lastNumberPtn.Match(line));
                valueSum2 += 10 * firstDigit2 + lastDigit2;

                numRead++;
            }

            writer.WriteLine();
            writer.WriteLine($"Total calibration value: {valueSum1}");
            writer.WriteLine($"Total calibration value including spelled-out digits: {valueSum2}");
        }
    }
}
