using Simblossom.Domain.Calendar;
using Simblossom.Domain.Content;
using Simblossom.Domain.Economy;
using Simblossom.Domain.Farming;
using Simblossom.Domain.Inventory;
using Simblossom.Domain.State;

namespace Simblossom.Domain.Construction;

/// <summary>
/// Hens and ducks, beehives, the orchard and the trees by the cottage (Appendix B13), the farm stand and egg stand
/// (B9), and the farmhand (B17). Everything is kept in the save's flags, so nothing here needs a save format of its own.
/// </summary>
public static class AnimalService
{
    public const string CoopFed = "coop.fed";
    public const string EggTray = "tray.egg";
    public const string DuckTray = "tray.duck";
    public const string HoneyTray = "tray.honey";
    public const string HiveClock = "clock.hive";
    public const string AppleTray = "tray.apple";
    public const string OrchardClock = "clock.orchard";
    public const string HouseAppleTray = "tray.houseapple";
    public const string HouseClock = "clock.house";
    public const string Hutches = "count.hutch";
    public const string Hives = "count.hives";
    public const string Orchards = "count.orchard";
    public const string StandBuilt = "count.stand";
    public const string StandNote = "stand";

    private static int Flag(GameState s, string key) => s.Flags.GetValueOrDefault(key);

    /// <summary>Hens: the coop's by level (1, 2, 4, 4, 4), plus one per chicken hutch.</summary>
    public static int Hens(GameState s)
    {
        int[] byLevel = [1, 2, 4, 4, 4];
        return byLevel[Math.Clamp(s.Level(Buildings.Coop), 1, 5) - 1] + Flag(s, Hutches);
    }

    /// <summary>The coop starts empty: the first hen arrives in Chapter 2 (a gift). Until then there are none.</summary>
    public static int HensPresent(GameState s) => Flag(s, "hens.arrived") == 0 ? 0 : Hens(s);

    public static int Ducks(GameState s) => Flag(s, "hens.arrived") != 0 && s.Level(Buildings.Coop) >= 4 ? 2 : 0;

    public static bool HasEggStand(GameState s) => s.Level(Buildings.Coop) >= 5;

    // ---- the night (step 4) ----

    /// <summary>Eggs, honey and apples. Returns what appeared, for the morning summary.</summary>
    public static NightFarmProduce Night(GameState s, GameContent content, Season season)
    {
        var animals = content.Rules.Animals;
        int eggs = 0, ducks = 0, honey = 0, apples = 0;

        // A hen fed today lays one egg tomorrow; a day without a visit: no egg, nothing else happens.
        if (Flag(s, CoopFed) != 0)
        {
            eggs = HensPresent(s);
            ducks = Ducks(s);
            s.Flags[EggTray] = Flag(s, EggTray) + eggs;
            s.Flags[DuckTray] = Flag(s, DuckTray) + ducks;
        }
        s.Flags[CoopFed] = 0;

        int hives = Flag(s, Hives);
        if (hives > 0)
        {
            s.Flags[HiveClock] = Flag(s, HiveClock) + 1;
            if (s.Flags[HiveClock] >= animals.HoneyEveryNights)
            {
                s.Flags[HiveClock] = 0;
                int before = Flag(s, HoneyTray);
                s.Flags[HoneyTray] = Math.Min(hives * animals.HoneyPerHiveMax, before + hives);
                honey = s.Flags[HoneyTray] - before;
            }
        }

        if (season == Season.Autumn)
        {
            if (Flag(s, Orchards) > 0)
            {
                s.Flags[OrchardClock] = Flag(s, OrchardClock) + 1;
                if (s.Flags[OrchardClock] >= animals.OrchardEveryNights)
                {
                    s.Flags[OrchardClock] = 0;
                    int before = Flag(s, AppleTray);
                    s.Flags[AppleTray] = animals.OrchardApples;
                    apples += animals.OrchardApples - before;
                }
            }
            if (s.Level(Buildings.Farmhouse) >= 6)
            {
                s.Flags[HouseClock] = Flag(s, HouseClock) + 1;
                if (s.Flags[HouseClock] >= animals.OrchardEveryNights)
                {
                    s.Flags[HouseClock] = 0;
                    int before = Flag(s, HouseAppleTray);
                    s.Flags[HouseAppleTray] = animals.HouseApples;
                    apples += animals.HouseApples - before;
                }
            }
        }

        return new NightFarmProduce(eggs + ducks, honey, apples);
    }

    // ---- collecting ----

