namespace AOC2023.Day17
{
    internal class Day17(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 17;
        public override string Title => "Clumsy Crucible";

        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");

            // Load grid
            Grid<int> grid = new();
            foreach (string line in ReadLines(inputPath))
            {
                grid.Add(line.Select(c => c - '0').ToList());
            }

            // Gp from top left to bottom right
            int startY = 0;
            int startX = 0;
            int endY = grid.Count - 1;
            int endX = grid[endY].Count - 1;

            // Part 1: least-cost path with straight segments of max. 3
            long minHeatLoss = Astar(grid, startY, startX, endY, endX,
                1, 3, token);
            if (token.IsCancellationRequested) { return; }
            writer.WriteLine();
            writer.WriteLine($"Minimum crucible heat loss: {minHeatLoss}");
            writer.WriteLine();

            // Part 2: least-cost path with straight segments of 4-10
            minHeatLoss = Astar(grid, startY, startX, endY, endX,
                4, 10, token);
            if (token.IsCancellationRequested) { return; }
            writer.WriteLine();
            writer.WriteLine($"Minimum ultra crucible heat loss: {minHeatLoss}");
        }

        private long Astar(Grid<int> grid,
            int startY, int startX, int endY, int endX,
            int minSegmentLength, int maxSegmentLength,
            CancellationToken token)
        {
            HashSet<LavaPath> openSet = new();
            HashSet<LavaPath> closedSet = new();

            // Try going every initial direction
            // (Heat loss on starting tile doesn't count)
            LavaPath path = new(startY, startX, new Direction(0, 0), 0);
            foreach (Direction dir in Direction.All)
            {
                foreach (LavaPath newPath in MoveForward(
                    grid, path, dir, minSegmentLength, maxSegmentLength))
                {
                    newPath.GetHeuristic(endY, endX);
                    openSet.Add(newPath);
                }
            }

            long i = 0;
            while (openSet.Count > 0)
            {
                if (token.IsCancellationRequested) { return 0; }

                // Pop the most promising path
                path = openSet.MinBy(p => p.HeatLoss + p.Heuristic)!;
                openSet.Remove(path);
                closedSet.Add(path);
                i++;

                if (i % 10000 == 0)
                {
                    writer.WriteLine($"Iteration {i}...");
                }

                if (path.Y == endY && path.X == endX)
                {
                    // Finished
                    return path.HeatLoss;
                }

                // Turn either left or right & move any
                // allowed number of tiles forward
                IEnumerable<LavaPath> newPaths =
                    MoveForward(grid, path, path.Dir.TurnCW(),
                     minSegmentLength, maxSegmentLength).Concat(
                    MoveForward(grid, path, path.Dir.TurnCCW(),
                     minSegmentLength, maxSegmentLength));
                foreach (LavaPath newPath in newPaths)
                {
                    // Check if this spot has been visited before
                    // (taking direction into account)
                    if (closedSet.Contains(newPath))
                    {
                        // Can't have lower cost than a closed path
                        continue;
                    }
                    else if (openSet.TryGetValue(newPath,
                        out LavaPath? existingPath))
                    {
                        // Replace if cost is lower
                        existingPath.HeatLoss = Math.Min(
                            existingPath.HeatLoss, newPath.HeatLoss);
                    }
                    else
                    {
                        // Add new
                        newPath.GetHeuristic(endY, endX);
                        openSet.Add(newPath);
                    }
                }
            }

            // No solution
            return 0;
        }

        private IEnumerable<LavaPath> MoveForward(
            Grid<int> grid, LavaPath path, Direction dir,
            int minSegmentLength, int maxSegmentLength)
        {
            int newY = path.Y;
            int newX = path.X;
            // Add heat loss from in-between steps
            long totalHeatLoss = path.HeatLoss;
            for (int i = 1; i < minSegmentLength; i++)
            {
                newY += dir.Dy;
                newX += dir.Dx;
                if (grid.TryGetValue(newY, newX, out int heatLoss))
                {
                    totalHeatLoss += heatLoss;
                }
                else
                {
                    // Out of range
                    yield break;
                }
            }

            // Move a number of steps between the min and max
            for (int i = minSegmentLength; i <= maxSegmentLength; i++)
            {
                newY += dir.Dy;
                newX += dir.Dx;
                if (grid.TryGetValue(newY, newX, out int heatLoss))
                {
                    totalHeatLoss += heatLoss;
                    yield return new LavaPath(newY, newX, dir,
                        totalHeatLoss);
                } else
                {
                    // Out of range
                    yield break;
                }
            }
        }
    }

    internal class Grid<T> : List<List<T>>
    {
        public bool TryGetValue(int y, int x, out T? value)
        {
            if (y >= 0 && y < Count)
            {
                List<T> row = this[y];
                if (x >= 0 && x < row.Count)
                {
                    value = row[x];
                    return true;
                }
            }
            value = default;
            return false;
        }
    }

    internal class LavaPath(int y, int x, Direction dir, long heatLoss = 0)
    {
        public readonly int Y = y;
        public readonly int X = x;
        public readonly Direction Dir = dir;
        public long HeatLoss = heatLoss;
        public long Heuristic = 0;

        public void GetHeuristic(int endY, int endX)
        {
            // Manhattan distance
            Heuristic = Math.Abs(Y - endY) + Math.Abs(X - endX);
        }

        public override int GetHashCode()
        {
            // Besides the current location, it only matters
            // whether we last went horizontally or vertically
            return HashCode.Combine(Y, X, Dir.IsVertical);
        }

        public override bool Equals(object? other)
        {
            if (other is LavaPath lp)
            {
                return Y == lp.Y && X == lp.X &&
                    Dir.IsVertical == lp.Dir.IsVertical;
            }
            return false;
        }
    }

    internal readonly record struct Direction(int Dy, int Dx)
    {
        public Direction TurnCW() => new(Dx, -Dy);
        public Direction TurnCCW() => new(-Dx, Dy);
        public bool IsVertical => Dy != 0;

        public static List<Direction> All = new()
        {
            new Direction(-1, 0),
            new Direction(0, -1),
            new Direction(0, 1),
            new Direction(1, 0)
        };
    }
}
