using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.App.Shell;
using Simblossom.Contracts;

namespace Simblossom.App.Screens.Story;

/// <summary>
/// The distributor's offer (Chapter 4, Appendix C7): a letter on the left, the terms on the right. There is no accept
/// button: the decision is the finale's. "There's no deadline on this."
/// </summary>
public sealed class ContractScreen : GameScreen
{
    public ContractScreen(ScreenHost host) : base("contract", host, isPanel: false)
    {
        Place(Ui.RoundButton("contract.back", null, () => Host.Back(), size: 44, glyph: "‹"), 16, 12);
        Place(Ui.Heading("The distributor's offer", 21), 72, 20);

        var letter = new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Text("A LETTER", 11.5, Fonts.NunitoExtraBold, Palette.MutedText),
                new Label { Text = "Exclusive regional supply agreement", FontFamily = Fonts.FrauncesBold, FontSize = 18 * Ui.TextScale, TextColor = Palette.Text, AutomationId = "contract.title" },
                Ui.Text("The distributor will collect your produce weekly at a guaranteed price: wholesale plus twenty per cent.", 13.5, Fonts.NunitoSemiBold),
                Ui.Text("It came in the order box, in a clean white envelope, with none of the usual ruled paper.", 12.5, Fonts.NunitoSemiBold, Palette.MutedText),
            },
        };
        var paper = new Border
        {
            AutomationId = "contract.letter",
            Padding = new Thickness(20, 16),
            BackgroundColor = Color.FromArgb("#F9EFCF"),
            Stroke = new SolidColorBrush(Palette.OptionBorder),
            StrokeThickness = 1.5,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Content = letter,
        };
        Place(paper, 24, 68, 410, 330);

        var terms = new VerticalStackLayout
        {
            Spacing = 8,
            Children =
            {
                Ui.Heading("The terms", 18),
                Ui.Text("• All produce sold exclusively to the distributor.", 13.5, Fonts.NunitoBold),
                Ui.Text("• No direct sales to local shops, cafés or institutions.", 13.5, Fonts.NunitoBold),
                Ui.Text("• Minimum weekly volumes, set by the distributor.", 13.5, Fonts.NunitoBold),
                Ui.Text("There's no deadline on this. Nothing happens unless you decide, and the decision comes later.", 12.5, Fonts.NunitoSemiBold, Palette.MutedText),
                Ui.Button("contract.keep", "Keep it in the journal", () => Host.Go("journal"), ButtonKind.Main),
                Ui.Button("contract.neighbours", "Talk to the neighbours", () => Host.Go("map"), ButtonKind.Option),
            },
        };
        Place(Ui.Panel("contract.terms", terms, padding: new Thickness(20, 14)), 452, 68, 440, 330);
    }

    public override void OnShown(string? argument) => Game.Session?.Execute(new OpenContract());
}

/// <summary>
/// The finale choice (Appendix C8): the golden-hour backdrop, two cards, no timer. "Not yet" always goes back; the
/// choice can be made on any later day from the Journal.
/// </summary>
public sealed class FinaleScreen : GameScreen
{
    public FinaleScreen(ScreenHost host) : base("finale", host, isPanel: false)
    {
        Children.Insert(1, new Image
        {
            Source = ImageSource.FromStream(() => Ui.Catalog?.OpenRaster("scenes/golden_hour") ?? Stream.Null),
            Aspect = Aspect.AspectFill,
            Opacity = 0.9,
            InputTransparent = true,
        });

        Place(Ui.Pill("finale.heading", Ui.Heading("A different kind of success", 20), height: 46), 232, 16);
        Place(Card("finale.commercial", "Accept the exclusive contract", "Focus on one large commercial farm. Steady guaranteed income every week.", "Choose the contract", "commercial", ButtonKind.Option), 40, 82, 400, 230);
        Place(Card("finale.coop", "Join the cooperative", "Keep control of your farm and help run a shared network with your neighbours.", "Join the cooperative", "coop", ButtonKind.Main), 475, 82, 400, 230);
        Place(Ui.Pill("finale.time", Ui.Text("You can take your time.", 13, Fonts.NunitoExtraBold, Palette.Page), dark: true, height: 34), 350, 330);
        Place(Ui.Button("finale.notyet", "Not yet", () => Host.ShowFarm(), ButtonKind.Option, fontSize: 14), 396, 366);
    }

