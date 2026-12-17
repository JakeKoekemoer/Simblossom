using System.Numerics;
using Simblossom.Rendering;

namespace Simblossom.App.World;

public enum EffectKind : byte
{
    /// <summary>A puff of dirt: something was planted, picked, cleared or dug up.</summary>
    DirtPuff,
    /// <summary>Drops of water over a plot.</summary>
    WaterSparkle,
    /// <summary>A ring that opens out: a harvest.</summary>
    HarvestPop,
    /// <summary>SB-26: a small musical note floats up from a struck chime and fades.</summary>
    Note,
    /// <summary>A sprinkler's morning spray (B28): drops thrown out in a ring.</summary>
    Spray,
}

/// <summary>
/// Short world effects drawn over the farm (SPEC §5 step 5.6): dirt puffs, watering sparkles, harvest pops, and
/// the "plop" scale of a crop that has just appeared. Purely visual; with Reduced effects they become short fades.
/// </summary>
public sealed class FarmEffects
{
    private const int Max = 48;
    public float PlopSeconds { get; set; } = 0.34f;

    private struct Effect
    {
        public EffectKind Kind;
        public float X, Y, Age, Life;
        public bool Alive;
    }

    private readonly Effect[] _effects = new Effect[Max];
    private readonly Dictionary<string, float> _plops = new(StringComparer.Ordinal);
    private readonly List<string> _finished = [];

    private static readonly Color Dust = Color.FromArgb("#D9C3A0");
    private static readonly Color DustInk = Color.FromArgb("#8A6A4E");
    private static readonly Color Water = Color.FromArgb("#9FC8D6");
    private static readonly Color Butter = Color.FromArgb("#F6E3AE");

    public bool Reduced { get; set; }

    /// <summary>The Debug "Animations off" switch: no effects at all.</summary>
    public bool Off { get; set; }

    public bool Any
    {
        get
        {
            if (_plops.Count > 0) return true;
            for (int i = 0; i < Max; i++) if (_effects[i].Alive) return true;
            return false;
        }
    }

    public void Add(EffectKind kind, float worldX, float worldY)
    {
        if (Off) return;
        for (int i = 0; i < Max; i++)
        {
            if (_effects[i].Alive) continue;
            _effects[i] = new Effect { Kind = kind, X = worldX, Y = worldY, Age = 0, Life = kind == EffectKind.Spray ? (Reduced ? 1.2f : 4f) : Reduced ? 0.25f : kind == EffectKind.Note ? 1.1f : kind == EffectKind.WaterSparkle ? 0.7f : 0.5f, Alive = true };
            return;
        }
    }

    /// <summary>A crop has just appeared on a plot: it scales in with a soft overshoot.</summary>
    public void Plop(string plotId)
    {
        if (!Off) _plops[plotId] = 0f;
    }

    /// <summary>The scale to draw a plot's crop at right now (1 when it is not plopping).</summary>
    public float PlopScale(string plotId)
    {
        if (!_plops.TryGetValue(plotId, out float age)) return 1f;
        float t = Math.Clamp(age / PlopSeconds, 0f, 1f);
        if (Reduced) return 1f;
        // Ease-out-back: overshoots a little past 1 and settles.
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }

    /// <summary>A plopping crop fades in when effects are reduced.</summary>
    public float PlopAlpha(string plotId) =>
        Reduced && _plops.TryGetValue(plotId, out float age) ? Math.Clamp(age / PlopSeconds, 0f, 1f) : 1f;

    /// <summary>Moves the effects on. Returns true while any is still playing.</summary>
    public bool Advance(float dt)
    {
        for (int i = 0; i < Max; i++)
        {
            if (!_effects[i].Alive) continue;
            _effects[i].Age += dt;
            if (_effects[i].Age >= _effects[i].Life) _effects[i].Alive = false;
        }

        if (_plops.Count > 0)
        {
            _finished.Clear();
            foreach (string key in _plops.Keys) _finished.Add(key);
            foreach (string key in _finished)
            {
                float age = _plops[key] + dt;
                if (age >= PlopSeconds) _plops.Remove(key);
                else _plops[key] = age;
            }
        }
        return Any;
    }

