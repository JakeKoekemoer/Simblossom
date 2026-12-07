using Simblossom.Rendering.Assets;
using Simblossom.Rendering.Svg;

namespace Simblossom.Rendering.Tests.Assets;

public class SilhouetteTests
{
    [Fact]
    public void ASilhouette_IsTheSameShapes_InOneColour()
    {
        var document = SvgParser.Parse("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 10 10'><circle cx='5' cy='5' r='4' fill='#ff0000' stroke='#00ff00'/><rect width='3' height='3' fill='#0000ff'/></svg>");

        var plain = DrawListCompiler.Compile(document, null, -1);
        var shadow = DrawListCompiler.Compile(document, null, -1, Silhouette.Ink);

        Assert.Equal(plain.Ops.Count, shadow.Ops.Count);
        var colours = shadow.Ops.SelectMany(o => new[] { o.FillColor, o.StrokeColor }).Where(c => c is not null).Select(c => c!.ToArgbHex()).Distinct().ToList();
        Assert.Equal(["#4A372B"], colours);
    }
}
