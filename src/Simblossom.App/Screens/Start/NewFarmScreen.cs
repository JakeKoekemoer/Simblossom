using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.App.Shell;
using Simblossom.Domain.Content;
using Simblossom.Domain.Naming;
using Simblossom.Domain.State;
using Simblossom.Engine;

namespace Simblossom.App.Screens.Start;

/// <summary>
/// New farm in two steps (the character creator design of 12 Nov, design/updates/2026-11-12, with the order changed after the owner's play-test,
/// P20): first your name, the farm's name (it follows your name, and Suggest uses it) and the pace (Classic to begin with), then make your farmer
/// (Surprise me and the step marks in the top bar, the farmer card, icon tabs, option tiles, previous / next category and
/// Woman / Man / Non-binary along the bottom); the last category's forward button is Begin.
/// </summary>
public sealed class NewFarmScreen : GameScreen
{
    private const string RelaxedNote = "Crops never wilt. Miss a day of watering and they simply wait for you.";
    private const string ClassicNote = "Dry crops slow down and lose freshness. Rain still helps.";

    private readonly AbsoluteLayout _sLook = new(), _sNames = new();
    private readonly FarmerCard _card;
    private readonly Label _title, _stepLabel, _paceNote;
    private readonly Border _stepTwoBar, _back1, _back2;
    private readonly UiButton _surprise;
    private readonly LookEditor _editor;
    private readonly Entry _nameEntry, _farmEntry;
    private readonly Segmented _pacePill;
    private FarmerLook _look = new(HairStyle: "pony", Hat: "straw", Item: "can"); // the design's starting farmer
    private Pace _pace = Pace.Classic;
    private int _slot = 1, _suggestion, _step = 1;

    /// <summary>The farm name was typed by hand: it no longer follows the player's name.</summary>
    private bool _farmEdited, _settingFarm;

    public NewFarmScreen(ScreenHost host) : base("newfarm", host, isPanel: false)
    {
        _card = new FarmerCard("newfarm.preview", _look);
        Place(_card.Panel, 24, 66, 230, 330);

        // ---- the top bar, shared by both steps ----
        _back1 = CloseButton("newfarm.back", back: true);
        Resize(_back1, 44);
        Place(_back1, 24, 12);
        _back2 = Ui.RoundButton("newfarm.changelook", null, () => ShowStep(1), size: 44, glyph: "‹");
        SemanticProperties.SetDescription(_back2, "Back to naming your farm");
        Place(_back2, 24, 12);

        _title = Ui.Heading("Name your farm", 24);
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
        _stepMarks = Place(new HorizontalStackLayout { Spacing = 6, VerticalOptions = LayoutOptions.Center, Children = { firstBar, _stepTwoBar, _stepLabel } }, 748, 26);

        Place(_sLook, 0, 0, DesignWidth, DesignHeight);
        Place(_sNames, 0, 0, DesignWidth, DesignHeight);
        _sLook.InputTransparent = _sNames.InputTransparent = true;
        _sLook.CascadeInputTransparent = _sNames.CascadeInputTransparent = false;

        // ---- step 2: your farmer (the look editor; its last forward button is Begin) ----
        _editor = new LookEditor("newfarm", _look, text => Host.Toast(text, atTop: true));
        _editor.Changed += look =>
        {
            _look = look;
            RefreshCard();
        };
        // The last category's forward button is Begin: the names and the pace are already chosen, so it starts the farm (and its practice).
        _editor.FinishLabel = "Begin";
        _editor.FinishDescription = "Begin: start your farm";
        _editor.Finished += Begin;
        Add(_sLook, _editor, 270, 66, 621, 276);
        _hint1 = Add(_sLook, Ui.Text("Change clothes any time from the Wardrobe in the menu.", 12, Fonts.NunitoBold, Palette.MutedText), 270, 354, 350);

        // ---- step 1: the names and the pace ----
        _nameEntry = Field("newfarm.name", FarmNaming.DefaultPlayerName, 14);
        _farmEntry = Field("newfarm.farmname", FarmNaming.Nth(FarmNaming.DefaultPlayerName, 0), FarmNaming.MaxFarmNameLength);
        _nameEntry.TextChanged += (_, _) => OnNameChanged();
        _farmEntry.TextChanged += (_, _) => OnFarmTyped();

        _lblName = Add(_sNames, Ui.Text("Your name", 13, Fonts.NunitoExtraBold), 270, 66);
        _boxName = Add(_sNames, FieldBox(_nameEntry), 270, 87, 304, 44);
        _lblFarm = Add(_sNames, Ui.Text("Farm name", 13, Fonts.NunitoExtraBold), 586, 66);
        _boxFarm = Add(_sNames, FieldBox(_farmEntry), 586, 87, 205, 44);
        var suggest = Ui.Button("newfarm.suggest", "Suggest", Suggest, ButtonKind.Option, fontSize: 13);
        suggest.MinimumHeightRequest = 44;
        suggest.Padding = new Thickness(12, 0);
        SemanticProperties.SetDescription(suggest, "Suggest another farm name");
        _suggestButton = Add(_sNames, suggest, 797, 87, 94);

        _lblPace = Add(_sNames, Ui.Text("Pace", 13, Fonts.NunitoExtraBold), 270, 145);
        _pacePill = new Segmented("newfarm.pace",
            [new Segmented.Choice("newfarm.pace.relaxed", "Relaxed", null, "Relaxed pace"), new Segmented.Choice("newfarm.pace.classic", "Classic", null, "Classic pace")],
            621, 40, index => SetPace(index == 0 ? Pace.Relaxed : Pace.Classic));
        Add(_sNames, _pacePill, 270, 165, 621);
        _paceNote = Ui.Text("", 13, Fonts.NunitoSemiBold);
        _paceNote.AutomationId = "newfarm.pacenote";
        Add(_sNames, _paceNote, 270, 222, 621);
        _paceLater = Add(_sNames, Ui.Text("You can change the pace later in Settings.", 12, Fonts.NunitoBold, Palette.MutedText), 270, 262, 621);

        _saves = Add(_sNames, Ui.Text("Your farm saves on this phone. No account, no internet needed.", 12, Fonts.NunitoBold, Palette.MutedText), 270, 354, 330);
        _next = Add(_sNames, Ui.Button("newfarm.next", "Design your farmer ›", () => ShowStep(2), ButtonKind.Main), 651, 352, 240);

        SetPace(Pace.Classic);
        ShowStep(1);
    }

