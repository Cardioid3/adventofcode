using System.Text.RegularExpressions;

namespace AOC2023.Day5
{
    internal class Day5(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 5;
        public override string Title => "If You Give a Seed a Fertilizer";

        private readonly Regex seedPtn = new(@"^seeds: ([\d ]+)$");
        private readonly Regex mapPtn = new(@"^(\w+)-to-(\w+) map:$");
        private readonly Regex rangePtn = new(@"^(\d+) (\d+) (\d+)$");

        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");

            IEnumerator<string> lines = ReadLines(inputPath).GetEnumerator();
            if (!lines.MoveNext())
            {
                throw new Exception("Empty input file");
            }

            // Seed numbers
            Match seedMatch = seedPtn.Match(lines.Current);
            if (!seedMatch.Success)
            {
                throw new Exception($"Seed match failed for line: {lines.Current}");
            }
            var seeds = seedMatch.Groups[1].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(long.Parse);

            // Maps
            Dictionary<string, Map> maps = new();
            while (lines.MoveNext())
            {
                // Skip empty lines
                if (lines.Current == "")
                {
                    continue;
                }

                // Map header
                Match mapMatch = mapPtn.Match(lines.Current);
                if (!mapMatch.Success)
                {
                    throw new Exception($"Map match failed for line: {lines.Current}");
                }
                Map map = new(mapMatch.Groups[1].Value, mapMatch.Groups[2].Value);

                // Map ranges
                while (lines.MoveNext())
                {
                    // Break on empty line
                    if (lines.Current == "")
                    {
                        break;
                    }

                    Match rangeMatch = rangePtn.Match(lines.Current);
                    if (!rangeMatch.Success)
                    {
                        throw new Exception($"Range match failed for line: {lines.Current}");
                    }
                    map.Ranges.Add(new RangeMap(
                        long.Parse(rangeMatch.Groups[1].Value),
                        long.Parse(rangeMatch.Groups[2].Value),
                        long.Parse(rangeMatch.Groups[3].Value)));
                }

                maps.Add(map.FromType, map);
            }

            // Part 1: convert input seeds to locations
            string currentType = "seed";
            var currentValues = seeds;
            writer.WriteLine($"Starting seeds: {ListToString(currentValues)}");

            // Part 2: convert ranges of seeds to locations
            RangeList currentRanges = new(GetSeedRanges(seeds));
            writer.WriteLine($"Starting seed ranges: {currentRanges.Count}");
            writer.WriteLine();

            while (currentType != "location")
            {
                if (maps.TryGetValue(currentType, out Map map))
                {
                    currentValues = currentValues.Select(map.Convert);
                    currentRanges = map.ConvertRanges(currentRanges);
                    currentType = map.ToType;
                    writer.WriteLine($"{currentType} values: {ListToString(currentValues)}");
                    writer.WriteLine($"{currentType} ranges: {currentRanges.Count}");
                    writer.WriteLine();
                }
                else
                {
                    throw new Exception($"No map found to convert {currentType}");
                }
            }

            writer.WriteLine($"Lowest location number for seeds: {currentValues.Min()}");
            writer.WriteLine($"Lowest location number for seed ranges: {currentRanges.Min(r => r.Start)}");
        }

        private static IEnumerable<Range> GetSeedRanges(IEnumerable<long> seeds)
        {
            // Group input values two by two & yield ranges
            IEnumerator<long> it = seeds.GetEnumerator();
            while (it.MoveNext())
            {
                long start = it.Current;

                if (!it.MoveNext())
                {
                    throw new Exception("odd number of input values");
                }
                long length = it.Current;
                yield return new Range(start, start + length - 1);
            }
        }

        private static string ListToString(IEnumerable<long> currentValues)
        {
            return string.Join(", ", currentValues.Select(x => x.ToString()));
        }
    }

    internal class Range(long start, long end)
    {
        public long Start = start;
        public long End = end;
        public long Length => End - Start + 1;
        public bool Contains(long value)
        {
            return value >= Start && value <= End;
        }
        public bool Intersects(Range other)
        {
            return End >= other.Start && other.End >= Start;
        }
        public void Merge(Range other)
        {
            Start = Math.Min(Start, other.Start);
            End = Math.Max(End, other.End);
        }
        public bool Split(long at, out Range? newRange)
        {
            if (Contains(at))
            {
                // Cut this off at at-1; return new range from at
                newRange = new(at, End);
                End = at - 1;
                return true;
            }
            newRange = null;
            return false;
        }
    }

    internal class RangeList : List<Range>
    {
        public RangeList() : base() { }
        public RangeList(IEnumerable<Range> ranges) : base(ranges) { }
        public void SortAndMerge()
        {
            Sort((r1, r2) => r1.Start.CompareTo(r2.Start));
            // Merge ranges with subsequent overlapping ranges in the list
            for (int i = 0; i < Count - 1; i++)
            {
                Range range = this[i];
                while (i + 1 < Count && range.Intersects(this[i + 1]))
                {
                    range.Merge(this[i + 1]);
                    RemoveAt(i + 1);
                }
            }
        }
    }

    internal readonly struct RangeMap(long toStart, long fromStart, long length)
    {
        public readonly long ToStart = toStart;
        public readonly long FromStart = fromStart;
        public readonly long Length = length;
        public readonly Range SourceRange = new Range(fromStart, fromStart + length - 1);
        public long Shift => ToStart - FromStart;
    }

    internal readonly struct Map(string fromType, string toType)
    {
        public readonly string FromType = fromType;
        public readonly string ToType = toType;
        public readonly List<RangeMap> Ranges = new();

        public long Convert(long value)
        {
            foreach (RangeMap rm in Ranges)
            {
                if (value >= rm.FromStart && value < rm.FromStart + rm.Length)
                {
                    // In source range; convert according to map
                    return value + rm.Shift;
                }
            }
            // No matching range -> no-op
            return value;
        }

        public RangeList ConvertRanges(RangeList ranges)
        {
            RangeList newRanges = new();
            foreach (RangeMap rm in Ranges)
            {
                // Find & convert parts of ranges that overlap the RangeMap
                var affectedRanges = ranges.Where(r => r.Intersects(rm.SourceRange)).ToList();
                foreach (var range in affectedRanges)
                {
                    var thisRange = range;
                    if (range.Start < rm.SourceRange.Start)
                    {
                        // Keep first part of range in original list;
                        // split second part off
                        range.Split(rm.SourceRange.Start, out Range? newRange);
                        thisRange = newRange!;
                    }
                    else
                    {
                        ranges.Remove(range);
                    }
                    if (range.End > rm.SourceRange.End)
                    {
                        // Add second part back into original list
                        range.Split(rm.SourceRange.End + 1, out Range? newRange);
                        ranges.Add(newRange!);
                        thisRange = range;
                    }
                    // Convert affected range
                    thisRange.Start += rm.Shift;
                    thisRange.End += rm.Shift;
                    newRanges.Add(thisRange);
                }
            }
            // Add remaining unaffected ranges
            newRanges.AddRange(ranges);
            newRanges.SortAndMerge();
            return newRanges;
        }
    }
}
