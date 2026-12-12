using System.Text.Json;

namespace Portau.Server;

/// <summary>
/// Wire codec for the game's actions. GameKit forwards actions as opaque
/// <see cref="JsonElement"/>s, so the shape lives here and nowhere else.
/// </summary>
public static class PortauGameActions
{
    public static JsonElement Pick(int pick) =>
        JsonSerializer.SerializeToElement(new { pick });

    public static bool TryDecodePick(JsonElement action, out int pick)
    {
        pick = 0;
        return action.ValueKind == JsonValueKind.Object
            && action.TryGetProperty("pick", out var value)
            && value.ValueKind == JsonValueKind.Number
            && value.TryGetInt32(out pick);
    }
}
