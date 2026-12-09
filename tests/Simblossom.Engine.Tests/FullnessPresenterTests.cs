using Simblossom.Contracts;

namespace Simblossom.Engine.Tests;

public class FullnessPresenterTests
{
    [Theory]
    [InlineData(0, 20, "Empty")]
    [InlineData(2, 20, "Plenty of room")]
    [InlineData(5, 20, "Room to spare")]
    [InlineData(12, 20, "Filling up")]
    [InlineData(17, 20, "Nearly full")]
    [InlineData(20, 20, "Full")]
    [InlineData(25, 20, "Over full")]
    [InlineData(0, 0, "No room here")]
    [InlineData(3, 0, "Over full")]
    public void TheWords_FollowHowFullItIs(int used, int capacity, string expected) =>
        Assert.Equal(expected, FullnessPresenter.Words(used, capacity));

    [Fact]
    public void TheDescription_SaysTheNumbersToo() =>
        Assert.Equal("Crop store: Filling up, 14 of 20 spaces", FullnessPresenter.Description("Crop store", 14, 20));
}
