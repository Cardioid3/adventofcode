using System.Diagnostics;
using System.Runtime.CompilerServices;

string day = args.Length > 0 ? args[0] : PromptDayNumber();
RunDay(day);

static string PromptDayNumber()
{
    Console.Write("Day number: ");
    var inp = Console.ReadLine() ?? "";
    Console.WriteLine();
    return inp;
}

static void RunDay(string day, [CallerFilePath] string thisPath = "")
{
    if (!int.TryParse(day, out int number))
    {
        PrintError($"Day number '{day}' is not an integer");
        return;
    }

    if (number < 1 || number > 25)
    {
        PrintError($"Day number {number} out of range");
        return;
    }

    var dayDir = Directory.GetDirectories(Path.GetDirectoryName(thisPath)!, $"Day {number:00} - *")
        .FirstOrDefault();

    if (dayDir == null)
    {
        PrintError($"Day {number} directory not found");
        return;
    }

    Console.WriteLine($"Running day {number}...");
    try
    {
        Directory.SetCurrentDirectory(dayDir);
        Process.Start("java", $"Day{number}.java");
    }
    catch (Exception ex)
    {
        PrintError($"Error running day: {ex.Message}");
    }
}

static void PrintError(string message)
{
    var prevColor = Console.ForegroundColor;
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine(message);
    Console.ForegroundColor = prevColor;
}
