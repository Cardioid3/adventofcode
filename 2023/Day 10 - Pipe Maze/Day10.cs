using System.Text;
using static AOC2023.Day10.Direction;

namespace AOC2023.Day10
{
    internal class Day10(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 10;
        public override string Title => "Pipe Maze";

        public override void Run(CancellationToken token)
        {
            string dir = GetScriptDirectory();
            string inputPath = Path.Combine(dir, "input.txt");

            var lines = ReadLines(inputPath).ToList();
            Maze maze = new(lines, writer);

            // Search S
            for (int i = 0; i < lines.Count; i++)
            {
                int sIndex = lines[i].IndexOf('S');
                if (sIndex >= 0)
                {
                    maze.SetPos(y: i, x: sIndex);
                    break;
                }
            }
            if (maze.CurrentY == -1)
            {
                throw new Exception("No S found");
            }

            // Part 1: number of moves to the furthest point in the pipe

            // Find a pipe connecting to S
            if (!maze.TryMove(North) &&
                !maze.TryMove(West) &&
                !maze.TryMove(South) &&
                !maze.TryMove(East))
            {
                throw new Exception("No pipe found from S");
            }

            // Traverse the loop
            int loopLength = 1;
            while (maze.CurrentPipe != 'S')
            {
                loopLength++;
                if (!maze.TryMove())
                {
                    throw new Exception($"Error moving from {maze.CurrentX},{maze.CurrentY}");
                }
            }
            writer.WriteLine($"Loop length: {loopLength}");
            // Furthest point is half the loop length
            writer.WriteLine($"Furthest point: {loopLength/2}");
            writer.WriteLine();

            // Part 2: count points enclosed by loop
            maze.SaveEnclosureMap(Path.Combine(dir, "output_enclosure.txt"));
            (int numInside, int numOutside) = maze.CountAreas();
            maze.SaveEnclosureMap(Path.Combine(dir, "output_enclosure_filled.txt"));
            writer.WriteLine($"Spots outside the loop: {numOutside}");
            writer.WriteLine($"Spots inside the loop: {numInside}");
        }
    }

    internal class Maze
    {
        public readonly List<string> Lines;
        public int CurrentY { get; private set; } = -1;
        public int CurrentX { get; private set; } = -1;
        public char CurrentPipe { get; private set; } = '.';
        public Direction CurrentDir { get; private set; } = None;
        public readonly List<List<Enclosure>> EnclosureMap;
        private readonly TextWriter? writer;

        public Maze(List<string> lines, TextWriter? writer = null)
        {
            Lines = lines;
            EnclosureMap = lines.Select(line =>
                Enumerable.Repeat(Enclosure.Empty, line.Length).ToList()
            ).ToList();
            this.writer = writer;
        }

        public void SetPos(int y, int x)
        {
            CurrentY = y;
            CurrentX = x;
            CurrentPipe = Lines[y][x];
            CurrentDir = None;
            EnclosureMap[y][x] = Enclosure.Pipe;
        }

        public bool TryMove(Direction dir = None)
        {
            if (CurrentY < 0 || CurrentX < 0)
            {
                throw new Exception("No start position");
            }
            if (dir == None)
            {
                if (CurrentDir == None)
                {
                    throw new Exception("No direction given");
                }
                dir = CurrentDir;
            }

            string yLine = Lines[CurrentY];
            int y = CurrentY;
            int x = CurrentX;

            // Set new x/y & check if in bounds
            if (dir == North)
            {
                y--;
                if (y < 0) { return false; }
                yLine = Lines[y];
                if (x >= yLine.Length) { return false; }
            }
            else if (dir == South)
            {
                y++;
                if (y >= Lines.Count) { return false; }
                yLine = Lines[y];
                if (x >= yLine.Length) { return false; }
            }
            else if (dir == West)
            {
                x--;
                if (x < 0) { return false; }
            }
            else if (dir == East)
            {
                x++;
                if (x >= yLine.Length) { return false; }
            } else
            {
                throw new Exception($"Invalid move direction {dir}");
            }

            // Get opposite direction
            int iDir = (int)dir;
            Direction opp = (Direction)(iDir >= 4 ? iDir >> 2 : iDir << 2);

            // Check if pipe at new position points back to current position
            char pipe = yLine[x];
            Direction pipeDir = pipes[pipe];
            if (!pipeDir.HasFlag(opp))
            {
                return false;
            }

            // Move succeeds
            CurrentY = y;
            CurrentX = x;
            CurrentPipe = pipe;
            // Set direction to the other one the pipe points at
            if (pipe != 'S')
            {
                CurrentDir = (Direction)(pipeDir - opp);
                UpdateEnclosure(opp, CurrentDir);
            }
            return true;
        }

