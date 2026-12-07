using System.Text;
using Simblossom.Contracts;
using Simblossom.Domain.Content;
using Simblossom.Infrastructure.Content;

namespace Simblossom.Infrastructure.Tuning;

/// <summary>
/// The player's numbers over the game's (Appendix B30). It lists every number that may change, rewrites the content files with the
/// ones in play before they are loaded, and refuses a change the content validator would not accept. With nothing changed the files
/// are passed through byte for byte.
/// </summary>
public sealed class Tuner
{
    private readonly IContentSource _base;
    private readonly TuningRuleFile _rules;
    private readonly List<TunableNumber> _numbers = [];
    private readonly Dictionary<string, TunableNumber> _byKey = new(StringComparer.Ordinal);
    private readonly List<string> _files;
    private readonly List<string> _unlisted = [];
    private readonly HashSet<string> _outside = new(StringComparer.Ordinal);
    private Dictionary<string, double> _inPlay = new(StringComparer.Ordinal);

    /// <param name="outside">Numbers that live outside the content files (how the game sounds); their owner reads <see cref="Profile"/>.</param>
    public Tuner(IContentSource source, TuningProfile profile, IReadOnlyList<TunableNumber>? outside = null)
    {
        _base = source;
        _rules = TuningRuleFile.Read(source);
        _files = _rules.Rules.Select(r => r.File).Concat(_rules.Ignore.Select(i => i[..i.IndexOf(':')])).Distinct(StringComparer.Ordinal).ToList();
        List();
        foreach (var number in outside ?? [])
            if (_byKey.TryAdd(number.Key, number))
            {
                _numbers.Add(number);
                _outside.Add(number.Key);
            }

        Profile = profile.Copy();
        foreach (string key in Profile.Values.Keys.Where(k => !_byKey.ContainsKey(k)).ToList()) Profile.Values.Remove(key);
        foreach (string dial in Profile.Dials.Keys.Where(d => _rules.Dials.All(x => x.Id != d)).ToList()) Profile.Dials.Remove(dial);

        if (Build(Profile) is null) return;
        // Numbers kept from before no longer fit this version of the game: start from standard rather than not at all.
        Profile = new TuningProfile();
        if (Build(Profile) is { } broken) throw new ContentException([broken]);
    }

    public TuningProfile Profile { get; private set; }

    public IReadOnlyList<TunableNumber> Numbers => _numbers;

    public IReadOnlyList<string> Groups => _rules.Groups;

    public IReadOnlyList<TuningDial> Dials => _rules.Dials;

    /// <summary>The game as it is to be played.</summary>
    public GameContent Content { get; private set; } = null!;

    public FarmLayout Layout { get; private set; } = null!;

    /// <summary>The content files with the player's numbers written in.</summary>
    public IContentSource Source { get; private set; } = null!;

    public int Dial(string id) => Profile.Dial(id);

    /// <summary>The number as the game sees it now, with its dial and any rebalancing applied.</summary>
    public double Value(string key) =>
        _outside.Contains(key) ? Profile.Resolve(_byKey[key]) : _inPlay.GetValueOrDefault(key, _byKey[key].Standard);

    public bool IsChanged(string key) => Profile.Values.ContainsKey(key);

    /// <summary>Numbers in the content files that tuning-rules.json neither lists nor names as not editable (a test keeps this empty).</summary>
    public IEnumerable<string> Unlisted() => _unlisted;

    public CommandResult SetValue(string key, double value)
    {
        if (!_byKey.TryGetValue(key, out var number)) return CommandResult.Refused("That number is not on the list.");
        var next = Profile.Copy();
        value = Math.Clamp(value, number.Min, number.Max);
        if (value == number.Standard) next.Values.Remove(key);
        else next.Values[key] = value;
        return Take(next);
    }

    /// <summary>The − and + buttons: so many steps from the hand-edited (or standard) value.</summary>
    public CommandResult Step(string key, int steps) =>
        _byKey.TryGetValue(key, out var number)
            ? SetValue(key, Math.Round(Profile.Values.GetValueOrDefault(key, number.Standard) + steps * number.Step, 2))
            : CommandResult.Refused("That number is not on the list.");

    public CommandResult SetDial(string id, int percent)
    {
        if (_rules.Dials.All(d => d.Id != id)) return CommandResult.Refused("There is no such dial.");
        var next = Profile.Copy();
        if (percent == 100) next.Dials.Remove(id);
        else next.Dials[id] = percent;
        return Take(next);
    }

