// Reads a .gcdump and writes JSON for scripts/e2e/sbtest/heapdump.py:
//   types : exact bytes and count of every type (what the objects of that type take themselves)
//   owners, game_owners, screen_owners: the same bytes, each object charged to the nearest object above it on its path from the
//           roots that is of the wanted kind (so the strings and dictionaries inside the art catalog count as the art catalog)
// The path is the one PerfView uses (its spanning tree). Usage: HeapParts <file.gcdump>
using System.Text.Json;
using System.Text.RegularExpressions;
using Graphs;

if (args.Length < 1) { Console.Error.WriteLine("usage: HeapParts <file.gcdump>"); return 2; }
var dump = new GCHeapDump(args[0]);
MemoryGraph g = dump.MemoryGraph;
var node = g.AllocNodeStorage();
var typeStorage = g.AllocTypeNodeStorage();
int limit = (int)g.NodeIndexLimit;
var names = new Dictionary<int, string>();
string TypeName(NodeTypeIndex t)
{
    if (!names.TryGetValue((int)t, out var n)) names[(int)t] = n = g.GetType(t, typeStorage).Name;
    return n;
}

var owner = new Regex(@"^(Simblossom\.|MeltySynth\.|Microsoft\.Maui\.|Android\.|AndroidX\.|Java\.|Xamarin\.)", RegexOptions.Compiled);
var sizes = new int[limit];
var types = new int[limit];
var byType = new Dictionary<string, (long Bytes, long Count)>();
long total = 0, count = 0;
for (int i = 0; i < limit; i++)
{
    var idx = (NodeIndex)i;
    if (!g.IsDefined(idx)) { types[i] = -1; continue; }
    g.GetNode(idx, node);
    sizes[i] = node.Size;
    types[i] = (int)node.TypeIndex;
    var name = TypeName(node.TypeIndex);
    if (name.StartsWith('[')) continue;           // pseudo nodes: [root], [static vars], ...
    byType.TryGetValue(name, out var s);
    byType[name] = (s.Bytes + node.Size, s.Count + 1);
    total += node.Size;
    count++;
}

var tree = new SpanningTree(g, TextWriter.Null);
tree.ForEach(null!);
// Three ways of charging each object to an owner (the nearest matching object on its path from the roots):
//   owners       : game, MeltySynth, MAUI or Android objects (what kind of thing holds it)
//   game_owners  : game or MeltySynth objects only, so MAUI views count against the game object that built them
//   screen_owners: a screen, panel, page, overlay or the screen host, so every view counts against its screen
var views = new (string Key, Regex Match)[]
{
    ("owners", owner),
    ("game_owners", new Regex(@"^(Simblossom\.|MeltySynth\.)", RegexOptions.Compiled)),
    ("screen_owners", new Regex(@"^Simblossom\.App\.(Screens|Shell)\..*(Screen|Panel|Page|Overlay|Host|View)( \(Bytes > [^)]*\))?$", RegexOptions.Compiled)),
};
var charged = new Dictionary<string, Dictionary<string, (long Bytes, long Count)>>();
foreach (var (key, match) in views)
{
    var ownerOf = new int[limit];                 // -2 unknown, -1 none, else node index of the owning object
    Array.Fill(ownerOf, -2);
    int Owner(int i)
    {
        var path = new List<int>();
        int cur = i, found = -1;
        while (cur >= 0 && cur < limit)
        {
            if (ownerOf[cur] != -2) { found = ownerOf[cur]; break; }
            path.Add(cur);
            if (types[cur] >= 0 && match.IsMatch(TypeName((NodeTypeIndex)types[cur]))) { found = cur; break; }
            int parent = (int)tree.Parent((NodeIndex)cur);
            if (parent == cur || parent < 0 || path.Count > 100_000) break;
            cur = parent;
        }
        foreach (int p in path) ownerOf[p] = found;
        return found;
    }
    var byOwner = new Dictionary<string, (long Bytes, long Count)>();
    for (int i = 0; i < limit; i++)
    {
        if (types[i] < 0) continue;
        var name = TypeName((NodeTypeIndex)types[i]);
        if (name.StartsWith('[')) continue;
        int o = Owner(i);
        string k = o < 0 ? "[no owner of this kind]" : TypeName((NodeTypeIndex)types[o]);
        byOwner.TryGetValue(k, out var s);
        byOwner[k] = (s.Bytes + sizes[i], s.Count + 1);
    }
    charged[key] = byOwner;
}

object Rows(Dictionary<string, (long Bytes, long Count)> d) =>
    d.OrderByDescending(p => p.Value.Bytes).Select(p => new { type = p.Key, bytes = p.Value.Bytes, count = p.Value.Count });

var result = new
{
    file = Path.GetFileName(args[0]),
    total_bytes = total,
    objects = count,
    sampled = dump.AverageSizeMultiplier != 1 || dump.AverageCountMultiplier != 1,
    size_multiplier = dump.AverageSizeMultiplier,
    count_multiplier = dump.AverageCountMultiplier,
    types = byType.OrderByDescending(p => p.Value.Bytes).Select(p => new { type = p.Key, bytes = p.Value.Bytes, count = p.Value.Count }),
    owners = Rows(charged["owners"]),
    game_owners = Rows(charged["game_owners"]),
    screen_owners = Rows(charged["screen_owners"]),
};
Console.WriteLine(JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
return 0;
