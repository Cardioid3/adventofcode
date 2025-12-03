using System.Collections;
using System.Diagnostics;

namespace AOC2023.Day21
{
    internal class Day21(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 21;
        public override string Title => "Step Counter";

        private void Assert(bool condition, string message)
        {
            if (!condition)
                throw new Exception($"Assertion failed: {message}");
                //writer.WriteLine($"Assertion failed: {message}");
        }

        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");

            // Parse grid
            // Assertions of the data that are useful for Part 2: there are no rocks (#) on
            // the perimeter of the garden, nor in the row and column of the starting point
            // (Note that this isn't true for the example input!)
            Garden garden = new();
            int y = 0;
            int startY = -1;
            int startX = -1;
            foreach (string line in ReadLines(inputPath))
            {
                Assert(line[0] != '#' && line.Last() != '#', "no rocks on perimeter");
                garden.AddRow(line);

                // Find starting point
                int sPos = line.IndexOf('S');
                if (sPos >= 0)
                {
                    if (startX >= 0)
                        throw new Exception("Multiple start positions found in garden");
                    Assert(!line.Any(c => c == '#'), "no rocks in starting row");
                    startY = y;
                    startX = sPos;
                }
                y++;
            }
            if (startX < 0)
                throw new Exception("No start position found in garden");
            Assert(garden.Plots[0].HasAllSet() && garden.Plots.Last().HasAllSet(), "no rocks on perimeter");
            Assert(garden.Plots.All(r => r[startX]), "no rocks in starting column");

            // Find distances from starting point
            DistanceMap distMap = new(garden, startY, startX);
            //distMap.Print(writer);

            // Part 1: number of spaces a distance of 64 away from starting space
            int numSteps = 64;
            long numPositions = distMap.SpacesAtDistance(numSteps);
            writer.WriteLine($"Possible positions after {numSteps} steps: {numPositions}");
            writer.WriteLine();

            if (token.IsCancellationRequested) return;

            // Part 2: number of spaces a bigger distance away on infinitely repeating grid
            numSteps = 26501365;
            numPositions = distMap.SpacesAtDistance(numSteps);

            // Add reachable spaces on copies of garden in all 8 directions
            foreach ((int dy, int dx) in Neighbours.Orthogonal)
            {
                writer.WriteLine($"Checking copies in direction ({dy},{dx})...");
                numPositions += AddCopies(garden, distMap, numSteps, dy, dx);
                if (token.IsCancellationRequested) return;
            }

            foreach ((int dy, int dx) in Neighbours.Diagonal)
            {
                writer.WriteLine($"Checking copies in direction ({dy},{dx})...");
                numPositions += AddCopies(garden, distMap, numSteps, dy, dx);
                if (token.IsCancellationRequested) return;
            }

            writer.WriteLine($"Possible positions after {numSteps} steps: {numPositions}");
        }

        private static long AddCopies(Garden garden, DistanceMap distFromStart, int numSteps, int dy, int dx)
        {
            int startY = distFromStart.StartY;
            int startX = distFromStart.StartX;

            // Find the furthest point on the garden perimeter in the given direction
            int edgeY = dy switch
            {
                -1 => 0,
                0 => startY,
                1 => garden.Height - 1,
                _ => throw new Exception("Invalid y step")
            };
            int edgeX = dx switch
            {
                -1 => 0,
                0 => startX,
                1 => garden.Width - 1,
                _ => throw new Exception("Invalid x step")
            };

            // Because all spaces on the garden perimeter and central lines are asserted
            // to be free of rocks, all spaces on the perimeter of any garden copy must
            // be able to be reached from the start point in the minimum number of steps
            // (their Manhattan distance) by traversing just these lines.
            Debug.Assert(distFromStart.Distances[edgeY][edgeX]
                == Math.Abs(edgeY - startY) + Math.Abs(edgeX - startX));

            // Move to the adjacent edge point on the next copy of the garden
            // (offset (dy,dx)), and calculate distance map from that point.
            // This new distance map applies to all garden copies in this direction.
            numSteps -= distFromStart.Distances[edgeY][edgeX] + Math.Abs(dy) + Math.Abs(dx);
            int nextStartY = dy == 0 ? startY : garden.Height - 1 - edgeY;
            int nextStartX = dx == 0 ? startX : garden.Width - 1 - edgeX;
            DistanceMap distFromEdge = new(garden, nextStartY, nextStartX);

            // Distance from each garden to the next along direction
            int gardenDistY = Math.Abs(dy) * garden.Height;
            int gardenDistX = Math.Abs(dx) * garden.Width;
            int gardenDistXY = gardenDistY + gardenDistX;
            Debug.Assert(distFromEdge.Distances[edgeY][edgeX]
                == Math.Max(gardenDistY - 1, 0) + Math.Max(gardenDistX - 1, 0));

            // Count spaces on gardens along orthogonal or 45-degree diagonal lines
            // (multiples of (dy, dx))
            long numSpaces = AddCopiesAlongLine(distFromEdge, numSteps, gardenDistXY);

            // If diagonal, add in-between wedges of gardens line by line
            if (dy * dx != 0)
            {
                // Garden offsets with abs(y) > abs(x)
                // Start at (2dy, dx), (3dy, 2dx), etc., and move vertically from each
                int stepsRemaining = numSteps - gardenDistY;
                while (stepsRemaining >= 0)
                {
                    numSpaces += AddCopiesAlongLine(distFromEdge, stepsRemaining, gardenDistY);
                    stepsRemaining -= gardenDistXY;
                }
                // Garden offsets with abs(x) > abs(y)
                // Start at (dy, 2dx), (2dy, 3dx), etc., and move horizontally from each
                stepsRemaining = numSteps - gardenDistX;
                while (stepsRemaining >= 0)
                {
                    numSpaces += AddCopiesAlongLine(distFromEdge, stepsRemaining, gardenDistX);
                    stepsRemaining -= gardenDistXY;
                }
            }

            return numSpaces;
        }