        public (int, int) CountAreas()
        {
            // Fill empty spots in map
            FillEnclosure();

            // Count spots inside and outside the loop &
            // try to determine which is which
            int area1 = 0;
            int area2 = 0;
            int whichOutside = 0;
            int y = 0;
            foreach (List<Enclosure> row in EnclosureMap)
            {
                if (row.Any(e => e == Enclosure.Empty))
                {
                    throw new Exception("Empty spots left in enclosure map");
                }
                int rowArea1 = row.Count(e => e == Enclosure.Area1);
                int rowArea2 = row.Count(e => e == Enclosure.Area2);

                // Check which area appears on the edges of the map
                if (y == 0 || y == EnclosureMap.Count - 1)
                {
                    // First or last row; all edge spots
                    if (rowArea1 > 0) { whichOutside |= 1; }
                    if (rowArea2 > 0) { whichOutside |= 2; }
                }
                else
                {
                    // Middle area; first and last spots are edges
                    if (row[0] == Enclosure.Area1
                        || row[row.Count - 1] == Enclosure.Area1)
                    {
                        whichOutside |= 1;
                    }
                    if (row[0] == Enclosure.Area2
                        || row[row.Count - 1] == Enclosure.Area2)
                    {
                        whichOutside |= 2;
                    }
                }

                area1 += rowArea1;
                area2 += rowArea2;
                y++;
            }

            if (whichOutside == 0)
            {
                writer?.WriteLine("Can't determine inside: no regions touch edge");
            }
            if (whichOutside == 3)
            {
                writer?.WriteLine("Can't determine inside: multiple regions touch edge");
            }

            // Flip areas if necessary
            if (whichOutside == 1)
            {
                int temp = area1;
                area1 = area2;
                area2 = temp;
            }

            return (area1, area2);
        }

        public void SaveEnclosureMap(string path)
        {
            Dictionary<Enclosure, char> encPrint = new()
            {
                { Enclosure.Empty, '.' },
                { Enclosure.Area1, '1' },
                { Enclosure.Area2, '2' },
                { Enclosure.Pipe, '#' }
            };
            using (var file = new StreamWriter(File.OpenWrite(path), Encoding.UTF8))
            {
                foreach (var row in EnclosureMap)
                {
                    file.WriteLine(new string(row.Select(e => encPrint[e]).ToArray()));
                }
            }
        }

        private bool IsInRange(int y, int x)
        {
            return y >= 0 && y < Lines.Count
                && x >= 0 && x < Lines[y].Length;
        }

        private void UpdateEnclosure(Direction fromDir, Direction toDir)
        {
            // Set current point to pipe
            EnclosureMap[CurrentY][CurrentX] = Enclosure.Pipe;
            // Set 8-neighbours to either region
            int i1 = Neighbour.GetIndex(fromDir);
            int i2 = Neighbour.GetIndex(toDir);
            // Clockwise between from and to
            foreach (Neighbour n in Neighbour.Between(i1, i2))
            {
                int y = CurrentY + n.Dy;
                int x = CurrentX + n.Dx;
                if (IsInRange(y, x) && EnclosureMap[y][x] == Enclosure.Empty)
                {
                    EnclosureMap[y][x] = Enclosure.Area1;
                }
            }
            // Anticlockwise between from and to
            foreach (Neighbour n in Neighbour.Between(i2, i1))
            {
                int y = CurrentY + n.Dy;
                int x = CurrentX + n.Dx;
                if (IsInRange(y, x) && EnclosureMap[y][x] == Enclosure.Empty)
                {
                    EnclosureMap[y][x] = Enclosure.Area2;
                }
            }
        }

