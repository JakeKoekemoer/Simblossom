using Simblossom.Domain.Content;
using Simblossom.Domain.State;

namespace Simblossom.Engine.Tests;

/// <summary>A running farm takes new numbers straight away (Appendix B30).</summary>
public class RetuneTests
{
    private static GameContent With(int satchel = 40, int storage = 60, int stamina = 100) => Farm.Content with
    {
        Inventory = Farm.Content.Inventory with
        {
            SatchelSpaces = [satchel, satchel + 20, satchel + 40],
            StorageSpaces = [storage, storage, storage, storage, storage],
        },
        Stamina = Farm.Content.Stamina with { BaseMax = stamina },
    };

    [Fact]
    public void BagsShedAndStamina_FollowTheNewNumbers()
    {
        var farm = new Farm();

        farm.Session.Retune(With(satchel: 80, storage: 200, stamina: 150));

        Assert.Equal(80, farm.State.Inventory.Satchel.Capacity);
        Assert.Equal(200, farm.State.Inventory.Storage.Capacity);
        Assert.Equal(150, farm.State.Player.Stamina.Max);
        Assert.Equal(80, farm.Session.Snapshot.Inventory.SatchelCapacity);
    }

    [Fact]
    public void LoweringASize_NeverThrowsAnythingAway()
    {
        var farm = new Farm();
        farm.State.Inventory.Storage.AddUpTo("timber", Quality.Standard, 120);

        farm.Session.Retune(With(storage: 1, stamina: 40));

        Assert.Equal(120, farm.State.Inventory.Storage.Count("timber"));
        Assert.Equal(1, farm.State.Inventory.Storage.Capacity);
        Assert.Equal(40, farm.State.Player.Stamina.Current);
    }

    [Fact]
    public void WhatIsAlreadyGrowing_StaysAsItIs()
    {
        var farm = new Farm();
        var plot = farm.State.Fields[NewGame.HomeFieldId].Plots[0];
        farm.State.Wallet.Coins = 77;

        farm.Session.Retune(With());

        Assert.Equal(77, farm.State.Wallet.Coins);
        Assert.Same(plot, farm.State.Fields[NewGame.HomeFieldId].Plots[0]);
    }
}
