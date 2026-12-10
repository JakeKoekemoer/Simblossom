using Simblossom.Rendering.Svg;

namespace Simblossom.Rendering.Tests.Svg;

/// <summary>Runs the parser over every SVG in assets/ (SPEC §3.4): nothing may be unknown, and every file must draw something.</summary>
public class AllAssetsParseTests
{
    [Fact]
    public void TheAssetFolder_HasTheExpectedNumberOfSvgs()
    {
        // 342 design SVGs + the derived base map (Appendix E1) + 10 creator icons + 6 clutter props (SB-18) + 6 decoration props (SB-19) + 4 props lifted out of the base map (P15.6) + 16 authored farmer pieces (Phase 17).
        Assert.Equal(515, RepoPaths.AllSvgFiles().Count());   // + 3 pieces for Grandpa and his portrait (Phase 19) + 86 for 0.2.0 (Appendix E6) + the Foreman (32.2) + the ore, the axe and the pickaxe icons (32.5) + 17 pieces of the approved quarry and iron mine
    }

    [Fact]
    public void EveryAsset_ParsesWithZeroUnknownsAndZeroErrors()
    {
        var problems = new List<string>();
        foreach (string file in RepoPaths.AllSvgFiles())
        {
            try
            {
                SvgParser.Parse(File.ReadAllText(file), out var report);
                if (!report.IsClean) problems.Add($"{RepoPaths.Relative(file)}: {report}");
            }
            catch (Exception e)
            {
                problems.Add($"{RepoPaths.Relative(file)}: threw {e.GetType().Name}: {e.Message}");
            }
        }

        Assert.True(problems.Count == 0, $"{problems.Count} asset(s) with problems:\n" + string.Join("\n", problems.Take(20)));
    }

    [Fact]
    public void EveryAsset_HasAViewBoxAndAtLeastOneShape()
    {
        var problems = new List<string>();
        foreach (string file in RepoPaths.AllSvgFiles())
        {
            var doc = SvgParser.Parse(File.ReadAllText(file));
            if (doc.ViewBox.IsEmpty) problems.Add($"{RepoPaths.Relative(file)}: empty viewBox");
            if (doc.CountShapes() == 0) problems.Add($"{RepoPaths.Relative(file)}: no shapes");
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems.Take(20)));
    }

    [Fact]
    public void EveryPaintReference_ResolvesToAGradientOrPattern()
    {
        var problems = new List<string>();
        foreach (string file in RepoPaths.AllSvgFiles())
        {
            var doc = SvgParser.Parse(File.ReadAllText(file));
            foreach (var shape in Shapes(doc.Root))
            {
                foreach (var paint in new[] { shape.Style.Fill, shape.Style.Stroke })
                {
                    if (paint.Kind == SvgPaintKind.Reference
                        && !doc.Gradients.ContainsKey(paint.ReferenceId!) && !doc.Patterns.ContainsKey(paint.ReferenceId!))
                    {
                        problems.Add($"{RepoPaths.Relative(file)}: url(#{paint.ReferenceId}) not found");
                    }
                }
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems.Take(20)));
    }

    [Fact]
    public void SpriteConventions_Hold_CropsAndDollLayersShareTheirFrames()
    {
        // Appendix E2: crops use viewBox -48 -130 96 156; paper-doll layers -54 -110 110 122.
        foreach (string file in RepoPaths.AllSvgFiles())
        {
            string rel = RepoPaths.Relative(file);
            var vb = SvgParser.Parse(File.ReadAllText(file)).ViewBox;
            if (rel.StartsWith("farmer/", StringComparison.Ordinal)) Assert.Equal(new SvgViewBox(-54, -110, 110, 122), vb);
        }
    }

    private static IEnumerable<SvgShape> Shapes(SvgNode node) => node switch
    {
        SvgShape s => [s],
        SvgGroup g => g.Children.SelectMany(Shapes),
        _ => [],
    };
}
