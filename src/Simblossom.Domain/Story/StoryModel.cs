namespace Simblossom.Domain.Story;

/// <summary>
/// The shape of an objective's test (Appendix C11). The type is one of a closed set; the other fields are the
/// arguments that type reads.
/// </summary>
public sealed record PredicateDef(
    string Type,
    string? Item = null,
    int Count = 1,
    string? Resident = null,
    string? Building = null,
    int Level = 0,
    string? Id = null,
    string? Name = null,
    int Amount = 0,
    string? Target = null,
    IReadOnlyList<PredicateDef>? All = null);

/// <summary>Something that happens when a scene, choice or objective finishes.</summary>
public sealed record EffectDef(string Type, string? Item = null, int Amount = 0, string? Resident = null, string? Name = null, int Value = 1);

/// <summary>One objective of a chapter: what the journal and the task chip say, and how it is completed.</summary>
/// <summary>
/// One objective of a chapter: what the journal and the task chip say, and how it is completed. An <see cref="Optional"/> one is never
/// the current step and no chapter waits for it; it shows once <see cref="After"/> is done, can be finished in a later chapter too, and
/// gives its <see cref="Effects"/> and <see cref="Toast"/> once.
/// </summary>
public sealed record ObjectiveDef(string Id, string Text, string Hint, PredicateDef Predicate, string? GoTo = null,
    bool Optional = false, string? After = null, IReadOnlyList<EffectDef>? Effects = null, string? Toast = null);

/// <summary>A chapter. The Prologue is chapter 0. Sequential chapters show one objective at a time.</summary>
public sealed record ChapterDef(
    int Number,
    string Id,
    string Label,
    string Title,
    string Blurb,
    IReadOnlyList<ObjectiveDef> Objectives,
    bool Sequential = false,
    string? EndCard = null,
    string? EndScene = null,
    string? MorningNote = null);

/// <summary>A choice in a scene: a reply, and what it does. Once-only choices disappear after they are used.</summary>
public sealed record ChoiceDef(string Text, IReadOnlyList<LineDef>? Reply = null, IReadOnlyList<EffectDef>? Effects = null, bool Once = true);

/// <summary>A line of a scene. Speakers: a resident id, "farmer" (thoughts, in italics), "narration" or "letter".</summary>
public sealed record LineDef(string Speaker, string Text, IReadOnlyList<ChoiceDef>? Choices = null);

/// <summary>When a scene starts by itself.</summary>
public sealed record TriggerDef(
    string On,
    string? Id = null,
    int Chapter = -1,
    string? Place = null);

/// <summary>A short scene (content/story/scenes.json). The player can read it in under a minute.</summary>
public sealed record SceneDef(
    string Id,
    string Location,
    TriggerDef? Trigger,
    IReadOnlyList<LineDef> Lines,
    IReadOnlyList<EffectDef>? Effects = null,
    bool Repeatable = false);

public sealed record SlipLineDef(string Item, int Quantity, string Address);

/// <summary>An order slip of the story (content/story/slips.json, Appendix B19 / C).</summary>
public sealed record SlipDef(
    int Id,
    IReadOnlyList<SlipLineDef> Lines,
    string Note,
    string? Clue,
    int RewardCoins,
    IReadOnlyDictionary<string, int>? Friendship,
    TriggerDef? Arrives,
    IReadOnlyList<string>? Signers = null);

/// <summary>Everything the story needs (chapters, scenes, slips). Built once by the loader.</summary>
public sealed record StoryContent(
    IReadOnlyList<ChapterDef> Chapters,
    IReadOnlyDictionary<string, SceneDef> Scenes,
    IReadOnlyList<SlipDef> Slips)
{
    public static readonly StoryContent Empty = new([], new Dictionary<string, SceneDef>(), []);

    public ChapterDef? Chapter(int number) => Chapters.FirstOrDefault(c => c.Number == number);

    public SceneDef? Scene(string id) => Scenes.TryGetValue(id, out var s) ? s : null;

    public SlipDef? Slip(int id) => Slips.FirstOrDefault(s => s.Id == id);

    public int LastChapter => Chapters.Count == 0 ? 0 : Chapters.Max(c => c.Number);
}
