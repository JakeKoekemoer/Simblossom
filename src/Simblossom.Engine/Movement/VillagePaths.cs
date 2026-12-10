using Simblossom.Contracts;

namespace Simblossom.Engine.Movement;

/// <summary>
/// The paths of the village map (915 × 412 units): a handful of junctions joined to the eight places. The farmer
/// token on the map follows the shortest route between two places (Dijkstra). Pure geometry, no game rules.
/// </summary>
public static class VillagePaths
{
    public static readonly IReadOnlyList<string> Places = ["farm", "workshop", "cafe", "store", "market", "bus", "mill", "depot", "inn", "forest", "quarry", "iron_mine"];

    private static readonly Dictionary<string, Pt> Nodes = new(StringComparer.Ordinal)
    {
        ["farm"] = new Pt(150, 302),
        ["workshop"] = new Pt(318, 186),
        ["cafe"] = new Pt(468, 152),
        ["store"] = new Pt(594, 234),
        ["market"] = new Pt(452, 348),
        ["bus"] = new Pt(262, 298),
        ["mill"] = new Pt(786, 218),
        ["depot"] = new Pt(812, 377),
        ["inn"] = new Pt(366, 94),
        ["forest"] = new Pt(575, 42),
        ["quarry"] = new Pt(655, 372),
        ["iron_mine"] = new Pt(850, 262),
        ["j.inn"] = new Pt(400, 160),
        ["j.west"] = new Pt(240, 250),
        ["j.centre"] = new Pt(450, 240),
        ["j.east"] = new Pt(690, 262),
        ["j.south"] = new Pt(640, 340),
    };

    private static readonly (string A, string B)[] Edges =
    [
        ("farm", "j.west"), ("bus", "j.west"), ("workshop", "j.west"), ("j.west", "j.centre"),
        ("cafe", "j.centre"), ("market", "j.centre"), ("store", "j.centre"), ("store", "j.east"),
        ("mill", "j.east"), ("j.east", "j.south"), ("market", "j.south"), ("depot", "j.south"),
        ("inn", "j.inn"), ("j.inn", "j.centre"), ("j.inn", "workshop"),
        ("forest", "cafe"), ("quarry", "j.south"), ("iron_mine", "j.east"),
    ];

    public static Pt Position(string place) => Nodes.TryGetValue(place, out var p) ? p : throw new ArgumentException($"Unknown place '{place}'.", nameof(place));

    /// <summary>The points to walk through from one place to another, both ends included. Empty when either is unknown.</summary>
    public static IReadOnlyList<Pt> Route(string from, string to)
    {
        if (!Nodes.ContainsKey(from) || !Nodes.ContainsKey(to)) return [];
        if (from == to) return [Nodes[from]];

        var dist = Nodes.Keys.ToDictionary(k => k, _ => double.MaxValue, StringComparer.Ordinal);
        var previous = new Dictionary<string, string>(StringComparer.Ordinal);
        var open = new List<string>(Nodes.Keys);
        dist[from] = 0;

        while (open.Count > 0)
        {
            // Smallest distance first; ties by name so the route never depends on dictionary order.
            string current = open.OrderBy(n => dist[n]).ThenBy(n => n, StringComparer.Ordinal).First();
            open.Remove(current);
            if (current == to || dist[current] == double.MaxValue) break;

            foreach (var (a, b) in Edges)
            {
                string? other = a == current ? b : b == current ? a : null;
                if (other is null || !open.Contains(other)) continue;
                double step = dist[current] + Distance(Nodes[current], Nodes[other]);
                if (step < dist[other])
                {
                    dist[other] = step;
                    previous[other] = current;
                }
            }
        }

        if (!previous.ContainsKey(to)) return [];
        var route = new List<Pt>();
        for (string? at = to; at is not null; at = previous.GetValueOrDefault(at)) route.Add(Nodes[at]);
        route.Reverse();
        return route;
    }

    public static double Length(IReadOnlyList<Pt> route)
    {
        double total = 0;
        for (int i = 1; i < route.Count; i++) total += Distance(route[i - 1], route[i]);
        return total;
    }

    private static double Distance(Pt a, Pt b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
}
