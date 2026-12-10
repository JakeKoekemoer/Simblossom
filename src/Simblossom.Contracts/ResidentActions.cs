namespace Simblossom.Contracts;

/// <summary>31.2: what a resident's dialogue can open besides a chat. Only the shopkeeper has a shop today (the counter).</summary>
public static class ResidentActions
{
    public const string ShopLabel = "Shop ›";

    /// <summary>The screen to open for this resident's shop, or null when they have none: the shopkeeper has the counter, the Foreman the tool shop (32.2).</summary>
    public static string? ShopFor(string residentId) => residentId switch { "shopkeeper" => "counter", "foreman" => "toolshop", _ => null };

    /// <summary>What the button says: "Shop ›" for the counter, "Tools ›" for the Foreman.</summary>
    public static string ShopLabelFor(string residentId) => residentId == "foreman" ? "Tools ›" : ShopLabel;
}
