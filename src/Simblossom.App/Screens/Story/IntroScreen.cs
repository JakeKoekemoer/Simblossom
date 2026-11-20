using Simblossom.App.Controls;
using Simblossom.App.Shell;

namespace Simblossom.App.Screens.Story;

/// <summary>
/// The intro storybook (Appendix C2): two pages about the end of the holidays at Grandpa's, then the five of "The Last Commute"; seven pages, each with a picture drawn in code in the Hedgerow Tales
/// palette, a Fraunces heading and a few Nunito sentences. Next › or a tap turns the page; Skip goes straight on.
/// </summary>
public sealed class IntroScreen : GameScreen
{
    private sealed record Page(string Heading, string Text);

    private static readonly Page[] Pages =
    [
        new("The end of the holidays", "Grandpa walked you down the lane to the bus. \"Keep growing things,\" he said, and waved until the bus turned the corner."),
        new("Twenty-five years later", "School ended. Years went by the way they do."),
        new("Every weekday, the same", "You took the 7:40 bus to a warehouse office, checked stock lists against deliveries, and took the 18:10 bus home. Then you did it again."),
        new("The numbers never matched", "Perfectly good food went in the skip because it arrived a day late, or looked a bit odd. Small growers couldn't get on the trucks at all. You wrote it all down. Nobody read it."),
        new("A notice on a Tuesday", "The department was \"restructured\". You got a modest final payment and a box for your mug."),
        new("A listing you'd saved", "A land-restoration lease in the countryside: neglected land, a small shack, a low rent, and a long lease if you bring the land back to life. The photo reminded you of Grandpa's farm. You read it again. Then you signed."),
        new("The end of the line", "The bus left you at a sign post with a key and a letter. Somewhere past the hedges was a patch of ground with your name on the lease."),
    ];

    private readonly Illustration _art = new();
    private readonly Label _heading, _text, _dots;
    private readonly UiButton _next;
    private int _page;
    private bool _replay;

    public IntroScreen(ScreenHost host) : base("intro", host, isPanel: false)
    {
        _art.WidthRequest = 400;
        _art.HeightRequest = 300;
        _heading = Ui.Heading("", 22);
        _heading.AutomationId = "intro.heading";
        _text = Ui.Text("", 14.5, Fonts.NunitoSemiBold);
        _text.AutomationId = "intro.text";
        _dots = Ui.Text("", 14, Fonts.NunitoExtraBold, Palette.MutedText);
        _dots.AutomationId = "intro.page";
        _next = Ui.Button("intro.next", "Next ›", Advance, ButtonKind.Main);

        Place(new Border
        {
            Content = _art,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 22 },
            Stroke = new SolidColorBrush(Palette.PanelBorder),
            StrokeThickness = 1.5,
            Padding = 0,
            Shadow = Ui.SoftShadow(),
            AutomationId = "intro.picture",
        }, 40, 56, 400, 300);

        var right = new VerticalStackLayout { Spacing = 10, Children = { _heading, _text, _next, _dots } };
        Place(Ui.Panel("intro.panel", right, padding: new Thickness(22, 18)), 470, 56, 410, 300);
        Place(Ui.Button("intro.skip", "Skip", Finish, ButtonKind.Option, fontSize: 14), 790, 12);

