namespace AOC2023.Day16
{
    internal class Day16(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 16;
        public override string Title => "The Floor Will Be Lava";

        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");

            // Parse grid
            Grid grid = new();
            foreach (var line in ReadLines(inputPath))
            {
                grid.Add(line.Select(c => new Tile(c)).ToList());
            }

            // Part 1: number of tiles hit by light from top left
            // Part 2: maximum number of tiles hit from any edge tile
            int startY;
            int startX;
            Direction startDir = new()
            {
                Dy = 0,
                Dx = 1,
                Orient = Orientation.Horizontal
            };
            long maxEnergised = 0;

            // Left edge
            writer.WriteLine("Firing beams from the left...");
            startX = 0;
            for (startY = 0; startY < grid.Count; startY++)
            {
                grid.Light(startY, startX, startDir.Copy());
                long numEnergised = grid.CountEnergised();
                if (startY == 0)
                {
                    // Print answer for Part 1
                    writer.WriteLine($"Number of energised tiles from top left moving right: {numEnergised}");
                }
                maxEnergised = Math.Max(maxEnergised, numEnergised);
                grid.Reset();
            }
            if (token.IsCancellationRequested) { return; }

            // Top edge
            writer.WriteLine("Firing beams from the top...");
            startY = 0;
            startDir.TurnCW();
            int width = grid[0].Count;
            for (startX = 0; startX < width; startX++)
            {
                grid.Light(startY, startX, startDir.Copy());
                maxEnergised = Math.Max(maxEnergised, grid.CountEnergised());
                grid.Reset();
            }
            if (token.IsCancellationRequested) { return; }

            // Right edge
            writer.WriteLine("Firing beams from the right...");
            startX = width - 1;
            startDir.TurnCW();
            for (startY = 0; startY < grid.Count; startY++)
            {
                grid.Light(startY, startX, startDir.Copy());
                maxEnergised = Math.Max(maxEnergised, grid.CountEnergised());
                grid.Reset();
            }
            if (token.IsCancellationRequested) { return; }

            // Bottom edge
            writer.WriteLine("Firing beams from the bottom...");
            startY = grid.Count - 1;
            startDir.TurnCW();
            for (startX = 0; startX < width; startX++)
            {
                grid.Light(startY, startX, startDir.Copy());
                maxEnergised = Math.Max(maxEnergised, grid.CountEnergised());
                grid.Reset();
            }

            writer.WriteLine($"Maximum mumber of energised tiles from any start position: {maxEnergised}");
        }

        private void PrintGrid(List<List<Tile>> grid)
        {
            foreach (List<Tile> row in grid)
            {
                writer.WriteLine(new string(row.Select(tile =>
                    tile.Type == TileType.Space && tile.Light != Orientation.None
                        ? '#' : tile.Symbol
                ).ToArray()));
            }
        }
    }

    internal class Grid : List<List<Tile>>
    {
        public void Reset()
        {
            foreach (List<Tile> row in this)
            {
                foreach (Tile tile in row)
                {
                    tile.Light = Orientation.None;
                }
            }
        }

        public void Light(int y, int x, Direction dir)
        {
            while (true)
            {
                // Check if beam leaves grid
                if (y < 0 || y >= Count || x < 0 || x >= this[y].Count)
                {
                    return;
                }

                Tile tile = this[y][x];
                bool isMirror = tile.Type >= TileType.DiagonalMirror;
                if (!isMirror && tile.Light.HasFlag(dir.Orient))
                {
                    // Space or splitter has already been lit
                    // in this direction; can stop
                    return;
                }
                tile.Light |= dir.Orient;

                if (tile.Type == TileType.Space || (int)tile.Type == (int)dir.Orient)
                {
                    // Empty space or splitter aligned with beam: move along
                    y += dir.Dy;
                    x += dir.Dx;
                }
                else if (isMirror)
                {
                    // Diagonal mirror; flip along (anti)diagonal
                    int flipDir = tile.Type == TileType.DiagonalMirror ? 1 : -1;
                    dir.Flip(flipDir, flipDir);
                    y += dir.Dy;
                    x += dir.Dx;
                }
                else
                {
                    // Perpendicular splitter: turn 90 degrees both ways
                    // Go one way here, and use recursion to go the other
                    Direction newDir = dir.Copy();
                    newDir.TurnCW();
                    Light(y + newDir.Dy, x + newDir.Dx, newDir);

                    dir.TurnCCW();
                    y += dir.Dy;
                    x += dir.Dx;
                }
            }
        }

        public long CountEnergised()
        {
            long count = 0;
            foreach (List<Tile> row in this)
            {
                count += row.Count(tile => tile.Light != Orientation.None);
            }
            return count;
        }
    }

    internal class Tile(char c)
    {
        public readonly char Symbol = c;
        public readonly TileType Type = tileMap[c];
        public Orientation Light = Orientation.None;

        private static readonly Dictionary<char, TileType> tileMap = new()
        {
            { '.', TileType.Space },
            { '-', TileType.HorizontalSplitter },
            { '|', TileType.VerticalSplitter },
            { '\\', TileType.DiagonalMirror },
            { '/', TileType.AntidiagonalMirror }
        };
    }

    internal enum TileType
    {
        Space = 0,
        HorizontalSplitter = 1,
        VerticalSplitter = 2,
        DiagonalMirror = 3,
        AntidiagonalMirror = 4
    }

    [Flags]
    internal enum Orientation
    {
        None = 0,
        Horizontal = 1,
        Vertical = 2
    }

    internal class Direction
    {
        public int Dy;
        public int Dx;
        public Orientation Orient;

        public Direction Copy()
        {
            return new Direction { Dy = Dy, Dx = Dx, Orient = Orient };
        }

        public void Flip(int yFlip = 1, int xFlip = 1)
        {
            (Dy, Dx) = (yFlip*Dx, xFlip*Dy);
            Orient = 3 - Orient; // Flip 1 to 2 or vice versa
        }

        public void TurnCW()
        {
            Flip(1, -1);
        }

        public void TurnCCW()
        {
            Flip(-1, 1);
        }
    }
}