namespace Portau.Domain;

public enum PortauMoveType
{
    Play = 0,
    Swap = 1,
    Trade = 2,
    Mulligan = 3,
    EndTurn = 4,
}

/// <summary>A bot's chosen legal action, translated to JSON by the server adapter.</summary>
public sealed record PortauMove(PortauMoveType Type, string? CardId = null, int? Slot = null);
