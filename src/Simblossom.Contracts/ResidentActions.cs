namespace Simblossom.Contracts;

/// <summary>31.2: what a resident's dialogue can open besides a chat. Only the shopkeeper has a shop today (the counter).</summary>
public static class ResidentActions
{
    public const string ShopLabel = "Shop ›";

    /// <summary>The screen to open for this resident's shop, or null when they have none.</summary>
    public static string? ShopFor(string residentId) => residentId == "shopkeeper" ? "counter" : null;
}
