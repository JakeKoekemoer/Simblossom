using Simblossom.Contracts;

namespace Simblossom.Engine.Tests;

/// <summary>31.2: which residents have a shop behind their dialogue, so chatting with the shopkeeper can open the counter.</summary>
public class ResidentActionsTests
{
    [Fact]
    public void TheShopkeeper_HasTheCounter() =>
        Assert.Equal("counter", ResidentActions.ShopFor("shopkeeper"));

    [Theory]
    [InlineData("cafe_owner")]
    [InlineData("grandpa")]
    [InlineData("")]
    [InlineData("nobody")]
    public void OtherResidents_HaveNoShopYet(string id) =>
        Assert.Null(ResidentActions.ShopFor(id));

    [Fact]
    public void TheShopButton_ReadsAsAShopButton() =>
        Assert.Equal("Shop ›", ResidentActions.ShopLabel);
}