    // The views that move when the phone is held upright.
    private readonly View _stepMarks = null!, _hint1 = null!, _lblName = null!, _boxName = null!, _lblFarm = null!, _boxFarm = null!,
        _suggestButton = null!, _lblPace = null!, _paceLater = null!, _saves = null!, _next = null!;

    protected override bool SupportsPortrait => true;

    /// <summary>
    /// Held upright (412 by 915) the creator is one column. On the naming step the two text fields come first, at the top, so the keyboard never
    /// covers what is being typed, with the card under them as it fills in; on the farmer step it is the card, then the editor (its last button is Begin).
    /// </summary>
    protected override void ApplyLayout(bool portrait)
    {
        _editor.SetPortrait(portrait);
        _pacePill.WidthRequest = portrait ? 380 : 621; // the Relaxed / Classic pill is as wide as the column it sits in
        if (!portrait)
        {
            Move(_back1, 24, 12); Move(_back2, 24, 12); Move(_title, 80, 18); Move(_surprise, 606, 12, 130); Move(_stepMarks, 748, 26);
            Move(_sLook, 0, 0, DesignWidth, DesignHeight); Move(_sNames, 0, 0, DesignWidth, DesignHeight);
            Move(_card.Panel, 24, 66, 230, 330);
            Move(_editor, 270, 66, 621, 276); Move(_hint1, 270, 354, 350);
            Move(_lblName, 270, 66); Move(_boxName, 270, 87, 304, 44); Move(_lblFarm, 586, 66); Move(_boxFarm, 586, 87, 205, 44); Move(_suggestButton, 797, 87, 94);
            Move(_lblPace, 270, 145); Move(_pacePill, 270, 165, 621); Move(_paceNote, 270, 222, 621); Move(_paceLater, 270, 262, 621);
            Move(_saves, 270, 354, 330); Move(_next, 651, 352, 240);
            return;
        }

        Move(_back1, 16, 12); Move(_back2, 16, 12); Move(_title, 72, 18); Move(_stepMarks, 18, 70); Move(_surprise, 266, 60, 130);
        Move(_sLook, 0, 0, 412, 915); Move(_sNames, 0, 0, 412, 915);

        // Step 2: the card, the editor and a reminder.
        Move(_editor, 16, 412, 380, 466); Move(_hint1, 16, 884, 380);

        // Step 1: name and farm first, the card as it fills in, then the pace and the button.
        Move(_lblName, 16, 112); Move(_boxName, 16, 134, 380, 44);
        Move(_lblFarm, 16, 190); Move(_boxFarm, 16, 212, 288, 44); Move(_suggestButton, 312, 212, 84);
        Move(_lblPace, 16, 590); Move(_pacePill, 16, 612, 380); Move(_paceNote, 16, 662, 380); Move(_paceLater, 16, 728, 380);
        Move(_saves, 16, 784, 380); Move(_next, 16, 846, 380);
        Move(_card.Panel, 91, _step == 2 ? 108 : 272, 230, 300);
    }

