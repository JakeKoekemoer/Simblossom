using Simblossom.Contracts;

namespace Simblossom.Engine.Tests;

public class FarmActionPresenterTests
{
    private static FarmAction For(AtHandKind kind, Tool tool = Tool.Hoe, string verb = "Clear", string? debris = null, bool rod = true, bool lesson = false) =>
        FarmActionPresenter.For(kind, tool, verb, debris, rod, lesson);

    [Fact]
    public void WithNothingAtHand_NeitherTheButtonNorTheToolsShow()
    {
        var action = For(AtHandKind.Nothing);

        Assert.False(action.ButtonShown);
        Assert.False(action.DockShown);
    }

    [Theory]
    [InlineData(Tool.Hoe, "Clear", "ui/icons/hoe")]
    [InlineData(Tool.Seeds, "Plant", "ui/icons/seeds")]
    [InlineData(Tool.WateringCan, "Water", "ui/icons/watering_can")]
    [InlineData(Tool.Basket, "Harvest", "ui/icons/basket")]
    public void OnAPlot_TheButtonSaysTheToolsVerb_AndTheToolsShow(Tool tool, string verb, string icon)
    {
        var action = For(AtHandKind.Plot, tool, verb);

        Assert.Equal(new FarmAction(true, verb, icon, true, true), action);
    }

    [Theory]
    [InlineData("rock", "Clear", "ui/icons/hoe")]
    [InlineData("stump", "Clear", "ui/icons/hoe")]
    [InlineData("mushrooms", "Pick", "props/mushrooms")]
    public void AtDebris_TheButtonClearsOrPicks_WhateverToolIsInHand(string debris, string label, string icon)
    {
        var action = For(AtHandKind.Debris, Tool.Seeds, "Plant", debris);

        Assert.Equal(new FarmAction(true, label, icon, true, false), action);
    }

    [Fact]
    public void AtClutter_TheButtonClears() =>
        Assert.Equal(new FarmAction(true, "Clear", "ui/icons/hoe", true, false), For(AtHandKind.Clutter, Tool.WateringCan, "Water"));

    [Fact]
    public void AtThePond_TheButtonFishes() =>
        Assert.Equal(new FarmAction(true, "Fish", "ui/icons/rod", true, false), For(AtHandKind.Pond));

    [Fact]
    public void AtThePondWithNoRod_TheButtonSaysSoAndIsOff() =>
        Assert.Equal(new FarmAction(true, "No rod", "ui/icons/rod", false, false), For(AtHandKind.Pond, rod: false));

    [Fact]
    public void WhenALessonPointsAtTheTools_TheyShowAwayFromAPlot()
    {
        var action = For(AtHandKind.Nothing, lesson: true);

        Assert.True(action.DockShown);
        Assert.False(action.ButtonShown);
    }
}
