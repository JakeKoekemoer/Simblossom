using Simblossom.Contracts;

namespace Simblossom.Engine.Tests;

/// <summary>31.2: which residents have a shop behind their dialogue, so chatting with the shopkeeper can open the counter.</summary>
public class ResidentActionsTests
{
    [Fact]
    public void TheShopkeeper_HasTheCounter() =>
        Assert.Equal("counter", ResidentActions.ShopFor("shopkeeper"));

    [Fact]
    public void TheForeman_HasTheToolShop() =>
        Assert.Equal("toolshop", ResidentActions.ShopFor("foreman"));

    [Fact]
    public void EachShop_HasItsOwnLabel()
    {
        Assert.Equal("Shop ›", ResidentActions.ShopLabelFor("shopkeeper"));
        Assert.Equal("Tools ›", ResidentActions.ShopLabelFor("foreman"));
    }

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
