namespace AOC2023.Day23
{
    internal class Day23(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 23;
        public override string Title => "A Long Walk";

        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");
            Grid grid = new(ReadLines(inputPath));

            // Start on sole '.' on top edge; end on sole '.' on bottom edge
            int startX = grid[0].IndexOf('.');
            if (startX < 0)
            {
                throw new Exception("No start cell found");
            }
            Point startPos = new(0, startX);
            Direction startDir = new(1, 0);

            int endX = grid[grid.Count - 1].IndexOf(".");
            if (endX < 0)
            {
                throw new Exception("No end cell found");
            }
            Point endPos = new(grid.Count - 1, endX);

            // Create graph
            Graph graph = grid.ToGraph(startPos, startDir);
            writer.WriteLine($"Found {graph.Nodes.Count} nodes and {graph.Edges.Count} edges");
            writer.WriteLine();

            // Part 1: longest possible path that visits each spot at most once
            int bestSolution = graph.LongestPath(startPos, endPos, token);
            writer.WriteLine($"Length of longest path with icy slopes: {bestSolution}");

            // Part 2: all one-way edges become two-way
            foreach (Edge edge in graph.Edges.Where(e => !e.Bidirectional).ToList())
            {
                graph.Edges.Add(edge.Flip());
            }
            bestSolution = graph.LongestPath(startPos, endPos, token);
            writer.WriteLine($"Length of longest path with climbable slopes: {bestSolution}");
        }

