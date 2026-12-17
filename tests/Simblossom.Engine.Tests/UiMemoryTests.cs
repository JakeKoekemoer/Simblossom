using Simblossom.Contracts;

namespace Simblossom.Engine.Tests;

/// <summary>What a screen remembers (its tab, its pick) while it is not built: screens are dropped as soon as they are left.</summary>
public class UiMemoryTests
{
    [Fact]
    public void ARememberedValue_ComesBack_ForTheSameScreenAndKey()
    {
        var memory = new UiMemory();
        memory.Set("journal", "tab", "Order slips");
        Assert.Equal("Order slips", memory.Get("journal", "tab"));
    }

    [Fact]
    public void NothingRemembered_GivesNull()
    {
        var memory = new UiMemory();
        Assert.Null(memory.Get("journal", "tab"));
        memory.Set("journal", "tab", "Pond");
        Assert.Null(memory.Get("satchel", "tab"));      // another screen
        Assert.Null(memory.Get("journal", "selected"));  // another key
    }

    [Fact]
    public void SettingNull_Forgets()
    {
        var memory = new UiMemory();
        memory.Set("kitchen", "selected", "soup");
        memory.Set("kitchen", "selected", null);
        Assert.Null(memory.Get("kitchen", "selected"));
    }

    [Fact]
    public void Clear_ForgetsEverything()
    {
        var memory = new UiMemory();
        memory.Set("a", "tab", "x");
        memory.Set("b", "tab", "y");
        memory.Clear();
        Assert.Null(memory.Get("a", "tab"));
        Assert.Null(memory.Get("b", "tab"));
    }
}
