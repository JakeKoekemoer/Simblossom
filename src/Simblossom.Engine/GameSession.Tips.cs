using Simblossom.Contracts;
using Simblossom.Domain.Tips;

namespace Simblossom.Engine;

/// <summary>The tutorial: tip cards the first time a place opens, and the How to play guide (content/tips.json).</summary>
public sealed partial class GameSession
{
    /// <summary>The tip to show for a place that just opened (a screen or panel id), or null when there is none left.</summary>
    public TipInfo? NextTip(string place) =>
        !TutorialActive && TipService.Next(Content.Tips.Where(t => TipService.Ready(State, t)).ToList(), State.Flags, place) is { } tip ? new TipInfo(tip.Id, tip.Group, Say(tip.Title), Say(tip.Text)) : null;

    /// <summary>Every topic of the guide in file order, with whether its card has been read on this farm.</summary>
    public IReadOnlyList<GuideTopic> GuideTopics() =>
        Content.Tips.Select(t => new GuideTopic(t.Id, t.Group, Say(t.Title), Say(t.Text), TipService.IsSeen(State.Flags, t.Id))).ToList();

    /// <summary>P22.4: the Field guide for this farm: the tips say the farm's own names ({player}, {farm}…).</summary>
    public Domain.Guide.GuideBook FieldGuide() =>
        Domain.Guide.FieldGuide.Build(Content with { Tips = Content.Tips.Select(t => t with { Title = Say(t.Title), Text = Say(t.Text) }).ToList() });

    private CommandResult DoSeeTip(string id)
    {
        if (!Content.Tips.Any(t => t.Id == id)) return CommandResult.Refused($"There is no tip called '{id}'.");
        State.Flags[TipService.FlagFor(id)] = 1;
        return CommandResult.Done;
    }
}
