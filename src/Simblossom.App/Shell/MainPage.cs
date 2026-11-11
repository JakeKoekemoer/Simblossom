using Microsoft.Extensions.Logging;

namespace Simblossom.App.Shell;

/// <summary>
/// The single page of the app. For now it shows the parchment background with the logo;
/// the ScreenHost replaces this content in Phase 6.
/// </summary>
public sealed class MainPage : ContentPage
{
    public MainPage(ILogger<MainPage> log)
    {
        BackgroundColor = (Color)Application.Current!.Resources["Parchment"];

        Content = new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = LayoutOptions.Center,
            Spacing = 14,
            Children =
            {
                new Image
                {
                    Source = "brand_logo.png",
                    WidthRequest = 338,
                    HeightRequest = 80,
                    Aspect = Aspect.AspectFit,
                    AutomationId = "boot.logo",
                },
                new Label
                {
                    Text = "A little farm, a long road home.",
                    FontFamily = Fonts.FrauncesItalic,
                    FontSize = 16,
                    TextColor = (Color)Application.Current.Resources["MutedText"],
                    HorizontalTextAlignment = TextAlignment.Center,
                    AutomationId = "boot.tagline",
                },
            },
        };

        Loaded += (_, _) => log.LogInformation("MainPage loaded (first frame)");
    }
}
