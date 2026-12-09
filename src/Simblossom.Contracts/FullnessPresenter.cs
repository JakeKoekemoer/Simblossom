namespace Simblossom.Contracts;

/// <summary>How full a store is, in words, so a bar is never the only cue (P30.31).</summary>
public static class FullnessPresenter
{
    public static string Words(int used, int capacity)
    {
        if (capacity <= 0) return used > 0 ? "Over full" : "No room here";
        if (used > capacity) return "Over full";
        if (used >= capacity) return "Full";
        int percent = used * 100 / capacity;
        if (used == 0) return "Empty";
        if (percent >= 85) return "Nearly full";
        if (percent >= 60) return "Filling up";
        if (percent >= 25) return "Room to spare";
        return "Plenty of room";
    }

    /// <summary>A screen-reader line: "Crop store: Filling up, 14 of 20 spaces".</summary>
    public static string Description(string name, int used, int capacity) =>
        $"{name}: {Words(used, capacity)}, {used} of {capacity} spaces";
}