    public CommandResult StepDial(string id, int steps)
    {
        var all = TuningProfile.DialSteps;
        int at = 0;
        for (int i = 0; i < all.Count; i++)
            if (all[i] <= Dial(id)) at = i;
        return SetDial(id, all[Math.Clamp(at + steps, 0, all.Count - 1)]);
    }

    public CommandResult Reset(string key)
    {
        var next = Profile.Copy();
        next.Values.Remove(key);
        return Take(next);
    }

    public CommandResult ResetGroup(string group)
    {
        var next = Profile.Copy();
        foreach (var n in _numbers.Where(n => n.Group == group)) next.Values.Remove(n.Key);
        return Take(next);
    }

    public CommandResult ResetAll() => Take(new TuningProfile());

    private CommandResult Take(TuningProfile next)
    {
        if (Build(next) is { } failure) return CommandResult.Refused(failure);
        Profile = next;
        return CommandResult.Done;
    }

    // ---- the list ----

    private void List()
    {
        var rules = _rules.Rules.GroupBy(r => r.File + ":" + r.Path, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        foreach (string file in _files)
        {
            if (TuningFiles.Parse(_base, file) is not { } root) continue;
            foreach (var leaf in TuningFiles.Numbers(root))
            {
                var (rule, starred) = Match(rules, file, leaf);
                if (rule is null)
                {
                    if (!_rules.Ignore.Contains(file + ":" + leaf.Pattern) && !_rules.Partial.Contains(file)) _unlisted.Add(file + ":" + leaf.Path);
                    continue;
                }
                double standard = leaf.Value;
                if (rule.SkipZero && standard == 0) continue;
                var names = Names(leaf, starred);
                string name = rule.Name;
                for (int i = 0; i < names.Count; i++) name = name.Replace("{" + i + "}", names[i]);
                string? dial = rule.DialKeys is null || rule.DialKeys.Contains(leaf.LastKey) ? rule.Dial : null;
                var number = new TunableNumber(
                    file + ":" + leaf.Path, rule.Group, name, standard,
                    Math.Min(rule.Min, standard), Math.Max(rule.Max, standard),
                    rule.Step ?? WholeStep(standard), dial, rule.Inverse);
                if (_byKey.TryAdd(number.Key, number)) _numbers.Add(number);
                else _unlisted.Add("twice: " + number.Key);
            }
        }
    }

    /// <summary>The rule for a number: its exact place, or with any of its object keys written as "*".</summary>
    private static (TuningRule? Rule, IReadOnlyList<int> Starred) Match(Dictionary<string, TuningRule> rules, string file, Leaf leaf)
    {
        var parts = leaf.Pattern.Split('.');
        for (int mask = 0; mask < 1 << parts.Length; mask++)
        {
            var tried = parts.Select((p, i) => (mask & (1 << i)) == 0 ? p : p.EndsWith("[]", StringComparison.Ordinal) ? "*[]" : "*");
            if (rules.TryGetValue(file + ":" + string.Join('.', tried), out var rule))
                return (rule, Enumerable.Range(0, parts.Length).Where(i => (mask & (1 << i)) != 0).ToList());
        }
        return (null, []);
    }

    /// <summary>What fills the {0}, {1}… of a rule's name: list elements and starred keys, outermost first.</summary>
    private static IReadOnlyList<string> Names(Leaf leaf, IReadOnlyList<int> starred)
    {
        var parts = leaf.Pattern.Split('.');
        var keys = leaf.Path.Split('.');
        var names = new List<string>();
        int element = 0;
        for (int i = 0; i < parts.Length; i++)
        {
            if (starred.Contains(i)) names.Add(TuningFiles.Pretty(keys[i].Split('[')[0]));
            if (parts[i].EndsWith("[]", StringComparison.Ordinal)) names.Add(leaf.Labels[element++]);
        }
        return names;
    }

    private static double WholeStep(double standard) => Math.Abs(standard) switch
    {
        <= 20 => 1,
        <= 100 => 5,
        <= 500 => 10,
        <= 2000 => 50,
        _ => 250,
    };

    // ---- the files in play ----

    /// <summary>Writes the profile into the files and loads them. Returns why not, in words, or null when the game accepts it.</summary>
    private string? Build(TuningProfile profile)
    {
        var rewritten = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        var inPlay = new Dictionary<string, double>(StringComparer.Ordinal);
        if (!profile.IsStandard)
        {
            foreach (string file in _files)
            {
                if (TuningFiles.Parse(_base, file) is not { } root) continue;
                var leaves = TuningFiles.Numbers(root).ToList();
                var changed = new HashSet<string>(StringComparer.Ordinal);
                foreach (var leaf in leaves)
                {
                    if (!_byKey.TryGetValue(file + ":" + leaf.Path, out var number)) continue;
                    double value = profile.Resolve(number);
                    if (value == number.Standard) continue;
                    leaf.Write(value);
                    changed.Add(leaf.Path);
                }
                if (changed.Count == 0) continue;
                Balance(file, leaves, changed);
                KeepRegrowShorter(file, leaves);
                foreach (var leaf in leaves) inPlay[file + ":" + leaf.Path] = leaf.Value;
                rewritten[file] = Encoding.UTF8.GetBytes(root.ToJsonString());
            }
        }

        var source = new Rewritten(_base, rewritten);
        try
        {
            var content = ContentLoader.Load(source);
            var layout = FarmLayoutLoader.Load(source);
            if (layout.ZoomSteps.Zip(layout.ZoomSteps.Skip(1)).Any(p => p.Second <= p.First))
                return "That can't be: each zoom step must be larger than the one before.";
            (Content, Layout, Source, _inPlay) = (content, layout, source, inPlay);
            return null;
        }
        catch (ContentException e)
        {
            return Words(e.Problems[0]);
        }
    }

    /// <summary>"crops.json: crop 'carrot': …" without the file name, which means nothing to a player.</summary>
    private static string Words(string problem)
    {
        int cut = problem.IndexOf(".json: ", StringComparison.Ordinal);
        return "That can't be: " + (cut < 0 ? problem : problem[(cut + 7)..]);
    }

    /// <summary>Shares that must add up to a total (weather, fish rarity): the changed ones stand and the rest make up the difference.</summary>
    private void Balance(string file, List<Leaf> leaves, HashSet<string> changed)
    {
        foreach (var rule in _rules.Balance.Where(b => b.File == file))
        {
            var at = rule.At.Split('.');
            var sets = leaves.Where(l => rule.Keys.Contains(l.LastKey))
                .Where(l => l.Path.Split('.') is var p && p.Length == at.Length + 1 && at.Select((a, i) => a == "*" || a == p[i]).All(x => x))
                .GroupBy(l => l.Path[..l.Path.LastIndexOf('.')], StringComparer.Ordinal);
            foreach (var set in sets)
            {
                var all = set.ToList();
                if (all.Sum(l => l.Value) == rule.Total) continue;
                var kept = all.Where(l => changed.Contains(l.Path)).ToList();
                var free = all.Except(kept).ToList();
                int left = rule.Total - (int)kept.Sum(l => l.Value);
                if (free.Count > 0 && left >= 0) Share(free, left);
                else Share(all, rule.Total);
            }
        }
    }

    private static void Share(List<Leaf> leaves, int total)
    {
        double sum = leaves.Sum(l => l.Value);
        var exact = leaves.Select(l => sum <= 0 ? (double)total / leaves.Count : l.Value * total / sum).ToList();
        var whole = exact.Select(x => (int)Math.Floor(x)).ToList();
        foreach (int i in Enumerable.Range(0, leaves.Count).OrderByDescending(i => exact[i] - whole[i]).Take(total - whole.Sum()).ToList()) whole[i]++;
        for (int i = 0; i < leaves.Count; i++) leaves[i].Write(whole[i]);
    }

    private static void KeepRegrowShorter(string file, List<Leaf> leaves)
    {
        if (file != "crops.json") return;
        foreach (var regrow in leaves.Where(l => l.LastKey == "regrowDays" && l.Value > 0))
        {
            var grow = leaves.First(l => l.LastKey == "growthDays" && l.Parent == regrow.Parent);
            if (regrow.Value >= grow.Value) regrow.Write(Math.Max(1, grow.Value - 1));
        }
    }

    private sealed class Rewritten(IContentSource source, Dictionary<string, byte[]> files) : IContentSource
    {
        public Stream? Open(string name) => files.TryGetValue(name, out var bytes) ? new MemoryStream(bytes, writable: false) : source.Open(name);
    }
}
