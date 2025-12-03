using System.Text.RegularExpressions;

namespace AOC2023.Day7
{
    internal class Day7(TextWriter writer) : DayBase(writer)
    {
        public override int DayNumber => 7;
        public override string Title => "Camel Cards";

        private readonly Regex handPtn = new(@"^([2-9TJQKA]{5}) (\d+)$");

        public override void Run(CancellationToken token)
        {
            string inputPath = Path.Combine(GetScriptDirectory(), "input.txt");

            // Parse hands
            List<Hand> hands1 = new();
            List<Hand2> hands2 = new();
            foreach (string line in ReadLines(inputPath))
            {
                Match match = handPtn.Match(line);
                if (!match.Success)
                {
                    throw new Exception($"Failed match on line: {line}");
                }
                string cards = match.Groups[1].Value;
                int bid = int.Parse(match.Groups[2].Value);
                hands1.Add(new Hand(cards, bid));
                hands2.Add(new Hand2(cards, bid));
            }

            // Part 1: sort hands by strength & sum winnings
            hands1.Sort();
            writer.WriteLine("Hands from weakest to strongest (J = jack):");
            int winnings1 = CountWinnings(hands1);
            writer.WriteLine();

            // Part 2: same, but J is joker instead of jack
            hands2.Sort();
            writer.WriteLine("Hands from weakest to strongest (J = joker):");
            int winnings2 = CountWinnings(hands2);
            writer.WriteLine();

            writer.WriteLine($"Total winnings (J = jack): {winnings1}");
            writer.WriteLine($"Total winnings (J = joker): {winnings2}");
        }

        private int CountWinnings<T>(IEnumerable<T> hands) where T : Hand
        {
            int rank = 1;
            int numHands = hands.Count();

            int winnings = 0;
            foreach (Hand hand in hands)
            {
                winnings += rank * hand.Bid;

                // Only print the first and last 10
                if (rank <= 10 || rank > numHands - 10)
                {
                    writer.WriteLine($"{rank}. {hand.Cards} ({hand.Type})");
                }
                else if (rank == 11)
                {
                    writer.WriteLine("...");
                }

                rank++;
            }
            return winnings;
        }
    }

    internal enum HandType
    {
        FiveOfAKind = 7,
        FourOfAKind = 6,
        FullHouse = 5,
        ThreeOfAKind = 4,
        TwoPair = 3,
        OnePair = 2,
        HighCard = 1
    }

    internal class Hand : IComparable<Hand>
    {
        public readonly string Cards;
        public readonly int[] CardValues;
        public readonly int Bid;
        public readonly HandType Type;

        public Hand(string cards, int bid)
        {
            if (cards.Length != 5)
            {
                throw new Exception("number of cards in hand is not 5");
            }
            Cards = cards;
            CardValues = Cards.Select(GetCardValue).ToArray();
            Bid = bid;
            Type = GetHandType();
        }

        public int CompareTo(Hand? other)
        {
            if (other == null)
            {
                throw new Exception("comparing with null hand");
            }
            // Stronger type wins
            if (Type != other.Type)
            {
                return Type.CompareTo(other.Type);
            }
            // Else, compare cards from left to right
            foreach ((var card, var otherCard) in CardValues.Zip(other.CardValues))
            {
                if (card != otherCard)
                {
                    return card.CompareTo(otherCard);
                }
            }
            return 0;
        }

        protected virtual int GetCardValue(char c)
        {
            if (c >= '2' && c <= '9')
            {
                return c - '0';
            }
            return c switch
            {
                'T' => 10,
                'J' => 11,
                'Q' => 12,
                'K' => 13,
                'A' => 14,
                _ => throw new Exception($"Invalid card {c}")
            };
        }

        protected virtual List<int> GetCardCounts()
        {
            // Count how often each type of card occurs &
            // return the counts, descending
            return Cards.GroupBy(c => c)
                .Select(g => g.Count())
                .OrderBy(amt => -amt).ToList();
        }

        protected HandType GetHandType()
        {
            var counts = GetCardCounts();

            // Determine type from highest and second-highest count
            switch (counts[0])
            {
                case 5:
                    return HandType.FiveOfAKind;
                case 4:
                    return HandType.FourOfAKind;
                case 3:
                    return counts[1] == 2 ? HandType.FullHouse
                        : HandType.ThreeOfAKind;
                case 2:
                    return counts[1] == 2 ? HandType.TwoPair
                        : HandType.OnePair;
                case 1:
                    return HandType.HighCard;
                default:
                    throw new Exception("Impossible card amounts");
            }
        }
    }

    // For Part 2
    internal class Hand2(string cards, int bid) : Hand(cards, bid)
    {
        protected override int GetCardValue(char c)
        {
            // Jokers are worth 1, otherwise the same as Part 1
            if (c == 'J')
            {
                return 1;
            }
            return base.GetCardValue(c);
        }

        protected override List<int> GetCardCounts()
        {
            // Jokers count towards the most common other card value
            int numJokers = Cards.Count(c => c == 'J');
            var counts = Cards.Where(c => c != 'J')
                .GroupBy(c => c)
                .Select(g => g.Count())
                .OrderBy(amt => -amt).ToList();
            if (counts.Count > 0)
            {
                counts[0] += numJokers;
            }
            else
            {
                // only Js; return { numJokers }
                counts.Add(numJokers);
            }
            return counts;
        }
    }
}
