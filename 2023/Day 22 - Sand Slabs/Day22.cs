using System.Text.RegularExpressions;

namespace AOC2023.Day22
{
    internal class Day22(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 22;
        public override string Title => "Sand Slabs";

        private readonly Regex brickPtn = new(@"^(\d+),(\d+),(\d+)~(\d+),(\d+),(\d+)$");

        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");

            // Parse bricks
            List<Brick> bricks = new();
            int i = 0;
            int minX = int.MaxValue; int maxX = int.MinValue;
            int minY = int.MaxValue; int maxY = int.MinValue;
            foreach (string line in ReadLines(inputPath))
            {
                Match match = brickPtn.Match(line);
                if (!match.Success)
                {
                    throw new Exception($"Brick match failed: {line}");
                }
                int[] coords = match.Groups.Values.Skip(1)
                    .Select(g => int.Parse(g.Value)).ToArray();
                Brick brick = new(i,
                    coords[0], coords[1], coords[2],
                    coords[3], coords[4], coords[5]
                );
                minX = Math.Min(minX, brick.X0);
                minY = Math.Min(minY, brick.Y0);
                maxX = Math.Max(maxX, brick.X1);
                maxY = Math.Max(maxY, brick.Y1);
                bricks.Add(brick);
                i++;

                if (token.IsCancellationRequested) { return; }
            }

            // Store a list of brick cross-sections at each Z level
            // Store a large brick at Z=0 to represent the ground
            List<List<CrossSection>> grid = new();
            CrossSection ground = new(
                new Brick(-1, minX, minY, 0, maxX, maxY, 0));
            grid.Add([ground]);

            // Part 1: count bricks that are safe to remove
            // (not the only support for a brick above them)
            HashSet<int> unsafeBricks = new();

            // Let the bricks fall into place, in order of Z position
            foreach (Brick brick in bricks.OrderBy(b => b.Z0))
            {
                CrossSection cross = new(brick);
                int z = brick.Z0;
                // Move down until the brick intersects an existing one
                while (true) {
                    if (z < grid.Count)
                    {
                        var intersections = grid[z].Where(cs => cs.Intersects(cross));
                        if (intersections.Any())
                        {
                            // Store intersecting bricks & move back up one
                            brick.BricksBelow.AddRange(
                                intersections.Select(b => b.Brick.Index));
                            foreach (var cs in intersections
                                .Where(cs => cs.Brick.Index >= 0))
                            {
                                cs.Brick.BricksAbove.Add(brick.Index);
                            }
                            
                                
                            z++;
                            break;
                        }
                    }
                    z--;
                }
                if (z > brick.Z0)
                {
                    throw new Exception("Brick start position intersects another brick");
                }

                // Store the brick's new position
                brick.Z1 -= (brick.Z0 - z);
                brick.Z0 = z;
                for (; z <= brick.Z1; z++)
                {
                    if (z == grid.Count)
                    {
                        grid.Add(new List<CrossSection>());
                    }
                    grid[z].Add(cross);
                }

                // If there is only one brick below, mark that brick unsafe
                if (brick.BricksBelow.Count == 1)
                {
                    int below = brick.BricksBelow[0];
                    unsafeBricks.Add(below);
                    if (below >= 0)
                    {
                        bricks[below].FallingBricks.Add(brick.Index);
                    }
                }

                if (token.IsCancellationRequested) { return; }
            }

            // Find number of safe bricks (subtract 1 to exclude ground)
            int numSafeBricks = bricks.Count - (unsafeBricks.Count - 1);
            writer.WriteLine($"Number of bricks safe to disintegrate: {numSafeBricks}");

            // Part 2: total number of falling bricks if each brick is removed
            long totalFalling = 0;

            // Go from high to low
            foreach (Brick brick in bricks.OrderByDescending(b => b.Z1))
            {
                // Falling bricks directly above have already been added in Part 1
                List<int> fallingBricksAbove = brick.FallingBricks.ToList();

                // Reuse previously calculated falling bricks for each of them
                foreach (int fb in fallingBricksAbove
                    .SelectMany(b => bricks[b].FallingBricks))
                {
                    brick.FallingBricks.Add(fb);
                }

                // Check higher bricks that haven't been counted yet, since
                // they may now fall due to a combination of other bricks falling
                List<int> newFallingBricks;
                do
                {
                    // Get bricks directly above previously found falling bricks
                    newFallingBricks = brick.FallingBricks
                        .SelectMany(b => bricks[b].BricksAbove
                            .Where(ba => !brick.FallingBricks.Contains(ba)))
                    // Check if any will fall
                        .Where(b => bricks[b].BricksBelow
                            .All(bb => brick.FallingBricks.Contains(bb)))
                        .ToList();
                    // Add to list
                    foreach (int fb in newFallingBricks)
                    {
                        brick.FallingBricks.Add(fb);
                    }
                } while (newFallingBricks.Any());

                totalFalling += brick.FallingBricks.Count;

                if (token.IsCancellationRequested) { return; }
            }

            writer.WriteLine($"Total number of falling bricks without each brick: {totalFalling}");
        }
    }

    internal class Brick(int index, int x0, int y0, int z0, int x1, int y1, int z1)
        : IComparable<Brick>
    {
        public readonly int Index = index;
        public readonly int X0 = x0;
        public readonly int X1 = x1;
        public readonly int Y0 = y0;
        public readonly int Y1 = y1;
        public int Z0 = z0;
        public int Z1 = z1;
        public readonly List<int> BricksBelow = new();
        public readonly List<int> BricksAbove = new();
        public readonly HashSet<int> FallingBricks = new();

        public int CompareTo(Brick? other)
        {
            if (other == null) { return 1; }
            if (Z0 != other.Z0) { return Z0 - other.Z0; }
            if (Z1 != other.Z1) { return Z1 - other.Z1; }
            return 0;
        }
    }

    internal class CrossSection(Brick brick)
    {
        public Brick Brick = brick;

        public bool Intersects(CrossSection other)
        {
            return Brick.X1 >= other.Brick.X0
                && Brick.X0 <= other.Brick.X1
                && Brick.Y1 >= other.Brick.Y0
                && Brick.Y0 <= other.Brick.Y1;
        }
    }
}
