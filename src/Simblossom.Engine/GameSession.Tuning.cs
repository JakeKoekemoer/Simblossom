using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.Player;
using Simblossom.Domain.State;

namespace Simblossom.Engine;

public sealed partial class GameSession
{
    /// <summary>
    /// The player changed the game's numbers (Appendix B30): this farm uses them from now on. What is paid for, growing or forecast is
    /// left alone; sizes are worked out again, and a smaller one never throws anything away.
    /// </summary>
    public void Retune(GameContent content, FarmLayout? layout = null)
    {
        Content = content;
        InventoryService.Configure(State.Inventory, content);
        State.Inventory.Satchel.Capacity = InventoryService.SatchelCapacity(State.Tools.SatchelLevel, content);
        State.Inventory.Storage.Capacity = InventoryService.StorageCapacity(State.Level(Buildings.Shed), State.StorageSheds, State.HarvestCrates, content);
        var stamina = State.Player.Stamina;
        stamina.Max = StaminaService.Max(State.Level(Buildings.Farmhouse), content);
        stamina.Current = Math.Min(stamina.Current, stamina.Max);
        _companion = null; // Grandpa picks up the new walking speed
        if (layout is not null && World is not null) AttachWorld(layout);
        Touch();
    }
}
