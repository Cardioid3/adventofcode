namespace AOC2023.Day17.V0
{
    internal class Day17(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 17;
        public override int? Version => 0;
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
            foreach (Direction dir in Direction.All)
            {
                int y = startY + dir.Dy;
                int x = startX + dir.Dx;
                if (grid.TryGetValue(y, x, out int heatLoss))
                {
                    LavaPath path = new(y, x, dir, 1, heatLoss);
                    path.GetHeuristic(endY, endX);
                    openSet.Add(path);
                }
            }

            long i = 0;
            while (openSet.Count > 0)
            {
                if (token.IsCancellationRequested) { return 0; }

                // Pop the most promising path
                LavaPath path = openSet.MinBy(
                    p => p.HeatLoss + p.Heuristic);
                openSet.Remove(path);
                closedSet.Add(path);
                i++;

                if (i % 10000 == 0)
                {
                    writer.WriteLine($"Iteration {i}...");
                }

                if (path.Y == endY && path.X == endX
                    && path.SegmentLength >= minSegmentLength)
                {
                    // Finished
                    return path.HeatLoss;
                }

                // Can turn left, right
                List<Direction> nextDirs = new();

                if (path.SegmentLength >= minSegmentLength)
                {
                    nextDirs.Add(path.Dir.TurnCW());
                    nextDirs.Add(path.Dir.TurnCCW());
                };
                // ... or straight ahead for a limited number of tiles
                if (path.SegmentLength < maxSegmentLength)
                {
                    nextDirs.Add(path.Dir);
                }

                foreach (Direction newDir in nextDirs)
                {
                    int newY = path.Y + newDir.Dy;
                    int newX = path.X + newDir.Dx;
                    if (grid.TryGetValue(newY, newX, out int heatLoss))
                    {
                        long totalHeatLoss = path.HeatLoss + heatLoss;
                        // Increment or reset segment length
                        int segmentLength = newDir == path.Dir
                            ? path.SegmentLength + 1 : 1;

                        LavaPath newPath = new(newY, newX, newDir,
                            segmentLength, totalHeatLoss);

                        // Check if this spot has been visited before
                        // (taking direction and segment length into account)
                        if (closedSet.Contains(newPath))
                        {
                            // Can't have lower cost than a closed path
                            continue;
                        }
                        else if (openSet.TryGetValue(newPath,
                            out LavaPath existingPath))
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
            }

            // No solution
            return 0;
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

    internal struct LavaPath(int y, int x, Direction dir, int segmentLength = 0, long heatLoss = 0)
    {
        public readonly int Y = y;
        public readonly int X = x;
        public readonly Direction Dir = dir;
        public readonly int SegmentLength = segmentLength;
        public long HeatLoss = heatLoss;
        public long Heuristic = 0;

        public void GetHeuristic(int endY, int endX)
        {
            // Manhattan distance
            Heuristic = Math.Abs(Y - endY) + Math.Abs(X - endX);
        }

        public readonly override int GetHashCode()
        {
            return HashCode.Combine(Y, X, Dir, SegmentLength);
        }

        public readonly override bool Equals(object? other)
        {
            if (other is LavaPath lp)
            {
                return Y == lp.Y && X == lp.X
                    && Dir == lp.Dir && SegmentLength == lp.SegmentLength;
            }
            return false;
        }
    }

    internal readonly record struct Direction(int Dy, int Dx)
    {
        public Direction TurnCW() => new(Dx, -Dy);
        public Direction TurnCCW() => new(-Dx, Dy);

        public static List<Direction> All = new()
        {
            new Direction(-1, 0),
            new Direction(0, -1),
            new Direction(0, 1),
            new Direction(1, 0)
        };
    }
}
