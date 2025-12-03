using System.Data;
using System.Text;
using System.Text.RegularExpressions;

namespace AOC2023.Day19
{
    internal class Day19(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 19;
        public override string Title => "Aplenty";

        private readonly Regex workflowPtn = new(@"^(\w+)\{(.+),(\w+)\}$");
        private readonly Regex rulePtn = new(@"^([xmas])([<>])(\d+):(\w+)$");

        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");

            using var reader = new StreamReader(File.OpenRead(inputPath), Encoding.UTF8);
            string? line = reader.ReadLine();

            // Parse workflows
            Dictionary<string, Workflow> workflows = new();
            while (line != null && line != "")
            {
                Match wfMatch = workflowPtn.Match(line);
                if (!wfMatch.Success)
                {
                    throw new Exception($"Workflow match failed: {line}");
                }

                string wfName = wfMatch.Groups[1].Value;
                List<Rule> rules = wfMatch.Groups[2].Value.Split(',').Select(r =>
                {
                    Match ruleMatch = rulePtn.Match(r);
                    if (!ruleMatch.Success)
                    {
                        throw new Exception($"Rule match failed: {r}");
                    }
                    return new Rule(
                        category: ruleMatch.Groups[1].Value,
                        compareFunction: ruleMatch.Groups[2].Value,
                        compareValue: int.Parse(ruleMatch.Groups[3].Value),
                        then: ruleMatch.Groups[4].Value
                    );
                }).ToList();
                string otherwise = wfMatch.Groups[3].Value;
                workflows[wfName] = new Workflow(rules, otherwise);

                if (token.IsCancellationRequested) { return; }

                line = reader.ReadLine();
            }

            // Parse parts
            List<Part> parts = new();
            line = reader.ReadLine();
            while (line != null)
            {
                if (!line.StartsWith('{') || !line.EndsWith('}')) {
                    throw new Exception($"Part match failed: {line}");
                }
                Part part = new(line[1..(line.Length - 1)]
                    .Split(',').Select(v =>
                    {
                        // key=value
                        int eqPos = v.LastIndexOf('=');
                        if (eqPos < 0)
                        {
                            throw new Exception($"Part value match failed: {v}");
                        }
                        return KeyValuePair.Create(
                            v[..eqPos],
                            int.Parse(v[(eqPos + 1)..]));
                    }));
                parts.Add(part);

                if (token.IsCancellationRequested) { return; }

                line = reader.ReadLine();
            }

            // Part 1: sum of category values of accepted parts
            long totalValue = 0;
            string startState = "in";
            HashSet<string> endStates = new() { "A", "R" };
            foreach (Part part in parts)
            {
                // Start with "in"; move to next workflow until reaching "A"/"R"
                string wf = startState;
                while (!endStates.Contains(wf))
                {
                    wf = workflows[wf].ProcessPart(part);
                }
                if (wf == "A")
                {
                    // Accepted; add values
                    totalValue += part.Values.Sum();
                }

                if (token.IsCancellationRequested) { return; }
            }

            writer.WriteLine($"Total value of accepted parts: {totalValue}");

            // Part 2: number of possible parts that will be accepted
            long numAccepted = 0;

            // Evaluate all ranges of values from 1-4000
            PartRange partRange = new(1, 4000);
            Stack<(PartRange, string)> rangeStack = new();
            rangeStack.Push((partRange, startState));

            while (rangeStack.Count > 0)
            {
                (PartRange range, string wf) = rangeStack.Pop();

                foreach ((PartRange newRange, string newWf)
                    in workflows[wf].ProcessRange(range))
                {
                    if (newWf == "A")
                    {
                        // Accepted; add count
                        numAccepted += newRange.Combinations();
                    }
                    if (!endStates.Contains(newWf))
                    {
                        // Add to stack
                        rangeStack.Push((newRange, newWf));
                    }
                }

                if (token.IsCancellationRequested) { return; }
            }

            writer.WriteLine($"Total number of possible accepted parts: {numAccepted}");
        }
    }

    internal class Workflow(List<Rule> rules, string otherwise)
    {
        public List<Rule> Rules = rules;
        public string Otherwise = otherwise;

        public string ProcessPart(Part part)
        {
            foreach (Rule rule in Rules)
            {
                if (rule.Evaluate(part))
                {
                    return rule.Then;
                }
            }
            return Otherwise;
        }

        public IEnumerable<(PartRange, string)> ProcessRange(PartRange range)
        {
            foreach (Rule rule in Rules)
            {
                (int rangeMin, int rangeMax) = range[rule.Category];
                // Check if range endpoints satisfy function
                bool minResult = rule.Evaluate(rangeMin);
                bool maxResult = rule.Evaluate(rangeMax);
                switch ((minResult, maxResult))
                {
                    case (true, true):
                        // Entire range matches
                        yield return (range, rule.Then);
                        yield break;
                    case (true, false):
                        // First part of range matches; split
                        PartRange ruleRange = range.Copy();
                        ruleRange.SetMax(rule.Category, rule.CompareValue - 1);
                        yield return (ruleRange, rule.Then);
                        // Continue with remainder of range
                        range.SetMin(rule.Category, rule.CompareValue);
                        break;
                    case (false, true):
                        // Second part of range matches; split
                        ruleRange = range.Copy();
                        ruleRange.SetMin(rule.Category, rule.CompareValue + 1);
                        yield return (ruleRange, rule.Then);
                        // Continue with remainder of range
                        range.SetMax(rule.Category, rule.CompareValue);
                        break;
                    case (false, false):
                        // Entire range doesn't match
                        break;
                }
            }

            // Return remaining range
            yield return (range, Otherwise);
        }
    }

    internal class Rule(string category, string compareFunction, int compareValue, string then)
    {
        public readonly string Category = category;
        public readonly Func<int, int, bool> CompareFunction = functions[compareFunction];
        public readonly int CompareValue = compareValue;
        public readonly string Then = then;

        private readonly static Dictionary<string, Func<int, int, bool>> functions = new()
        {
            { "<", (a,b) => a < b },
            { ">", (a,b) => a > b }
        };

        public bool Evaluate(Part part)
        {
            return CompareFunction(part[Category], CompareValue);
        }

        public bool Evaluate(int value)
        {
            return CompareFunction(value, CompareValue);
        }
    }

    internal class Part : Dictionary<string, int>
    {
        public Part() { }
        public Part(IEnumerable<KeyValuePair<string, int>> values) : base(values) { }
        public Part(int value)
        {
            this["x"] = value;
            this["m"] = value;
            this["a"] = value;
            this["s"] = value;
        }
    }

    internal class PartRange : Dictionary<string, (int, int)>
    {
        public PartRange() { }
        public PartRange(IDictionary<string, (int, int)> dict) : base(dict) { }
        public PartRange(int min, int max)
        {
            this["x"] = (min, max);
            this["m"] = (min, max);
            this["a"] = (min, max);
            this["s"] = (min, max);
        }

        public PartRange Copy()
        {
            return new PartRange(this);
        }

        public bool Contains(string category, int value)
        {
            (int min, int max) = this[category];
            return value >= min && value <= max;
        }

        public void SetMin(string category, int value)
        {
            this[category] = (value, this[category].Item2);
        }

        public void SetMax(string category, int value)
        {
            this[category] = (this[category].Item1, value);
        }

        public long Combinations()
        {
            long comb = 1;
            foreach ((int min, int max) in Values)
            {
                comb *= (max - min + 1);
            }
            return comb;
        }
    }
}
