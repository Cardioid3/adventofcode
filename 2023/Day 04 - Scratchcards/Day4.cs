using System.Text.RegularExpressions;

namespace AOC2023.Day4
{
    internal class Day4(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 4;
        public override string Title => "Scratchcards";

        private readonly Regex linePtn = new(@"^Card +(\d+): ([\d ]*) \| ([\d ]*)$");

        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");

            // Part 1: total number of points for all cards
            int totalPoints = 0;
            // Part 2: total number of cards including copies
            int totalCards = 0;

            // Number of copies won for each card (excl. the originals)
            Dictionary<int, int> numCopies = new();

            foreach (string line in ReadLines(inputPath))
            {
                Match match = linePtn.Match(line);
                if (!match.Success)
                {
                    writer.WriteLine("Failed to parse line: " + line);
                    continue;
                }
                var card = int.Parse(match.Groups[1].Value);

                // Number of instances of this card
                var cardAmount = 1 + numCopies.GetValueOrDefault(card);
                totalCards += cardAmount;

                var winningNumbers = match.Groups[2].Value
                    .Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse);
                var myNumbers = match.Groups[3].Value
                    .Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse);

                int myWinning = winningNumbers.Intersect(myNumbers).Count();
                writer.WriteLine($"Card {card}: {cardAmount} instances, {myWinning} winning numbers");
                if (myWinning > 0)
                {
                    // P1: each winning number doubles the card's points
                    totalPoints += 1 << (myWinning - 1);

                    // P2: each winning number adds cardAmount copies of the ith next card
                    for (int i = 0; i < myWinning; i++)
                    {
                        int nextCard = card + 1 + i;
                        int cardCopies = numCopies.GetValueOrDefault(nextCard);
                        cardCopies += cardAmount;
                        numCopies[nextCard] = cardCopies;
                    }
                }
            }
            writer.WriteLine($"Total points won: {totalPoints}");
            writer.WriteLine($"Total number of cards: {totalCards}");
        }
    }
}
