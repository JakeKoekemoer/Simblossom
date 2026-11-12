using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.App.Shell;
using Simblossom.Domain.Content;
using Simblossom.Domain.State;
using Simblossom.Engine;

namespace Simblossom.App.Screens.Start;

/// <summary>
/// New farm in two steps, as in the character creator design of 12 Nov (design/updates/2026-11-12): make your farmer
/// (Surprise me and the step marks in the top bar, the farmer card, icon tabs, option tiles, previous / next category and
/// Woman / Man / Non-binary along the bottom), then name the farm and pick a pace.
/// </summary>
public sealed class NewFarmScreen : GameScreen
{
    private static readonly string[] FarmNames = ["Hollyhock Farm", "Bramble End", "Willow Patch", "Foxglove Farm", "Little Ashby"];

    private const string RelaxedNote = "Crops never wilt. Miss a day of watering and they simply wait for you.";
    private const string ClassicNote = "Dry crops slow down and lose freshness. Rain still helps.";

    private readonly AbsoluteLayout _s1 = new(), _s2 = new();
    private readonly FarmerCard _card;
    private readonly Label _title, _stepLabel, _paceNote;
    private readonly Border _stepTwoBar, _back1, _back2;
    private readonly UiButton _surprise;
    private readonly LookEditor _editor;
    private readonly Entry _nameEntry, _farmEntry;
    private readonly Segmented _pacePill;
    private FarmerLook _look = new(HairStyle: "pony", Hat: "straw", Item: "can"); // the design's starting farmer
    private Pace _pace = Pace.Relaxed;
    private int _slot = 1, _suggestion, _step = 1;

    public NewFarmScreen(ScreenHost host) : base("newfarm", host, isPanel: false)
    {
        _card = new FarmerCard("newfarm.preview", _look);
        Place(_card.Panel, 24, 66, 230, 330);

        // ---- the top bar, shared by both steps ----
        _back1 = CloseButton("newfarm.back", back: true);
        Resize(_back1, 44);
        Place(_back1, 24, 12);
        _back2 = Ui.RoundButton("newfarm.changelook", null, () => ShowStep(1), size: 44, glyph: "‹");
        SemanticProperties.SetDescription(_back2, "Back to your farmer");
        Place(_back2, 24, 12);

        _title = Ui.Heading("Your farmer", 24);
        _title.AutomationId = "newfarm.title";
        Place(_title, 80, 18);

        _surprise = Ui.Button("newfarm.surprise", "✦ Surprise me", () => _editor!.Surprise(), ButtonKind.Option, fontSize: 14);
        _surprise.MinimumHeightRequest = 44;
        _surprise.Padding = new Thickness(14, 0);
        Place(_surprise, 606, 12, 130);

        var firstBar = StepBar(Palette.SageDeep);
        _stepTwoBar = StepBar(Color.FromArgb("#E6D6B4"));
        _stepLabel = Ui.Text("Step 1 of 2", 13, Fonts.NunitoExtraBold, Palette.MutedText);
        _stepLabel.AutomationId = "newfarm.step";
        _stepLabel.VerticalOptions = LayoutOptions.Center;
        Place(new HorizontalStackLayout { Spacing = 6, VerticalOptions = LayoutOptions.Center, Children = { firstBar, _stepTwoBar, _stepLabel } }, 748, 26);

        Place(_s1, 0, 0, DesignWidth, DesignHeight);
        Place(_s2, 0, 0, DesignWidth, DesignHeight);
        _s1.InputTransparent = _s2.InputTransparent = true;
        _s1.CascadeInputTransparent = _s2.CascadeInputTransparent = false;

        // ---- step 1: your farmer ----
        _editor = new LookEditor("newfarm", _look, text => Host.Toast(text, atTop: true));
        _editor.Changed += look =>
        {
            _look = look;
            RefreshCard();
        };
        Add(_s1, _editor, 270, 66, 621, 276);
        Add(_s1, Ui.Text("Change clothes any time from the Wardrobe in the menu.", 12, Fonts.NunitoBold, Palette.MutedText), 270, 354, 350);
        Add(_s1, Ui.Button("newfarm.next", "Finish: Name your farm ›", () => ShowStep(2), ButtonKind.Main), 641, 352, 250);

        // ---- step 2: the farm ----
        _nameEntry = Field("newfarm.name", "Rowan", 14);
        _farmEntry = Field("newfarm.farmname", FarmNames[0], 22);
        _nameEntry.TextChanged += (_, _) => RefreshCard();
        _farmEntry.TextChanged += (_, _) => RefreshCard();

        Add(_s2, Ui.Text("Your name", 13, Fonts.NunitoExtraBold), 270, 66);
        Add(_s2, FieldBox(_nameEntry), 270, 87, 304, 44);
        Add(_s2, Ui.Text("Farm name", 13, Fonts.NunitoExtraBold), 586, 66);
        Add(_s2, FieldBox(_farmEntry), 586, 87, 205, 44);
        var suggest = Ui.Button("newfarm.suggest", "Suggest", Suggest, ButtonKind.Option, fontSize: 13);
        suggest.MinimumHeightRequest = 44;
        suggest.Padding = new Thickness(12, 0);
        SemanticProperties.SetDescription(suggest, "Suggest another farm name");
        Add(_s2, suggest, 797, 87, 94);

        Add(_s2, Ui.Text("Pace", 13, Fonts.NunitoExtraBold), 270, 145);
        _pacePill = new Segmented("newfarm.pace",
            [new Segmented.Choice("newfarm.pace.relaxed", "Relaxed", null, "Relaxed pace"), new Segmented.Choice("newfarm.pace.classic", "Classic", null, "Classic pace")],
            621, 40, index => SetPace(index == 0 ? Pace.Relaxed : Pace.Classic));
        Add(_s2, _pacePill, 270, 165, 621);
        _paceNote = Ui.Text("", 13, Fonts.NunitoSemiBold);
        _paceNote.AutomationId = "newfarm.pacenote";
        Add(_s2, _paceNote, 270, 222, 621);
        Add(_s2, Ui.Text("You can change the pace later in Settings.", 12, Fonts.NunitoBold, Palette.MutedText), 270, 262, 621);

        Add(_s2, Ui.Text("Your farm saves on this phone. No account, no internet needed.", 12, Fonts.NunitoBold, Palette.MutedText), 270, 354, 330);
        Add(_s2, Ui.Button("newfarm.changelook2", "Change look", () => ShowStep(1), ButtonKind.Option), 611, 352, 130);
        Add(_s2, Ui.Button("newfarm.begin", "Begin", Begin, ButtonKind.Main), 751, 352, 140);

        SetPace(Pace.Relaxed);
        ShowStep(1);
    }