        private void ExamplePath(Graph graph, Point startPos) {
            // Follow longest path from prompt on example grid
            List<Direction> exampleDirs = new()
            {
                new(1, 0), new(0,1), new(1,0), new(0,1), new(1,0), new(1,0)
            };
            Node node = graph.Nodes[startPos];
            int pathLength = 0;
            foreach (Direction dir in exampleDirs)
            {
                Edge edge = node.OutEdges[dir];
                node = edge.To!;
                writer.WriteLine($"Moved to {node.Position} (edge length: {edge.Length})");
                pathLength += edge.Length;
            }
            writer.WriteLine($"Total path length: {pathLength}");
        }
    }

    internal class Grid(IEnumerable<string> arr) : List<string>(arr)
    {
        public bool InBounds(Point point)
        {
            return point.Y >= 0 && point.Y < Count
                && point.X >= 0 && point.X < this[point.Y].Length;
        }

        public char CharAt(Point point)
        {
            return this[point.Y][point.X];
        }

        public Graph ToGraph(Point startPos, Direction startDir)
        {
            Node start = new(startPos);
            Edge startPath = new(start, startDir, true);

            Dictionary<Point, Node> nodes = new()
            {
                { startPos, start }
            };
            Stack<Edge> edgeStack = new();
            edgeStack.Push(startPath);
            List<Edge> edges = new() { startPath };

            while (edgeStack.Count > 0)
            {
                Edge edge = edgeStack.Pop();

                // Follow edge until the next crossroads
                Direction dir = edge.FromDir!.Value;
                Point pos = edge.From!.Position.Move(dir);
                while (true)
                {
                    // Check for pathways in each new direction
                    var pathways = CheckPathways(pos,
                        new List<Direction>() { dir, dir.TurnCW(), dir.TurnCCW() });
                    var canGoIn = pathways.Where(p => p.CanGoIn);

                    // If no or multiple outgoing paths, turn into node
                    if (pathways.Count() != 1)
                    {
                        if (!nodes.TryGetValue(pos, out Node? node))
                        {
                            node = new(pos);
                            nodes.Add(pos, node);
                        }
                        edge.SetTo(node, dir);

                        // Add new edges
                        foreach (Pathway p in canGoIn)
                        {
                            if (!node.OutEdges.ContainsKey(p.Dir))
                            {
                                Edge newEdge = new(node, p.Dir, p.CanComeFrom);
                                edgeStack.Push(newEdge);
                                edges.Add(newEdge);
                            }
                        }

                        // Flip this edge if possible
                        if (edge.Bidirectional)
                        {
                            edges.Add(edge.Flip());
                        }

                        break;
                    }

                    if (!canGoIn.Any())
                    {
                        // No entry into sole pathway; abandon edge
                        edge.Detach();
                        edges.Remove(edge);
                        break;
                    }

                    // One pathway: continue this edge
                    Pathway path = canGoIn.First();
                    edge.Bidirectional &= path.CanComeFrom;
                    edge.Length++;
                    pos = path.Pos;
                    dir = path.Dir;
                }
            }

            if (edges.Any(e => e.To == null))
            {
                throw new Exception("Remaining edges without end node");
            }

            return new Graph(nodes, edges);
        }

        private readonly struct Pathway(Point pos, Direction dir, bool canGoIn, bool canComeFrom)
        {
            public readonly Point Pos = pos;
            public readonly Direction Dir = dir;
            public readonly bool CanGoIn = canGoIn;
            public readonly bool CanComeFrom = canComeFrom;
        }

        private IEnumerable<Pathway> CheckPathways(Point from, IEnumerable<Direction> dirs)
        {
            // returns (dir, canGoInto, canComeFrom)
            foreach (Direction dir in dirs)
            {
                Point nextPos = from.Move(dir);
                if (!InBounds(nextPos))
                {
                    // Move out of bounds
                    continue;
                }

                char nextCell = CharAt(nextPos);
                if (nextCell == '#')
                {
                    // Wall
                    continue;
                }
                else if (nextCell == '.')
                {
                    // Ground
                    yield return new Pathway(nextPos, dir, true, true);
                }
                else if (Direction.Arrows.TryGetValue(nextCell, out Direction arrowDir))
                {
                    // Slope (one-way cell)
                    if (arrowDir == dir)
                    {
                        yield return new Pathway(nextPos, dir, true, false);
                    }
                    else if (arrowDir == dir.Turn180())
                    {
                        yield return new Pathway(nextPos, dir, false, true);
                    }
                    else
                    {
                        throw new Exception("Invalid arrow direction");
                    }
                }
                else
                {
                    throw new Exception($"Invalid character: {nextCell}");
                }
            }
        }
    }

    internal readonly struct Point(int y, int x)
    {
        public readonly int Y = y;
        public readonly int X = x;

        public override string ToString() => $"Point({Y},{X})";

        public static bool operator ==(Point a, Point b)
            => a.Y == b.Y && a.X == b.X;
        public static bool operator !=(Point a, Point b)
            => !(a == b);
        public override bool Equals(object? other)
            => other is Point p && this == p;
        public override int GetHashCode() => HashCode.Combine(Y, X);

        public Point Move(Direction direction)
        {
            return new Point(Y + direction.Dy, X + direction.Dx);
        }
    }

    internal readonly struct Direction(int dy, int dx)
    {
        public readonly int Dy = dy;
        public readonly int Dx = dx;

        public override string ToString() => $"Direction({Dy},{Dx})";

        public Direction TurnCW() => new Direction(Dx, -Dy);
        public Direction TurnCCW() => new Direction(-Dx, Dy);
        public Direction Turn180() => new Direction(-Dy, -Dx);

        public static bool operator ==(Direction a, Direction b)
            => a.Dy == b.Dy && a.Dx == b.Dx;
        public static bool operator !=(Direction a, Direction b)
            => !(a == b);
        public override bool Equals(object? other)
            => other is Direction od && this == od;
        public override int GetHashCode() => HashCode.Combine(Dy, Dx);

        public static readonly Dictionary<char, Direction> Arrows = new()
        {
            { '^', new(-1, 0) },
            { '<', new( 0,-1) },
            { 'v', new( 1, 0) },
            { '>', new( 0, 1) }
        };
    }

    internal class Node(Point position)
    {
        public readonly Point Position = position;
        public readonly Dictionary<Direction, Edge> InEdges = new();
        public readonly Dictionary<Direction, Edge> OutEdges = new();

        public override string ToString() => $"Node({Position.Y},{Position.X}, in:{InEdges.Count}, out:{OutEdges.Count})";
    }

    internal class Edge
    {
        public Node? From { get; private set; } = null;
        public Direction? FromDir { get; private set; } = null;
        public Node? To { get; private set; } = null;
        public Direction? ToDir { get; private set; } = null;
        public int Length = 1; // start at 1 to include one endpoint node
        public bool Bidirectional = false;

        public Edge(Node from, Direction fromDir, bool bidirectional = false)
        {
            SetFrom(from, fromDir);
            Bidirectional = bidirectional;
        }

        private void SetFrom(Node from, Direction fromDir)
        {
            From?.OutEdges.Remove(FromDir!.Value);
            From = from;
            FromDir = fromDir;
            From.OutEdges.Add(FromDir.Value, this);
        }

        public void SetTo(Node to, Direction toDir)
        {
            To?.InEdges.Remove(ToDir!.Value);
            To = to;
            ToDir = toDir;
            To.InEdges.Add(ToDir.Value, this);
        }

        public void Detach()
        {
            From?.OutEdges.Remove(FromDir!.Value);
            From = null;
            FromDir = null;
            To?.InEdges.Remove(ToDir!.Value);
            To = null;
            ToDir = null;
        }

        public override string ToString() => $"Edge({From?.Position}, {To?.Position}, length:{Length})";

        public Edge Flip()
        {
            Edge newEdge = new(To!, ToDir!.Value.Turn180(), Bidirectional);
            newEdge.SetTo(From!, FromDir!.Value.Turn180());
            newEdge.Length = Length;
            return newEdge;
        }
    }

    internal class Graph(Dictionary<Point, Node> nodes, List<Edge> edges)
    {
        public readonly Dictionary<Point, Node> Nodes = nodes;
        public readonly List<Edge> Edges = edges;

        public int LongestPath(Point start, Point end, CancellationToken token)
        {
            // Branch and bound

            // Take the sum of all edge lengths as an initial heuristic
            // (count each edge twice to account for removing them twice)
            int totalEdgeLength = 2 * Edges.Sum(e => e.Length);

            return LongestPath(new Hike(Nodes[start], totalEdgeLength),
                end, 0, token);
        }

        private static int LongestPath(Hike path, Point end, int bestSolution, CancellationToken token)
        {
            if (token.IsCancellationRequested) { return bestSolution; }

            if (path.CurrentNode.Position == end)
            {
                // A solution found
                return Math.Max(bestSolution, path.Length);
            }

            if (path.Length + path.Heuristic < bestSolution)
            {
                // Path can't be better than best path so far
                return bestSolution;
            }

            // Move to each next edge
            foreach (Edge edge in path.CurrentNode.OutEdges.Values)
            {
                // Can only visit each node once
                if (path.VisitedNodes.Contains(edge.To!.Position))
                {
                    continue;
                }

                // Remove the lengths of edges that can't be used anymore
                int heur = path.Heuristic
                    - edge.From!.OutEdges.Values.Sum(e => e.Length)
                    - edge.To!.InEdges.Values.Sum(e => e.Length);

                Hike newPath = new(path, edge, heur);
                bestSolution = Math.Max(bestSolution,
                    LongestPath(newPath, end, bestSolution, token));

                if (token.IsCancellationRequested) { return bestSolution; }
            }

            return bestSolution;
        }
    }

    internal readonly struct Hike
    {
        public readonly List<Direction> Directions = new();
        public readonly HashSet<Point> VisitedNodes = new();
        public readonly Node CurrentNode;
        public readonly int Length = 0;
        public readonly int Heuristic = 0;

        public Hike(Node node, int heuristic)
        {
            VisitedNodes.Add(node.Position);
            CurrentNode = node;
            Heuristic = heuristic;
        }

        public Hike(Hike prev, Edge edge, int heuristic) {
            Directions = prev.Directions.Append(edge.FromDir!.Value).ToList();
            VisitedNodes = new(prev.VisitedNodes.Append(edge.To!.Position));
            CurrentNode = edge.To;
            Length = prev.Length + edge.Length;
            Heuristic = heuristic;
        }
    }
}
