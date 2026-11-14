namespace Simblossom.Contracts;

/// <summary>The words of the bench scene (SB-25, SB-29), kept out of the views so they can be tested.</summary>
public static class BenchPresenter
{
    /// <summary>"Resting" while the bar fills, "Rested" once it is full.</summary>
    public static string RestWords(bool full) => full ? "Rested" : "Resting";
}
