using System.Diagnostics;
using System.Text.RegularExpressions;
using static AOC2023.Day12.DamageValues;

namespace AOC2023.Day12
{
    internal class Day12(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 12;
        public override string Title => "Hot Springs";

        private readonly Regex linePtn = new(@"^([#\.\?]+) (\d+(?:,\d+)*)$");

        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");

            // Part 1: number of ways to fit blocks of damaged springs into missing data
            long possibilities1 = 0;

            // Part 2: number of ways with five times the blocks and data
            long possibilities2 = 0;

            foreach (string line in ReadLines(inputPath))
            {
                Match match = linePtn.Match(line);
                if (!match.Success)
                {
                    throw new Exception($"Failed line match: {line}");
                }

                string data = match.Groups[1].Value;
                string blockLengths = match.Groups[2].Value;
                int[] blocks = blockLengths.Split(',').Select(int.Parse).ToArray();

                // Calculate number of block arrangements
                long rowPossibilities1 = FitBlocks(blocks, data, token);
                if (token.IsCancellationRequested) { return; }
                possibilities1 += rowPossibilities1;
                writer.WriteLine($"Blocks {blockLengths}: {rowPossibilities1} arrangements found");

                // Quintuple the data
                const int numRepeats = 5;
                string data2 = string.Join(Unknown, Enumerable.Repeat(data, numRepeats));
                var blocks2 = new int[numRepeats * blocks.Length];
                for (int i = 0; i < numRepeats; i++)
                {
                    Array.Copy(blocks, 0, blocks2, i * blocks.Length, blocks.Length);
                }

                // Calculate number of block arrangements
                long rowPossibilities2 = FitBlocks(blocks2, data2, token);
                if (token.IsCancellationRequested) { return; }
                possibilities2 += rowPossibilities2;
                writer.WriteLine($"x5: {rowPossibilities2} arrangements found");

                if (token.IsCancellationRequested) { return; }
            }

            writer.WriteLine();
            writer.WriteLine($"Total options: {possibilities1}");
            writer.WriteLine($"Total options x5: {possibilities2}");
        }

