namespace Portau.Domain;

/// <summary>Builds and shuffles the 56-card Portau deck.</summary>
public static class PortauDeck
{
    public const int JokerCount = 4;

    public static IReadOnlyList<PortauCard> Full()
    {
        var cards = new List<PortauCard>(4 * PortauRanks.Count + JokerCount);

        foreach (var suit in Enum.GetValues<CardSuit>())
        {
            for (var rank = 0; rank < PortauRanks.Count; rank++)
            {
                cards.Add(new PortauCard($"{suit.ToString().ToLowerInvariant()}-{rank}", suit, rank));
            }
        }

        for (var joker = 0; joker < JokerCount; joker++)
        {
            cards.Add(new PortauCard($"joker-{joker}", null, null));
        }

        return cards;
    }

    public static List<PortauCard> Shuffled(Random random)
    {
        var deck = Full().ToList();
        for (var i = deck.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (deck[i], deck[j]) = (deck[j], deck[i]);
        }

        return deck;
    }
}
