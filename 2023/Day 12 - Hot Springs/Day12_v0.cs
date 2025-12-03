using System.Text.RegularExpressions;

namespace AOC2023.Day12.V0
{
    internal class Day12(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 12;
        public override int? Version => 0;
        public override string Title => "Hot Springs";

        private readonly Regex linePtn = new(@"^([#\.\?]+) (\d+(?:,\d+)*)$");
        private const char dmg = '#';
        private const char gap = '.';
        private const char unknown = '?';

        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");

            // Part 1: number of ways to fit groups of damaged springs into missing data
            int possibilities1 = 0;

            // Part 2: number of ways with five times the groups and data
            int possibilities2 = 0;

            foreach (string line in ReadLines(inputPath))
            {
                Match match = linePtn.Match(line);
                if (!match.Success)
                {
                    throw new Exception($"Failed line match: {line}");
                }

                string data = match.Groups[1].Value;
                string groupLengths = match.Groups[2].Value;
                List<DamagedGroup> groups = new(groupLengths.Split(',').Select(
                    l => new DamagedGroup(int.Parse(l))));

                // Calculate number of group arrangements
                int rowPossibilities1 = FitGroups(groups, data);
                possibilities1 += rowPossibilities1;
                writer.WriteLine($"Groups {groupLengths}: {rowPossibilities1} options found");

                if (token.IsCancellationRequested) { return; }

                // Quintuple the data
                const int numRepeats = 5;
                string data2 = string.Join(unknown, Enumerable.Repeat(data, numRepeats));
                List<DamagedGroup> groups2 = new(numRepeats * groups.Count);
                for (int i = 0; i < numRepeats; i++)
                {
                    groups.ForEach(g => groups2.Add(g.Copy()));
                }

                // Calculate number of group arrangements
                int rowPossibilities2 = FitGroups(groups2, data2);
                possibilities2 += rowPossibilities2;
                writer.WriteLine($"x5: {rowPossibilities2} options found");

                if (token.IsCancellationRequested) { return; }
            }

            writer.WriteLine();
            writer.WriteLine($"Total options: {possibilities1}");
        }

        private string PrintGroups(IEnumerable<DamagedGroup> groups, int dataLength)
        {
            string s = "";
            foreach (DamagedGroup group in groups)
            {
                s += new string(gap, group.Offset);
                s += new string(dmg, group.Length);
                s += gap;
            }
            if (s.Length < dataLength)
            {
                s += new string(gap, dataLength - s.Length);
            }
            return s.Substring(0, dataLength);
        }

        private int FitGroups(List<DamagedGroup> groups, string data)
        {
            int possibilities = 0;
            //writer.WriteLine();
            //writer.WriteLine(line);

            // Calculate the minimum remaining lengths starting from each group,
            // by summing their lengths (including a gap of 1) from right to left
            List<int> minRemainingLengths = new(Enumerable.Repeat(0, groups.Count));
            int remLength = -1;
            for (int i = groups.Count - 1; i >= 0; i--)
            {
                remLength += 1 + groups[i].Length;
                minRemainingLengths[i] = remLength;
            }

            // Find group positions that fit the known data
            int iGroup = 0;
            DamagedGroup group = groups[iGroup];
            int lastGroupEnd = 0;
            while (true)
            {
                int groupX = lastGroupEnd + group.Offset;
                bool fits = false;

                // Check if remaining groups are shorter than remaining data
                if (lastGroupEnd + group.Offset + minRemainingLengths[iGroup] <= data.Length)
                {
                    do
                    {
                        // Try moving the group to the right until there's no conflicting data;
                        // break if it's impossible for this group
                        groupX = lastGroupEnd + group.Offset;

                        // Check if group overflows data row
                        if (groupX + group.Length > data.Length)
                        {
                            break;
                        }

                        // Check for "#" directly to the left and right of the group
                        if (groupX > 0 && data[groupX - 1] == dmg)
                        {
                            break;
                        }
                        if (groupX + group.Length < data.Length
                            && data[groupX + group.Length] == dmg)
                        {
                            // Shift right, unless that will leave a "#" behind
                            if (data[groupX] == dmg)
                            {
                                break;
                            }
                            group.Offset++;
                            continue;
                        }

                        // Check for "."s overlapping the group
                        string overlappingData = data.Substring(groupX, group.Length);
                        int gapPos = overlappingData.LastIndexOf(gap);
                        if (gapPos >= 0)
                        {
                            // Check for "#"s left behind in the gap to the left
                            if (overlappingData.IndexOf(dmg, 0, gapPos) >= 0)
                            {
                                break;
                            }

                            // Shift group to the right of the last "." & try again
                            group.Offset += gapPos + 1;
                            continue;
                        }
                        fits = true;
                    } while (!fits);
                }

                //writer.WriteLine($"{PrintGroups(groups.Take(iGroup + 1), data.Length)}: {(fits ? (iGroup + 1).ToString() : "no")} fit");

                if (fits)
                {
                    if (iGroup == groups.Count - 1)
                    {
                        // All groups fit: solution found if no
                        // "#"s remain to the right
                        if (data.IndexOf(dmg, groupX + group.Length) < 0)
                        {
                            possibilities++;
                        }

                        // Try moving this group further
                        group.Offset++;
                        continue;
                    }

                    // Place the next group
                    lastGroupEnd += (1 + group.Length + group.Offset);
                    iGroup++;
                    group = groups[iGroup];
                    continue;
                }

                if (iGroup == 0)
                {
                    // First group doesn't fit anywhere anymore; stop
                    break;
                }
                // Group doesn't fit; reset it & try moving the previous one
                group.Offset = 0;
                iGroup--;
                group = groups[iGroup];
                lastGroupEnd -= (1 + group.Length + group.Offset);
                group.Offset++;
            }
            return possibilities;
        }
    }

    internal class DamagedGroup(int length)
    {
        public int Length = length;
        public int Offset = 0;

        public DamagedGroup Copy()
        {
            return new DamagedGroup(Length);
        }
    }
}