        private static long FitBlocks(int[] blocks, string data, CancellationToken token)
        {
            long res = 0;

            // Divide the blocks over the groups of possibly damaged springs
            DataGroup[] dataGroups = data.Split(Gap, StringSplitOptions.RemoveEmptyEntries)
                .Select(d => new DataGroup(d)).ToArray();
            var groupBlocks = new List<int>[dataGroups.Length];

            // Cumulative count of combinations per group
            var combStack = new long[dataGroups.Length];

            // Start with all blocks on the first group
            int iDmg = 0;
            int iBlock = 0;
            groupBlocks[0] = blocks.ToList();

            while (true)
            {
                // Number of possible arrangements within group
                var comb = dataGroups[iDmg].Combinations(groupBlocks[iDmg]);

                if (comb > 0)
                {
                    combStack[iDmg] = comb * (iDmg == 0 ? 1 : combStack[iDmg - 1]);

                    if (iDmg == dataGroups.Length - 1)
                    {
                        // Solution found; add & backtrack for more
                        res += combStack[iDmg];
                    }
                    else
                    {
                        // Put remaining blocks in next group
                        iBlock += groupBlocks[iDmg].Count;
                        iDmg++;
                        groupBlocks[iDmg] = blocks.Skip(iBlock).ToList();
                        continue;
                    }
                }

                // Next partition: try moving the last block to the next group
                while (iDmg == dataGroups.Length - 1 || groupBlocks[iDmg].Count == 0)
                {
                    iDmg--;
                    if (iDmg < 0)
                        // No more possibilities
                        return res;
                    iBlock -= groupBlocks[iDmg].Count;
                }

                groupBlocks[iDmg].RemoveAt(groupBlocks[iDmg].Count - 1);
                Debug.Assert(iBlock == groupBlocks[..iDmg].Select(g => g.Count).Sum());

                if (token.IsCancellationRequested) { return res; }
            }
        }
    }

    internal static class DamageValues
    {
        public const char Dmg = '#';
        public const char Gap = '.';
        public const char Unknown = '?';
    }

    // Sequence of consecutive known damaged springs
    internal record struct KnownDamageGroup(int Start, int Length)
    {
        // End index = position directly after last spring in interval
        public readonly int End => Start + Length;
    }

    // Sequence of consecutive possibly damaged springs
    internal class DataGroup(string data)
    {
        public readonly string Data = data;
        public readonly KnownDamageGroup[] Damaged = dmgPtn.Matches(data)
            .Select(m => new KnownDamageGroup(m.Index, m.Length)).ToArray();
        public readonly bool AllUnknown = !data.Contains(Dmg);

        private readonly static Regex dmgPtn = new($"{Dmg}+");
        private readonly static Dictionary<CombinationCountKey, long> _combinationCountCache = [];

        public int Length => Data.Length;

        public bool Equals(DataGroup? other)
        {
            return other != null && Data == other.Data;
        }

        public long Combinations(List<int> blocks)
        {
            var totalBlockLength = SumBlocks(blocks);
            if (totalBlockLength > Length)
                // Doesn't fit
                return 0;

            if (AllUnknown)
            {
                // No known damaged springs restricting how blocks can fit;
                // calculate arrangements directly using stars & bars
                if (blocks.Count == 0 || totalBlockLength == Length)
                    return 1;

                int numExtraGaps = Length - totalBlockLength;
                if (blocks.Count == 1)
                    return numExtraGaps + 1;

                return Maths.Choose(numExtraGaps + blocks.Count, numExtraGaps);
            }

            if (blocks.Count == 0)
                // Unaccounted known damaged springs
                return 0;

            // Cache non-trivial cases
            var blocksArr = blocks.ToArray();
            var key = new CombinationCountKey(Data, blocksArr);
            if (_combinationCountCache.TryGetValue(key, out var res))
                return res;

            res = MatchDamagedSprings(blocksArr);
            _combinationCountCache[key] = res;
            return res;
        }

        private static int SumBlocks(IEnumerable<int> blocks)
        {
            // Minimum total length of blocks (assuming single gaps)
            return blocks.Sum(g => g + 1) - 1;
        }

       private long MatchDamagedSprings(int[] blocks)
        {
            long res = 0;

            foreach (var dmgMatches in SpringBlockCombinations(blocks))
            {
                // For each possible position of the last block plus gap, count the
                // number of possible arrangements of the blocks up until that point
                int minLastGapPos = 0;
                var numArrs = new List<long> { 1 };

                // Keep track of minimum total length of remaining blocks to quit early
                int remTotalLength = SumBlocks(blocks);

                int iBlock = 0;
                int iNextDmg = 0;
                foreach (int blockLength in blocks)
                {
                    // Find possible positions for this block
                    int minBlockStart = minLastGapPos;
                    int maxBlockStart = Data.Length - remTotalLength;

                    if (iNextDmg < Damaged.Length)
                    {
                        Debug.Assert(iBlock <= dmgMatches[iNextDmg]);
                        if (iBlock < dmgMatches[iNextDmg])
                        {
                            // Must precede the next damaged group
                            maxBlockStart = Damaged[iNextDmg].Start - blockLength - 1;
                        }
                        else
                        {
                            // Must hit one or more groups
                            maxBlockStart = Math.Min(maxBlockStart, Damaged[iNextDmg].Start);

                            while (iNextDmg < Damaged.Length && iBlock == dmgMatches[iNextDmg])
                            {
                                iNextDmg++;
                            }

                            minBlockStart = Math.Max(minBlockStart,
                                Damaged[iNextDmg - 1].End - blockLength);

                            // Check if remaining blocks will still fit
                            if (minBlockStart + remTotalLength > Data.Length)
                                break;
                        }
                    }

                    if (maxBlockStart < minBlockStart)
                        // No possible positions
                        break;

                    // Accumulate the number of arrangements for each position of this block
                    var newMinGapPos = minBlockStart + blockLength + 1;
                    var newNumArrs = Enumerable.Repeat(0L, maxBlockStart - minBlockStart + 1).ToList();
                    long totalPoss = 0;

                    // Count arrangements of previous blocks before minBlockStart
                    int startOffset = minBlockStart - minLastGapPos;
                    for (int i = 0; i < startOffset && i < numArrs.Count; i++)
                    {
                        totalPoss += numArrs[i];
                    }

                    for (int i = 0; i < newNumArrs.Count; i++)
                    {
                        if (i + startOffset < numArrs.Count)
                        {
                            totalPoss += numArrs[i + startOffset];
                        }
                        newNumArrs[i] = totalPoss;
                    }

                    remTotalLength -= blockLength + 1;
                    iBlock++;
                    minLastGapPos = newMinGapPos;
                    numArrs = newNumArrs;
                }

                if (iBlock == blocks.Length)
                {
                    // All blocks fit; add total number of arrangements
                    res += numArrs.Sum();
                }
            }

            return res;
        }

        private IEnumerable<int[]> SpringBlockCombinations(int[] blocks)
        {
            // Find combinations of blocks that can span over all known damaged groups
            // (map from group index to block index)
            var dmgMatches = new int[Damaged.Length];
            int iDmg = 0;
            while (true)
            {
                var iBlock = dmgMatches[iDmg];
                var currentBlockStart = Damaged[iDmg].Start;

                // Check if current block fits, and if it can stretch into the next groups
                while (Damaged[iDmg].End - currentBlockStart <= blocks[iBlock])
                {
                    if (iDmg == Damaged.Length - 1)
                    {
                        // All spring groups accounted for; possible solution found
                        yield return dmgMatches;
                        break;
                    }

                    iDmg++;
                    dmgMatches[iDmg] = iBlock;
                }

                // Try assigning the current group to the next block
                dmgMatches[iDmg]++;
                    while (dmgMatches[iDmg] >= blocks.Length)
                {
                    iDmg--;
                    if (iDmg < 0)
                        // No more possibilities
                        yield break;

                    dmgMatches[iDmg]++;
                }
            }
        }
    }

    internal record struct CombinationCountKey(string Data, int[] Blocks) : IEquatable<CombinationCountKey>
    {
        public readonly bool Equals(CombinationCountKey other)
        {
            return Data == other.Data && Blocks.SequenceEqual(other.Blocks);
        }

        public readonly override int GetHashCode()
        {
            HashCode hash = new();
            hash.Add(Data);
            foreach (int v in Blocks)
            {
                hash.Add(v);
            }
            return hash.ToHashCode();
        }
    }

    internal static class Maths
    {
        private readonly static Dictionary<(int, int), long> _factorialCache = [];
        public static long Factorial(int x, int until = 1)
        {
            // x! / until! (falling factorial)
            if (_factorialCache.TryGetValue((x, until), out var res))
                return res;

            res = x;
            for (int a = x - 1; a > until; a--)
            {
                if (_factorialCache.TryGetValue((a, until), out var res1))
                {
                    res *= res1;
                    break;
                }

                res *= a;

                if (res <= 0)
                    throw new OverflowException();
            }
            _factorialCache[(x, until)] = res;
            return res;
        }

        private static readonly List<long[]> _pascal = [[1]];
        private static void AddPascalRow()
        {
            var lastRow = _pascal[^1];
            var newRow = new long[lastRow.Length + 1];
            newRow[0] = 1;
            for (int i = 1; i < lastRow.Length; i++)
            {
                newRow[i] = lastRow[i - 1] + lastRow[i];
            }
            newRow[^1] = 1;
            _pascal.Add(newRow);
        }

        public static long Choose(int n, int k)
        {
            // Factorial implementation: causes long overflow (even with falling factorials)
            //k = Math.Max(k, n - k);
            //return Factorial(n, k) / Factorial(n - k);

            // Recursive implementation (Pascal triangle)
            if (k == 0 || k == n)
                return 1;

            while (_pascal.Count <= n)
            {
                AddPascalRow();
            }
            return _pascal[n][k];
        }
    }
}
