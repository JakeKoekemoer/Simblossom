using Simblossom.Domain.Content;
using Simblossom.Domain.Farming;
using Simblossom.Domain.State;

namespace Simblossom.Domain.Construction;

/// <summary>One bar on the café restoration screen: how much is needed, how much has been given, how much you hold.</summary>
public readonly record struct CafeNeed(string Item, string Name, int Needed, int Given, int Have)
{
    public bool Full => Given >= Needed;
}

/// <summary>The café restoration (Appendix B17 "Restoration", C story): the café's side of <see cref="RestorationService"/>.</summary>
public static class CafeService
{
    public const string CoinsItem = "coins";
    public const int MinChapter = 2;

    public static bool IsOpen(GameState s) => RestorationService.IsOpen(s, Buildings.Cafe);

    public static IReadOnlyList<CafeNeed> Needs(GameState s, GameContent content) => RestorationService.Needs(s, content, Buildings.Cafe);

    public static bool AllFull(GameState s, GameContent content) => RestorationService.AllFull(s, content, Buildings.Cafe);

    public static ActionResult Give(GameState s, GameContent content, string item, int chapter) =>
        RestorationService.Give(s, content, Buildings.Cafe, item, chapter);

    public static ActionResult Reopen(GameState s, GameContent content, int chapter) =>
        RestorationService.Reopen(s, content, Buildings.Cafe, chapter);
}
