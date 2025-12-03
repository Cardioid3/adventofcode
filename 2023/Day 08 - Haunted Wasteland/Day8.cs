using System.Text.RegularExpressions;

namespace AOC2023.Day8
{
    internal class Day8(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 8;
        public override string Title => "Haunted Wasteland";

        private readonly Regex nodePtn = new(@"(\w+) = \((\w+), (\w+)\)");

        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");

            var lines = ReadLines(inputPath);

            // Line 1: LR string
            var directions = lines.ElementAt(0);
            if (directions.Any(d => d != 'L' && d != 'R'))
            {
                throw new Exception($"Invalid direction string: {directions}");
            }

            // Remaining lines: nodes
            Dictionary<string, Tuple<string, string>> nodes = new();
            foreach (string line in lines.Skip(1))
            {
                if (line == "")
                {
                    continue;
                }
                Match match = nodePtn.Match(line);
                if (!match.Success)
                {
                    throw new Exception($"Match failed on line: {line}");
                }
                nodes.Add(match.Groups[1].Value, new Tuple<string, string>(
                    match.Groups[2].Value, match.Groups[3].Value));
            }

            // Part 1: number of moves from AAA to ZZZ
            string startNode = "AAA";
            string endNode = "ZZZ";

            int numMoves = 0;
            string currentNode = startNode;
            bool finished = false;
            while (!finished)
            {
                // Loop direction string
                foreach (var dir in directions)
                {
                    // Go left or right according to direction
                    numMoves++;
                    currentNode = dir == 'L'
                        ? nodes[currentNode].Item1
                        : nodes[currentNode].Item2;
                    if (currentNode == endNode)
                    {
                        finished = true;
                        break;
                    }
                }
            }
            writer.WriteLine($"Number of moves from {startNode} to {endNode}: {numMoves}");
            writer.WriteLine();

            if (token.IsCancellationRequested) { return; }

            // Part 2: number of moves until all paths from nodes
            // ending with A are at a node ending with Z
            Func<string, bool> isEnd = k => k.EndsWith('Z');
            List<NodePath> nodePaths = nodes.Keys.Where(k => k.EndsWith('A'))
                .Select(n => new NodePath(n, isEnd)).ToList();

            // Run until all paths repeat themselves
            // when the list of directions loops
            List<NodePath> notYetLooped = new(nodePaths);
            while (notYetLooped.Count > 0)
            {
                foreach (var dir in directions)
                {
                    // Go left or right according to direction
                    nodePaths.ForEach(p =>
                        p.GoTo(dir == 'L'
                            ? nodes[p.CurrentNode].Item1
                            : nodes[p.CurrentNode].Item2)
                    );
                }

                // Check for repeats
                for (int i = notYetLooped.Count - 1; i >= 0; i--)
                {
                    NodePath p = notYetLooped[i];
                    p.AddLoopNode();
                    if (p.HasLooped)
                    {
                        writer.WriteLine($"Path from {p.StartNode} repeats with period {p.LoopPeriod} after {p.LoopStart} loops");
                        notYetLooped.RemoveAt(i);
                    }
                }

                if (token.IsCancellationRequested) { return; }
            }

            // Calculate the earliest point where all paths
            // are at a Z point

            // Find Z points (mod the loop length) that appear in all paths
            var zPointsMod = nodePaths
                .Select(p => new HashSet<int>(
                    p.ZPoints.Select(t => t % directions.Length)))
                .Aggregate((zp1, zp2) => zp1.Intersect(zp2).ToHashSet());
            // Find lowest Z point in any mod group
            long minZ = long.MaxValue;
            foreach (int z in zPointsMod)
            {
                // Calculate and intersect sequences of Z points
                var loops = nodePaths.Select(
                    p => p.GetLoopSequence(z, directions.Length));
                LoopSequence commonLoops = loops.TreeAggregate(
                    (l1,l2) => l1.Intersect(l2));
                // Get Z point from first matching Z loop
                if (commonLoops.Any())
                {
                    long firstLoop = commonLoops.Yield().First();
                    long firstZ = firstLoop * directions.Length + z;
                    minZ = Math.Min(minZ, firstZ);
                }

                if (token.IsCancellationRequested) { return; }
            }

            if (minZ < long.MaxValue)
            {
                writer.WriteLine($"Number of moves from all **A to **Z: {minZ}");
            }
            else
            {
                writer.WriteLine("No solution found for **A to **Z");
            }
        }
    }

    internal class NodePath(string node, Func<string,bool> endCondition)
    {
        public readonly string StartNode = node;
        public readonly Func<string, bool> EndCondition = endCondition;
        public string CurrentNode { get; private set; } = node;
        public int NumMoves { get; private set; } = 0;
        // Move indices at which a Z was hit
        public readonly List<int> ZPoints = new();
        // Nodes at the start of each direction loop
        public readonly List<string> LoopNodes = new() { node };
        // Number of loops until nodes repeat
        public int? LoopStart { get; private set; } = null;
        // Number of loops between repeats
        public int? LoopPeriod { get; private set; } = null;
        public bool HasLooped => LoopStart != null && LoopPeriod != null;

        public void GoTo(string node)
        {
            CurrentNode = node;
            NumMoves++;
            if (!HasLooped && EndCondition(node))
            {
                ZPoints.Add(NumMoves);
            }
        }

        public void AddLoopNode()
        {
            // Check if current node has been visited before at a loop start
            int nodePos = LoopNodes.IndexOf(CurrentNode);
            if (nodePos >= 0)
            {
                LoopStart = nodePos;
                LoopPeriod = LoopNodes.Count - LoopStart;
            }
            LoopNodes.Add(CurrentNode);
        }

        public LoopSequence GetLoopSequence(int modValue, int loopLength)
        {
            if (!HasLooped)
            {
                throw new Exception("Path hasn't looped");
            }
            // Filter z points on the given mod value &
            // divide to get loop indices
            var zLoops = ZPoints.Where(z => z % loopLength == modValue)
                .Select(z => (long)((z - modValue) / loopLength));
            // Split between loops before & during repeat
            return new LoopSequence(
                zLoops.Where(loop => loop < LoopStart).ToList(),
                zLoops.Where(loop => loop >= LoopStart).ToList(),
                LoopStart!.Value, LoopPeriod!.Value
            );
        }
    }

    internal struct LoopSequence(List<long> beforeLoop, List<long> duringLoop, long loopStart, long loopPeriod)
    {
        public List<long> BeforeLoop = beforeLoop;
        public List<long> DuringLoop = duringLoop;
        public long LoopStart = loopStart;
        public long LoopPeriod = loopPeriod;

        public readonly bool Any()
        {
            return BeforeLoop.Any() || DuringLoop.Any();
        }

        public readonly IEnumerable<long> Yield()
        {
            foreach (long l in BeforeLoop)
            {
                yield return l;
            }
            foreach (long l in DuringLoop.RepeatShift(LoopPeriod))
            {
                // indefinite
                yield return l;
            }
        }

        public readonly LoopSequence Intersect(LoopSequence other)
        {
            // New period is LCM of loop periods
            long period = Helpers.LCM(LoopPeriod, other.LoopPeriod);
            // Highest of the sequence's repeat starts
            long start = Math.Max(LoopStart, other.LoopStart);
            // Compare before-repeat loops (including periods
            // where one sequence repeats but the other doesn't yet)
            var before1 = BeforeLoop.Concat(
                DuringLoop.RepeatShift(LoopPeriod, start));
            var before2 = other.BeforeLoop.Concat(
                other.DuringLoop.RepeatShift(other.LoopPeriod, start));
            var before = before1.IntersectSorted(before2).ToList();
            // Convert during-repeat loops to the new loop start and length
            var during1 = DuringLoop.RepeatShift(
                LoopPeriod, start + period).Where(l => l >= start);
            var during2 = other.DuringLoop.RepeatShift(
                other.LoopPeriod, start + period).Where(l => l >= start);
            var during = during1.IntersectSorted(during2).ToList();

            return new LoopSequence(before, during, start, period);
        }
    }

    internal static class Helpers
    {
        public static long GCD(long a, long b)
        {
            // Euclid's algorithm
            return b == 0 ? a : GCD(b, a % b);
        }

        public static long LCM(long a, long b)
        {
            return a * (b / GCD(a, b));
        }

        public static IEnumerable<long> RepeatShift(this IEnumerable<long> arr, long shift, long? limit = null)
        {
            // Repeat a sequence offset by multiples of shift
            long offset = 0;
            while (true)
            {
                foreach (var item in arr)
                {
                    if (limit.HasValue && item + offset > limit.Value)
                    {
                        yield break;
                    }
                    yield return item + offset;
                }
                offset += shift;
            }
        }

        public static IEnumerable<long> IntersectSorted(this IEnumerable<long> arr, IEnumerable<long> other)
        {
            // Intersection of two sorted arrays
            IEnumerator<long> enum1 = arr.GetEnumerator();
            IEnumerator<long> enum2 = other.GetEnumerator();
            if (!enum1.MoveNext() || !enum2.MoveNext()) { yield break; }
            long val1 = enum1.Current;
            long val2 = enum2.Current;
            while (true)
            {
                // Matching value: yield
                if (val1 == val2)
                {
                    yield return val1;
                    if (!enum1.MoveNext() || !enum2.MoveNext()) { yield break; }
                    val1 = enum1.Current;
                    val2 = enum2.Current;
                }
                // Else, move the enum with the lower value along
                else if (val1 < val2)
                {
                    if (!enum1.MoveNext()) { yield break; }
                    val1 = enum1.Current;
                } else
                {
                    if (!enum2.MoveNext()) { yield break; }
                    val2 = enum2.Current;
                }
            }
        }

        public static T TreeAggregate<T>(this IEnumerable<T> arr, Func<T,T,T> aggregator)
        {
            // The normal Aggregate() gets very slow due to the intermediate
            // loops getting very large compared to the individual loops;
            // combine loops two by two for a more balanced approach
            var items = arr.ToList();
            while (items.Count > 1)
            {
                // Iterate over pairs of items
                for (int i = items.Count / 2 - 1; i >= 0; i--)
                {
                    items[2 * i] = aggregator(items[2 * i], items[2 * i + 1]);
                    items.RemoveAt(2 * i + 1);
                }
            }
            return items.First();
        }
    }
}
