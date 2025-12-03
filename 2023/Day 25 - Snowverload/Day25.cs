using AOC2023.Day23;

namespace AOC2023.Day25
{
    internal class Day25(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 25;
        public override string Title => "Snowverload";

        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");

            // Parse nodes and edges
            Graph graph = new();
            foreach (string line in ReadLines(inputPath))
            {
                int colonPos = line.IndexOf(':');
                string fromNode = line.Substring(0, colonPos);
                string[] toNodes = line.Substring(colonPos + 1).Split(' ',
                    StringSplitOptions.RemoveEmptyEntries);

                Node node1 = graph.GetOrAddNode(fromNode);
                foreach (string toNode in toNodes)
                {
                    Node node2 = graph.GetOrAddNode(toNode);
                    graph.AddEdge(node1, node2);
                }
            }

            // Part 1: find a cut of the graph with 3 edges
            GraphCut cut = new(graph, 3);
            cut.FindCut(token);
            int group1 = cut.NodesInside.Count;
            int group2 = graph.Nodes.Count - group1;

            writer.WriteLine($"3-cut found with group sizes {group1} and {group2} (product: {group1 * group2})");
        }
    }

    internal class Graph
    {
        public readonly Dictionary<string, Node> Nodes = new();
        public readonly List<Edge> Edges = new();

        public Node GetOrAddNode(string name)
        {
            if (Nodes.TryGetValue(name, out Node? node))
            {
                return node;
            }
            node = new Node(name);
            Nodes.Add(name, node);
            return node;
        }

        public void AddEdge(Node node1, Node node2)
        {
            Edge edge = new(node1, node2);
            node1.Edges.Add(edge);
            node2.Edges.Add(edge);
            Edges.Add(edge);
        }
    }

    internal class Node(string name)
    {
        public readonly string Name = name;
        public readonly List<Edge> Edges = new();

        public IEnumerable<Node> ConnectedTo()
        {
            return Edges.Select(e => e.Node1 != this ? e.Node1 : e.Node2);
        }
    }

    internal class Edge(Node node1, Node node2)
    {
        public readonly Node Node1 = node1;
        public readonly Node Node2 = node2;
        public bool BordersNode(Node node) => node == Node1 || node == Node2;
    }

    internal class GraphCut(Graph graph, int targetCut)
    {
        public readonly Graph Graph = graph;
        public int TargetCut = targetCut;
        // A cut separates the graph into a set of "inside" and "outside" vertices
        public readonly HashSet<string> NodesInside = new();
        // Edges crossing over the cut & vertices touching these edges
        private int NumCrossingEdges = 0;
        private Counter<string> BorderNodesInside = new();
        private Counter<string> BorderNodesOutside = new();

        private readonly HashSet<HashSet<string>> GroupsTried = new();
        private readonly IEqualityComparer<HashSet<string>> SetComparer = HashSet<string>.CreateSetComparer();

        public void FindCut(CancellationToken token)
        {
            // Arbitrarily start with just the vertex with the most edges inside
            Node start = Graph.Nodes.Values.MaxBy(n => n.Edges.Count)!;
            MoveInside(start);
            while (NumCrossingEdges != TargetCut)
            {
                // Find node to add to or remove from the group
                // This could theoretically fail if every possible move leads to
                // a state we've already seen (there's no backtracking mechanism)
                NodeMove move = NextMoves().MinBy(Heuristic)
                    ?? throw new Exception("No new moves possible");

                // Move the node in or out
                GroupsTried.Add(move.NewState);
                if (move.IsInside)
                {
                    MoveOutside(move.Node);
                }
                else
                {
                    MoveInside(move.Node);
                }

                if (BorderNodesInside.Total != NumCrossingEdges || BorderNodesOutside.Total != NumCrossingEdges)
                {
                    throw new Exception();
                }

                if (token.IsCancellationRequested) { return; }
            }
        }

        private double Heuristic(NodeMove move)
        {
            // Compare number of crossing edges to the target
            int cutDiff = Math.Abs(move.NumCrossingEdges - TargetCut);
            // Compare new number of nodes to half the total nodes, and cube the
            // difference ratio to incentivise going towards a more even vertex split
            int newNodeCount = NodesInside.Count + (move.IsInside ? -1 : 1);
            double splitDiff = 2 * Math.Abs((double)newNodeCount / Graph.Nodes.Count - 0.5);
            double splitFactor = Graph.Nodes.Count * (splitDiff * splitDiff * splitDiff);
            return cutDiff + splitFactor;
        }

        private record NodeMove(Node Node, bool IsInside, int NumCrossingEdges, HashSet<string> NewState);

        private IEnumerable<NodeMove> NextMoves()
        {
            // Enumerate vertices on either side of the cut
            List<(string, int, bool)> borderNodes = new();
            // Avoid making either group empty
            if (NodesInside.Count > 1)
            {
                borderNodes.AddRange(BorderNodesInside.Where(item => item.Value > 0)
                    .Select(item => (item.Key, item.Value, true)));
            }
            if (NodesInside.Count < Graph.Nodes.Count - 2)
            {
                borderNodes.AddRange(BorderNodesOutside.Where(item => item.Value > 0)
                    .Select(item => (item.Key, item.Value, false)));
            }

            foreach ((string nodeName, int crossingEdges, bool isInside) in borderNodes)
            {
                // Skip if the new group state has already been encountered
                HashSet<string> newState = new(NodesInside);
                if (isInside) { newState.Remove(nodeName); } else { newState.Add(nodeName); }
                if (GroupsTried.Contains(newState, SetComparer))
                {
                    continue;
                }

                Node node = Graph.Nodes[nodeName];

                // Adding or removing a node flips whether each of its edges cross the cut
                int newCrossingEdges = node.Edges.Count - crossingEdges;
                int newTotal = NumCrossingEdges + newCrossingEdges - crossingEdges;

                yield return new NodeMove(node, isInside, newTotal, newState);
            }
        }

        private void MoveInside(Node node)
        {
            if (NodesInside.Contains(node.Name)) { throw new Exception(); }
            NodesInside.Add(node.Name);

            // Check this node's edges
            var connectedNodes = node.ConnectedTo();

            // Other node already inside: edge no longer on border
            var connectedInside = connectedNodes.Where(n => NodesInside.Contains(n.Name));
            foreach (Node other in connectedInside)
            {
                BorderNodesInside[other.Name]--;
            }
            BorderNodesOutside.Remove(node.Name);
            NumCrossingEdges -= connectedInside.Count();

            // Other node outside: new border edge
            var connectedOutside = connectedNodes.Except(connectedInside);
            foreach (Node other in connectedOutside)
            {
                BorderNodesOutside[other.Name]++;
            }
            BorderNodesInside[node.Name] = connectedOutside.Count();
            NumCrossingEdges += connectedOutside.Count();
        }

        private void MoveOutside(Node node)
        {
            if (!NodesInside.Contains(node.Name)) { throw new Exception(); }
            NodesInside.Remove(node.Name);

            // Check this node's edges
            var connectedNodes = node.ConnectedTo();

            // Other node still inside: new border edge
            var connectedInside = connectedNodes.Where(n => NodesInside.Contains(n.Name));
            foreach (Node other in connectedInside)
            {
                BorderNodesInside[other.Name]++;
            }
            BorderNodesOutside[node.Name] = connectedInside.Count();
            NumCrossingEdges += connectedInside.Count();

            // Other node outside: no longer a border edge
            var connectedOutside = connectedNodes.Except(connectedInside);
            foreach (Node other in connectedOutside)
            {
                BorderNodesOutside[other.Name]--;
            }
            BorderNodesInside.Remove(node.Name);
            NumCrossingEdges -= connectedOutside.Count();
        }
    }

    internal class Counter<T> : Dictionary<T, int> where T : notnull
    {
        // default to 0 if key doesn't exist yet
        public new int this[T key]
        {
            get => TryGetValue(key, out int count) ? count : 0;
            set { if (value == 0) { Remove(key); } else { base[key] = value; } }
        }

        public int Total => Values.Sum();
        public T Max() => this.MaxBy(item => item.Value).Key;
        public T Min() => this.MinBy(item => item.Value).Key;
    }
}
