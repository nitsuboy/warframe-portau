namespace Portau.Domain;

public static class PortauRules
{
    public const int SlotCount = PortauRanks.Count;

    public const int HandSize = 4;

    public const int TradeCost = 1;

    public const int MaxTradesPerMatch = 4;

    /// <summary>Ten consecutive forfeited turns end the match as a draw.</summary>
    public const int ForfeitDrawLimit = 10;

    public static bool IsValidSlot(int slot) => slot is >= 0 and < SlotCount;

    /// <summary>A normal card is playable only on its own empty slot; a Joker on any empty slot.</summary>
    public static bool IsPlayable(PortauCard card, IReadOnlyList<PortauCard?> board) =>
        card.IsJoker
            ? board.Any(slot => slot is null)
            : board[card.Slot] is null;

    /// <summary>True when a Joker on the board can be taken with this real card.</summary>
    public static bool IsSwap(PortauCard card, IReadOnlyList<PortauCard?> board) =>
        !card.IsJoker && board[card.Slot] is { IsJoker: true };
}
