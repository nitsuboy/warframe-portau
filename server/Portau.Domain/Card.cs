namespace Portau.Domain;

public enum CardSuit
{
    Suns = 0,
    Moons = 1,
    Blooms = 2,
    Cores = 3,
}

/// <summary>Red/blue is presentation only; suits never affect the rules.</summary>
public enum CardColor
{
    Red = 0,
    Blue = 1,
}

/// <summary>
/// One physical card. A stable <see cref="Id"/> is used on the wire so a hand
/// card keeps its identity across state broadcasts. Normal cards carry a suit
/// and a rank (Ace = 0 … King = 12); Jokers carry neither.
/// </summary>
public sealed record PortauCard(string Id, CardSuit? Suit, int? Rank)
{
    public bool IsJoker => Rank is null;

    /// <summary>The board slot for a normal card. Throws for a Joker.</summary>
    public int Slot => Rank
        ?? throw new InvalidOperationException("A Joker has no fixed slot.");

    public CardColor? Color => Suit switch
    {
        CardSuit.Suns or CardSuit.Moons => CardColor.Red,
        CardSuit.Blooms or CardSuit.Cores => CardColor.Blue,
        _ => null,
    };

    public string RankName => Rank is { } rank ? PortauRanks.Name(rank) : "Joker";

    public string SuitName => Suit?.ToString() ?? "Joker";

    public override string ToString() => IsJoker ? "Joker" : $"{RankName} of {SuitName}";
}

public static class PortauRanks
{
    public const int Count = 13;

    private static readonly string[] Names =
        ["A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K"];

    public static string Name(int rank)
    {
        if (rank is < 0 or >= Count)
        {
            throw new ArgumentOutOfRangeException(nameof(rank));
        }

        return Names[rank];
    }

    public static bool IsValid(int rank) => rank is >= 0 and < Count;
}
