using System.Collections;

namespace AOC2023.Day21.V0
{
    internal class Day21(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 21;
        public override int? Version => 0;
        public override string Title => "Step Counter";

        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");

            // Parse grid
            Garden garden = new();
            foreach (string line in ReadLines(inputPath))
            {
                garden.AddRow(line);
            }

            // Part 1: number of spaces a distance of 64 away from starting space
            for (int i = 0; i < 64; i++)
            {
                long numPositions = garden.Move();
                writer.WriteLine($"Possible positions after move {i}: {numPositions}");
            }
            //garden.Print(writer);
        }
    }

    internal class Garden
    {
        public List<BitArray> Plots = new(); // true for accessible spaces
        public List<BitArray> Position = new(); // true for the starting space
        public int Height => Plots.Count;

        public void AddRow(string line)
        {
            Plots.Add(new BitArray(line.Select(c => c != '#').ToArray()));
            Position.Add(new BitArray(line.Select(c => c == 'S').ToArray()));
        }

        public long Move()
        {
            BitArray? prevRowPlots = null;
            BitArray? prevRowOldPosition = null;
            BitArray? prevRowNewPosition = null;
            for (int i = 0; i < Height; i++)
            {
                BitArray plots = Plots[i];
                BitArray oldPosition = Position[i];
                BitArray newPosition = oldPosition;

                // No need to do anything on adjacent empty rows
                bool any = oldPosition.HasAnySet();
                bool prevRowAny = prevRowOldPosition != null && prevRowOldPosition.HasAnySet();
                if (any || prevRowAny)
                {
                    newPosition = (BitArray)oldPosition.Clone();
                    // Move up into previous row
                    if (any && i > 0)
                    {
                        prevRowNewPosition!.Or(oldPosition);
                        prevRowNewPosition!.And(prevRowPlots!);
                    }
                    // Move left & right
                    if (any)
                    {
                        newPosition.LeftShift(1);
                        BitArray right = ((BitArray)oldPosition.Clone()).RightShift(1);
                        newPosition.Or(right);
                    }
                    // Move down from previous row
                    if (prevRowAny)
                    {
                        newPosition.Or(prevRowOldPosition!);
                    }
                    // Remove invalid positions
                    newPosition.And(plots);

                    Position[i] = newPosition;
                }

                prevRowPlots = plots;
                prevRowOldPosition = oldPosition;
                prevRowNewPosition = newPosition;
            }

            // Count new positions
            return Position.Select(pos => (long)pos.Cast<bool>().Count(b => b)).Sum();
        }

        public void Print(TextWriter writer)
        {
            foreach ((BitArray plotRow, BitArray posRow) in Plots.Zip(Position))
            {
                writer.WriteLine(new string(
                    plotRow.Cast<bool>().Zip(posRow.Cast<bool>())
                    .Select(pp => pp.Item2 ? 'o' : pp.Item1 ? '.' : '#')
                    .ToArray()
                ));
            }
        }
    }
}
