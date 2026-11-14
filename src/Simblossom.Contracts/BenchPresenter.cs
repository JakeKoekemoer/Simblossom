namespace Simblossom.Contracts;

/// <summary>The stamina pill's words (SB-29): "Stamina 100 / 100 · Rested ×3". Numbers and words, never colour alone.</summary>
public static class StaminaPresenter
{
    public static string Words(int current, int max, int restedCharges) =>
        $"Stamina {current} / {max}" + (restedCharges > 0 ? $" · Rested ×{restedCharges}" : "");
}

/// <summary>The words of the bench scene (SB-25, SB-29), kept out of the views so they can be tested.</summary>
public static class BenchPresenter
{
    /// <summary>"Resting" while the bar fills, "Rested" once it is full.</summary>
    public static string RestWords(bool full) => full ? "Rested" : "Resting";
}