        var tap = new TapGestureRecognizer { Command = new Command(Advance) };
        _art.GestureRecognizers.Add(tap);
    }

    public override void OnShown(string? argument)
    {
        _replay = argument == "replay";
        _page = 0;
        Render();
    }

    public override bool OnBack()
    {
        Finish();
        return true;
    }

    private void Render()
    {
        var p = Pages[_page];
        _heading.Text = p.Heading;
        _text.Text = p.Text;
        _dots.Text = $"Page {_page + 1} of {Pages.Length}";
        _next.Text = _page == Pages.Length - 1 ? (_replay ? "Close" : "Begin") : "Next ›";
        Host.Audio?.SetPlace(_page == 0 ? Simblossom.Audio.MusicPlace.Farm : _page == Pages.Length - 1 ? Simblossom.Audio.MusicPlace.Evening : Simblossom.Audio.MusicPlace.IntroCity);
        _art.Page = _page;
        _art.Invalidate();
        Host.Report();
    }

    private void Advance()
    {
        Host.Audio?.Play(Simblossom.Audio.Sound.PageTurn);
        if (_page >= Pages.Length - 1) Finish();
        else
        {
            _page++;
            Render();
        }
    }

    private void Finish()
    {
        if (_replay) Host.Go("journal:story"); // not Back(): Back asks this screen first, and this screen calls Finish
        else Host.ShowFarm();
    }

    /// <summary>The pictures: simple shapes, ink outlines, no faces.</summary>
    private sealed class Illustration : GraphicsView, IDrawable
    {
        public int Page { get; set; }

        public Illustration() => Drawable = this;

        private static void Ink(ICanvas c) { c.StrokeColor = Palette.DarkInk; c.StrokeSize = 2; }

        public void Draw(ICanvas c, RectF r)
        {
            switch (Page)
            {
                case 0: Lane(c, r); break;
                case 1: Skyline(c, r); break;
                case 2: City(c, r); break;
                case 3: Desk(c, r); break;
                case 4: Envelope(c, r); break;
                case 5: Room(c, r); break;
                default: Road(c, r); break;
            }
        }

        /// <summary>The end of the holidays: a spring lane, the bus at the far end, Grandpa with his stick and the child waving. No faces.</summary>
        private static void Lane(ICanvas c, RectF r)
        {
            c.FillColor = Color.FromArgb("#CFE3E8");
            c.FillRectangle(r);
            c.FillColor = Color.FromArgb("#FBF3D4");
            c.FillCircle(70, 56, 32);
            c.FillColor = Palette.Sage;
            c.FillCircle(90, 190, 110);
            c.FillCircle(330, 200, 120);
            c.FillColor = Palette.Meadow;
            c.FillRectangle(0, 172, r.Width, r.Height - 172);
            Ink(c);
            for (int i = 0; i < 7; i++)
            {
                c.FillColor = i % 2 == 0 ? Palette.SageDeep : Palette.Sage;
                c.FillCircle(20 + i * 58, 172, 26);
            }
            var lane = new PathF();
            lane.MoveTo(150, r.Height); lane.LineTo(290, r.Height); lane.LineTo(228, 178); lane.LineTo(196, 178); lane.Close();
            c.FillColor = Color.FromArgb("#B8A17A");
            c.FillPath(lane);
            // the bus, pulling away at the far end
            c.FillColor = Palette.Thatch;
            c.FillRoundedRectangle(184, 150, 56, 30, 7);
            c.DrawRoundedRectangle(184, 150, 56, 30, 7);
            c.FillColor = Color.FromArgb("#D8E1E6");
            for (int i = 0; i < 3; i++) c.FillRectangle(190 + i * 16, 156, 11, 10);
            c.FillColor = Palette.DarkInk;
            c.FillCircle(198, 181, 5);
            c.FillCircle(226, 181, 5);
            // the sign post
            c.FillColor = Palette.Ink;
            c.FillRectangle(318, 196, 8, 64);
            c.FillColor = Palette.Page;
            c.FillRectangle(298, 186, 48, 22);
            c.DrawRectangle(298, 186, 48, 22);
            // Grandpa: a flat cap, a plaid back and a walking stick
            c.FillColor = Palette.Berry;
            c.FillRoundedRectangle(52, 208, 26, 48, 8);
            c.DrawRoundedRectangle(52, 208, 26, 48, 8);
            c.FillColor = Color.FromArgb("#EFC7A6");
            c.FillCircle(65, 196, 12);
            c.DrawCircle(65, 196, 12);
            c.FillColor = Color.FromArgb("#7E5F44");
            c.FillRoundedRectangle(52, 184, 26, 9, 4);
            c.DrawRoundedRectangle(52, 184, 26, 9, 4);
            c.StrokeColor = Palette.DarkInk;
            c.StrokeSize = 3;
            c.DrawLine(86, 222, 86, 262);
            c.DrawLine(86, 222, 91, 218);
            Ink(c);
            // the child, a waving arm up
            c.FillColor = Palette.Thatch;
            c.FillRoundedRectangle(104, 228, 20, 32, 7);
            c.DrawRoundedRectangle(104, 228, 20, 32, 7);
            c.FillColor = Color.FromArgb("#EFC7A6");
            c.FillCircle(114, 218, 10);
            c.DrawCircle(114, 218, 10);
            c.StrokeSize = 3;
            c.DrawLine(124, 234, 136, 214);
        }

        /// <summary>Twenty-five years later: the same sky as the city, at night, one window lit. No characters.</summary>
        private static void Skyline(ICanvas c, RectF r)
        {
            c.FillColor = Color.FromArgb("#2E3A4B");
            c.FillRectangle(r);
            c.FillColor = Color.FromRgba(246, 227, 174, 210);
            for (int i = 0; i < 16; i++) c.FillCircle(12 + i * 53 % 380, 10 + i * 37 % 110, 1.8f);
            c.FillColor = Color.FromArgb("#FBE6B6");
            c.FillCircle(322, 62, 26);
            c.FillColor = Color.FromArgb("#2E3A4B");
            c.FillCircle(332, 56, 22);
            Ink(c);
            for (int i = 0; i < 6; i++)
            {
                float x = 12 + i * 64, h = 110 + (i * 41 % 80);
                c.FillColor = i % 2 == 0 ? Color.FromArgb("#3C4A5C") : Color.FromArgb("#34414F");
                c.FillRectangle(x, r.Height - 50 - h, 58, h);
                c.DrawRectangle(x, r.Height - 50 - h, 58, h);
                for (int row = 0; row < h / 22; row++)
                    for (int col = 0; col < 3; col++)
                    {
                        bool lit = i == 3 && row == 2 && col == 1;
                        c.FillColor = lit ? Color.FromArgb("#F6D27A") : Color.FromArgb("#4A586A");
                        c.FillRectangle(x + 8 + col * 17, r.Height - 50 - h + 10 + row * 22, 10, 12);
                    }
            }
            c.FillColor = Color.FromArgb("#28323F");
            c.FillRectangle(0, r.Height - 50, r.Width, 50);
        }

        private static void City(ICanvas c, RectF r)
        {
            c.FillColor = Color.FromArgb("#B7C4CC");
            c.FillRectangle(r);
            Ink(c);
            for (int i = 0; i < 6; i++)
            {
                float x = 12 + i * 64, h = 120 + (i * 37 % 70);
                c.FillColor = i % 2 == 0 ? Color.FromArgb("#8C9AA6") : Color.FromArgb("#7B8995");
                c.FillRectangle(x, r.Height - 70 - h, 58, h);
                c.DrawRectangle(x, r.Height - 70 - h, 58, h);
                c.FillColor = Color.FromArgb("#D8E1E6");
                for (int row = 0; row < h / 22; row++)
                    for (int col = 0; col < 3; col++) c.FillRectangle(x + 8 + col * 17, r.Height - 70 - h + 10 + row * 22, 10, 12);
            }
            c.FillColor = Color.FromArgb("#5C6670");
            c.FillRectangle(0, r.Height - 70, r.Width, 70);
            c.FillColor = Palette.Thatch;
            c.FillRoundedRectangle(120, r.Height - 66, 130, 44, 10);
            Ink(c);
            c.DrawRoundedRectangle(120, r.Height - 66, 130, 44, 10);
            c.FillColor = Color.FromArgb("#D8E1E6");
            for (int i = 0; i < 4; i++) c.FillRectangle(130 + i * 28, r.Height - 60, 20, 16);
            c.FillColor = Palette.DarkInk;
            c.FillCircle(150, r.Height - 20, 9);
            c.FillCircle(225, r.Height - 20, 9);
            c.StrokeColor = Color.FromArgb("#6A7F8E");
            c.StrokeSize = 1.5f;
            for (int i = 0; i < 26; i++) c.DrawLine(10 + i * 15, 6 + i * 11 % 60, 4 + i * 15, 24 + i * 11 % 60);
        }

        private static void Desk(ICanvas c, RectF r)
        {
            c.FillColor = Color.FromArgb("#C9D2D8");
            c.FillRectangle(r);
            Ink(c);
            c.FillColor = Palette.Ink;
            c.FillRectangle(30, 190, 250, 14);
            c.FillRectangle(46, 204, 12, 70);
            c.FillRectangle(252, 204, 12, 70);
            c.FillColor = Palette.DarkInk;
            c.FillRoundedRectangle(80, 90, 130, 90, 6);
            c.FillColor = Color.FromArgb("#DCE6EA");
            c.FillRectangle(90, 100, 110, 70);
            c.FillColor = Color.FromArgb("#8C9AA6");
            for (int i = 0; i < 5; i++) { c.FillRectangle(98 + i * 20, 160 - (i * 13 % 40) - 16, 12, 16 + i * 13 % 40); }
            c.FillColor = Palette.DarkInk;
            c.FillRectangle(135, 180, 20, 10);
            // a skip with crates
            c.FillColor = Color.FromArgb("#4F6B56");
            c.FillRectangle(290, 170, 100, 90);
            c.DrawRectangle(290, 170, 100, 90);
            for (int i = 0; i < 3; i++)
            {
                c.FillColor = i == 1 ? Palette.Berry : Palette.Meadow;
                c.FillCircle(310 + i * 28, 168, 15);
            }
            c.FillColor = Palette.Thatch;
            c.FillRectangle(300, 224, 80, 36);
            c.DrawRectangle(300, 224, 80, 36);
        }

        private static void Envelope(ICanvas c, RectF r)
        {
            c.FillColor = Color.FromArgb("#D9C7A6");
            c.FillRectangle(r);
            Ink(c);
            c.FillColor = Palette.Page;
            c.FillRectangle(60, 90, 190, 120);
            c.DrawRectangle(60, 90, 190, 120);
            var flap = new PathF();
            flap.MoveTo(60, 90); flap.LineTo(155, 160); flap.LineTo(250, 90); flap.Close();
            c.FillColor = Palette.PageShade;
            c.FillPath(flap);
            c.DrawPath(flap);
            c.FillColor = Palette.Berry;
            c.FillCircle(155, 160, 12);
            // a box with a mug
            c.FillColor = Palette.Thatch;
            c.FillRectangle(270, 170, 100, 80);
            c.DrawRectangle(270, 170, 100, 80);
            c.FillColor = Palette.Page;
            c.FillRoundedRectangle(296, 138, 46, 44, 8);
            c.DrawRoundedRectangle(296, 138, 46, 44, 8);
            c.DrawEllipse(334, 150, 20, 22);
        }

        private static void Room(ICanvas c, RectF r)
        {
            c.FillColor = Color.FromArgb("#3E4A57");
            c.FillRectangle(r);
            c.FillColor = Color.FromRgba(246, 227, 174, 64);
            c.FillCircle(120, 120, 90);
            Ink(c);
            c.FillColor = Palette.Thatch;
            c.FillRectangle(110, 80, 20, 70);
            c.FillCircle(120, 76, 22);
            c.FillColor = Palette.Ink;
            c.FillRectangle(40, 190, 320, 14);
            // a saved page: a field and a cottage outline
            c.FillColor = Palette.Page;
            c.FillRectangle(200, 80, 140, 110);
            c.DrawRectangle(200, 80, 140, 110);
            c.FillColor = Palette.Meadow;
            c.FillRectangle(210, 140, 120, 40);
            c.FillColor = Color.FromArgb("#B8A17A");
            c.FillRectangle(250, 112, 40, 30);
            var roof = new PathF();
            roof.MoveTo(244, 114); roof.LineTo(270, 94); roof.LineTo(296, 114); roof.Close();
            c.FillColor = Palette.Berry;
            c.FillPath(roof);
        }

        private static void Road(ICanvas c, RectF r)
        {
            c.FillColor = Color.FromArgb("#F2C77E");
            c.FillRectangle(r);
            c.FillColor = Color.FromArgb("#FBE6B6");
            c.FillCircle(300, 70, 46);
            c.FillColor = Palette.Meadow;
            c.FillRectangle(0, 150, r.Width, r.Height - 150);
            Ink(c);
            for (int i = 0; i < 7; i++)
            {
                c.FillColor = i % 2 == 0 ? Palette.SageDeep : Palette.Sage;
                c.FillCircle(20 + i * 58, 150, 30);
            }
            var road = new PathF();
            road.MoveTo(150, r.Height); road.LineTo(250, r.Height); road.LineTo(215, 160); road.LineTo(185, 160); road.Close();
            c.FillColor = Color.FromArgb("#B8A17A");
            c.FillPath(road);
            c.FillColor = Palette.Ink;
            c.FillRectangle(290, 190, 8, 70);
            c.FillColor = Palette.Page;
            c.FillRectangle(270, 180, 52, 24);
            c.DrawRectangle(270, 180, 52, 24);
            c.FillColor = Palette.Thatch;
            c.FillRoundedRectangle(40, 205, 70, 28, 8);
            c.DrawRoundedRectangle(40, 205, 70, 28, 8);
        }
    }
}
