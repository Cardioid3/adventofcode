using AOC2023.Forms;
using System.Runtime.CompilerServices;
using System.Text;

namespace AOC2023
{
    internal abstract class DayBase(TextWriter writer)
    {
        protected readonly TextWriter writer = writer;
        public abstract int DayNumber { get; }
        public virtual int? Version { get; } = null;
        public abstract string Title { get; }

        public abstract void Run(CancellationToken token);

        public static string GetScriptDirectory([CallerFilePath] string scriptPath = "")
        {
            return Path.GetDirectoryName(scriptPath)!;
        }

        public static IEnumerable<string> ReadLines(string path)
        {
            using (var reader = new StreamReader(File.OpenRead(path), Encoding.UTF8))
            {
                string? line = reader.ReadLine();
                while (line != null)
                {
                    yield return line;
                    line = reader.ReadLine();
                }
            }
        }

        public void PrintHeader()
        {
            string version = Version.HasValue ? $" (V{Version})" : "";
            string text = $"* Day {DayNumber} - {Title}{version} *";

            if (writer is TextBoxWriter tbw)
            {
                Color yellow = Color.FromArgb(0xff, 0xff, 0x66);
                tbw.Write(yellow, "* ");
                tbw.Write(text.Substring(2, text.Length - 4));
                tbw.WriteLine(yellow, " *");
            } else
            {
                writer.WriteLine(text);
            }

            writer.WriteLine(new string('=', text.Length));
            writer.WriteLine();
        }
    }
}
