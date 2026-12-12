namespace Portau.Domain;

/// <summary>
/// Placeholder rule set for the new game: both seats secretly pick a number
/// from 1 to 5, the higher pick takes the round, and the first seat to win
/// three rounds takes the match. Replace this file (and <see cref="PortauMatch"/>)
/// with the real rules.
/// </summary>
public static class PortauRules
{
    public const int MinPick = 1;

    public const int MaxPick = 5;

    public const int RoundsToWin = 3;

    public static int PickCount => MaxPick - MinPick + 1;

    public static bool IsValidPick(int pick) => pick is >= MinPick and <= MaxPick;
}
