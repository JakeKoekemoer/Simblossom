using Simblossom.Domain.State;

namespace Simblossom.Domain.Story;

/// <summary>
/// Fills the tokens of story text (Appendix C0): {player} (also {name}, which the walkthrough uses), {farm}, {season}, {weekday} and the pronouns
/// {they}, {them}, {their} chosen on New farm. Lines are written so they read well for every choice.
/// </summary>
public static class StoryText
{
    public static string Format(string text, GameState s)
    {
        if (text.IndexOf('{') < 0) return text;

        (string they, string them, string their) = s.Player.Pronouns switch
        {
            "she" or "she/her" => ("she", "her", "her"),
            "he" or "he/him" => ("he", "him", "his"),
            _ => ("they", "them", "their"),
        };

        return text
            .Replace("{player}", s.Player.Name)
            .Replace("{name}", s.Player.Name)
            .Replace("{farm}", s.Player.FarmName)
            .Replace("{season}", s.Date.Season.ToString())
            .Replace("{weekday}", s.Date.Weekday.ToString())
            .Replace("{they}", they)
            .Replace("{them}", them)
            .Replace("{their}", their);
    }
}
