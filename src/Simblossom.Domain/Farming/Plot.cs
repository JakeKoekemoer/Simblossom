using Simblossom.Domain.Content;

namespace Simblossom.Domain.Farming;

public enum PlotState
{
    /// <summary>Covered in weeds: clear it with the hoe first.</summary>
    Overgrown,
    /// <summary>Cleared soil with nothing planted.</summary>
    Empty,
    /// <summary>A crop is growing here, or is ready to pick.</summary>
    Planted,
}

/// <summary>One crop growing on one plot.</summary>
public sealed class CropInstance
{
    public required string CropId { get; init; }

    /// <summary>Growth nights so far. The crop is ready when this reaches the crop's growth days.</summary>
    public int Progress { get; set; }

    /// <summary>Watered growth nights (Appendix B7).</summary>
    public int CareDays { get; set; }

    /// <summary>Sum of the nightly care scores, in thousandths.</summary>
    public int CareSum { get; set; }

    /// <summary>Dry nights on Classic pace.</summary>
    public int DrySpells { get; set; }

    /// <summary>Rabbits got at it: one less at harvest. At most once per crop.</summary>
    public bool Nibbled { get; set; }

    /// <summary>
    /// The yield roll for the coming harvest, kept once made so that a refused harvest (no room) cannot be
    /// retried for a better roll.
    /// </summary>
    public int? RolledYield { get; set; }
}

/// <summary>A plot in a field, or a bed in a polytunnel or greenhouse (indoor).</summary>
public sealed class Plot
{
    public required string Id { get; init; }

    /// <summary>The field ("home", "north"…) or the building that holds this bed.</summary>
    public required string FieldId { get; init; }

    /// <summary>Indoor beds grow any crop in any season and are never rained on.</summary>
    public bool Indoor { get; init; }

    public PlotState State { get; set; } = PlotState.Overgrown;

    /// <summary>0–100.</summary>
    public int Water { get; set; }

    /// <summary>0–100.</summary>
    public int Fertility { get; set; }

    public string? LastHarvestedCrop { get; set; }

    /// <summary>Compost was used: the next harvest gives one more.</summary>
    public bool RichBonus { get; set; }

    public CropInstance? Crop { get; set; }

    public bool IsReady(GameContent content) =>
        State == PlotState.Planted && Crop is not null && Crop.Progress >= content.Crop(Crop.CropId).GrowthDays;
}

/// <summary>The answer to "may I do this?": yes, or no with words the player can read.</summary>
public readonly record struct ActionResult(bool Ok, string? Reason = null, bool NeedsConfirmation = false, string? Note = null)
{
    public static readonly ActionResult Done = new(true);

    public static ActionResult DoneWithNote(string note) => new(true, Note: note);

    public static ActionResult Refused(string reason) => new(false, reason);

    public static ActionResult Confirm(string question) => new(false, question, NeedsConfirmation: true);
}