    private View Card(string id, string title, string text, string button, string ending, ButtonKind kind)
    {
        var content = new VerticalStackLayout
        {
            Spacing = 10,
            Children =
            {
                new Label { Text = title, FontFamily = Fonts.FrauncesBold, FontSize = 19 * Ui.TextScale, TextColor = Palette.Text, AutomationId = id + ".title" },
                Ui.Text(text, 14, Fonts.NunitoSemiBold),
                Ui.Button(id + ".choose", button, () => Choose(ending), kind),
            },
        };
        return Ui.Panel(id, content, padding: new Thickness(20, 16));
    }

    public override void OnShown(string? argument) => Game.Session?.Execute(new FinaleSeen());

    private void Choose(string ending)
    {
        var result = Game.Session?.Execute(new ChooseEnding(ending));
        if (result is { Ok: false, Reason: not null }) Host.Toast(result.Value.Reason);
        else Host.ShowFarm(); // the ending's scene starts as soon as the farm is showing
    }
}

/// <summary>The ending (Appendix C8): the golden-hour farm, a closing line, then credits or back to farming.</summary>
public sealed class EndingScreen : GameScreen
{
    private readonly Label _heading = new() { FontFamily = Fonts.FrauncesBold, FontSize = 24 * Ui.TextScale, TextColor = Palette.Text, AutomationId = "ending.heading" };
    private readonly Label _text = Ui.Text("", 14.5, Fonts.NunitoSemiBold);

    public EndingScreen(ScreenHost host) : base("ending", host, isPanel: false)
    {
        Children.Insert(1, new Image
        {
            Source = ImageSource.FromStream(() => Ui.Catalog?.OpenRaster("scenes/golden_hour") ?? Stream.Null),
            Aspect = Aspect.AspectFill,
            InputTransparent = true,
        });
        _text.AutomationId = "ending.text";

        var content = new VerticalStackLayout
        {
            Spacing = 10,
            Children =
            {
                _heading,
                _text,
                Ui.Button("ending.credits", "Roll credits", () => Host.Go("credits"), ButtonKind.Main),
                Ui.Button("ending.keep", "Keep farming", () => Host.ShowFarm(), ButtonKind.Option),
            },
        };
        Place(Ui.Panel("ending.panel", content, padding: new Thickness(24, 18)), 458, 66, 410, 280);
    }

    public override void OnShown(string? argument)
    {
        Game.Session?.Execute(new EndingSeen());
        bool coop = Game.Session?.Ending == 2;
        _heading.Text = coop ? "The shared van" : "The distributor's trucks";
        _text.Text = coop
            ? "The shared van leaves the depot on Tuesdays. Your farm is still yours. You're not the only one carrying it anymore."
            : "The farm grows. The work is steady and the future is secure, and some evenings you still walk down to the market, just to see who's there.";
    }
}

/// <summary>The credits (Appendix D3): a quiet list, skippable, also reachable from the menu after an ending.</summary>
public sealed class CreditsScreen : GameScreen
{
    public CreditsScreen(ScreenHost host) : base("credits", host, isPanel: false)
    {
        var list = new VerticalStackLayout
        {
            Spacing = 10,
            Children =
            {
                Ui.Heading("SimBlossom", 28),
                Ui.Text("a countryside story", 13, Fonts.NunitoSemiBold, Palette.MutedText),
                Section("Design and story", "The Hedgerow Tales design, the village and its people."),
                Section("Code", "C# and .NET MAUI. Every rule is tested; every day is the same for everyone with the same seed."),
                Section("Type", "Fraunces and Nunito, under the SIL Open Font License."),
                Section("Sound", "Music played by MeltySynth with the GeneralUser GS instruments, by S. Christian Collins. Effects and voices are made as the game runs."),
                Section("Saves", "Everything stays on your phone. Nothing is sent anywhere."),
                Ui.Text("Thank you for playing. There was never a deadline.", 14, Fonts.NunitoExtraBold),
            },
        };
        var panel = Ui.Panel("credits.panel", new ScrollView { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Never, HeightRequest = 290 }, padding: new Thickness(24, 14));
        Place(panel, 228, 40, 460, 330);
        Place(Ui.Button("credits.back", "Back", () => Host.Back(), ButtonKind.Option, fontSize: 14), 396, 372);
    }

    private static View Section(string title, string text) => new VerticalStackLayout
    {
        Spacing = 1,
        Children = { Ui.Text(title.ToUpperInvariant(), 11, Fonts.NunitoExtraBold, Palette.SageDeep), Ui.Text(text, 13, Fonts.NunitoSemiBold) },
    };
}