        private static long AddCopiesAlongLine(DistanceMap distMap, int numSteps, int gardenDist)
        {
            long numSpaces = 0;

            // Count garden copies for which all spaces can be reached
            int fullGardens = Math.Max(0,
                (int)Math.Floor((float)(numSteps - distMap.MaxDistance) / gardenDist) + 1);
            if (fullGardens > 0)
            {
                if ((gardenDist & 1) == 0)
                {
                    // Same parity for all gardens
                    numSpaces += fullGardens * distMap.TotalSpacesByParity[numSteps & 1];
                }
                else
                {
                    // Alternating parity
                    var numSameParity = (long)Math.Ceiling((float)fullGardens / 2);
                    numSpaces += numSameParity * distMap.TotalSpacesByParity[numSteps & 1]
                        + (fullGardens - numSameParity) * distMap.TotalSpacesByParity[1 - (numSteps & 1)];
                }
            }

            // Count spaces on further gardens that can be reached
            int gardenOffset = fullGardens * gardenDist;
            while (gardenOffset <= numSteps)
            {
                numSpaces += distMap.SpacesAtDistance(numSteps - gardenOffset);
                gardenOffset += gardenDist;
            }
            return numSpaces;
        }
    }

    internal static class Neighbours
    {
        public static readonly List<(int, int)> Orthogonal =
            [(-1, 0), (0, -1), (0, 1), (1, 0)];
        public static readonly List<(int, int)> Diagonal =
            [(-1, -1), (-1, 1), (1, -1), (1, 1)];
    }

    internal class Garden
    {
        // Bitmap of accessible spaces (non-rocks)
        public List<BitArray> Plots = [];
        public int Height => Plots.Count;
        public int Width = 0;

        public void AddRow(string line)
        {
            if (Width > 0 && Width != line.Length)
                throw new Exception("Inconsistent line width");
            Plots.Add(new BitArray(line.Select(c => c != '#').ToArray()));
            Width = line.Length;
        }
    }

    internal class DistanceMap
    {
        public List<List<int>> Distances;
        public readonly int StartY;
        public readonly int StartX;
        public int MaxDistance { get; private set; }
        public long[] TotalSpacesByParity { get; private set; }
            = new long[2];

        public DistanceMap(Garden garden, int startY, int startX)
        {
            Distances = new(garden.Height);
            for (int i = 0; i < garden.Height; i++)
            {
                Distances.Add(new(Enumerable.Repeat(int.MaxValue, garden.Width)));
            }
            StartY = startY;
            StartX = startX;
            CalculateDistances(garden);
        }

        public void Print(TextWriter writer)
        {
            Distances.ForEach(ds => writer.WriteLine(string.Join(' ',
                ds.Select(d => (d == int.MaxValue ? "#" : d.ToString()).PadLeft(2)))));
        }

        public long SpacesAtDistance(int distance)
        {
            // Since the elf can go back and forth, spaces that can be
            // reached in 'n' steps are those with a shortest distance
            // that is at most 'n' and has the same parity
            int parity = distance & 1;
            return Distances.Select(row =>
                (long)row.Count(d => d <= distance && (d & 1) == parity)
                ).Sum();
        }

        private void CalculateDistances(Garden garden)
        {
            int dist = 0;
            HashSet<(int, int)> currentPlots = [(StartY, StartX)];
            while (currentPlots.Count > 0)
            {
                HashSet<(int, int)> nextPlots = [];
                foreach ((int y, int x) in currentPlots)
                {
                    // Set distance and find unvisited neighbour spaces
                    Distances[y][x] = dist;
                    foreach ((int dy, int dx) in Neighbours.Orthogonal)
                    {
                        int newY = y + dy;
                        int newX = x + dx;
                        if (newY >= 0 && newY < garden.Height
                            && newX >= 0 && newX < garden.Width
                            && garden.Plots[newY][newX]
                            && Distances[newY][newX] > dist)
                        {
                            nextPlots.Add((newY, newX));
                        }
                    }
                }

                dist++;
                currentPlots = nextPlots;
            }

            MaxDistance = dist - 1;
            // Count accessible spaces with even and odd distances from starting point
            TotalSpacesByParity[MaxDistance & 1] = SpacesAtDistance(MaxDistance);
            TotalSpacesByParity[1 - (MaxDistance & 1)] = SpacesAtDistance(MaxDistance + 1);
        }
    }
}
