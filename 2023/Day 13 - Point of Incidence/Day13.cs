using static System.Windows.Forms.LinkLabel;

namespace AOC2023.Day13
{
    internal class Day13(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 13;
        public override string Title => "Point of Incidence";

        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");

            // Part 1: find lines of symmetry & combine their positions
            // Part 2: find lines of symmetry assuming 1 wrong spot
            MirrorSearch pattern = new();
            long summary1 = 0;
            long summary2 = 0;

            int numPattern = 1;
            foreach (string line in ReadLines(inputPath))
            {
                if (line != "")
                {
                    pattern.AddRow(line);
                }
                else
                {
                    // End of pattern; gather results & reset
                    pattern.Finish();
                    long[] summaries = GetSummary(numPattern, pattern);
                    summary1 += summaries[0];
                    summary2 += summaries[1];

                    pattern.Clear();
                    numPattern++;
                }

                if (token.IsCancellationRequested) { return; }
            }

            // Process final pattern
            if (pattern.Rows.Count > 0)
            {
                pattern.Finish();
                long[] summaries = GetSummary(numPattern, pattern);
                summary1 += summaries[0];
                summary2 += summaries[1];
            }

            writer.WriteLine();
            writer.WriteLine($"Summary of mirror positions: {summary1}");
            writer.WriteLine($"Summary of smudged mirror positions: {summary2}");
        }

        private long[] GetSummary(int numPattern, MirrorSearch pattern)
        {
            string s = $"Pattern {numPattern}: ";

            // There should be one mirror with 0 smudges, and one with 1
            long[] summary = { 0, 0 };
            foreach (int sm in new int[] {0, 1})
            {
                IEnumerable<int> hMirrors = pattern.HorizontalMirrors
                    .Where(m => m.Value == sm).Select(m => m.Key);
                IEnumerable<int> vMirrors = pattern.VerticalMirrors
                    .Where(m => m.Value == sm).Select(m => m.Key);
                if (hMirrors.Count() + vMirrors.Count() > 1)
                {
                    s += $"multiple {sm}-smudge mirrors! ";
                } else

                // Summary = vertical pos or 100 * horizontal pos
                if (hMirrors.Any())
                {
                    s += $"{sm}-smudge mirror at H {hMirrors.First()}, ";
                    summary[sm] += 100 * hMirrors.First();
                }
                else if (vMirrors.Any())
                {
                    s += $"{sm}-smudge mirror at V {vMirrors.First()}, ";
                    summary[sm] += vMirrors.First();
                }
            }
            if (s.EndsWith(", ")) { s = s.Substring(0, s.Length - 2); }
            writer.WriteLine(s);

            return summary;
        }
    }

    internal class MirrorSearch
    {
        // Map from x/y position to number of smudges (imperfect matches)
        // Use the 0-indexed position of the line after a potential mirror,
        // which equals the number of lines above/to the left of the mirror
        public readonly Dictionary<int, int> HorizontalMirrors = new();
        public readonly Dictionary<int, int> VerticalMirrors = new();

        public readonly List<string> Rows = new();
        public int CurrentY = 0;
        private string? lastLine = null;
        // Bit mask of all values in each column
        private List<long>? columnMask = null;

        // Total allowed number of imperfect matches
        const int MaxSmudges = 1;

        public MirrorSearch()
        {
            Clear();
        }

        public void Clear()
        {
            HorizontalMirrors.Clear();
            VerticalMirrors.Clear();
            Rows.Clear();
            CurrentY = 0;
            lastLine = null;
            columnMask = null;
        }

        public void AddRow(string line)
        {
            // Add to rows & columns
            Rows.Add(line);

            if (columnMask == null)
            {
                // Convert line to array of 0s & 1s
                columnMask = line.Select(c => c == '#' ? 1L : 0L).ToList();
            }
            else
            {
                // Add this line's values as the next bit for each column
                if (columnMask.Count != line.Length)
                {
                    throw new Exception("Inconsistent row width");
                }
                for (int i = 0; i < columnMask.Count; i++)
                {
                    columnMask[i] |= (line[i] == '#' ? 1L : 0L) << CurrentY;
                }
            }

            // Check whether the row matches its reflection
            // across each potential horizontal mirror
            foreach (int mirrorY in HorizontalMirrors.Keys)
            {
                // Reflect across (mirrorY - 0.5)
                int reflY = (2 * mirrorY - 1) - CurrentY;
                if (reflY >= 0)
                {
                    // Remove mirror if too many wrong matches
                    CheckMatch(Rows[reflY], line, out int smudges_);
                    if ((HorizontalMirrors[mirrorY] += smudges_) > MaxSmudges)
                    {
                        HorizontalMirrors.Remove(mirrorY);
                    }
                }
            }

            if (lastLine != null && CheckMatch(line, lastLine, out int smudges))
            {
                // Two consecutive matching rows;
                // add potential horizontal mirror
                HorizontalMirrors.Add(CurrentY, smudges);
            }

            lastLine = line;
            CurrentY++;
        }

        public void Finish()
        {
            // Search for vertical mirrors
            if (columnMask == null)
            {
                return;
            }
            int x = 0;
            long? lastCol = null;
            foreach (long col in columnMask)
            {
                // Check reflections like with horizontal mirrors
                foreach (int mirrorX in VerticalMirrors.Keys)
                {
                    int reflX = (2 * mirrorX - 1) - x;
                    if (reflX >= 0)
                    {
                        CheckMatch(columnMask[reflX], col, out int smudges_);
                        if ((VerticalMirrors[mirrorX] += smudges_) > MaxSmudges)
                        {
                            VerticalMirrors.Remove(mirrorX);
                        }
                    }
                }

                if (lastCol.HasValue && CheckMatch(col, lastCol.Value, out int smudges))
                {
                    // Consecutive matching columns; add mirror
                    VerticalMirrors.Add(x, smudges);
                }

                lastCol = col;
                x++;
            }
        }

        private static bool CheckMatch(string a, string b, out int smudges)
        {
            // Number of char mismatches between a and b
            smudges = 0;
            foreach ((char c1, char c2) in a.Zip(b))
            {
                if (c1 != c2)
                {
                    smudges++;
                    if (smudges > MaxSmudges)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        private static bool CheckMatch(long a, long b, out int smudges)
        {
            // Number of bit mismatches = Hamming weight of a XOR b
            smudges = 0;
            long diff = a ^ b;
            while (diff != 0)
            {
                smudges += (int)(diff & 1);
                if (smudges > MaxSmudges)
                {
                    return false;
                }
                diff >>= 1;
            }
            return true;
        }
    }
}
