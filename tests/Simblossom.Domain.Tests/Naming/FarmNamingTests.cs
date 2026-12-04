using Simblossom.Domain.Naming;

namespace Simblossom.Domain.Tests.Naming;

/// <summary>P20: the farm name follows the player's name, and the Suggest button uses it.</summary>
public class FarmNamingTests
{
    [Fact]
    public void TheFirstSuggestion_IsTheFarmOfThePlayer()
    {
        Assert.Equal("Rowan's Farm", FarmNaming.Suggestions("Rowan")[0]);
        Assert.Equal("Sam's Farm", FarmNaming.Suggestions("Sam")[0]);
    }

    [Fact]
    public void TheNameBasedSuggestionsComeFirst_ThenTheFixedNames()
    {
        var all = FarmNaming.Suggestions("Rowan");

        Assert.Equal(["Rowan's Farm", "Rowan's Patch", "Rowan's Acre", "Little Rowan"], all.Take(4));
        Assert.Equal(["Bramble End", "Willow Patch", "Foxglove Farm", "Little Ashby", "Hollyhock Farm"], all.Skip(4));
    }

    [Fact]
    public void EveryName_FitsTheFarmNameField_EvenForALongPlayerName()
    {
        foreach (string name in new[] { "Al", "Rowan", "Bartholomew Jo", "A very very long name indeed" })
            Assert.All(FarmNaming.Suggestions(name), s => Assert.True(s.Length <= FarmNaming.MaxFarmNameLength, $"{name}: {s}"));
    }

    [Fact]
    public void ALongName_IsShortenedNotDropped()
    {
        var first = FarmNaming.Suggestions("Bartholomew Jo")[0];

        Assert.StartsWith("Bartholomew", first);
        Assert.EndsWith("'s Farm", first);
    }

    [Fact]
    public void ANameWithSpaces_IsTrimmed_AndAnEmptyNameFallsBackToTheDefault()
    {
        Assert.Equal("Rowan's Farm", FarmNaming.Suggestions("  Rowan  ")[0]);
        Assert.Equal("Rowan's Farm", FarmNaming.Suggestions("")[0]);
        Assert.Equal("Rowan's Farm", FarmNaming.Suggestions("   ")[0]);
        Assert.Equal("Rowan's Farm", FarmNaming.Suggestions(null)[0]);
    }

    [Fact]
    public void TheSuggestions_AreDistinct_AndTheSameEveryTime()
    {
        var a = FarmNaming.Suggestions("Rowan");
        var b = FarmNaming.Suggestions("Rowan");

        Assert.Equal(a, b);
        Assert.Equal(a.Count, a.Distinct().Count());
    }

    [Fact]
    public void TheNth_WrapsAround_SoSuggestKeepsCycling()
    {
        var all = FarmNaming.Suggestions("Rowan");

        Assert.Equal(all[0], FarmNaming.Nth("Rowan", 0));
        Assert.Equal(all[3], FarmNaming.Nth("Rowan", 3));
        Assert.Equal(all[0], FarmNaming.Nth("Rowan", all.Count));
        Assert.Equal(all[^1], FarmNaming.Nth("Rowan", -1));
    }
}
