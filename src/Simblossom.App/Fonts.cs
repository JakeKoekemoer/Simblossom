namespace Simblossom.App;

/// <summary>Font aliases registered in <see cref="MauiProgram"/>. Headings use Fraunces; buttons and body use Nunito.</summary>
public static class Fonts
{
    public const string FrauncesMedium = "FrauncesMedium";
    public const string FrauncesSemiBold = "FrauncesSemiBold";
    public const string FrauncesBold = "FrauncesBold";
    public const string FrauncesExtraBold = "FrauncesExtraBold";
    public const string FrauncesItalic = "FrauncesItalic";
    public const string NunitoRegular = "NunitoRegular";
    public const string NunitoSemiBold = "NunitoSemiBold";
    public const string NunitoBold = "NunitoBold";
    public const string NunitoExtraBold = "NunitoExtraBold";

    /// <summary>File name in the package → alias.</summary>
    public static readonly (string File, string Alias)[] All =
    [
        ("Fraunces-500.ttf", FrauncesMedium),
        ("Fraunces-600.ttf", FrauncesSemiBold),
        ("Fraunces-700.ttf", FrauncesBold),
        ("Fraunces-800.ttf", FrauncesExtraBold),
        ("Fraunces-Italic-500.ttf", FrauncesItalic),
        ("Nunito-400.ttf", NunitoRegular),
        ("Nunito-600.ttf", NunitoSemiBold),
        ("Nunito-700.ttf", NunitoBold),
        ("Nunito-800.ttf", NunitoExtraBold),
    ];
}
