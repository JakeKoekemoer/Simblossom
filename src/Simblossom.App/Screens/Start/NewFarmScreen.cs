using Simblossom.App.Controls;
using Simblossom.App.Shell;
using Simblossom.Domain.Content;
using Simblossom.Domain.State;
using Simblossom.Engine;

namespace Simblossom.App.Screens.Start;

/// <summary>
/// New farm in two steps (Appendix D "New farm"): make your farmer, then name the farm and pick a pace.
/// </summary>
public sealed class NewFarmScreen : GameScreen
{
    private static readonly string[] FarmNames =
    [
        "Hollyhock Farm", "Bramble Farm", "Hedgerow Farm", "Larkspur Farm", "Willow End", "Clover Hill", "Foxglove Farm", "Meadowsweet Farm",
    ];

    private readonly AbsoluteLayout _s1 = new(), _s2 = new();
    private readonly DollView _preview1, _preview2;
    private readonly Label _name1, _pronouns1, _cardName, _cardFarm, _paceNote;
    private readonly LookEditor _editor;
    private readonly Entry _nameEntry, _farmEntry;
    private readonly UiButton _relaxed, _classic;
    private FarmerLook _look = new();
    private Pace _pace = Pace.Relaxed;
    private int _slot = 1, _suggestion;

    public NewFarmScreen(ScreenHost host) : base("newfarm", host, isPanel: false)
    {
        Place(_s1, 0, 0, DesignWidth, DesignHeight);
        Place(_s2, 0, 0, DesignWidth, DesignHeight);

        // ---- step 1: your farmer ----
        Add(_s1, CloseButton("newfarm.back", back: true), 24, 16);
        Add(_s1, Ui.Heading("Your farmer", 22), 76, 14);
        Add(_s1, Ui.Text("Step 1 of 2", 12, Fonts.NunitoBold, Palette.MutedText), 78, 44);

        _preview1 = new DollView(_look, 190, 210);
        _name1 = Ui.Heading("Rowan", 18);
        _name1.HorizontalTextAlignment = TextAlignment.Center;
        _pronouns1 = Ui.Text("she/her", 12, Fonts.NunitoBold, Palette.MutedText);
        _pronouns1.HorizontalTextAlignment = TextAlignment.Center;
        _pronouns1.AutomationId = "newfarm.pronouns";
        Add(_s1, Ui.Panel("newfarm.preview", new VerticalStackLayout { Spacing = 2, Children = { _preview1, _name1, _pronouns1 } }), 30, 76, 230, 290);

        _editor = new LookEditor("newfarm", _look);
        _editor.Changed += look =>
        {
            _look = look;
            RefreshPreview();
        };
        Add(_s1, _editor, 284, 74, 600, 250);

        Add(_s1, Ui.Text("You can change clothes any time from the Wardrobe in the menu.", 11.5, Fonts.NunitoSemiBold, Palette.MutedText), 284, 372, 330);
        Add(_s1, Ui.Button("newfarm.next", "Next: name your farm ›", () => ShowStep(2), ButtonKind.Main), 660, 356, 226);

        // ---- step 2: the farm ----
        Add(_s2, Ui.RoundButton("newfarm.changelook", null, () => ShowStep(1), size: 38, glyph: "‹"), 24, 16);
        Add(_s2, Ui.Heading("Your farm", 22), 76, 14);
        Add(_s2, Ui.Text("Step 2 of 2", 12, Fonts.NunitoBold, Palette.MutedText), 78, 44);

        _preview2 = new DollView(_look, 120, 132);
        _cardName = Ui.Heading("Rowan", 16);
        _cardFarm = Ui.Text("Hollyhock Farm", 12.5, Fonts.NunitoBold, Palette.MutedText);
        Add(_s2, Ui.Panel("newfarm.card", new VerticalStackLayout
        {
            Spacing = 2,
            HorizontalOptions = LayoutOptions.Center,
            Children = { _preview2, Centre(_cardName), Centre(_cardFarm), Ui.Button("newfarm.changelook2", "Change look", () => ShowStep(1), fontSize: 12) },
        }), 30, 76, 230, 290);

        _nameEntry = Field("newfarm.name", "Rowan", 14);
        _farmEntry = Field("newfarm.farmname", FarmNames[0], 22);
        _nameEntry.TextChanged += (_, _) => RefreshPreview();
        _farmEntry.TextChanged += (_, _) => RefreshPreview();

        Add(_s2, Ui.Text("Your name", 12, Fonts.NunitoExtraBold), 290, 84);
        Add(_s2, FieldBox(_nameEntry), 290, 104, 300, 44);
        Add(_s2, Ui.Text("Farm name", 12, Fonts.NunitoExtraBold), 290, 158);
        Add(_s2, FieldBox(_farmEntry), 290, 178, 300, 44);
        Add(_s2, Ui.Button("newfarm.suggest", "Suggest", Suggest, ButtonKind.Suggested, fontSize: 13), 602, 178, 110);

        Add(_s2, Ui.Text("Pace", 12, Fonts.NunitoExtraBold), 290, 234);
        _relaxed = Ui.Button("newfarm.pace.relaxed", "Relaxed", () => SetPace(Pace.Relaxed), fontSize: 13);
        _classic = Ui.Button("newfarm.pace.classic", "Classic", () => SetPace(Pace.Classic), fontSize: 13);
        Add(_s2, _relaxed, 290, 254, 144);
        Add(_s2, _classic, 446, 254, 144);
        _paceNote = Ui.Text("", 12, Fonts.NunitoSemiBold, Palette.MutedText);
        Add(_s2, _paceNote, 290, 306, 420);

        Add(_s2, Ui.Button("newfarm.begin", "Begin", Begin, ButtonKind.Main), 742, 356, 144);

        SetPace(Pace.Relaxed);
        ShowStep(1);
    }

