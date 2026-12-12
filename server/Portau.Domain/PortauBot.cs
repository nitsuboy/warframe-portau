namespace Portau.Domain;

/// <summary>
/// Placeholder bot: uniform random pick. Swap for a strategy once the real
/// rules exist.
/// </summary>
public static class PortauBot
{
    public static int Choose(Random? random = null)
    {
        var rng = random ?? Random.Shared;
        return rng.Next(PortauRules.MinPick, PortauRules.MaxPick + 1);
    }
}
