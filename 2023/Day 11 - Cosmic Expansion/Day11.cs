namespace AOC2023.Day11
{
    internal class Day11(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 11;
        public override string Title => "Cosmic Expansion";

        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");

            // Total distance between every pair of galaxies
            // Part 1: each empty row or column counts for 1 more
            long expansion1 = 1;
            long totalDistance1 = 0;
            // Part 2: each empty row or column counts for 1,000,000
            long expansion2 = 999_999;
            long totalDistance2 = 0;

            List<Galaxy> galaxies = new();
            Dictionary<long, List<Galaxy>> galaxiesByColumn = new();

            // Stretch rows while iterating through files; account for column stretching later
            long y1 = 0;
            long y2 = 0;
            long x;
            long maxX = 0;
            foreach (string line in ReadLines(inputPath))
            {
                // Search row for galaxies
                x = 0;
                long rowGalaxies = 0;
                foreach (char c in line)
                {
                    if (c == '#')
                    {
                        Galaxy galaxy = new(x, y1, y2);

                        // Calculate distance to earlier galaxies
                        foreach (Galaxy other in galaxies)
                        {
                            totalDistance1 += galaxy.Distance1(other);
                            totalDistance2 += galaxy.Distance2(other);
                        }

                        // Add to list
                        galaxies.Add(galaxy);
                        if (!galaxiesByColumn.ContainsKey(x))
                        {
                            galaxiesByColumn[x] = new();
                        }
                        galaxiesByColumn[x].Add(galaxy);
                        rowGalaxies++;
                    }
                    x++;
                }
                if (rowGalaxies == 0)
                {
                    // Empty row; expand space
                    y1 += expansion1;
                    y2 += expansion2;
                }
                maxX = Math.Max(maxX, x);
                y1++;
                y2++;
            }

            writer.WriteLine($"{galaxies.Count} galaxies found");

            // Check for empty columns & calculate extra distance
            // Keep track of number of galaxies on each side of the current column
            long numLeftGalaxies = 0;
            long numRightGalaxies = galaxies.Count;
            for (x = 0; x < maxX; x++)
            {
                if (galaxiesByColumn.TryGetValue(x, out var colGalaxies))
                {
                    numLeftGalaxies += colGalaxies.Count;
                    numRightGalaxies -= colGalaxies.Count;
                }
                else
                {
                    // Empty column; all distances between galaxies on different sides increase
                    long numPairs = numLeftGalaxies * numRightGalaxies;
                    totalDistance1 += numPairs * expansion1;
                    totalDistance2 += numPairs * expansion2;
                }
            }

            writer.WriteLine($"Total pairwise distance with expansion factor 2: {totalDistance1}");
            writer.WriteLine($"Total pairwise distance with expansion factor 1,000,000: {totalDistance2}");
        }
    }

    internal readonly struct Galaxy(long x, long y1, long y2)
    {
        readonly long X = x;
        readonly long Y1 = y1;
        readonly long Y2 = y2;

        public readonly long Distance1(Galaxy other)
        {
            return Math.Abs(Y1 - other.Y1) + Math.Abs(X - other.X);
        }

        public readonly long Distance2(Galaxy other)
        {
            return Math.Abs(Y2 - other.Y2) + Math.Abs(X - other.X);
        }
    }
}
