namespace Portau.Domain;

/// <summary>
/// The 2/4/7 placement score. Distances are measured in slots to the nearest
/// occupied card on each side; Jokers count as occupied.
/// </summary>
public static class PortauScoring
{
    public static int Points(IReadOnlyList<PortauCard?> board, int slot)
    {
        if (slot < 0 || slot >= board.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(slot));
        }

        var left = NearestOccupied(board, slot, -1);
        var right = NearestOccupied(board, slot, 1);

        if (left < 0 || right < 0)
        {
            return 2;
        }

        return slot - left == right - slot ? 7 : 4;
    }

    private static int NearestOccupied(IReadOnlyList<PortauCard?> board, int slot, int step)
    {
        for (var i = slot + step; i >= 0 && i < board.Count; i += step)
        {
            if (board[i] is not null)
            {
                return i;
            }
        }

        return -1;
    }
}