    /// <summary>The coop visit: take the tray, feed the hens. Needs at least one hen.</summary>
    public static ActionResult CollectEggs(GameState s, GameContent content)
    {
        if (HensPresent(s) == 0) return ActionResult.Refused("There are no hens yet. A neighbour's hen needs a home: she'll come with the story.");

        int eggs = Flag(s, EggTray), duck = Flag(s, DuckTray);
        if (!Fits(s, eggs + duck)) return ActionResult.Refused(InventoryService.BothFull);

        Give(s, "egg", eggs);
        Give(s, "duck_egg", duck);
        s.Flags[EggTray] = 0;
        s.Flags[DuckTray] = 0;
        bool alreadyFed = Flag(s, CoopFed) != 0;
        s.Flags[CoopFed] = 1;

        string fed = alreadyFed ? "" : " The hens are fed.";
        if (eggs + duck == 0) return ActionResult.DoneWithNote($"No eggs yet.{fed}".Trim());
        return ActionResult.DoneWithNote($"Collected {Words(eggs, "egg")}{(duck > 0 ? $" and {Words(duck, "duck egg")}" : "")}.{fed}");
    }

    public static ActionResult CollectHoney(GameState s)
    {
        int honey = Flag(s, HoneyTray);
        if (Flag(s, Hives) == 0) return ActionResult.Refused("There are no beehives yet.");
        if (honey == 0) return ActionResult.Refused("No honey yet: a jar every 4 nights.");
        if (!Fits(s, honey)) return ActionResult.Refused(InventoryService.BothFull);

        Give(s, "honey", honey);
        s.Flags[HoneyTray] = 0;
        return ActionResult.DoneWithNote($"Collected {Words(honey, "jar")} of honey.");
    }

    public static ActionResult CollectApples(GameState s)
    {
        int apples = Flag(s, AppleTray) + Flag(s, HouseAppleTray);
        if (apples == 0) return ActionResult.Refused("No apples waiting. They ripen in autumn.");
        if (!Fits(s, apples)) return ActionResult.Refused(InventoryService.BothFull);

        Give(s, "apple", apples);
        s.Flags[AppleTray] = 0;
        s.Flags[HouseAppleTray] = 0;
        return ActionResult.DoneWithNote($"Picked {Words(apples, "apple")}.");
    }

    private static bool Fits(GameState s, int n) => n <= 0 || s.Inventory.Satchel.Free + s.Inventory.Storage.Free >= n;

    private static void Give(GameState s, string item, int n)
    {
        if (n <= 0) return;
        var added = InventoryService.Add(s.Inventory, item, Quality.Standard, n);
        if (!added.Result.Ok) InventoryService.AddToStorageFirst(s.Inventory, item, Quality.Standard, n);
    }

    private static string Words(int n, string noun) => n == 1 ? $"1 {noun}" : $"{n} {noun}s";

    // ---- passive sales (step 6) ----

    /// <summary>The egg stand sells the whole tray at wholesale; the farm stand sells up to 4 items. Returns the coins.</summary>
    public static int PassiveSales(GameState s, GameContent content, out List<string> lines, int charmPerMille = 1000)
    {
        lines = [];
        int coins = 0;

        if (HasEggStand(s))
        {
            int eggs = Flag(s, EggTray), duck = Flag(s, DuckTray);
            int e = PricingService.WholesaleTotal(content.Item("egg"), Quality.Standard, s.Level(Buildings.Store), eggs, charmPerMille, content);
            int d = PricingService.WholesaleTotal(content.Item("duck_egg"), Quality.Standard, s.Level(Buildings.Store), duck, charmPerMille, content);
            if (eggs + duck > 0)
            {
                coins += e + d;
                lines.Add($"The egg stand sold {Words(eggs + duck, "egg")} for {e + d} coins.");
                s.Flags[EggTray] = 0;
                s.Flags[DuckTray] = 0;
            }
        }

        var stand = Stand(s);
        if (stand.Count > 0)
        {
            int sold = 0, earned = 0;
            for (int i = 0; i < stand.Count && sold < content.Rules.Animals.StandSellsPerNight;)
            {
                var stack = stand[i];
                int take = Math.Min(content.Rules.Animals.StandSellsPerNight - sold, stack.Quantity);
                earned += PricingService.WholesaleTotal(content.Item(stack.ItemId), stack.Quality, s.Level(Buildings.Store), take, charmPerMille, content);
                sold += take;
                if (take == stack.Quantity) stand.RemoveAt(i);
                else
                {
                    stand[i] = stack with { Quantity = stack.Quantity - take };
                    i++;
                }
            }
            SetStand(s, stand);
            coins += earned;
            lines.Add($"The farm stand sold {Words(sold, "item")} for {earned} coins.");
        }

        s.Wallet.Earn(coins, Records.CoinFlow.Stand);
        return coins;
    }