    public override void OnShown(string? argument)
    {
        _slot = int.TryParse(argument, out int slot) ? slot : Game.Saves.FirstEmptySlot() ?? 1;
        ShowStep(1);
        RefreshPreview();
    }

    /// <summary>Back on step 2 returns to step 1 with the choices kept; on step 1 it leaves for the title.</summary>
    public override bool OnBack()
    {
        if (!_s2.IsVisible) return false;
        ShowStep(1);
        return true;
    }

    private static void Add(AbsoluteLayout layout, View view, double x, double y, double width = -1, double height = -1)
    {
        AbsoluteLayout.SetLayoutBounds(view, new Rect(x, y, width < 0 ? AbsoluteLayout.AutoSize : width, height < 0 ? AbsoluteLayout.AutoSize : height));
        layout.Children.Add(view);
    }

    private static Label Centre(Label label)
    {
        label.HorizontalTextAlignment = TextAlignment.Center;
        return label;
    }

    private static Entry Field(string id, string text, int maxLength) => new()
    {
        AutomationId = id,
        Text = text,
        MaxLength = maxLength,
        FontFamily = Fonts.NunitoBold,
        FontSize = 15,
        TextColor = Palette.Text,
        BackgroundColor = Colors.Transparent,
        ClearButtonVisibility = ClearButtonVisibility.WhileEditing,
        ReturnType = ReturnType.Done,
    };

    private static Border FieldBox(Entry entry)
    {
        var box = Ui.Panel(entry.AutomationId + ".box", entry, radius: 14, padding: new Thickness(10, 0));
        box.Shadow = null!;
        return box;
    }

    private void ShowStep(int step)
    {
        _s1.IsVisible = step == 1;
        _s2.IsVisible = step == 2;
        RefreshPreview();
        Host.Report();
    }

    private void RefreshPreview()
    {
        string name = string.IsNullOrWhiteSpace(_nameEntry.Text) ? "Rowan" : _nameEntry.Text.Trim();
        _preview1.Look = _look;
        _preview2.Look = _look;
        _name1.Text = name;
        _pronouns1.Text = _editor.PronounWords;
        _cardName.Text = $"{name} · {_editor.PronounWords}";
        _cardFarm.Text = string.IsNullOrWhiteSpace(_farmEntry.Text) ? FarmNames[0] : _farmEntry.Text.Trim();
    }

    private void Suggest()
    {
        _suggestion = (_suggestion + 1) % FarmNames.Length;
        _farmEntry.Text = FarmNames[_suggestion];
    }

    private void SetPace(Pace pace)
    {
        _pace = pace;
        _relaxed.Kind = pace == Pace.Relaxed ? ButtonKind.Main : ButtonKind.Option;
        _classic.Kind = pace == Pace.Classic ? ButtonKind.Main : ButtonKind.Option;
        _paceNote.Text = pace == Pace.Relaxed
            ? "Relaxed · crops never wilt. Forget to water and they simply wait for you."
            : "Classic · dry crops lose freshness, and rabbits nibble behind a wild hedgerow.";
    }

    private void Begin()
    {
        string name = string.IsNullOrWhiteSpace(_nameEntry.Text) ? "Rowan" : _nameEntry.Text.Trim();
        string farm = string.IsNullOrWhiteSpace(_farmEntry.Text) ? FarmNames[0] : _farmEntry.Text.Trim();
        string pronouns = _look.Face switch { "woman" => "she", "man" => "he", _ => "they" };

        // The save's seed comes from a fresh Guid (Appendix B21). From here on, all randomness is the game's own.
        ulong seed = BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(), 0);
        Game.StartNew(new NewGameOptions(seed, name, farm, pronouns, _pace, _look, StartChapter: 0), _slot);
        Host.Settings.LastSlot = _slot;
        // The storybook first; its last page (or Skip) opens the farm.
        if (Host.Knows("intro")) Host.Go("intro");
        else Host.ShowFarm();
    }
}
