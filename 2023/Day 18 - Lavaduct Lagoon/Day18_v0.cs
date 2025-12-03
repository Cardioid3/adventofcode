using System.Collections;
using System.Text;
using System.Text.RegularExpressions;

namespace AOC2023.Day18.V0
{
    internal class Day18(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 18;
        public override int? Version => 0;
        public override string Title => "Lavaduct Lagoon";

        private readonly Regex ptn = new(@"^([UDLR]) (\d+) \((#[\da-f]{6})\)$");

        public override void Run(CancellationToken token)
        {
            string dir = GetScriptDirectory();
            string inputPath = Path.Combine(dir, "input.txt");

            // Store edges and calculate grid bounds
            List<Edge> edges = new();
            int y = 0;
            int x = 0;
            int minY = 0;
            int minX = 0;
            int maxY = 0;
            int maxX = 0;
            foreach (string line in ReadLines(inputPath))
            {
                Match match = ptn.Match(line);
                if (!match.Success)
                {
                    throw new Exception($"Match failed: {line}");
                }

                string direction = match.Groups[1].Value;
                int dist = int.Parse(match.Groups[2].Value);
                string colour = match.Groups[3].Value;
                Edge edge = new(y, x, direction, dist, colour);
                edges.Add(edge);
                y = edge.Y1;
                x = edge.X1;
                minY = Math.Min(minY, y);
                minX = Math.Min(minX, x);
                maxY = Math.Max(maxY, y);
                maxX = Math.Max(maxX, x);

                if (token.IsCancellationRequested) { return; }
            }
            int height = maxY - minY + 1;
            int width = maxX - minX + 1;

            // Fill grid with lagoon perimeter
            List<BitArray> wallGrid = new(height);
            for (int i = 0; i < height; i++)
            {
                wallGrid.Add(new BitArray(width));
            }
            foreach (Edge edge in edges)
            {
                if (edge.Y0 == edge.Y1)
                {
                    // Horizontal
                    BitArray row = wallGrid[edge.Y0 - minY];
                    (int x0, int x1) = edge.X0 < edge.X1
                        ? (edge.X0 - minX, edge.X1 - minX)
                        : (edge.X1 - minX, edge.X0 - minX);
                    for (int i = x0; i <= x1; i++)
                    {
                        row[i] = true;
                    }
                }
                else
                {
                    // Vertical
                    (int y0, int y1) = edge.Y0 < edge.Y1
                        ? (edge.Y0 - minY, edge.Y1 - minY)
                        : (edge.Y1 - minY, edge.Y0 - minY);
                    for (int i = y0; i <= y1; i++)
                    {
                        wallGrid[i][edge.X0 - minX] = true;
                    }
                }

                if (token.IsCancellationRequested) { return; }
            }
            PrintGrid(wallGrid, Path.Combine(dir, "output_v0_walls.txt"));

            // Part 1: total area of filled-in lagoon

            // Find spots 4-connected to the edge of the grid, and
            // subtract them from the grid size (assuming there
            // aren't any islands that are "outside" like in Day 10)
            List<BitArray> outsideGrid = FillOutside(wallGrid,
                width, height, out long outsideArea, token);

            if (token.IsCancellationRequested) { return; }

            PrintGrid(outsideGrid, Path.Combine(dir, "output_v0_outside.txt"));
            writer.WriteLine($"Outside area: {outsideArea}");
            long lagoonArea = (long)width * height - outsideArea;
            writer.WriteLine($"Lagoon area: {lagoonArea}");
        }

        private static List<BitArray> FillOutside(List<BitArray> wallGrid,
            int width, int height, out long outsideArea,
            CancellationToken token)
        {
            outsideArea = 0;
            List<BitArray> outsideGrid = new(height);

            // Bitmask for edges of middle rows (1000...0001)
            // and top/bottom rows (1111...1111)
            BitArray edgeMask = new(width);
            edgeMask[0] = true;
            edgeMask[width - 1] = true;
            BitArray fullMask = new(width, true);

            // Count undug spots (falses) along top edge
            BitArray rowWalls = wallGrid[0];
            BitArray? rowOutside = Copy(rowWalls).Not();
            outsideArea += CountTrues(rowOutside);
            outsideGrid.Add(rowOutside);

            // Continue row by row
            int y = 1;
            BitArray lastRowOutside = rowOutside;
            while (y < wallGrid.Count)
            {
                if (token.IsCancellationRequested) { return outsideGrid; }

                rowWalls = wallGrid[y];
                rowOutside = outsideGrid.ElementAtOrDefault(y);

                // Find spots connected to the edge or previous outside
                BitArray rowEdges = y == wallGrid.Count - 1 ? fullMask : edgeMask;
                rowOutside = FindOutside(rowWalls, rowOutside, lastRowOutside,
                    rowEdges, out int numAdded);

                // Add or replace outside cells
                if (y < outsideGrid.Count)
                {
                    outsideGrid[y] = rowOutside;
                }
                else
                {
                    outsideGrid.Add(rowOutside);
                }
                lastRowOutside = rowOutside;

                if (numAdded > 0)
                {
                    outsideArea += numAdded;
                    // Go back up in case there're more outside cells
                    // only connected to the edge from below
                    if (y > 1)
                    {
                        y--;
                        continue;
                    }
                }
                y++;
            }
            return outsideGrid;
        }

        private static BitArray Copy(BitArray arr)
        {
            return (BitArray)arr.Clone();
        }

        private static int CountTrues(BitArray arr)
        {
            return arr.Cast<bool>().Count(b => b);
        }

        private static BitArray EdgeDetect(BitArray arr)
        {
            // Find false values directly next to trues
            return Copy(arr).LeftShift(1)
                .Or(Copy(arr).RightShift(1))
                .And(Copy(arr).Not());
        }

        private static BitArray FindOutside(BitArray wall, BitArray? rowOutside, BitArray prevRowOutside, BitArray edgeCells, out int numAdded)
        {
            numAdded = 0;
            // Find non-wall spots touching either the edge
            // or the outside spots from an adjacent row
            BitArray emptySpots = Copy(wall).Not();
            BitArray outside = Copy(prevRowOutside).Or(edgeCells)
                .And(emptySpots);
            if (outside.HasAnySet())
            {
                // Find adjacent non-wall spots in this row horizontally
                BitArray adjOutside = EdgeDetect(outside).And(emptySpots);
                while (adjOutside.HasAnySet())
                {
                    outside.Or(adjOutside);
                    adjOutside = EdgeDetect(outside).And(emptySpots);
                }
            }
            if (rowOutside == null)
            {
                numAdded = CountTrues(outside);
            }
            else
            {
                // Add to existing value; only add new spots to count
                outside.Or(rowOutside);
                BitArray diff = Copy(rowOutside).Not().And(outside);
                numAdded = CountTrues(diff);
            }

            return outside;
        }

        private static void PrintGrid(List<BitArray> grid, string path)
        {
            using TextWriter f = new StreamWriter(File.OpenWrite(path), Encoding.UTF8);
            foreach (BitArray row in grid)
            {
                f.WriteLine(new string(row.Cast<bool>().Select(
                    b => b ? '#' : '.').ToArray()));
            }
            f.WriteLine();
        }
    }

    internal class Edge
    {
        public int Y0;
        public int X0;
        public int Y1;
        public int X1;
        public string Colour;

        public Edge(int startY, int startX, string direction,
        int length, string colour)
        {
            Y0 = startY;
            X0 = startX;
            Colour = colour;
            (int dy, int dx) = Directions[direction];
            Y1 = startY + dy * length;
            X1 = startX + dx * length;
        }

        public static Dictionary<string, (int, int)> Directions = new()
        {
            { "U", (-1, 0) },
            { "D", (1, 0) },
            { "L", (0, -1) },
            { "R", (0, 1) }
        };
    }
}