    // ---- the farm stand's stock ----

    public static List<ItemStack> Stand(GameState s)
    {
        var list = new List<ItemStack>();
        if (!s.Notes.TryGetValue(StandNote, out string? text) || string.IsNullOrEmpty(text)) return list;
        foreach (string part in text.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var bits = part.Split(':');
            if (bits.Length == 3 && Enum.TryParse<Quality>(bits[1], out var q) && int.TryParse(bits[2], out int n) && n > 0)
                list.Add(new ItemStack(bits[0], q, n));
        }
        return list;
    }

    private static void SetStand(GameState s, List<ItemStack> stand)
    {
        if (stand.Count == 0) s.Notes.Remove(StandNote);
        else s.Notes[StandNote] = string.Join(';', stand.Select(x => $"{x.ItemId}:{x.Quality}:{x.Quantity}"));
    }

    public static int StandCount(GameState s) => Stand(s).Sum(x => x.Quantity);

    /// <summary>"Stock the stand": up to 8 items. Moves what you give from the satchel, then the shed.</summary>
    public static ActionResult Stock(GameState s, GameContent content, string itemId, Quality quality, int quantity)
    {
        if (Flag(s, StandBuilt) == 0) return ActionResult.Refused("Build a farm stand on a lot first.");
        if (quantity <= 0) return ActionResult.Refused("Choose how many to put out.");
        if (!content.Items.TryGetValue(itemId, out var item) || !item.CanBeSold) return ActionResult.Refused("The stand can't sell that.");

        var stand = Stand(s);
        int room = content.Rules.Animals.StandCapacity - stand.Sum(x => x.Quantity);
        if (room <= 0) return ActionResult.Refused("The stand is full: it holds 8 items.");
        quantity = Math.Min(quantity, room);

        int have = s.Inventory.Satchel.Count(itemId, quality) + s.Inventory.Storage.Count(itemId, quality);
        if (have < quantity) return ActionResult.Refused("You don't have that many.");

        int fromSatchel = Math.Min(quantity, s.Inventory.Satchel.Count(itemId, quality));
        if (fromSatchel > 0) s.Inventory.Satchel.Remove(itemId, quality, fromSatchel);
        if (quantity > fromSatchel) s.Inventory.Storage.Remove(itemId, quality, quantity - fromSatchel);

        int at = stand.FindIndex(x => x.ItemId == itemId && x.Quality == quality);
        if (at >= 0) stand[at] = stand[at] with { Quantity = stand[at].Quantity + quantity };
        else stand.Add(new ItemStack(itemId, quality, quantity));
        SetStand(s, stand);
        return ActionResult.DoneWithNote($"Put {quantity} on the stand.");
    }

    /// <summary>"Take back": everything goes back to the shed (overflow to the satchel).</summary>
    public static ActionResult TakeBack(GameState s)
    {
        var stand = Stand(s);
        if (stand.Count == 0) return ActionResult.Refused("The stand is empty.");
        int total = stand.Sum(x => x.Quantity);
        if (!Fits(s, total)) return ActionResult.Refused(InventoryService.BothFull);

        foreach (var x in stand)
        {
            int left = x.Quantity - s.Inventory.Storage.AddUpTo(x.ItemId, x.Quality, x.Quantity);
            if (left > 0) s.Inventory.Satchel.AddUpTo(x.ItemId, x.Quality, left);
        }
        SetStand(s, []);
        return ActionResult.DoneWithNote($"Took {total} back to the shed.");
    }

    // ---- the farmhand (step 10) ----

    /// <summary>Farmhouse Lv7: a farmhand waters every outdoor plot of the Home field each morning.</summary>
    public static int Farmhand(GameState s, GameContent content)
    {
        if (s.Level(Buildings.Farmhouse) < 7 || !s.Fields.TryGetValue("field", out var home)) return 0;

        int watered = 0;
        foreach (var plot in home.Plots)
        {
            if (plot.State == PlotState.Overgrown || plot.Water >= content.Farming.Water.Full) continue;
            WaterService.Water(plot, content);
            watered++;
        }
        return watered;
    }
}

/// <summary>What the night added to the coop, hives and trees.</summary>
public readonly record struct NightFarmProduce(int Eggs, int Honey, int Apples);
