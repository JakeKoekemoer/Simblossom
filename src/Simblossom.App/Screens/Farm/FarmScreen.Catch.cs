using Simblossom.App.Controls;
using Simblossom.Contracts;

namespace Simblossom.App.Screens.Farm;

/// <summary>The Catch card (SB-13): a landed fish at twice the size, in words, to keep or let go.</summary>
public sealed partial class FarmScreen
{
    private Brush? _sheetStroke;
    private double _sheetThickness;
    private int _shimmerToken;

    /// <summary>Opens on a catch. A Rare gets a sparkle ring, a Very rare a gold frame, the Legendary both and a golden shimmer over the farm.</summary>
    private void ShowCatchCard()
    {
        if (_session?.CatchCard is not { } card) return;

        _cardKind = "catch";
        _card.IsVisible = false;
        _hint.IsVisible = false;
        _sheetStroke ??= _sheet.Stroke;
        if (_sheetThickness == 0) _sheetThickness = _sheet.StrokeThickness;

        bool gold = card.Tier >= FishTierName.VeryRare;
        _sheet.Stroke = gold ? new SolidColorBrush(Palette.Butter) : _sheetStroke;
        _sheet.StrokeThickness = gold ? 5 : _sheetThickness;

        // The fish at 2x, with a sparkle ring from Rare up.
        var art = new FishArtView(card.Fish, 66) { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        var stage = new Grid { WidthRequest = 170, HeightRequest = 130 };
        if (card.Tier >= FishTierName.Rare) stage.Children.Add(new SparkleRingView(card.Tier == FishTierName.Legendary ? 14 : 9) { InputTransparent = true });
        stage.Children.Add(art);

        var name = Ui.Heading(card.Fish.Name, 20);
        name.AutomationId = "farm.catch.name";
        var tier = Ui.Text(card.TierWords, 12, Fonts.NunitoExtraBold, Palette.SageDeep);
        tier.AutomationId = "farm.catch.tier";
        var length = Ui.Text(card.LengthWords, 13.5, Fonts.NunitoBold);
        length.AutomationId = "farm.catch.length";
        var price = Ui.Text(card.PriceWords, 12.5, Fonts.NunitoSemiBold, Palette.MutedText);
        price.AutomationId = "farm.catch.price";

        var words = new VerticalStackLayout { Spacing = 3, VerticalOptions = LayoutOptions.Center, Children = { name, tier, length, price } };
        if (card.SpecialLine is not null)
        {
            var special = Ui.Text(card.SpecialLine, 12.5, Fonts.NunitoBold);
            special.AutomationId = "farm.catch.special";
            special.MaximumWidthRequest = 250;
            words.Children.Add(special);
        }

        var keep = Ui.Button("farm.catch.keep", "Keep", () => FinishCatch(new KeepCatch()), ButtonKind.Main, fontSize: 13);
        var release = Ui.Button("farm.catch.release", "Release", () => FinishCatch(new ReleaseCatch()), ButtonKind.Option, fontSize: 13);
        keep.MinimumHeightRequest = release.MinimumHeightRequest = 38;
        var buttons = new HorizontalStackLayout { Spacing = 8, Margin = new Thickness(0, 6, 0, 0), Children = { keep, release } };
        words.Children.Add(buttons);

        var body = new Grid { ColumnSpacing = 10 };
        body.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        body.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        body.Add(stage, 0);
        body.Add(words, 1);

        var close = Ui.RoundButton("farm.catch.close", null, () => FinishCatch(new KeepCatch()), size: 32, glyph: "×");
        close.Shadow = null!;
        close.HorizontalOptions = LayoutOptions.End;
        close.VerticalOptions = LayoutOptions.Start;

        var root = new Grid { AutomationId = "farm.catch.card" };
        root.Children.Add(body);
        root.Children.Add(close);
        _sheet.Content = root;
        _sheet.IsVisible = true;

        if (card.Tier == FishTierName.Legendary) StartShimmer();
        ReportProbeSoon();
    }

    private void FinishCatch(ICommand command)
    {
        // The close button keeps the fish: nothing is lost by closing the card.
        _cardKind = null; // the player is choosing, so this needs no "Fish kept" note
        var result = Do(command);
        if (result.Reason is not null) ShowToast(result.Reason);
        if (!result.Ok && _session?.PendingCatch is not null) // no room: the fish is still there to choose about
        {
            _cardKind = "catch";
            return;
        }
        CloseCards();
        ShowPondCard();
    }

    /// <summary>A golden glow over the farm for about three seconds (Reduced effects: one plain fade).</summary>
    private void StartShimmer()
    {
        int token = ++_shimmerToken;
        bool reduced = _effects.Reduced;
        const int steps = 50;
        for (int i = 0; i <= steps; i++)
        {
            int step = i;
            Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(i * 3000 / steps), () =>
            {
                if (token != _shimmerToken) return;
                float t = step / (float)steps;
                float alpha = step == steps ? 0f : reduced ? 0.28f * (1 - t) : 0.34f * (0.55f + 0.45f * MathF.Sin(t * MathF.PI * 6)) * (1 - t * 0.6f);
                Canvas.Scene.ShimmerAlpha = Math.Max(0, alpha);
                Canvas.Wake();
            });
        }
    }
}

/// <summary>A ring of small four-point sparkles round the fish on a Rare or better Catch card.</summary>
public sealed class SparkleRingView : GraphicsView, IDrawable
{
    private readonly int _count;

    public SparkleRingView(int count)
    {
        _count = count;
        Drawable = this;
    }

    public void Draw(ICanvas canvas, RectF dirty)
    {
        float cx = dirty.Width / 2, cy = dirty.Height / 2, rx = dirty.Width * 0.46f, ry = dirty.Height * 0.46f;
        canvas.FillColor = Palette.Thatch;
        canvas.StrokeColor = Palette.Ink;
        canvas.StrokeSize = 0.9f;
        for (int i = 0; i < _count; i++)
        {
            double a = i * Math.PI * 2 / _count;
            float x = cx + (float)Math.Cos(a) * rx, y = cy + (float)Math.Sin(a) * ry;
            float r = i % 2 == 0 ? 6.5f : 4f;
            var star = new PathF();
            star.MoveTo(x, y - r);
            star.LineTo(x + r * 0.28f, y - r * 0.28f);
            star.LineTo(x + r, y);
            star.LineTo(x + r * 0.28f, y + r * 0.28f);
            star.LineTo(x, y + r);
            star.LineTo(x - r * 0.28f, y + r * 0.28f);
            star.LineTo(x - r, y);
            star.LineTo(x - r * 0.28f, y - r * 0.28f);
            star.Close();
            canvas.FillPath(star);
            canvas.DrawPath(star);
        }
    }
}
