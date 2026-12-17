// Reads a .gcdump and writes JSON for scripts/e2e/sbtest/heapdump.py:
//   types : exact bytes and count of every type (what the objects of that type take themselves)
//   screen_reach: what each built screen or panel holds on its own (see below)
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

// screen_reach: what each screen or panel holds on its own. From every built screen, follow its references (not into another
// screen, the screen host or the main page); an object reached from exactly one screen counts against it, one reached from
// several counts as "[shared by several screens]". Unlike the spanning tree, this does not depend on which path to a root is
// shortest (for MAUI views that path usually runs through Android's peer tables, not through the screen).
var screenType = new Regex(@"^Simblossom\.App\.(Screens|Shell)\..*(Screen|Panel|Overlay|View)( \(Bytes > [^)]*\))?$", RegexOptions.Compiled);
var boundary = new Regex(@"^Simblossom\.App\.(Screens|Shell)\..*(Screen|Panel|Page|Overlay|Host|View)( \(Bytes > [^)]*\))?$", RegexOptions.Compiled);
var isBoundary = new bool[limit];
var starts = new List<int>();
for (int i = 0; i < limit; i++)
{
    if (types[i] < 0) continue;
    var name = TypeName((NodeTypeIndex)types[i]);
    if (!boundary.IsMatch(name)) continue;
    isBoundary[i] = true;
    if (screenType.IsMatch(name)) starts.Add(i);
}
var reachedBy = new int[limit];                   // -1 none, -3 several, else the start node
Array.Fill(reachedBy, -1);
var seen = new int[limit];
var queue = new Queue<int>();
int stamp = 0;
foreach (int start in starts)
{
    stamp++;
    queue.Clear();
    queue.Enqueue(start);
    seen[start] = stamp;
    while (queue.Count > 0)
    {
        int cur = queue.Dequeue();
        reachedBy[cur] = reachedBy[cur] == -1 || reachedBy[cur] == start ? start : -3;
        g.GetNode((NodeIndex)cur, node);
        for (var c = node.GetFirstChildIndex(); c != NodeIndex.Invalid; c = node.GetNextChildIndex())
        {
            int ci = (int)c;
            if (ci < 0 || ci >= limit || seen[ci] == stamp || types[ci] < 0 || isBoundary[ci]) continue;
            seen[ci] = stamp;
            queue.Enqueue(ci);
        }
    }
}
var reach = new Dictionary<string, (long Bytes, long Count)>();
var instances = new Dictionary<string, int>();
foreach (int start in starts)
{
    var n = TypeName((NodeTypeIndex)types[start]);
    instances[n] = instances.GetValueOrDefault(n) + 1;
}
for (int i = 0; i < limit; i++)
{
    if (reachedBy[i] == -1) continue;
    string k = reachedBy[i] == -3 ? "[shared by several screens]" : TypeName((NodeTypeIndex)types[reachedBy[i]]);
    reach.TryGetValue(k, out var s);
    reach[k] = (s.Bytes + sizes[i], s.Count + 1);
}

// detached: MAUI and Android objects that can no longer be reached from the app (its App and MainPage objects, followed
// everywhere). Something else keeps them alive, in practice Android's table of Java peers, until Android's own collector frees
// the Java side. Views a screen threw away when it redrew show up here.
var appRoots = new Regex(@"^Simblossom\.App\.(App|Shell\.MainPage)( \(Bytes > [^)]*\))?$", RegexOptions.Compiled);
var fromApp = new bool[limit];
queue.Clear();
for (int i = 0; i < limit; i++)
{
    if (types[i] >= 0 && appRoots.IsMatch(TypeName((NodeTypeIndex)types[i]))) { fromApp[i] = true; queue.Enqueue(i); }
}
while (queue.Count > 0)
{
    int cur = queue.Dequeue();
    g.GetNode((NodeIndex)cur, node);
    for (var c = node.GetFirstChildIndex(); c != NodeIndex.Invalid; c = node.GetNextChildIndex())
    {
        int ci = (int)c;
        if (ci < 0 || ci >= limit || fromApp[ci] || types[ci] < 0) continue;
        fromApp[ci] = true;
        queue.Enqueue(ci);
    }
}
var detachedRoots = new Regex(@"^(Microsoft\.Maui\.|Android\.|AndroidX\.|Java\.|Simblossom\.App\.)", RegexOptions.Compiled);
var detached = new Dictionary<string, (long Bytes, long Count)>();
long detachedBytes = 0, appBytes = 0;
for (int i = 0; i < limit; i++)
{
    if (types[i] < 0) continue;
    var name = TypeName((NodeTypeIndex)types[i]);
    if (name.StartsWith('[')) continue;
    if (fromApp[i]) { appBytes += sizes[i]; continue; }
    // only the view, Android and app objects themselves (their strings and arrays are not counted here)
    if (!detachedRoots.IsMatch(name)) continue;
    detached.TryGetValue(name, out var s);
    detached[name] = (s.Bytes + sizes[i], s.Count + 1);
    detachedBytes += sizes[i];
}