    public void Draw(ICanvas canvas, Camera camera)
    {
        for (int i = 0; i < Max; i++)
        {
            ref var e = ref _effects[i];
            if (!e.Alive) continue;
            float t = e.Age / e.Life;
            var p = camera.WorldToScreen(new Vector2(e.X, e.Y));
            float z = camera.Zoom;
            float fade = 1f - t;

            switch (e.Kind)
            {
                case EffectKind.DirtPuff:
                    canvas.Alpha = fade * 0.9f;
                    canvas.FillColor = Dust;
                    canvas.StrokeColor = DustInk;
                    canvas.StrokeSize = 1.2f;
                    for (int k = 0; k < 4; k++)
                    {
                        float angle = k * 1.6f + 0.4f;
                        float distance = (Reduced ? 6 : 6 + 16 * t) * z;
                        float r = (Reduced ? 5 : 4 + 5 * t) * z;
                        float cx = p.X + MathF.Cos(angle) * distance, cy = p.Y - 4 * z + MathF.Sin(angle) * distance * 0.45f - 6 * t * z;
                        canvas.FillEllipse(cx - r, cy - r, r * 2, r * 2);
                        canvas.DrawEllipse(cx - r, cy - r, r * 2, r * 2);
                    }
                    break;

                case EffectKind.WaterSparkle:
                    canvas.Alpha = fade;
                    canvas.FillColor = Water;
                    for (int k = 0; k < 6; k++)
                    {
                        float dx = (k - 2.5f) * 7f * z;
                        float fall = Reduced ? 0 : ((t * 1.4f + k * 0.17f) % 1f) * 18f * z;
                        float r = 2.2f * z;
                        canvas.FillEllipse(p.X + dx - r, p.Y - 22 * z + fall - r, r * 2, r * 2.6f);
                    }
                    break;

                case EffectKind.Spray:
                {
                    // Drops arcing out and falling; with Reduced effects they stand still and only fade.
                    canvas.Alpha = Math.Min(1f, fade * 2f);
                    canvas.FillColor = Water;
                    for (int k = 0; k < 12; k++)
                    {
                        float angle = k * MathF.PI / 6f + (Reduced ? 0 : e.Age * 0.9f);
                        float out_ = Reduced ? 0.7f : (e.Age * 1.3f + k * 0.29f) % 1f;
                        float reach = (8 + 30 * out_) * z, lift = MathF.Sin(out_ * MathF.PI) * 16f * z;
                        float r = 1.9f * z;
                        float dropX = p.X + MathF.Cos(angle) * reach, dropY = p.Y - 14 * z + MathF.Sin(angle) * reach * 0.5f - lift;
                        canvas.FillEllipse(dropX - r, dropY - r, r * 2, r * 2.4f);
                    }
                    break;
                }

                case EffectKind.Note:
                {
                    // A note head, a stem and a flag, drifting up and a little sideways. Shape as well as sound: never only colour.
                    float rise = 34f * t * z, sway = MathF.Sin(t * 5f) * 4f * z;
                    float nx = p.X + sway, ny = p.Y - 24 * z - rise;
                    canvas.Alpha = fade;
                    canvas.FillColor = DustInk;
                    canvas.FillEllipse(nx - 3.6f * z, ny - 2.4f * z, 7.2f * z, 4.8f * z);
                    canvas.StrokeColor = DustInk;
                    canvas.StrokeSize = 1.6f * z;
                    canvas.DrawLine(nx + 3.4f * z, ny, nx + 3.4f * z, ny - 11 * z);
                    canvas.DrawLine(nx + 3.4f * z, ny - 11 * z, nx + 8 * z, ny - 7 * z);
                    break;
                }

                case EffectKind.HarvestPop:
                    canvas.Alpha = fade;
                    canvas.StrokeColor = Butter;
                    canvas.StrokeSize = 3f * z * fade + 1f;
                    float radius = (Reduced ? 14 : 8 + 22 * t) * z;
                    canvas.DrawEllipse(p.X - radius, p.Y - 10 * z - radius * 0.55f, radius * 2, radius * 1.1f);
                    break;
            }
        }
        canvas.Alpha = 1f;
    }
}