    public override void OnShown(string? argument)
    {
        _slot = int.TryParse(argument, out int slot) ? slot : Game.Saves.FirstEmptySlot() ?? 1;

        // Every visit starts from the design's starting farmer, not the last one made.
        _look = new FarmerLook(HairStyle: "pony", Hat: "straw", Item: "can");
        _editor.Look = _look;
        _editor.ShowFirstCategory();
        _nameEntry.Text = "Rowan";
        _farmEntry.Text = FarmNames[0];
        _suggestion = 0;
        SetPace(Pace.Relaxed);
        ShowStep(1);
        RefreshCard();
    }

    /// <summary>Back on step 2 returns to step 1 with the choices kept; on step 1 it leaves for the title.</summary>
    public override bool OnBack()
    {
        if (_step != 2) return false;
        ShowStep(1);
        return true;
    }

    private static void Resize(Border button, double size)
    {
        button.WidthRequest = size;
        button.HeightRequest = size;
    }

    private static Border StepBar(Color colour) => new()
    {
        WidthRequest = 26,
        HeightRequest = 8,
        BackgroundColor = colour,
        StrokeThickness = 0,
        StrokeShape = new RoundRectangle { CornerRadius = 4 },
        VerticalOptions = LayoutOptions.Center,
    };

    private static void Add(AbsoluteLayout layout, View view, double x, double y, double width = -1, double height = -1)
    {
        AbsoluteLayout.SetLayoutBounds(view, new Rect(x, y, width < 0 ? AbsoluteLayout.AutoSize : width, height < 0 ? AbsoluteLayout.AutoSize : height));
        layout.Children.Add(view);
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
        box.BackgroundColor = Color.FromArgb("#FFFBF2");
        box.HeightRequest = 44;
        return box;
    }

    private void ShowStep(int step)
    {
        _step = step;
        _s1.IsVisible = step == 1;
        _s2.IsVisible = step == 2;
        _back1.IsVisible = step == 1;
        _back2.IsVisible = step == 2;
        _surprise.IsVisible = step == 1;
        _title.Text = step == 1 ? "Your farmer" : "Name your farm";
        _stepLabel.Text = $"Step {step} of 2";
        SemanticProperties.SetDescription(_stepLabel, $"Step {step} of 2");
        _stepTwoBar.BackgroundColor = step == 2 ? Palette.SageDeep : Color.FromArgb("#E6D6B4");
        RefreshCard();
        Host.Report();
    }

    private string Name => string.IsNullOrWhiteSpace(_nameEntry.Text) ? "Rowan" : _nameEntry.Text.Trim();

    private string Farm => string.IsNullOrWhiteSpace(_farmEntry.Text) ? FarmNames[0] : _farmEntry.Text.Trim();

    private void RefreshCard()
    {
        _card.SetLook(_look);
        _card.SetPerson(Name, $"{_editor.FarmerWord} · {_editor.PronounWords}");
        _card.SetFarm(_step == 2 ? Farm : null);
        SemanticProperties.SetDescription(_card.Panel, $"Your farmer: {_editor.FarmerWord}, {_editor.PronounWords}");
    }

    private void Suggest()
    {
        _suggestion = (_suggestion + 1) % FarmNames.Length;
        _farmEntry.Text = FarmNames[_suggestion];
    }

    private void SetPace(Pace pace)
    {
        _pace = pace;
        _pacePill.Select(pace == Pace.Relaxed ? 0 : 1);
        _paceNote.Text = pace == Pace.Relaxed ? RelaxedNote : ClassicNote;
    }

    private void Begin()
    {
        string pronouns = _look.Face switch { "woman" => "she", "man" => "he", _ => "they" };

        // The save's seed comes from a fresh Guid (Appendix B21). From here on, all randomness is the game's own.
        ulong seed = BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(), 0);
        Game.StartNew(new NewGameOptions(seed, Name, Farm, pronouns, _pace, _look, StartChapter: 0), _slot);
        Host.Settings.LastSlot = _slot;
        // The real farm is saved. Its practice farm comes first; when the practice ends, the intro storybook and then the farm follow.
        Host.ShowFarm();
    }
}
