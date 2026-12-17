#if DEBUG
using Simblossom.App.Controls;
using Simblossom.App.Debugging;
using Simblossom.App.Shell;
using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Engine;

namespace Simblossom.App.Screens.System;

/// <summary>
/// The Debug menu (Debug builds only; this whole file is left out of Release): a QA tool grouped by area, with pick lists
/// read from the content and number boxes. Every change goes through the session's Debug calls
/// (<c>GameSession.Debug.cs</c>), which say what changed; the panel shows that in its status line and a toast.
/// Opened from the 🐞 button on the farm HUD or Settings → Debug menu.
/// </summary>
public sealed class DebugPanel : GameScreen
{
    private sealed record Section(string Id, string Name, bool NeedsFarm, Action<VerticalStackLayout> Build);

    private static readonly (ItemKind Kind, string Name)[] Kinds =
    [
        (ItemKind.Produce, "Crops"), (ItemKind.Gathered, "Gathered"), (ItemKind.Crafted, "Made"),
        (ItemKind.Material, "Materials"), (ItemKind.Goods, "Goods"), (ItemKind.Decoration, "Decor"),
    ];

    private const double LabelWidth = 92, BodyWidth = 606;

    private readonly Label _summary = Ui.Text("", 12, Fonts.NunitoSemiBold, Palette.MutedText);
    private readonly Label _status = Ui.Text("", 12, Fonts.NunitoBold, Palette.Text);
    private readonly Label _detail = Ui.Text("", 11.5, Fonts.NunitoSemiBold, Palette.MutedText);
    private readonly VerticalStackLayout _rail = new() { Spacing = 3 };
    private readonly VerticalStackLayout _body = new() { Spacing = 8, Padding = new Thickness(0, 0, 8, 8) };
    private readonly ScrollView _scroll;
    private readonly List<Section> _sections;

    /// <summary>What was typed and picked, by control id, so a section can be rebuilt (to show new numbers) without losing it.</summary>
    private readonly Dictionary<string, string> _remember = new(StringComparer.Ordinal);

    /// <summary>The number and text boxes of the section on show, by control id.</summary>
    private readonly Dictionary<string, Entry> _boxes = new(StringComparer.Ordinal);

    private Section _current;

