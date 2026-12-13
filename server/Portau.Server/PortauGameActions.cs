using System.Text.Json;
using Portau.Domain;

namespace Portau.Server;

/// <summary>
/// The decoded game action. GameKit forwards actions as opaque JSON, so this is
/// the only place the action shape lives.
/// </summary>
public sealed record PortauAction(string Type, string? CardId = null, int? Slot = null);

/// <summary>Wire codec for Portau actions and bot moves.</summary>
public static class PortauGameActions
{
    public static JsonElement Play(string cardId, int? slot) =>
        JsonSerializer.SerializeToElement(new { type = "play", cardId, slot });

    public static JsonElement Swap(string cardId) =>
        JsonSerializer.SerializeToElement(new { type = "swap", cardId });

    public static JsonElement Trade(string cardId) =>
        JsonSerializer.SerializeToElement(new { type = "trade", cardId });

    public static JsonElement Mulligan() =>
        JsonSerializer.SerializeToElement(new { type = "mulligan" });

    public static JsonElement EndTurn() =>
        JsonSerializer.SerializeToElement(new { type = "endTurn" });

    public static JsonElement Encode(PortauMove move) => move.Type switch
    {
        PortauMoveType.Play => Play(move.CardId!, move.Slot),
        PortauMoveType.Swap => Swap(move.CardId!),
        PortauMoveType.Trade => Trade(move.CardId!),
        PortauMoveType.Mulligan => Mulligan(),
        PortauMoveType.EndTurn => EndTurn(),
        _ => throw new ArgumentOutOfRangeException(nameof(move)),
    };

    public static bool TryDecode(JsonElement action, out PortauAction decoded)
    {
        decoded = default!;

        if (action.ValueKind != JsonValueKind.Object
            || !action.TryGetProperty("type", out var typeElement)
            || typeElement.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        var type = typeElement.GetString();
        string? cardId = null;
        int? slot = null;

        if (action.TryGetProperty("cardId", out var idElement)
            && idElement.ValueKind != JsonValueKind.Null)
        {
            if (idElement.ValueKind != JsonValueKind.String)
            {
                return false;
            }

            cardId = idElement.GetString();
        }

        if (action.TryGetProperty("slot", out var slotElement)
            && slotElement.ValueKind != JsonValueKind.Null)
        {
            if (slotElement.ValueKind != JsonValueKind.Number
                || !slotElement.TryGetInt32(out var value))
            {
                return false;
            }

            slot = value;
        }

        var valid = type switch
        {
            "play" => !string.IsNullOrEmpty(cardId),
            "swap" or "trade" => !string.IsNullOrEmpty(cardId),
            "mulligan" or "endTurn" => true,
            _ => false,
        };

        if (!valid)
        {
            return false;
        }

        decoded = new PortauAction(type!, cardId, slot);
        return true;
    }
}
