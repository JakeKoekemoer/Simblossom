using Simblossom.App.Controls;
using Simblossom.Contracts;
using Simblossom.Domain.Fishing;

namespace Simblossom.App.Screens.Farm;

/// <summary>The pond (SB-9): the card that opens when the farmer reaches the fishing spot.</summary>
public sealed partial class FarmScreen
{
    private void ShowPondCard()
    {
        if (_session is null) return;
        string state = PondText.Words(_session.PondMood);
        string? rod = _session.RodName;
        string detail = rod is null ? state : $"{state} · {rod}";

        var buttons = new List<(string Id, string Text, ButtonKind Kind, Action OnTap)>();
        if (rod is null)
        {
            buttons.Add(("farm.pond.cast", "Cast a line", ButtonKind.NotYet, () => ShowToast("You need a rod")));
        }
        else
        {
            buttons.Add(("farm.pond.cast", "Cast a line", ButtonKind.Main, () =>
            {
                var result = Do(new CastLine());
                if (result.Reason is not null) ShowToast(result.Reason);
                else CloseCards();
            }));
        }
        buttons.Add(("farm.pond.almanac", "Pond almanac", ButtonKind.Option, () => Go("journal:pond")));

        _cardIds = ("farm.pond.title", "farm.pond.state", "farm.pond.close");
        ShowCard("pond", "The pond", detail, buttons.ToArray());
    }
}