    public DebugPanel(ScreenHost host) : base("debug", host, isPanel: true)
    {
        _summary.AutomationId = "debug.summary";
        _status.AutomationId = "debug.status";
        _detail.AutomationId = "debug.detail";
        _sections =
        [
            new("money", "Money", true, BuildMoney),
            new("items", "Items & seeds", true, BuildItems),
            new("fields", "Fields & crops", true, BuildFields),
            new("friends", "Friendship", true, BuildFriendship),
            new("time", "Time & story", true, BuildTime),
            new("buildings", "Buildings", true, BuildBuildings),
            new("animals", "Animals & gathering", true, BuildAnimals),
            new("player", "Player & tools", true, BuildPlayer),
            new("screens", "Screens & tools", false, BuildScreens),
        ];
        _current = _sections[0];

        var header = new Grid { ColumnSpacing = 8 };
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        header.Add(new VerticalStackLayout { Spacing = 0, Children = { Ui.Heading("Debug menu", 19), _summary } }, 0);
        header.Add(CloseButton("debug.close"), 1);

        _scroll = new ScrollView { AutomationId = "debug.body", Content = _body, HeightRequest = 250 };
        var middle = new Grid { ColumnSpacing = 12, HeightRequest = 250 };
        middle.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(162)));
        middle.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        middle.Add(_rail, 0);
        middle.Add(_scroll, 1);

        var footer = new VerticalStackLayout { Spacing = 0, Children = { _status, _detail } };
        Place(Ui.Panel("debug.panel", new VerticalStackLayout { Spacing = 6, Children = { header, middle, footer } }, padding: new Thickness(16, 10)), 40, 8, 835);
    }

    private GameSession? Session => Game.Session;

    private GameContent Content => Game.Content;

    public override void OnShown(string? argument)
    {
        _status.Text = Session is null ? "No farm is open: only Screens & tools works." : "";
        _detail.Text = "";
        Show(_current);
    }

    // The frame: the rail of sections, the summary line and the status line

    private void Show(Section section)
    {
        _current = section;
        _rail.ClearAndRelease();
        foreach (var s in _sections)
        {
            bool on = s == section;
            // The chosen section is dark and marked with ▸, so colour is not the only cue.
            var words = Ui.Text(on ? "▸ " + s.Name : s.Name, 12, Fonts.NunitoExtraBold, on ? Palette.Page : Palette.Text);
            words.HorizontalTextAlignment = TextAlignment.Center;
            words.VerticalTextAlignment = TextAlignment.Center;
            var tab = Ui.Pill($"debug.tab.{s.Id}", words, dark: on, onTap: () => { Ui.Audio?.Play(Simblossom.Audio.Sound.Tap); Show(s); }, height: 25);
            tab.Shadow = null!;
            _rail.Children.Add(tab);
        }

        _body.ClearAndRelease();
        _boxes.Clear();
        _body.Children.Add(Ui.Heading(section.Name, 16));
        if (section.NeedsFarm && Session is null) _body.Children.Add(Ui.Text("Open a farm first: these change the farm that is open.", 12.5, Fonts.NunitoSemiBold, Palette.MutedText));
        else section.Build(_body);
        RefreshSummary();
    }

    private void RefreshSummary()
    {
        if (Session is not { } session)
        {
            _summary.Text = "Debug builds only. No farm is open.";
            return;
        }
        var s = session.State;
        _summary.Text = $"{s.Wallet.Coins:N0} gold · {s.Date.ToShortText()}, Year {s.Date.Year} (day {s.Date.DayIndex}) · Chapter {session.Chapter} · Stamina {s.Player.Stamina.Current} of {s.Player.Stamina.Max}";
    }

    /// <summary>Shows what an action did: the status line, the detail line, a toast; then the farm and this section catch up.</summary>
    private void Report(string status, string detail = "")
    {
        _status.Text = status;
        _detail.Text = detail;
        Host.Toast(detail.Length > 0 ? $"{status} {detail}" : status);
        if (Session is not null) Host.FarmScreen.RefreshAfterDebug();
        double y = _scroll.ScrollY;
        Show(_current);
        Dispatcher.Dispatch(() => _ = _scroll.ScrollToAsync(0, y, false));
    }

    // Controls

    /// <summary>A button that runs a farm change and reports what it said. <paramref name="status"/> replaces the status line (the detail keeps what changed).</summary>
    private UiButton Act(string id, string text, Func<GameSession, string?> action, string? status = null, bool close = false, ButtonKind kind = ButtonKind.Option)
    {
        var button = new UiButton($"debug.{id}", text, kind, () =>
        {
            if (Session is not { } session)
            {
                Report("Open a farm first.");
                return;
            }
            if (close) Host.CloseAllPanels();
            string? said;
            try
            {
                said = action(session);
            }
            catch (Exception e)
            {
                Diagnostics.Error($"Debug menu '{id}'", e);
                said = $"That didn't work: {e.Message}";
            }
            if (said is null) return;
            if (status is not null) Report(status, said);
            else Report(said);
        }, fontSize: 12, minHeight: 32);
        button.MinimumWidthRequest = 64;
        return button;
    }

    /// <summary>A button that sends one of the adb debug commands (galleries, reports): the same path the check scripts use.</summary>
    private UiButton Command(string id, string text, string command, string done, bool close = false)
    {
        var button = new UiButton($"debug.{id}", text, ButtonKind.Option, () =>
        {
            if (close) Host.CloseAllPanels();
            DebugCommandBus.Publish(command);
            if (done.Length > 0)
            {
                _status.Text = done;
                _detail.Text = "";
                Host.Toast(done);
            }
        }, fontSize: 12, minHeight: 32);
        button.MinimumWidthRequest = 64;
        return button;
    }

    private Entry Box(string id, string initial, double width = 80, bool numeric = true, string placeholder = "")
    {
        string key = $"debug.{id}";
        var entry = new Entry
        {
            AutomationId = key,
            Text = _remember.GetValueOrDefault(key, initial),
            Placeholder = placeholder,
            Keyboard = numeric ? Keyboard.Numeric : Keyboard.Plain,
            FontFamily = Fonts.NunitoBold,
            FontSize = 13 * Ui.TextScale,
            TextColor = Palette.Text,
            PlaceholderColor = Palette.MutedText,
            BackgroundColor = Palette.Page,
            WidthRequest = width,
            MaxLength = numeric ? 9 : 60,
        };
        entry.TextChanged += (_, e) => _remember[key] = e.NewTextValue ?? "";
        _boxes[key] = entry;
        return entry;
    }

    private Picker Pick(string id, IReadOnlyList<DebugChoice> choices, double width, Action? changed = null)
    {
        string key = $"debug.{id}";
        var picker = new Picker
        {
            AutomationId = key,
            Title = "Choose",
            FontFamily = Fonts.NunitoBold,
            FontSize = 13 * Ui.TextScale,
            TextColor = Palette.Text,
            BackgroundColor = Palette.Page,
            WidthRequest = width,
            ItemsSource = choices.Select(c => c.Label).ToList(),
        };
        int index = choices.Count == 0 ? -1 : Math.Clamp(choices.ToList().FindIndex(c => c.Id == _remember.GetValueOrDefault(key)), 0, choices.Count - 1);
        picker.SelectedIndex = index;
        if (index >= 0) _remember[key] = choices[index].Id;
        picker.SelectedIndexChanged += (_, _) =>
        {
            if (picker.SelectedIndex < 0) return;
            _remember[key] = choices[picker.SelectedIndex].Id;
            changed?.Invoke();
        };
        return picker;
    }

    /// <summary>A short choice in one pill (quality, hearts, levels). The pick is remembered as its index.</summary>
    private Segmented Choose(string id, IReadOnlyList<string> names, double width, int initial, Action? changed = null)
    {
        string key = $"debug.{id}";
        int chosen = int.TryParse(_remember.GetValueOrDefault(key), out int kept) && kept < names.Count ? kept : initial;
        _remember[key] = chosen.ToString(global::System.Globalization.CultureInfo.InvariantCulture);
        Segmented? control = null;
        control = new Segmented(key, [.. names.Select((n, i) => new Segmented.Choice($"{key}.{i}", n, null, n))], width, 28, i =>
        {
            _remember[key] = i.ToString(global::System.Globalization.CultureInfo.InvariantCulture);
            control!.Select(i);
            changed?.Invoke();
        }, fontSize: 12);
        control.Select(chosen);
        return control;
    }

    private string Picked(string id) => _remember.GetValueOrDefault($"debug.{id}", "");

    private int Chosen(string id) => int.Parse(_remember.GetValueOrDefault($"debug.{id}", "0"), global::System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>What is in a box now, trimmed.</summary>
    private string Typed(string id) => _boxes.TryGetValue($"debug.{id}", out var entry) ? (entry.Text ?? "").Trim() : "";

    /// <summary>The number in a box, or null after saying so.</summary>
    private int? Number(string id)
    {
        if (int.TryParse(Typed(id), out int n)) return n;
        Report("Type a whole number in the box first.");
        return null;
    }

    private static View Line(string label, params View[] views)
    {
        var row = new HorizontalStackLayout { Spacing = 6 };
        var words = Ui.Text(label, 12.5, Fonts.NunitoExtraBold, Palette.Text);
        words.WidthRequest = LabelWidth;
        words.VerticalTextAlignment = TextAlignment.Center;
        row.Children.Add(words);
        foreach (var view in views)
        {
            view.VerticalOptions = LayoutOptions.Center;
            row.Children.Add(view);
        }
        return row;
    }

    private static Label Sub(string text) => Ui.Text(text, 13.5, Fonts.FrauncesBold, Palette.SageDeep);

    private static Label Note(string text) => Ui.Text(text, 11.5, Fonts.NunitoSemiBold, Palette.MutedText);

    // Sections

    private void BuildMoney(VerticalStackLayout body)
    {
        body.Children.Add(Line("Amount", Box("money.amount", "1000", 110),
            Act("money.add", "Add", s => Number("money.amount") is { } n ? s.DebugAddCoins(n) : null, kind: ButtonKind.Main),
            Act("money.remove", "Remove", s => Number("money.amount") is { } n ? s.DebugAddCoins(-n) : null),
            Act("money.set", "Set to", s => Number("money.amount") is { } n ? s.DebugSetCoins(n) : null)));
        body.Children.Add(Line("Quick",
            Act("coins500", "+500", s => s.DebugAddCoins(500), status: "Added 500 coins."),
            Act("coins5000", "+5,000", s => s.DebugAddCoins(5000), status: "Added 5,000 coins."),
            Act("coins50000", "+50,000", s => s.DebugAddCoins(50000), status: "Added 50,000 coins.")));
    }

    private void BuildItems(VerticalStackLayout body)
    {
        var s0 = Session!;
        body.Children.Add(Sub("Seeds"));
        body.Children.Add(Line("Seed", Pick("seed.pick", DebugCatalog.Seeds(Content), 250), Box("seed.qty", "10", 64),
            Act("seed.add", "Add", s => Number("seed.qty") is { } n ? s.DebugSeeds(Picked("seed.pick"), n) : null, kind: ButtonKind.Main),
            Act("seed.remove", "Remove", s => Number("seed.qty") is { } n ? s.DebugSeeds(Picked("seed.pick"), -n) : null)));

        body.Children.Add(Sub("Items"));
        body.Children.Add(Line("Kind", Choose("item.kind", [.. Kinds.Select(k => k.Name)], 470, 0, () => Show(_current))));
        var kind = Kinds[Math.Clamp(Chosen("item.kind"), 0, Kinds.Length - 1)].Kind;
        var items = DebugCatalog.Items(Content, kind);
        if (items.Count == 0) body.Children.Add(Line("Item", Note("Nothing of this kind in the content.")));
        else
        {
            body.Children.Add(Line("Item", Pick($"item.pick.{kind}", items, 250), Box("item.qty", "10", 64),
                Act("item.add", "Add", s => Number("item.qty") is { } n ? s.DebugItem(Picked($"item.pick.{kind}"), ItemQuality(kind), n) : null, kind: ButtonKind.Main),
                Act("item.remove", "Remove", s => Number("item.qty") is { } n ? s.DebugItem(Picked($"item.pick.{kind}"), ItemQuality(kind), -n) : null)));
            if (DebugCatalog.HasQuality(kind)) body.Children.Add(Line("Quality", Choose("item.quality", ["Standard", "Fresh", "Exceptional"], 330, 0)));
            else body.Children.Add(Line("Quality", Note("Always Standard for this kind.")));
        }

        body.Children.Add(Sub("Fish"));
        var fish = DebugCatalog.Fish(Content);
        if (fish.Count > 0)
            body.Children.Add(Line("Fish", Pick("fish.pick", fish, 250),
                Act("fish.catch", "Catch now", s =>
                {
                    string id = Picked("fish.pick");
                    string name = Content.Fish.Find(id)?.Name ?? id;
                    return s.DebugCatch(id) ? $"A {name} is on the line: see the catch card on the farm." : $"Couldn't put a {name} on the line here.";
                }, close: true)));

        body.Children.Add(Sub("Space"));
        var inv = s0.State.Inventory;
        body.Children.Add(Line("Satchel", Box("space.satchel", inv.Satchel.Capacity.ToString(), 64), Note($"now {inv.Satchel.Capacity} spaces, {inv.Satchel.Used} used"),
            Act("space.satchel.set", "Set", s => Number("space.satchel") is { } n ? s.DebugCapacity(DebugContainer.Satchel, n) : null)));
        body.Children.Add(Line("Shed", Box("space.shed", inv.Storage.Capacity.ToString(), 64), Note($"now {inv.Storage.Capacity} spaces, {inv.Storage.Used} used"),
            Act("space.shed.set", "Set", s => Number("space.shed") is { } n ? s.DebugCapacity(DebugContainer.Shed, n) : null)));
        body.Children.Add(Line("Crop store", Box("space.crops", inv.Crops.Capacity.ToString(), 64), Note($"now {inv.Crops.Capacity} spaces, {inv.Crops.Used} used"),
            Act("space.crops.set", "Set", s => Number("space.crops") is { } n ? s.DebugCapacity(DebugContainer.CropStore, n) : null)));
    }

    private Quality ItemQuality(ItemKind kind) => DebugCatalog.HasQuality(kind) ? (Quality)Math.Clamp(Chosen("item.quality"), 0, 2) : Quality.Standard;

    private void BuildFriendship(VerticalStackLayout body)
    {
        var s0 = Session!;
        body.Children.Add(Line("Resident", Pick("friend.pick", DebugCatalog.Residents(Content, s0.State), 380)));
        body.Children.Add(Line("Points", Box("friend.points", "100", 72),
            Act("friend.add", "Add", s => Number("friend.points") is { } n ? s.DebugFriendship(Picked("friend.pick"), n) : null, kind: ButtonKind.Main),
            Act("friend.remove", "Remove", s => Number("friend.points") is { } n ? s.DebugFriendship(Picked("friend.pick"), -n) : null),
            Act("friend.set", "Set to", s => Number("friend.points") is { } n ? s.DebugSetPoints(Picked("friend.pick"), n) : null)));
        body.Children.Add(Note($"{Content.Friendship.PointsPerHeart} points a heart, {Content.Friendship.MaxPoints} at most."));
        body.Children.Add(Line("Hearts", Choose("friend.hearts", ["0", "1", "2", "3", "4", "5"], 270, 3),
            Act("friend.sethearts", "Set hearts", s => s.DebugSetHearts(Picked("friend.pick"), Chosen("friend.hearts"))),
            Act("friend.everyone", "Everyone", s => s.DebugSetEveryoneHearts(Chosen("friend.hearts")))));
        body.Children.Add(Line("Today", Act("friend.fresh", "Chat & gift again", s => s.DebugFreshDay(Picked("friend.pick")))));
    }

    private void BuildTime(VerticalStackLayout body)
    {
        var s0 = Session!;
        body.Children.Add(Line("Sleep", Box("time.nights", "1", 64), Note("nights"),
            Act("time.sleep", "Sleep", s => Number("time.nights") is { } n ? s.DebugSleep(n) : null, close: true, kind: ButtonKind.Main)));
        body.Children.Add(Line("Date", Box("time.day", s0.State.Date.DayIndex.ToString(), 72), Note($"day number (0 = Spring 1, Year 1; now {s0.State.Date.DayIndex})"),
            Act("time.setdate", "Set date", s => Number("time.day") is { } n ? s.DebugSetDate(n) : null)));
        int last = Math.Max(1, Content.Story.LastChapter);
        body.Children.Add(Line("Chapter", Choose("time.chapter", [.. Enumerable.Range(1, last).Select(c => c.ToString())], 46 * last, Math.Clamp(s0.Chapter, 1, last) - 1),
            Act("time.setchapter", "Set chapter", s => s.DebugSetChapter(Chosen("time.chapter") + 1))));
        body.Children.Add(Line("Flag", Box("time.flag", "", 190, numeric: false, placeholder: "flag name"), Box("time.flagvalue", "1", 56),
            Act("time.setflag", "Set", s => Typed("time.flag") is { Length: > 0 } f ? (Number("time.flagvalue") is { } n ? s.DebugSetFlag(f, n) : null) : "Type a flag name first."),
            Act("time.readflag", "Read", s => Typed("time.flag") is { Length: > 0 } f ? s.DebugReadFlag(f) : "Type a flag name first.")));
        var scenes = DebugCatalog.Scenes(Content);
        if (scenes.Count > 0)
            body.Children.Add(Line("Scene", Pick("time.scene", scenes, 270),
                Act("time.playscene", "Play now", _ =>
                {
                    string id = Picked("time.scene");
                    Dispatcher.Dispatch(() => Host.Go($"scene:{id}"));
                    return $"Playing scene {id}.";
                }, close: true),
                Act("time.seenscene", "Mark seen", s => s.DebugMarkSceneSeen(Picked("time.scene")))));
        body.Children.Add(Line("Tutorial",
            Act("time.tutorialskip", "Skip", s => { s.Execute(new TutorialSkip()); return "Tutorial skipped."; }),
            Act("time.tutorialstart", "Start again", s => { s.Execute(new TutorialStart()); return "Tutorial started from the beginning."; }, close: true)));
    }

    private void BuildBuildings(VerticalStackLayout body)
    {
        var s0 = Session!;
        var buildings = DebugCatalog.Buildings(Content, s0.State);
        body.Children.Add(Line("Building", Pick("build.pick", buildings, 420, () => { _remember.Remove("debug.build.level"); Show(_current); })));
        if (Content.Buildings.TryGetValue(Picked("build.pick"), out var building))
        {
            int max = building.MaxLevel;
            body.Children.Add(Line("Level", Choose("build.level", [.. Enumerable.Range(1, max).Select(l => l.ToString())], 46 * max, Math.Clamp(s0.State.Level(building.Id), 1, max) - 1),
                Act("build.setlevel", "Set level", s => s.DebugBuildingLevel(Picked("build.pick"), Chosen("build.level") + 1), kind: ButtonKind.Main)));
            body.Children.Add(Note(string.Join(" · ", building.Levels.Select(l => $"{l.Level} {l.Name}"))));
        }
    }

    private void BuildFields(VerticalStackLayout body)
    {
        var s0 = Session!;
        var plots = s0.State.AllPlots().Select(p => p.Plot).ToList();
        int full = Content.Farming.Water.Full;
        body.Children.Add(Note($"{plots.Count} plots: {plots.Count(p => p.Crop is not null)} planted, {plots.Count(p => p.IsReady(Content))} ready, " +
            $"{plots.Count(p => p.Water >= full)} watered, {plots.Count(p => p.State == Simblossom.Domain.Farming.PlotState.Overgrown)} overgrown."));

        body.Children.Add(Sub("Water"));
        body.Children.Add(Line("Every plot",
            Act("fields.water", "Water all", s => s.DebugWaterAll(true), kind: ButtonKind.Main),
            Act("fields.dry", "Dry all", s => s.DebugWaterAll(false))));
        // A real switch: Off / On, the chosen one raised, and it says so in words.
        Segmented? keep = null;
        keep = new Segmented("debug.fields.keepwatered", [new("debug.fields.keepwatered.off", "Off", null, "Keep watered off"), new("debug.fields.keepwatered.on", "On", null, "Keep watered on")], 130, 28, i =>
        {
            if (Session is not { } s) return;
            s.DebugKeepWatered = i == 1;
            keep!.Select(i);
            Report(i == 1 ? "Keep watered is on: every plot is watered through each night." : "Keep watered is off.");
        }, fontSize: 12);
        keep.Select(s0.DebugKeepWatered ? 1 : 0);
        body.Children.Add(Line("Keep watered", keep, Note(s0.DebugKeepWatered ? "on until the app restarts" : "waters every plot through each night")));

        body.Children.Add(Sub("Growth"));
        body.Children.Add(Line("Grow", Box("fields.nights", "1", 56), Note("nights"),
            Act("fields.grownights", "Grow", s => Number("fields.nights") is { } n ? s.DebugGrowNights(n) : null),
            Act("grow", "Ready to pick", s => s.DebugGrowAll(), kind: ButtonKind.Main),
            Act("fields.seedlings", "Back to seedlings", s => s.DebugSeedlingsAll())));

        body.Children.Add(Sub("Planting and weeds"));
        body.Children.Add(Line("Plant", Pick("fields.crop", DebugCatalog.Seeds(Content), 220),
            Act("fields.plant", "Plant every empty plot", s => s.DebugPlantAll(Picked("fields.crop")), kind: ButtonKind.Main)));
        body.Children.Add(Line("Clear",
            Act("fields.digup", "Dig up all crops", s => s.DebugClearCrops()),
            Act("fields.weed", "Clear all weeds", s => s.DebugClearWeeds()),
            Act("fields.overgrow", "Weeds back", s => s.DebugOvergrowAll())));

        body.Children.Add(Sub("Soil and fences"));
        body.Children.Add(Line("Fertility", Box("fields.fertility", "100", 56), Note("0 to 100"),
            Act("fields.setfertility", "Set on every plot", s => Number("fields.fertility") is { } n ? s.DebugFertilityAll(n) : null)));
        var fields = DebugCatalog.Fields(s0.State);
        if (fields.Count > 0)
        {
            int fences = Math.Max(1, Content.Fences.Count);
            body.Children.Add(Line("Fence", Pick("build.field", fields, 200), Choose("build.fence", [.. Enumerable.Range(1, fences).Select(l => l.ToString())], 40 * fences, 0),
                Act("build.setfence", "Set fence", s => s.DebugFence(Picked("build.field"), Chosen("build.fence") + 1))));
        }
    }

    private void BuildAnimals(VerticalStackLayout body)
    {
        var s0 = Session!;
        body.Children.Add(Line("Hens",
            Act("animals.hens", "Hens arrive", s => s.DebugHensArrived(true), kind: ButtonKind.Main),
            Act("animals.nohens", "Empty the coop", s => s.DebugHensArrived(false))));
        body.Children.Add(Line("Count", Pick("animals.pick", [.. DebugCatalog.AnimalCounts.Select(a => a with { Label = $"{a.Label} · {s0.State.Flags.GetValueOrDefault(a.Id)}" })], 220), Box("animals.count", "1", 56),
            Act("animals.set", "Set", s => Number("animals.count") is { } n ? s.DebugAnimalCount(Picked("animals.pick"), n) : null)));
        var places = DebugCatalog.GatherPlaces(Content, s0.State);
        if (places.Count > 0)
            body.Children.Add(Line("Gathering", Pick("gather.pick", places, 260), Box("gather.left", "0", 56), Note("left today"),
                Act("gather.set", "Set", s => Number("gather.left") is { } n ? s.DebugGatherLeft(Picked("gather.pick"), n) : null)));
        body.Children.Add(Line("", Act("gather.refill", "Refill every place", s => s.DebugRefillGathering())));
    }

    private void BuildPlayer(VerticalStackLayout body)
    {
        var s0 = Session!;
        var stamina = s0.State.Player.Stamina;
        body.Children.Add(Line("Stamina", Box("player.stamina", stamina.Current.ToString(), 64), Note($"of {stamina.Max}"),
            Act("player.setstamina", "Set", s => Number("player.stamina") is { } n ? s.DebugStamina(n) : null),
            Act("stamina", "Full", s => s.DebugStamina(s.State.Player.Stamina.Max), kind: ButtonKind.Main)));
        body.Children.Add(Line("Rested", Box("player.rested", stamina.RestedCharges.ToString(), 64), Note("charges, 0 to 9"),
            Act("player.setrested", "Set", s => Number("player.rested") is { } n ? s.DebugRested(n) : null)));
        var tools = s0.State.Tools;
        int LevelOf(string id) => id switch
        {
            "can" => tools.CanLevel, "hoe" => tools.HoeLevel, "basket" => tools.BasketLevel, "satchel" => tools.SatchelLevel,
            "rod" => tools.RodLevel, "axe" => tools.AxeLevel, _ => tools.PickaxeLevel,
        };
        var choices = DebugCatalog.Tools.Select(t =>
        {
            var (min, max) = DebugCatalog.ToolRange(Content, t.Id);
            return t with { Label = $"{t.Label} · Lv {LevelOf(t.Id)} ({min} to {max})" };
        }).ToList();
        body.Children.Add(Line("Tool", Pick("player.tool", choices, 250), Box("player.toollevel", "2", 56),
            Act("player.settool", "Set level", s => Number("player.toollevel") is { } n ? s.DebugToolLevel(Picked("player.tool"), n) : null)));

        body.Children.Add(Sub("Speed-ups for testing"));
        Segmented? move = null;
        move = new Segmented("debug.player.instantmove", [new("debug.player.instantmove.off", "Off", null, "Instant move off"), new("debug.player.instantmove.on", "On", null, "Instant move on")], 130, 28, i =>
        {
            DebugSwitches.Set(instantMove: i == 1);
            move!.Select(i);
            Report(i == 1 ? "Instant move is on: the farmer lands where you tap." : "Instant move is off: the farmer walks.");
        }, fontSize: 12);
        move.Select(DebugSwitches.InstantMove ? 1 : 0);
        body.Children.Add(Line("Instant move", move, Note("lands where you tap; until the app restarts")));

        Segmented? motion = null;
        motion = new Segmented("debug.player.animations", [new("debug.player.animations.on", "On", null, "Animations on"), new("debug.player.animations.off", "Off", null, "Animations off")], 130, 28, i =>
        {
            DebugSwitches.Set(noAnimations: i == 1);
            motion!.Select(i);
            Report(i == 1 ? "Animations are off: no effects, fades or crowd scenes, and fish bite at once." : "Animations are on.");
        }, fontSize: 12);
        motion.Select(DebugSwitches.NoAnimations ? 1 : 0);
        body.Children.Add(Line("Animations", motion, Note("off skips effects, fades, scenes and fishing waits")));
    }

    private void BuildScreens(VerticalStackLayout body)
    {
        var screens = Host.ScreenIds.Where(id => id != ScreenId).Select(id => new DebugChoice(id, id)).ToList();
        var open = new UiButton("debug.screen.open", "Open", ButtonKind.Main, () =>
        {
            string id = Picked("screen.pick");
            string arg = Typed("screen.arg");
            Host.CloseAllPanels();
            DebugCommandBus.Publish(arg.Length > 0 ? $"screen {id}:{arg}" : $"screen {id}");
        }, fontSize: 12, minHeight: 32);
        body.Children.Add(Line("Screen", Pick("screen.pick", screens, 220), Box("screen.arg", "", 150, numeric: false, placeholder: "argument (optional)"), open));
        body.Children.Add(Note("Some screens need a farm open, or an argument such as a building id."));
        body.Children.Add(Line("Galleries",
            Command("gallery", "Asset gallery", "screen gallery", "", close: true),
            Command("fishgallery", "Fish gallery", "fishgallery", "", close: true)));
        body.Children.Add(Line("Reports",
            Command("probe", "Probe report", "probe", "Probe written to logcat."),
            Command("report", "3 sample reports", "report 3", "Wrote three sample crash reports."),
            Command("crash", "Crash the app", "crash", "", close: true)));
    }
}
#endif
