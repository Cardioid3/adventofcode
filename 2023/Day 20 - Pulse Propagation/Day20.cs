using System.Text.RegularExpressions;

namespace AOC2023.Day20
{
    internal class Day20(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 20;
        public override string Title => "Pulse Propagation";

        private readonly Regex modulePtn = new(@"^([%&]?)(\w+) -> (.+)$");

        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");

            // Parse modules
            Dictionary<string, Module> modules = new();
            Dictionary<string, string[]> moduleOutputs = new();
            foreach (string line in ReadLines(inputPath))
            {
                Match match = modulePtn.Match(line);
                if (!match.Success)
                {
                    throw new Exception($"Module match failed: {line}");
                }
                string moduleType = match.Groups[1].Value;
                string moduleName = match.Groups[2].Value;
                string[] outputs = match.Groups[3].Value.Split(", ");
                moduleOutputs[moduleName] = outputs;

                Module module = moduleType switch
                {
                    "%" => new FlipFlopModule(moduleName),
                    "&" => new ConjunctionModule(moduleName),
                    _ => new Module(moduleName)
                };
                modules[module.Name] = module;
            }

            // Add button
            Button button = new("button");
            modules[button.Name] = button;
            moduleOutputs[button.Name] = ["broadcaster"];

            // Create missing outputless modules
            var missingModules = moduleOutputs.Values
                .SelectMany(o => o).Distinct().Except(modules.Keys);
            foreach (var moduleName in missingModules)
            {
                modules[moduleName] = new VoidModule(moduleName);
            }
            bool printOutput = modules.ContainsKey("output");

            // Connect modules
            foreach ((string inputName, string[] outputNames) in moduleOutputs)
            {
                Module inputModule = modules[inputName];
                foreach (string outputName in outputNames)
                {
                    inputModule.AddOutput(outputName);
                    modules[outputName].AddInput(inputName);
                    modules[outputName].BroadcastPaths |= inputModule.BroadcastPaths;
                }
            }

            // Part 1: total number of low and high pulses after 1000 button presses
            int numPresses = 1000;
            Dictionary<bool, long> numPulses = new()
            {
                { true, 0 },
                { false, 0 }
            };

            // Part 2: number of button presses until rx gets a low signal
            RxCheck rx = new(modules);

            Queue<Pulses> queue = new();
            if (printOutput) { writer.Write("Output pulses: "); }

            long i = 0;
            while (i < numPresses || !rx.RxReceived) {
                // Check for loops & skip over to next possible rx signal
                rx.CheckStates(i);
                if (i >= numPresses && rx.AllLooped)
                {
                    i = rx.SkipToNextRx();
                }

                Pulses press = button.Press();
                queue.Enqueue(press);
                numPulses[press.Value] += press.To.Count;

                while (queue.Count > 0)
                {
                    // Send the next pulse to its destination
                    Pulses pulses = queue.Peek();
                    string to = pulses.To.Dequeue();

                    //writer.WriteLine($"{pulses.From} -{(pulses.Value ? "high" : "low")}-> {to}");
                    if (printOutput && to == "output")
                    {
                        writer.Write(pulses.Value ? '1' : '0');
                    }
                    rx.Check(pulses, to);

                    Pulses? newPulses = modules[to].ProcessPulse(
                        pulses.From, pulses.Value);
                    if (newPulses != null)
                    {
                        // Add any new pulses to the back of the queue
                        queue.Enqueue(newPulses);
                        numPulses[newPulses.Value] += newPulses.To.Count();
                    }

                    if (pulses.To.Count == 0)
                    {
                        // No recipients left for this set of pulses
                        queue.Dequeue();
                    }

                    if (token.IsCancellationRequested) { return; }
                }

                if (token.IsCancellationRequested) { return; }

                i++;
            }

            if (printOutput) { writer.WriteLine("\n"); }
            writer.WriteLine($"Total pulses after {numPresses} presses: {numPulses[false]} low, {numPulses[true]} high");
            writer.WriteLine($"Product: {numPulses[false] * numPulses[true]}");

            if (rx.RxReceived)
            {
                writer.WriteLine();
                writer.WriteLine($"Number of button presses until rx low signal: {i}");
            }
        }
    }

    internal class Module(string name)
    {
        public readonly string Name = name;
        public int BroadcastPaths = 0;

        public readonly List<string> InputModules = new();
        public readonly List<string> OutputModules = new();

        public void AddOutput(string module)
        {
            OutputModules.Add(module);
        }

        public void AddInput(string module)
        {
            InputModules.Add(module);
        }

        public virtual Pulses? ProcessPulse(string from, bool pulse)
        {
            // Send through unaltered
            return SendPulse(pulse);
        }

        protected Pulses SendPulse(bool pulse)
        {
            return new Pulses(pulse, Name, OutputModules);
        }

        public virtual long AddStateToHash(long hash = 0)
        {
            // No state by default
            return hash;
        }

        public virtual long SetStateFromHash(long hash)
        {
            // Do nothing by default
            return hash;
        }
    }

    internal class FlipFlopModule(string name) : Module(name)
    {
        private bool State = false;

        public override Pulses? ProcessPulse(string from, bool pulse)
        {
            // When receiving a low pulse, flip state and send pulse
            if (!pulse)
            {
                State = !State;
                return SendPulse(State);
            }

            return null;
        }

        public override long AddStateToHash(long hash = 0)
        {
            // Add one state bit
            hash <<= 1;
            if (State) { hash |= 1; }
            return hash;
        }

        public override long SetStateFromHash(long hash)
        {
            // Use one state bit
            State = (hash & 1) != 0;
            return hash >>> 1;
        }
    }

    internal class ConjunctionModule(string name) : Module(name)
    {
        private readonly Dictionary<string, bool> InputMemory = new();

        public override Pulses? ProcessPulse(string from, bool pulse)
        {
            // Store input pulse
            InputMemory[from] = pulse;

            // Send NAND of the last pulse from each input
            var allInputsHigh = InputModules
                .Select(mod => InputMemory.GetValueOrDefault(mod, false))
                .All(p => p);
            return SendPulse(!allInputsHigh);
        }

        public override long AddStateToHash(long hash = 0)
        {
            // Add one state bit for each input
            hash <<= InputModules.Count;
            long h = 1;
            foreach (string inp in InputModules)
            {
                if (InputMemory.GetValueOrDefault(inp, false))
                {
                    hash |= h;
                }
                h <<= 1;
            }
            return hash;
        }

        public override long SetStateFromHash(long hash)
        {
            // Use one state bit for each input
            long h = 1;
            foreach (string inp in InputModules)
            {
                InputMemory[inp] = (hash & h) != 0;
                h <<= 1;
            }
            return hash >>> InputModules.Count;
        }
    }

    internal class Button(string name) : Module(name)
    {
        public Pulses Press()
        {
            // Send a low pulse
            return SendPulse(false);
        }
    }

    internal class VoidModule(string name) : Module(name)
    {
        public override Pulses? ProcessPulse(string from, bool pulse)
        {
            // Ignore pulse
            return null;
        }
    }

    internal class Pulses(bool value, string from, IEnumerable<string> to)
    {
        public readonly bool Value = value;
        public readonly string From = from;
        public readonly Queue<string> To = new(to);
    }

    internal class RxCheck
    {
        public bool RxReceived = false;
        private long NumButtonPresses = 0;
        private readonly Dictionary<string, Module> Modules;
        private readonly Module Rx;
        private readonly Module RxInput;

        private readonly Dictionary<int, ModuleSection> Sections = new();
        private int YetToLoop = 0;
        private HighLoop? CommonLoop = null;
        public bool AllLooped => YetToLoop == 0;

        public RxCheck(Dictionary<string, Module> modules)
        {
            Modules = modules;
            Rx = Modules["rx"];
            RxInput = Modules[Rx.InputModules[0]];
            PrepareCheck();
            YetToLoop = Sections.Count;
        }

        private void PrepareCheck()
        {
            // Assumptions from the data:
            // * rx is only connected to a conjunction module
            // * each of that module's inputs is part of a disjoint section of the graph
            //   up until the broadcaster, so that each section follows an independent loop of
            //   module states, during which some high pulses are sent to the conjunction module
            Assert(Rx.OutputModules.Count == 0);
            Assert(Rx.InputModules.Count == 1);
            Assert(RxInput is ConjunctionModule);
            Assert(RxInput.OutputModules.Count == 1);

            // Find the disjoint groups of modules
            FindSections("broadcaster", RxInput.Name);

            int pathFlags = 0;
            foreach (string moduleName in RxInput.InputModules)
            {
                Module input = Modules[moduleName];
                Assert((input.BroadcastPaths & pathFlags) == 0);
                pathFlags |= input.BroadcastPaths;
            }
        }

        private void FindSections(string startName, string endName)
        {
            Queue<Module> modQueue = new();

            // Assign each output of the start module a bit flag
            int path = 1;
            foreach (string modName in Modules[startName].OutputModules)
            {
                Module mod = Modules[modName];
                mod.BroadcastPaths |= path;
                Sections.Add(path, new ModuleSection());
                Sections[path].Modules.Add(mod);
                modQueue.Enqueue(mod);
                path <<= 1;
            }

            // Propagate these bit flags
            while (modQueue.Count > 0)
            {
                Module mod = modQueue.Dequeue();
                foreach (string outputName in mod.OutputModules)
                {
                    if (outputName == endName) { continue; }
                    Module output = Modules[outputName];
                    // If output doesn't have all of mod's flags
                    if ((output.BroadcastPaths & mod.BroadcastPaths) != mod.BroadcastPaths)
                    {
                        // Module can only have one flag, otherwise the sections aren't disjoint
                        Assert(output.BroadcastPaths == 0);
                        // Add flag & add to queue
                        output.BroadcastPaths |= mod.BroadcastPaths;
                        Sections[output.BroadcastPaths].Modules.Add(output);
                        modQueue.Enqueue(output);
                    }
                }
            }
        }

        public bool Check(Pulses pulses, string to)
        {
            if (to == RxInput.Name & pulses.Value)
            {
                // High pulse to the conjunction module before Rx
                Module from = Modules[pulses.From];
                Sections[from.BroadcastPaths].HighOutputs.Add(NumButtonPresses);
            }
            if (to == Rx.Name && !pulses.Value)
            {
                // Low pulse to Rx (finish)
                RxReceived = true;
            }
            return RxReceived;
        }

        public void CheckStates(long i)
        {
            NumButtonPresses = i;
            foreach (ModuleSection sec in Sections.Values)
            {
                if (!sec.HasLooped)
                {
                    // Calculate state hash for this section's modules
                    bool loopFound = sec.CalculateState();
                    if (loopFound) { YetToLoop--; }
                }
            }
        }

        public long SkipToNextRx()
        {
            if (CommonLoop == null)
            {
                // Line up high outputs between each section loop
                CommonLoop = Sections.Values
                    .Select(sec => sec.Loop)
                    .Aggregate((l1, l2) => l1!.Intersect(l2!));
            }

            // Find the next button press during which all sections
            // could output a high pulse simultaneously
            long nextPress = CommonLoop!.Generator(NumButtonPresses).First();

            // Set the modules' states to before this button press
            foreach (ModuleSection section in Sections.Values)
            {
                section.SetState(nextPress);
            }
            NumButtonPresses = nextPress;
            return nextPress;
        }

        public long SkipToNextCommonHigh_v0()
        {
            // Naive version (advancing each loop until they all line up); way too slow

            long loop = NumButtonPresses;
            // Get high value enumerators for each section
            List<IEnumerator<long>> sectionEnums = Sections.Values
                .Select(sec => sec.Loop!.Generator(loop).GetEnumerator()).ToList();
            sectionEnums.ForEach(e => e.MoveNext());

            // Move the enumerator with the lowest value along until all values match
            IEnumerator<long> minEnum = sectionEnums.MinBy(e => e.Current)!;
            while (!sectionEnums.All(e => e.Current == minEnum.Current))
            {
                minEnum.MoveNext();
                minEnum = sectionEnums.MinBy(e => e.Current)!;
            }

            // Set the modules' states to before this button press
            loop = minEnum.Current;
            foreach (ModuleSection section in Sections.Values)
            {
                section.SetState(loop);
            }
            NumButtonPresses = loop;
            return loop;
        }

        public static void Assert(bool pred)
        {
            if (!pred)
            {
                throw new Exception("Assertion for rx failed");
            }
        }
    }

    internal class ModuleSection
    {
        public List<Module> Modules = new();
        public List<long> StateHashes = new();
        public HashSet<long> HighOutputs = new();
        public HighLoop? Loop = null;
        public bool HasLooped => Loop != null;

        public bool CalculateState()
        {
            long hash = 0;
            foreach (Module mod in Modules)
            {
                hash = mod.AddStateToHash(hash);
            }

            // Check for loop
            int sameHash = StateHashes.IndexOf(hash);
            if (sameHash >= 0)
            {
                long loopStart = sameHash;
                long loopLength = StateHashes.Count - sameHash;
                Loop = new HighLoop(start: loopStart,
                    length: loopLength,
                    // High values within (and relative to) loop
                    values: HighOutputs.Select(h => h - loopStart).Where(h => h > 0));
                return true;
            }

            StateHashes.Add(hash);
            return false;
        }

        public void SetState(long index)
        {
            // Reduce index to the equivalent one in the first loop
            int i = (int)((index - Loop!.Start) % Loop!.Length + Loop!.Start);
            // Set the modules' states back to what they were after i button presses
            long hash = StateHashes[i];
            foreach (Module mod in Modules.Reverse<Module>())
            {
                hash = mod.SetStateFromHash(hash);
            }
        }
    }

    // Basically doing the same thing as in Day 8, but ignoring any winning values
    // before the loop (since we would have had an Rx signal already if they mattered)
    // and exact timing of values within a button press
    internal class HighLoop(long start, long length, IEnumerable<long> values)
    {
        public long Start = start;
        public long Length = length;
        // Button press indices that set a high output value, relative to the loop start
        public List<long> Values = values.OrderBy(v => v).ToList();

        public IEnumerable<long> Generator(long startFrom)
        {
            // Loop containing start point
            long loop = (startFrom - Start) / Length * Length + Start;
            // Yield (absolute) button press indices with high signals indefinitely
            while (true)
            {
                foreach (long v in Values)
                {
                    if (loop + v >= startFrom)
                    {
                        yield return loop + v;
                    }
                }
                loop += Length;
            }
        }

        public HighLoop Intersect(HighLoop other)
        {
            // Create a new loop representing when values in two loops line up
            long newStart = Math.Max(Start, other.Start);
            long newLength = LCM(Length, other.Length);
            List<long> newValues = new();

            // Sort the two loops descending by their size
            List<HighLoop> loops = new List<HighLoop> { this, other }
                .OrderByDescending(l => l.Length).ToList();
            HighLoop l0 = loops[0]; HighLoop l1 = loops[1];
            // Get the values from the smaller loop relative to the new start
            HashSet<long> values1 = new(l1.Values
                .Select(v1 => (v1 + l1.Start - newStart + l1.Length) % l1.Length));
            // Repeat values from the larger loop & check for congruence with values from smaller loop
            // (much more efficient than repeating and intersecting both sets of values like I did in Day 8)
            foreach (long v0 in l0.Values)
            {
                long v = (v0 + l0.Start - newStart + l0.Length) % l0.Length;
                while (v < newLength)
                {
                    if (values1.Contains(v % l1.Length))
                    {
                        newValues.Add(v);
                    }
                    v += l0.Length;
                }
            }
            newValues.Sort();

            // Create new loop with intersecting values
            return new HighLoop(newStart, newLength, newValues);
        }

        // Reused from Day 8
        public static long GCD(long a, long b) => b == 0 ? a : GCD(b, a % b);
        public static long LCM(long a, long b) => a * (b / GCD(a, b));
    }
}
