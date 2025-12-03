using System.Collections.ObjectModel;
using System.Text;

namespace AOC2023.Day15
{
    internal class Day15(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 15;
        public override string Title => "Lens Library";

        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");

            // Part 1: sum of hash values for comma-separated input steps
            long hashSum = 0;

            // Part 2: put lenses in the right boxes & calculate power
            List<LensBox> boxes = new(256);
            for (int i = 0; i < 256; i++)
            {
                boxes.Add(new LensBox(i));
            }

            foreach (string step in SplitRead(inputPath, ','))
            {
                // Get hash for whole instruction
                byte hash = GetHash(step);
                //writer.WriteLine($"{s.Trim()} => {hash}");
                hashSum += hash;

                // Parse & execute instruction
                if (step.Last() == '-')
                {
                    // "label-": remove lens
                    string label = step.Substring(0, step.Length - 1);
                    boxes[GetHash(label)].Remove(label);
                } else
                {
                    // "label=focalLength": add or replace lens
                    int split = step.IndexOf('=');
                    string label = step.Substring(0, split);
                    int focalLength = int.Parse(step.Substring(split + 1));

                    boxes[GetHash(label)].ReplaceOrAdd(label, focalLength);
                }

                if (token.IsCancellationRequested) { return; }
            }

            writer.WriteLine($"Sum of hashes: {hashSum}");

            long totalPower = boxes.Sum(box => (long)box.Power());
            writer.WriteLine($"Total lens power: {totalPower}");
        }

        public static byte GetHash(string s)
        {
            byte hash = 0;
            foreach (char c in s)
            {
                // Ignore newlines
                if (c == '\n') { continue; }

                hash += (byte)c;
                hash += (byte)(hash << 4); // same as hash = (hash * 17) % 256
            }
            return hash;
        }

        public static IEnumerable<string> SplitRead(string path, char sep)
        {
            using var reader = new StreamReader(File.OpenRead(path), Encoding.UTF8);

            string charStack = "";
            int charsRead;
            char[] buffer = new char[10];
            while ((charsRead = reader.ReadBlock(buffer)) > 0)
            {
                charStack += new string(buffer[..charsRead]);

                // Yield strings split at ','
                int index = charStack.IndexOf(sep);
                while (index >= 0)
                {
                    yield return charStack[..index];
                    charStack = charStack[(index + 1)..];
                    index = charStack.IndexOf(sep);
                }
            }
            yield return charStack;
        }
    }

    internal class Lens(string label, int focalLength)
    {
        public readonly string Label = label;
        public int FocalLength = focalLength;
    }

    internal class LensBox(int index) : KeyedCollection<string, Lens>
    {
        readonly int Index = index;

        protected override string GetKeyForItem(Lens lens) => lens.Label;

        public void ReplaceOrAdd(string label, int focalLength)
        {
            if (TryGetValue(label, out Lens? lens))
            {
                lens!.FocalLength = focalLength;
            }
            else
            {
                Add(new Lens(label, focalLength));
            }
        }

        public int Power()
        {
            // Sum of box index * lens index * lens focalLength
            int power = 0;
            int i = 1;
            foreach (Lens lens in this)
            {
                power += i * lens.FocalLength;
                i++;
            }
            return (Index + 1) * power;
        }
    }
}