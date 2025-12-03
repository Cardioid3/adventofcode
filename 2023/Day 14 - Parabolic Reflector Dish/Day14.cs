using System.Collections.Immutable;
using System.Text;

namespace AOC2023.Day14
{
    internal class Day14(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 14;
        public override string Title => "Parabolic Reflector Dish";

        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");

            // Part 1: Total load (sum of positions of O rocks from the bottom)
            long load = 0;

            // Keep track of y positions of the last rock in each column
            // (y=0 being the row above the grid)
            List<int> colRocks = new();
            int y = 1;
            long numRoundRocks = 0;
            Grid grid = new();
            foreach (string line in ReadLines(inputPath))
            {
                grid.AddRow(line);
                // Initialize missing columns
                if (colRocks.Count < line.Length)
                {
                    colRocks.AddRange(Enumerable.Repeat(y - 1,
                        line.Length - colRocks.Count));
                }

                int x = 0;
                foreach (char c in line)
                {
                    if (c == '#')
                    {
                        // Square rock will block rocks below
                        colRocks[x] = y;
                    } else if (c == 'O')
                    {
                        // Round rock will roll to the rock above,
                        // and block the next
                        int newPos = ++colRocks[x];
                        // Add load
                        load += newPos;
                        numRoundRocks++;
                    }
                    x++;
                }
                y++;

                if (token.IsCancellationRequested) { return; }
            }

            // Load is counted by distance to the bottom;
            // flip Y coordinates for all (round) rocks
            load = numRoundRocks * y - load;

            writer.WriteLine($"Total load: {load}");
            writer.WriteLine();

            if (token.IsCancellationRequested) { return; }

            // Part 2: total load after rolling in all four directions 1B times
            long numCycles = 1_000_000_000L;
            List<EqArray<bool>> hashes = new();
            bool loopFound = false;
            for (long cy = 0; cy < numCycles; cy++)
            {
                if (cy % 50 == 0)
                {
                    writer.WriteLine($"Cycle {cy}...");
                }

                for (int i = 0; i < 4; i++)
                {
                    grid.Roll();
                    //writer.WriteLine($"Cycle {cy} roll {i}:");
                    //grid.Print(writer, i + 1);
                }

                if (token.IsCancellationRequested) { return; };

                // Check if grid state has been encountered before
                if (!loopFound)
                {
                    var hash = grid.GetHash();
                    int found = hashes.LastIndexOf(hash);
                    if (found == -1)
                    {
                        hashes.Add(hash);
                        continue;
                    }

                    // Loop found; skip to the last loop before numCycles
                    loopFound = true;
                    long loopLength = cy - found;
                    long skipLoops = (numCycles - cy) / loopLength;
                    cy += loopLength * skipLoops;

                    writer.WriteLine($"Loop of length {loopLength} found starting at {found}");
                }
            }

            writer.WriteLine($"Total load after {numCycles} cycles: {grid.GetLoad()}");
        }
    }

    // Why is it such a hassle to compare arrays by value in search methods?
    internal class EqArray<T>(IEnumerable<T> array) : IEquatable<EqArray<T>>
    {
        public IEnumerable<T> Array = array;
        public bool Equals(EqArray<T>? other) => other != null && Enumerable.SequenceEqual(Array, other.Array);
    }

    // For Part 2
    internal class Grid
    {
        public List<string> Rows { get; private set; } = new();
        public int Height { get; private set; } = 0;
        public int Width { get; private set; } = 0;

        public void AddRow(string row)
        {
            Rows.Add(row);
            Height++;
            Width = Math.Max(Width, row.Length);
        }

        public void Roll()
        {
            // Build the new grid column by column;
            // number rows normally this time
            List<string> newColumns = new(Enumerable.Repeat("", Width));
            int y = 0;
            foreach (string row in Rows)
            {
                int x = 0;
                foreach (char c in row)
                {
                    if (c == '#')
                    {
                        // Fill column up to the current Y with '.'s
                        if (newColumns[x].Length < y)
                        {
                            newColumns[x] += new string('.', y - newColumns[x].Length);
                        }
                        newColumns[x] += c;
                    }
                    else if (c == 'O')
                    {
                        // Place the rock after the current last rock in the column
                        newColumns[x] += c;
                    }
                    x++;
                }
                y++;
            }

            // Pad and flip the columns and make them the new rows;
            // this rotates the grid CW in order to cycle through
            // rolling north, west, south and east
            Rows = newColumns.Select(s => Helpers.ReverseString(s).PadLeft(y, '.'))
                .ToList();
            (Width, Height) = (Height, Width);
        }

        public long GetLoad()
        {
            // Sum of Y positions of 'O's from the bottom
            // Assume the grid is right side up
            long load = 0;
            long y = Height;
            foreach (string row in Rows)
            {
                load += y * row.Count(c => c == 'O');
                y--;
            }
            return load;
        }

        public EqArray<bool> GetHash()
        {
            // Make a bit array of the positions of 'O's
            // There's probably more memory-efficient options
            // than an array of 10,000 bools, but it works
            bool[] barr = new bool[Height * Width];
            int i = 0;
            foreach (string row in Rows)
            {
                Array.Copy(row.Select(c => c == 'O').ToArray(), 0,
                    barr, i, Width);
                i += Width;
            }
            return new EqArray<bool>(barr.ToImmutableArray());
        }

        public void Print(TextWriter writer, int rotation = 0)
        {
            IEnumerable<string> rows = Rows;

            // Rotate the grid CCW so it appears right side up
            switch (rotation % 4)
            {
                case 1:
                    rows = Helpers.Transpose(rows).Reverse();
                    break;
                case 2:
                    rows = rows.Select(Helpers.ReverseString).Reverse();
                    break;
                case 3:
                    rows = Helpers.Transpose(rows.Reverse());
                    break;
            }

            foreach (string row in rows)
            {
                writer.WriteLine(row);
            }
            writer.WriteLine();
        }
    }

    internal static class Helpers
    {
        private class ActiveEnumerator(string s)
        {
            // Keep track of whether an enumerated string has values left
            public bool Active = true;
            public CharEnumerator Enum = s.GetEnumerator();
        }

        public static string ReverseString(string s)
        {
            return new string(s.Reverse().ToArray());
        }

        public static IEnumerable<string> Transpose(IEnumerable<string> arr)
        {
            // Flip rows and columns (only used for printing)
            List<ActiveEnumerator> itRows =
                arr.Select(s => new ActiveEnumerator(s)).ToList();
            int activeRows = arr.Count();
            while (true)
            {
                StringBuilder sb = new();
                foreach (var it in itRows)
                {
                    // Get next item, or pad with '.' if exhausted
                    if (it.Active && !it.Enum.MoveNext())
                    {
                        it.Active = false;
                        activeRows--;
                    }
                    sb.Append(it.Active ? it.Enum.Current : '.');
                }
                // Break if all rows are exhausted
                if (activeRows == 0)
                {
                    yield break;
                }
                yield return sb.ToString();
            }
        }
    }
}