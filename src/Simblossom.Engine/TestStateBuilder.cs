using System.Globalization;
using System.Text;
using System.Text.Json;
using Simblossom.Contracts;
using Simblossom.Domain.State;

namespace Simblossom.Engine;

/// <summary>
/// One JSON document of everything the on-device test suite (scripts/e2e) needs to decide what to do next: money, date, story,
/// plots, stock, shop shelf, slips, requests, buildings, gathering. It only reads: it uses the same read-only snapshots the screens
/// use and never runs the story or touches a counter. The app writes it to logcat in pieces for the "state" debug command.
/// </summary>
public static class TestStateBuilder
{
    public static string Build(GameSession s)
    {
        var state = s.State;
        var hud = s.Snapshot.Hud;
        var inv = s.Snapshot.Inventory;
        using var stream = new MemoryStream();
        using (var j = new Utf8JsonWriter(stream))
        {
            j.WriteStartObject();
            j.WriteNumber("coins", hud.Coins);
            j.WriteNumber("stamina", hud.Stamina);
            j.WriteNumber("staminaMax", hud.StaminaMax);
            j.WriteString("task", hud.TaskText);
            j.WriteBoolean("practice", s.IsPractice);
            j.WriteBoolean("tutorial", s.TutorialActive);
            j.WriteBoolean("sitting", state.Player.Sitting);
            j.WriteString("space", state.Player.Space ?? "farm");
            j.WriteString("pendingScene", s.PendingScene);
            j.WriteNumber("ending", s.Ending); // 0 until the finale choice is made, then 1 (commercial) or 2 (cooperative)
            j.WriteBoolean("finaleReady", s.FinaleReady);

            j.WriteStartObject("date");
            j.WriteNumber("year", state.Date.Year);
            j.WriteString("season", state.Date.Season.ToString());
            j.WriteNumber("day", state.Date.Day);
            j.WriteNumber("dayIndex", state.Date.DayIndex);
            j.WriteString("weekday", state.Date.Weekday.ToString());
            j.WriteBoolean("storeBuying", state.Date.IsStoreBuyingDay);
            j.WriteBoolean("marketDay", state.Date.IsMarketDay);
            j.WriteBoolean("marketOpenedToday", s.MarketOpenedToday);
            j.WriteString("weather", hud.WeatherWords);
            j.WriteString("tomorrow", state.Forecast.Days.Count > 1 ? state.Forecast.Days[1].ToWords() : "");
            j.WriteEndObject();

            var journal = s.BuildJournal();
            j.WriteNumber("chapter", journal.CurrentChapter);
            j.WriteStartArray("objectives");
            foreach (var chapter in journal.Chapters.Where(c => c.Number == journal.CurrentChapter))
                foreach (var o in chapter.Objectives)
                {
                    j.WriteStartObject();
                    j.WriteString("id", o.Id);
                    j.WriteString("text", o.Text);
                    j.WriteNumber("current", o.Current);
                    j.WriteNumber("target", o.Target);
                    j.WriteBoolean("done", o.Done);
                    j.WriteBoolean("optional", o.Optional);
                    j.WriteString("goTo", o.GoTo);
                    j.WriteEndObject();
                }
            j.WriteEndArray();

            j.WriteStartArray("plots");
            foreach (var p in s.Snapshot.Plots)
            {
                j.WriteStartObject();
                j.WriteString("id", p.Id);
                j.WriteString("field", p.FieldId);
                j.WriteBoolean("indoor", p.Indoor);
                j.WriteString("status", p.Status.ToString());
                j.WriteString("crop", p.CropId);
                j.WriteNumber("progress", p.Progress);
                j.WriteNumber("growthDays", p.GrowthDays);
                j.WriteBoolean("watered", p.Watered);
                j.WriteNumber("water", p.Water);
                j.WriteNumber("fertility", p.Fertility);
                j.WriteEndObject();
            }
            j.WriteEndArray();

            j.WriteStartArray("seeds");
            foreach (var seed in inv.Seeds) Pair(j, seed.CropId, seed.Count);
            j.WriteEndArray();
            Stacks(j, "satchel", inv.Satchel);
            Stacks(j, "storage", inv.Storage);
            Stacks(j, "crops", inv.CropStacks);
            j.WriteStartObject("capacity");
            j.WriteNumber("satchel", inv.SatchelCapacity);
            j.WriteNumber("satchelUsed", inv.SatchelUsed);
            j.WriteNumber("storage", inv.StorageCapacity);
            j.WriteNumber("storageUsed", inv.StorageUsed);
            j.WriteNumber("crops", inv.CropsCapacity);
            j.WriteNumber("cropsUsed", inv.CropsUsed);
            j.WriteEndObject();
            j.WriteNumber("compost", inv.CompostCount);
            j.WriteNumber("fish", inv.FishList.Count);

            j.WriteStartObject("tools");
            j.WriteNumber("can", inv.Tools.WateringCan);
            j.WriteNumber("hoe", inv.Tools.Hoe);
            j.WriteNumber("basket", inv.Tools.Basket);
            j.WriteNumber("satchel", inv.Tools.Satchel);
            j.WriteNumber("rod", inv.Tools.Rod);
            j.WriteNumber("axe", inv.Tools.Axe);
            j.WriteNumber("pickaxe", inv.Tools.Pickaxe);
            j.WriteEndObject();

            j.WriteStartObject("buildings");
            foreach (var id in Buildings.All) j.WriteNumber(id, state.Level(id));
            j.WriteEndObject();

            j.WriteStartArray("shelf");
            foreach (var item in s.BuildShelf())
            {
                j.WriteStartObject();
                j.WriteString("id", item.Id);
                j.WriteBoolean("seed", item.IsSeed);
                j.WriteNumber("price", item.Price);
                j.WriteEndObject();
            }
            j.WriteEndArray();

            j.WriteStartArray("slips");
            foreach (var slip in s.BuildSlips().Waiting)
            {
                j.WriteStartObject();
                j.WriteNumber("id", slip.Id);
                j.WriteBoolean("recurring", slip.Recurring);
                j.WriteNumber("reward", slip.RewardCoins);
                j.WriteBoolean("canSend", slip.CanSend);
                j.WriteBoolean("allPacked", slip.AllPacked);
                j.WriteStartArray("lines");
                foreach (var address in slip.Addresses)
                    foreach (var line in address.Lines)
                    {
                        j.WriteStartObject();
                        j.WriteString("item", line.ItemId);
                        j.WriteNumber("need", line.Need);
                        j.WriteNumber("have", line.Have);
                        j.WriteString("to", address.ResidentId);
                        j.WriteBoolean("packed", address.Packed);
                        j.WriteEndObject();
                    }
                j.WriteEndArray();
                j.WriteEndObject();
            }
            j.WriteEndArray();

            j.WriteStartArray("requests");
            foreach (var r in s.BuildRequests().Waiting)
            {
                j.WriteStartObject();
                j.WriteString("id", r.Id);
                j.WriteString("dish", r.DishId);
                j.WriteString("item", r.ItemId);
                j.WriteString("ask", r.Ask);
                j.WriteString("state", r.State);
                j.WriteBoolean("canSend", r.CanSend);
                j.WriteEndObject();
            }
            j.WriteEndArray();

            j.WriteStartArray("gather");
            foreach (var g in s.GatherPlaces())
            {
                j.WriteStartObject();
                j.WriteString("id", g.Id);
                j.WriteString("item", g.ItemId);
                j.WriteNumber("left", g.Left);
                j.WriteNumber("cost", g.Cost);
                j.WriteBoolean("open", g.Open);
                j.WriteEndObject();
            }
            j.WriteEndArray();

            Restoration(j, "cafe", s.BuildCafe());
            Restoration(j, "inn", s.BuildInnRestoration());
            j.WriteEndObject();
        }
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>The report cut into pieces short enough for one logcat line each (logcat cuts a line near 4000 characters).</summary>
    public static IReadOnlyList<string> Chunks(string json, int size = 3000)
    {
        var parts = new List<string>();
        for (int i = 0; i < json.Length; i += size) parts.Add(json.Substring(i, Math.Min(size, json.Length - i)));
        return parts;
    }

    private static void Pair(Utf8JsonWriter j, string id, int count)
    {
        j.WriteStartObject();
        j.WriteString("id", id);
        j.WriteNumber("count", count);
        j.WriteEndObject();
    }

    private static void Stacks(Utf8JsonWriter j, string name, IReadOnlyList<StackSnapshot> stacks)
    {
        j.WriteStartArray(name);
        foreach (var st in stacks)
        {
            j.WriteStartObject();
            j.WriteString("id", st.ItemId);
            j.WriteString("quality", st.Quality.ToString());
            j.WriteNumber("count", st.Quantity);
            j.WriteNumber("value", st.SellValue);
            j.WriteString("kind", st.Kind);
            j.WriteEndObject();
        }
        j.WriteEndArray();
    }

    private static void Restoration(Utf8JsonWriter j, string name, CafeSnapshot c)
    {
        j.WriteStartObject(name);
        j.WriteBoolean("open", c.Open);
        j.WriteBoolean("unlocked", c.Unlocked);
        j.WriteBoolean("allFull", c.AllFull);
        j.WriteStartArray("bars");
        foreach (var b in c.Bars)
        {
            j.WriteStartObject();
            j.WriteString("item", b.Item);
            j.WriteNumber("needed", b.Needed);
            j.WriteNumber("given", b.Given);
            j.WriteNumber("have", b.Have);
            j.WriteEndObject();
        }
        j.WriteEndArray();
        j.WriteEndObject();
    }
}
