using System.Text.RegularExpressions;

namespace AOC2023.Day3
{
    internal class Day3(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 3;
        public override string Title => "Gear Ratios";

        private readonly Regex symbolPtn = new(@"[^\d\.]");
        private readonly Regex numberPtn = new(@"\d+");

        private static IEnumerable<SymbolPos> FindAdjacentSymbols(NumberPos number, IEnumerable<SymbolPos> symbols)
        {
            return symbols.Where(
                sym => sym.Pos >= number.StartPos - 1 && sym.Pos <= number.EndPos + 1);
        }

        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");

            // Part 1: sum of numbers adjacent to symbols in the grid
            int partNumberSum = 0;

            // Store symbol x positions from the last three lines
            List<SymbolPos>[] symbolWindow = { new(), new(), new() };
            // Store number positions from the last line
            List<NumberPos> prevLineNumbers = new();
            // Store numbers adjacent to gears (* symbols)
            Dictionary<SymbolPos, List<int>> gearNumbers = new();

            int lineNum = 0;
            // Iterate once more after the final line so the last numbers are handled
            foreach (string line in ReadLines(inputPath).Append(""))
            {
                List<SymbolPos> lineSymbols = new();
                List<NumberPos> lineNumbers = new();
                if (line != "")
                {
                    // Get symbols and numbers from this line
                    MatchCollection symbolMatches = symbolPtn.Matches(line);
                    MatchCollection numberMatches = numberPtn.Matches(line);

                    // Find x positions of symbols
                    lineSymbols = symbolMatches.Select(
                        match => new SymbolPos {
                            Symbol = match.Value[0],
                            LineNum = lineNum,
                            Pos = match.Index
                        }).ToList();

                    // Find x spans of numbers
                    lineNumbers = numberMatches.Select(
                        match => new NumberPos
                        {
                            Value = int.Parse(match.Value),
                            LineNum = lineNum,
                            StartPos = match.Index,
                            EndPos = match.Index + match.Length - 1
                        }).ToList();
                }
                // Overwrite the third previous line in the window
                symbolWindow[lineNum % 3] = lineSymbols;

                // Find numbers in the previous row that are adjacent
                // to a symbol
                foreach (var number in prevLineNumbers)
                {
                    var adjSymbols = symbolWindow.SelectMany(
                        symbols => FindAdjacentSymbols(number, symbols));
                    if (adjSymbols.Any())
                    {
                        // Adjacent symbol found -> is part number
                        partNumberSum += number.Value;

                        // Update gear numbers
                        foreach (var symbol in adjSymbols)
                        {
                            if (symbol.Symbol == '*')
                            {
                                List<int>? gear = gearNumbers.GetValueOrDefault(symbol);
                                if (gear == null)
                                {
                                    gear = new List<int>();
                                    gearNumbers.Add(symbol, gear);
                                }
                                gear.Add(number.Value);
                            }
                        }
                    }
                }

                prevLineNumbers = lineNumbers;
                lineNum++;
            }

            writer.WriteLine($"Sum of part numbers: {partNumberSum}");

            // Part 2: sum of gear ratios (products of numbers adjacent to *s)
            int gearRatioSum = gearNumbers.Values.Where(nums => nums.Count == 2)
                .Select(nums => nums[0] * nums[1]).Sum();
            writer.WriteLine($"Sum of gear ratios: {gearRatioSum}");
        }
    }

    internal struct SymbolPos
    {
        public char Symbol;
        public int LineNum;
        public int Pos;
    }

    internal struct NumberPos
    {
        public int Value;
        public int LineNum;
        public int StartPos;
        public int EndPos;
    }
}
