using Simblossom.Domain.Player;

namespace Simblossom.Domain.Tests.Player;

/// <summary>SB-29: the rested buff. The next three tool actions that would cost stamina cost nothing.</summary>
public class StaminaRestedTests
{
    private static readonly Simblossom.Domain.Content.GameContent Content = TestContent.Real;

    [Fact]
    public void ACostedAction_UsesACharge_NotStamina()
    {
        var s = new Stamina(100, 100) { RestedCharges = 3 };
        Assert.True(StaminaService.Spend(s, 4, Content).Ok);
        Assert.Equal((100, 2), (s.Current, s.RestedCharges));
    }

    [Fact]
    public void AFreeAction_NeverUsesACharge()
    {
        var s = new Stamina(100, 100) { RestedCharges = 3 };
        StaminaService.Spend(s, 0, Content);
        Assert.Equal(3, s.RestedCharges);
    }

    [Fact]
    public void ThreeCostedActionsAreFree_TheFourthPays()
    {
        var s = new Stamina(100, 100) { RestedCharges = 3 };
        for (int i = 0; i < 3; i++) StaminaService.Spend(s, 5, Content);
        Assert.Equal((100, 0), (s.Current, s.RestedCharges));
        StaminaService.Spend(s, 5, Content);
        Assert.Equal(95, s.Current);
    }

    [Fact]
    public void WithChargesLeft_EvenAtZeroStamina_AnActionMayStart()
    {
        var s = new Stamina(0, 100) { RestedCharges = 1 };
        Assert.True(StaminaService.Check(s, Content).Ok);
        Assert.False(StaminaService.Check(new Stamina(0, 100), Content).Ok);
    }

    [Fact]
    public void GrantSetsThree_NeverStacks_AndCannotBeRefreshedWhileActive()
    {
        var s = new Stamina(100, 100);
        Assert.True(StaminaService.GrantRested(s, 3));
        Assert.Equal(3, s.RestedCharges);

        StaminaService.Spend(s, 2, Content);
        Assert.False(StaminaService.GrantRested(s, 3), "refreshing while it is active is refused");
        Assert.Equal(2, s.RestedCharges);

        s.RestedCharges = 0;
        Assert.True(StaminaService.GrantRested(s, 3));
        Assert.Equal(3, s.RestedCharges);
    }

    [Fact]
    public void Sleeping_ClearsIt()
    {
        var s = new Stamina(40, 100) { RestedCharges = 2 };
        StaminaService.Sleep(s);
        Assert.Equal((100, 0), (s.Current, s.RestedCharges));
    }

    [Fact]
    public void TheWordsMentionTheBuffWhenItIsActive()
    {
        Assert.Equal("Stamina 100 / 100", StaminaService.Words(new Stamina(100, 100)));
        Assert.Equal("Stamina 100 / 100 · Rested ×3", StaminaService.Words(new Stamina(100, 100) { RestedCharges = 3 }));
    }
}