        private void FillEnclosure()
        {
            // Flood fill remaining empty spots in map
            // At this point, all spots 4-connected to loop pipes should be
            // filled, so going row by row suffices unless a whole row is empty
            int y = 0;
            foreach (List<Enclosure> row in EnclosureMap)
            {
                int x = 0;
                while (x < row.Count)
                {
                    while (x < row.Count && row[x] != Enclosure.Empty)
                    {
                        x++;
                    }
                    if (x >= row.Count) { break; }

                    // Run of empty spots starts here; find neighbouring value
                    Enclosure fillValue;
                    if (x > 0)
                    {
                        // Take value to the left
                        fillValue = row[x - 1];
                    }
                    else
                    {
                        // Start of line; find value to the right
                        fillValue = row.FirstOrDefault(e => e != Enclosure.Empty);
                        if (fillValue == Enclosure.Empty)
                        {
                            // Empty row; search vertically
                            if (y > 0)
                            {
                                // up (previous row should already be filled)
                                fillValue = EnclosureMap[y - 1][x];
                            } else
                            {
                                // down
                                foreach (var rrow in EnclosureMap.Skip(1))
                                {
                                    fillValue = rrow.FirstOrDefault(
                                        e => e != Enclosure.Empty);
                                    if (fillValue != Enclosure.Empty)
                                    {
                                        break;
                                    }
                                }
                            }
                        }
                    }

                    if (fillValue == Enclosure.Pipe)
                    {
                        throw new Exception("empty spot bordering pipe");
                    }
                    else if (fillValue == Enclosure.Empty)
                    {
                        throw new Exception("no fill value found");
                    }

                    // Replace empty spots by new value
                    while (x < row.Count && row[x] == Enclosure.Empty)
                    {
                        row[x] = fillValue;
                    }
                }
                y++;
            }
        }

        private static readonly Dictionary<char, Direction> pipes = new()
        {
            { '.', None },
            { '|', North | South },
            { '-', East | West },
            { 'L', North | East },
            { 'J', North | West },
            { '7', South | West },
            { 'F', South | East },
            { 'S', North | South | East | West }
        };
    }

    [Flags]
    internal enum Direction
    {
        None = 0,
        North = 1,
        West = 2,
        South = 4,
        East = 8
    }

    internal enum Enclosure
    {
        Empty = 0,
        Area1,
        Area2,
        Pipe
    }

    internal struct Neighbour
    {
        public readonly Direction Dir;
        public readonly int Dy;
        public readonly int Dx;

        private Neighbour(Direction dir, int dy, int dx)
        {
            Dir = dir;
            Dy = dy;
            Dx = dx;
        }

        private readonly static List<Neighbour> neighbours = new()
        {
            new(North,        -1,  0),
            new(North | East, -1,  1),
            new(East,          0,  1),
            new(South | East,  1,  1),
            new(South,         1,  0),
            new(South | West,  1, -1),
            new(West,          0, -1),
            new(North | West, -1, -1)
        };

        public static int GetIndex(Direction dir)
        {
            int i = neighbours.FindIndex(n => n.Dir == dir);
            if (i < 0)
            {
                throw new Exception($"Invalid direction {dir}");
            }
            return i;
        }

        public static Neighbour FromIndex(int i)
        {
            return neighbours[i];
        }

        public static IEnumerable<Neighbour> Between(int i1, int i2)
        {
            // Yield neighbours between indices
            i2 %= 8;
            int i = (i1 + 1) % 8;
            while (i != i2)
            {
                yield return neighbours[i];
                i = (i + 1) % 8;
            }
        }
    }
}
