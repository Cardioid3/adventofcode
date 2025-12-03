namespace AOC2023.Day9
{
    internal class Day9(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 9;
        public override string Title => "Mirage Maintenance";

        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");

            // Part 1: extrapolate each sequence & sum the new values
            int exEndSum = 0;
            // Part 1: extrapolate each sequence backwards & sum the new values
            int exStartSum = 0;
            foreach (string line in ReadLines(inputPath))
            {
                var nums = line.Split(' ').Select(int.Parse);
                (int exValStart, int exValEnd) = nums.Extrapolate();
                exStartSum += exValStart;
                exEndSum += exValEnd;
                writer.WriteLine($"{exValStart} | {Helpers.PrintSeq(nums)} | {exValEnd}");
            }
            writer.WriteLine();
            writer.WriteLine($"Sum of extrapolated end values: {exEndSum}");
            writer.WriteLine($"Sum of extrapolated beginning values: {exStartSum}");
        }
    }

    internal static class Helpers
    {
        public static IEnumerable<int> Diff(this IEnumerable<int> arr)
        {
            int? last = null;
            foreach (int x in arr)
            {
                if (last.HasValue)
                {
                    yield return x - last.Value;
                }
                last = x;
            }
        }

        public static (int, int) Extrapolate(this IEnumerable<int> arr)
        {
            if (arr.All(x => x == 0))
            {
                return (0, 0);
            }
            (int exDiffStart, int exDiffEnd) = Extrapolate(arr.Diff());
            return (arr.First() - exDiffStart, arr.Last() + exDiffEnd);
        }

        public static string PrintSeq(IEnumerable<int> arr)
        {
            var count = arr.Count();
            if (count <= 6)
            {
                return string.Join(' ', arr);
            }
            // Long sequence: print first and last 3
            return string.Format("{0} ... {1}",
                string.Join(' ', arr.Take(3)),
                string.Join(' ', arr.Skip(count - 3)));
        }
    }
}
