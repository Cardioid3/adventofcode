using System.Collections;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace AOC2023.Day18
{
    internal class Day18(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 18;
        public override string Title => "Lavaduct Lagoon";

        private readonly Regex ptn = new(@"^([UDLR]) (\d+) \(#([\da-f]{6})\)$");

        public override void Run(CancellationToken token)
        {
            string dir = GetScriptDirectory();
            string inputPath = Path.Combine(dir, "input.txt");

            // Fill sparse grid with edges
            SparseGrid grid2 = new();
            int y1 = 0;
            int x1 = 0;
            SparseGrid grid1 = new();
            int y2 = 0;
            int x2 = 0;

            foreach (string line in ReadLines(inputPath))
            {
                Match match = ptn.Match(line);
                if (!match.Success)
                {
                    throw new Exception($"Match failed: {line}");
                }

                // Part 1: dig a given distance in the given direction
                string direction = match.Groups[1].Value;
                int dist = int.Parse(match.Groups[2].Value);
                Line edge1 = new(y1, x1, direction, dist);
                y1 = edge1.EndY;
                x1 = edge1.EndX;
                grid1.AddLine(edge1);

                // Part 2: get distance and direction from colour code
                string colour = match.Groups[3].Value;
                direction = colour[5..];
                dist = int.Parse(colour[..5], NumberStyles.HexNumber);
                Line edge2 = new(y2, x2, direction, dist);
                y2 = edge2.EndY;
                x2 = edge2.EndX;
                grid2.AddLine(edge2);

                if (token.IsCancellationRequested) { return; }
            }

            grid1.Print(Path.Combine(dir, "output_grid1.txt"));

            writer.WriteLine($"Area of lagoon: {grid1.InnerArea()}");
            writer.WriteLine($"Area of colour lagoon: {grid2.InnerArea()}");
        }
    }

    internal class SparseGrid()
    {
        public List<SparseRow> Rows = new();

        public void InsertOrAdd(int i, SparseRow row)
        {
            if (i > 0 && Rows[i - 1].Y1 >= row.Y0)
            {
                throw new Exception("Overlapping rows");
            }

            if (i >= 0 && i < Rows.Count)
            {
                Rows.Insert(i, row);
            }
            else if (i == Rows.Count)
            {
                Rows.Add(row);
            }
            else
            {
                throw new ArgumentOutOfRangeException();
            }
        }

        public void AddLine(Line line)
        {
            // Create x segment to add to affected rows
            EdgeSegment seg = new(line.MinX, line.MaxX);

            long minY = line.MinY;
            long maxY = line.MaxY;
            if (maxY > minY)
            {
                // For vertical lines, include the top corner but not the
                // bottom corner, so each vertical edge encountered in a row
                // flips whether we are inside or outside the path
                maxY--;
            }

            // Find the first row intersecting or following the line
            int i = Rows.FindIndex(r => r.Y1 >= minY);
            if (i < 0) { i = Rows.Count; }
            SparseRow? nextRow = i < Rows.Count ? Rows[i] : null;

            if (nextRow?.Y0 < minY)
            {
                // Line starts within row: split row & continue with second part
                nextRow = nextRow.Split(minY);
                i++;
                InsertOrAdd(i, nextRow);
            }

            while (nextRow?.Y0 <= maxY)
            {
                if (nextRow.Y0 > minY)
                {
                    // Section of line between rows: add new before nextRow
                    SparseRow newRow = new(minY, nextRow.Y0 - 1);
                    newRow.AddSegment(seg.Copy());
                    minY = nextRow.Y0;
                    InsertOrAdd(i, newRow);
                    i++;
                }
                // at this point, nextRow.Y0 == minY

                if (nextRow.Y1 <= maxY)
                {
                    // Entire row overlaps with line: add to it & move on
                    nextRow.AddSegment(seg.Copy());
                    minY = nextRow.Y1 + 1;
                    i++;
                    nextRow = i < Rows.Count ? Rows[i] : null;
                }
                else
                {
                    // Line ends within row: split row & add to first part
                    SparseRow after = nextRow.Split(maxY + 1);
                    nextRow.AddSegment(seg.Copy());
                    minY = nextRow.Y1 + 1;
                    i++;
                    InsertOrAdd(i, after);
                    break;
                }
            }

            if (minY <= maxY)
            {
                // (Remainder of) line doesn't intersect next row: add new
                SparseRow newRow = new(minY, maxY);
                newRow.AddSegment(seg.Copy());
                InsertOrAdd(i, newRow);
            }
        }

        public long InnerArea()
        {
            long area = 0;
            foreach (SparseRow row in Rows)
            {
                area += row.InnerArea();
            }
            return area;
        }

        public void Print(string path)
        {
            using TextWriter f = new StreamWriter(File.OpenWrite(path), Encoding.UTF8);

            var nonEmptyRows = Rows.Where(r => r.Edges.Any());
            int minX = nonEmptyRows.Min(r => (int)r.Edges.First().X0);
            int maxX = nonEmptyRows.Max(r => (int)r.Edges.Last().X1);
            string emptyRow = new string('.', maxX - minX + 1);
            int y = (int)Rows.First().Y0;

            foreach (SparseRow row in Rows)
            {
                for (int i = y; i < row.Y0; i++)
                {
                    f.WriteLine(emptyRow);
                }

                StringBuilder sb = new();
                int x = minX;
                foreach (EdgeSegment edge in row.Edges)
                {
                    sb.Append(new string('.', (int)edge.X0 - x));
                    char hv = edge.IsVertical ? '|' : '-';
                    sb.Append(new string(hv, (int)edge.Width));
                    x = (int)edge.X1 + 1;
                }
                sb.Append(new string('.', maxX - x + 1));
                string rowStr = sb.ToString();

                for (int i = 0; i < row.Height; i++)
                {
                    f.WriteLine(rowStr);
                }
                y = (int)row.Y1 + 1;
            }
            f.WriteLine();
        }
    }

    internal class SparseRow(long y0, long? y1 = null)
    {
        public List<EdgeSegment> Edges = new();
        public long Y0 = y0;
        public long Y1 = y1 ?? y0;
        public long Height => Y1 - Y0 + 1;

        public void InsertOrAdd(int i, EdgeSegment seg)
        {
            if (i >= 0 && i < Edges.Count)
            {
                Edges.Insert(i, seg);
            }
            else if (i == Edges.Count)
            {
                Edges.Add(seg);
            }
            else
            {
                throw new ArgumentOutOfRangeException();
            }
        }

        public void AddSegment(EdgeSegment newSeg)
        {
            // Find the first segment intersecting or following the new segment
            int i = Edges.FindIndex(e => e.X1 >= newSeg.X0);

            if (i < 0)
            {
                // No intersection; append segment to end
                Edges.Add(newSeg);
                return;
            }

            EdgeSegment nextSeg = Edges[i];
            if (nextSeg.X0 > newSeg.X1)
            {
                // No intersection; insert segment
                Edges.Insert(i, newSeg);
                return;
            }

            // Remove corner from horizontal edge if vertical edge also contains it
            if (nextSeg.IsVertical && newSeg.IsVertical)
            {
                throw new Exception("Overlapping vertical edges");
            }
            if (nextSeg.IsVertical)
            {
                // Reduce newSeg by one to remove overlap
                if (newSeg.X0 == nextSeg.X0)
                {
                    newSeg.X0++;
                    InsertOrAdd(i + 1, newSeg);
                    return;
                }
                if (newSeg.X1 == nextSeg.X0)
                {
                    newSeg.X1--;
                    Edges.Insert(i, newSeg);
                    return;
                }
                throw new Exception("Vertical edge cutting through horizontal edge");
            }
            if (newSeg.IsVertical)
            {
                // Reduce nextSeg by one to remove overlap
                if (nextSeg.X0 == newSeg.X0)
                {
                    nextSeg.X0++;
                    Edges.Insert(i, newSeg);
                    return;
                }
                if (nextSeg.X1 == newSeg.X0)
                {
                    nextSeg.X1--;
                    InsertOrAdd(i + 1, newSeg);
                    return;
                }
                throw new Exception("Vertical edge cutting through horizontal edge");
            }
            throw new Exception("Overlapping horizontal edges");
        }

        public SparseRow Split(long y)
        {
            // Cut row off at y-1; create copy starting at y
            SparseRow newRow = new(y, Y1);
            newRow.Edges.AddRange(Edges);
            Y1 = y - 1;
            return newRow;
        }

        public long InnerArea()
        {
            bool isInside = false;
            long innerLength = 0;

            long x = Edges.FirstOrDefault()?.X0 ?? 0;
            foreach (EdgeSegment edge in Edges)
            {
                if (isInside)
                {
                    // Add distance between edges if inside path
                    innerLength += edge.X0 - x - 1;
                }

                if (edge.IsVertical)
                {
                    // Add this vertical edge cell & flip in/outside
                    innerLength++;
                    isInside = !isInside;
                } else
                {
                    // Add horizontal edge width
                    innerLength += edge.Width;
                }
                x = edge.X1;
            }

            return innerLength * Height;
        }
    }

    internal class EdgeSegment(long x0, long? x1 = null)
    {
        public long X0 = x0;
        public long X1 = x1 ?? x0;
        public long Width => X1 - X0 + 1;
        // don't change if horizontal segment gets shortened to 1 later
        public bool IsVertical = x1 == null || x1 == x0;

        public EdgeSegment Copy()
        {
            return new EdgeSegment(X0, X1);
        }
    }


    internal class Line
    {
        public int StartY;
        public int StartX;
        public int EndY;
        public int EndX;

        public Line(int startY, int startX, string direction,
        int length)
        {
            StartY = startY;
            StartX = startX;
            (int dy, int dx) = Directions[direction];
            EndY = startY + dy * length;
            EndX = startX + dx * length;
        }

        public int MinY => Math.Min(StartY, EndY);
        public int MinX => Math.Min(StartX, EndX);
        public int MaxY => Math.Max(StartY, EndY);
        public int MaxX => Math.Max(StartX, EndX);

        public static Dictionary<string, (int, int)> Directions = new()
        {
            { "R", ( 0, 1) }, { "0", ( 0, 1) },
            { "D", ( 1, 0) }, { "1", ( 1, 0) },
            { "L", ( 0,-1) }, { "2", ( 0,-1) },
            { "U", (-1, 0) }, { "3", (-1, 0) },
        };
    }
}