    public override void OnShown(string? argument)
    {
        _slot = int.TryParse(argument, out int slot) ? slot : Game.Saves.FirstEmptySlot() ?? 1;

        // Every visit starts from the design's starting farmer (and name, farm name and pace), not the last one made.
        _look = new FarmerLook(HairStyle: "pony", Hat: "straw", Item: "can");
        _editor.Look = _look;
        _editor.ShowFirstCategory();
        _nameEntry.Text = FarmNaming.DefaultPlayerName;
        _suggestion = 0;
        _farmEdited = false;
        SetFarm(FarmNaming.Nth(FarmNaming.DefaultPlayerName, 0));
        SetPace(Pace.Classic);
        ShowStep(1);
        RefreshCard();
    }

    /// <summary>Back on step 2 (the farmer) returns to the names with the choices kept; on step 1 it leaves for the title.</summary>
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

    private static T Add<T>(AbsoluteLayout layout, T view, double x, double y, double width = -1, double height = -1) where T : View
    {
        AbsoluteLayout.SetLayoutBounds(view, new Rect(x, y, width < 0 ? AbsoluteLayout.AutoSize : width, height < 0 ? AbsoluteLayout.AutoSize : height));
        layout.Children.Add(view);
        return view;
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
        _sNames.IsVisible = step == 1;
        _sLook.IsVisible = step == 2;
        _back1.IsVisible = step == 1;
        _back2.IsVisible = step == 2;
        _surprise.IsVisible = step == 2;
        _title.Text = step == 1 ? "Name your farm" : "Your farmer";
        _stepLabel.Text = $"Step {step} of 2";
        SemanticProperties.SetDescription(_stepLabel, $"Step {step} of 2");
        _stepTwoBar.BackgroundColor = step == 2 ? Palette.SageDeep : Color.FromArgb("#E6D6B4");
        if (Portrait) ApplyLayout(true); // the card sits in a different place on each step when held upright
        RefreshCard();
        Host.Report();
    }

    private string Name => string.IsNullOrWhiteSpace(_nameEntry.Text) ? FarmNaming.DefaultPlayerName : _nameEntry.Text.Trim();

    private string Farm => string.IsNullOrWhiteSpace(_farmEntry.Text) ? FarmNaming.Nth(Name, 0) : _farmEntry.Text.Trim();

    private void RefreshCard()
    {
        _card.SetLook(_look);
        _card.SetPerson(Name, $"{_editor.FarmerWord} · {_editor.PronounWords}");
        _card.SetFarm(Farm);
        SemanticProperties.SetDescription(_card.Panel, $"Your farmer: {_editor.FarmerWord}, {_editor.PronounWords}");
    }

    /// <summary>The farm name follows the player's name until they type their own (Suggest starts it following again, with the next idea).</summary>
    private void OnNameChanged()
    {
        if (!_farmEdited) SetFarm(FarmNaming.Nth(Name, _suggestion));
        RefreshCard();
    }

    private void OnFarmTyped()
    {
        if (!_settingFarm) _farmEdited = true;
        RefreshCard();
    }

    private void SetFarm(string farm)
    {
        _settingFarm = true;
        try { _farmEntry.Text = farm; }
        finally { _settingFarm = false; }
    }

    private void Suggest()
    {
        _suggestion = (_suggestion + 1) % FarmNaming.Suggestions(Name).Count;
        _farmEdited = false;
        SetFarm(FarmNaming.Nth(Name, _suggestion));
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
