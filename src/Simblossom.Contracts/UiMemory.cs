namespace Simblossom.Contracts;

/// <summary>
/// What a screen remembers while it is not built: its tab and its pick. Screens and panels are dropped as soon as the player leaves
/// them (to free memory) and built again next time; this keeps the small things the player expects to find as they left them.
/// Not saved: a new or loaded game starts with it empty.
/// </summary>
public sealed class UiMemory
{
    private readonly Dictionary<(string Screen, string Key), string> _values = [];

    public string? Get(string screen, string key) => _values.GetValueOrDefault((screen, key));

    public void Set(string screen, string key, string? value)
    {
        if (value is null) _values.Remove((screen, key));
        else _values[(screen, key)] = value;
    }

    public void Clear() => _values.Clear();
}
