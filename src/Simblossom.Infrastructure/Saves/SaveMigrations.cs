using System.Text.Json.Nodes;

namespace Simblossom.Infrastructure.Saves;

/// <summary>Every upgrade step the game ships with, in order. The app hands this to <see cref="SaveRepository"/>.</summary>
public static class SaveMigrations
{
    public static IReadOnlyList<ISaveMigration> All { get; } = [new SaveMigration_1_to_2()];
}

/// <summary>
/// Schema 1 (0.1.x) to schema 2 (0.2.0, the kitchen update; Appendix B29). The new parts of the file are optional and
/// start empty, so a step only has to add something here when an old farm must not start from that empty value.
/// </summary>
public sealed class SaveMigration_1_to_2 : ISaveMigration
{
    public int FromVersion => 1;

    public JsonObject Migrate(JsonObject save) => save;
}