// detached_roots: for every object not reachable from the app, the kind of root its path (the spanning tree) starts from:
// the pseudo-node just below [root], such as [static vars], [finalizer queue] or [GC handles], plus the first real object on it.
var detachedRoots2 = new Dictionary<string, (long Bytes, long Count)>();
var rootKindOf = new string?[limit];
string RootKind(int i)
{
    var path = new List<int>();
    int cur = i;
    string kind = "[no path]";
    string? firstReal = null;
    while (cur >= 0 && cur < limit && path.Count < 100_000)
    {
        if (rootKindOf[cur] is { } known) { kind = known; break; }
        path.Add(cur);
        int parent = (int)tree.Parent((NodeIndex)cur);
        if (parent < 0 || parent == cur || parent >= limit) { kind = "[no path]"; break; }
        string pn = types[parent] >= 0 ? TypeName((NodeTypeIndex)types[parent]) : "?";
        if (pn.StartsWith('['))
        {
            int gp = (int)tree.Parent((NodeIndex)parent);
            string gpn = gp >= 0 && gp < limit && types[gp] >= 0 ? TypeName((NodeTypeIndex)types[gp]) : "";
            // keep climbing through nested pseudo-nodes until the one just below [root]
            firstReal ??= types[cur] >= 0 ? TypeName((NodeTypeIndex)types[cur]) : "?";
            if (gpn.StartsWith('[') && gpn != "[root]") { cur = parent; continue; }
            kind = $"{pn} > {firstReal}";
            break;
        }
        cur = parent;
    }
    foreach (int p in path) rootKindOf[p] = kind;
    return kind;
}
for (int i = 0; i < limit; i++)
{
    if (types[i] < 0 || fromApp[i]) continue;
    var name = TypeName((NodeTypeIndex)types[i]);
    if (name.StartsWith('[')) continue;
    string k = RootKind(i);
    detachedRoots2.TryGetValue(k, out var s);
    detachedRoots2[k] = (s.Bytes + sizes[i], s.Count + 1);
}

// label_paths: for detached MAUI Labels (a good marker of a thrown-away view), the first types on the path from the root,
// so it shows which object keeps the old views alive.
var labelPaths = new Dictionary<string, (long Bytes, long Count)>();
for (int i = 0; i < limit; i++)
{
    if (types[i] < 0 || fromApp[i]) continue;
    var name = TypeName((NodeTypeIndex)types[i]);
    if (!name.StartsWith("Microsoft.Maui.Controls.Label")) continue;
    var chain = new List<string>();
    int cur = i;
    for (int step = 0; step < 100_000; step++)
    {
        int parent = (int)tree.Parent((NodeIndex)cur);
        if (parent < 0 || parent == cur || parent >= limit) break;
        chain.Add(types[parent] >= 0 ? TypeName((NodeTypeIndex)types[parent]) : "?");
        cur = parent;
    }
    chain.Reverse();
    var top = chain.Where(c => c != "[root]").Take(9).Select(c => System.Text.RegularExpressions.Regex.Replace(c, @" \(Bytes > [^)]*\)", ""));
    string key = string.Join(" > ", top);
    labelPaths.TryGetValue(key, out var s);
    labelPaths[key] = (s.Bytes + sizes[i], s.Count + 1);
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
    reachable_from_app_bytes = appBytes,
    detached_bytes = detachedBytes,
    detached = Rows(detached),
    unreached_by_root = Rows(detachedRoots2),
    detached_label_paths = Rows(labelPaths),
    screen_reach = reach.OrderByDescending(p => p.Value.Bytes)
        .Select(p => new { type = p.Key, bytes = p.Value.Bytes, count = p.Value.Count, instances = instances.GetValueOrDefault(p.Key) }),
};
Console.WriteLine(JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
return 0;
