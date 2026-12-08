using System.Numerics;
using Microsoft.Maui.Graphics;

namespace Simblossom.Rendering;

/// <summary>
/// The farm view's camera (SPEC §3.5): five zoom steps, dragging with a little overscroll past every edge,
/// and centring on the farmer while they walk. World units are the design's farm pixels; screen units are dp.
/// It holds view state only: no game state.
/// </summary>
public sealed class Camera
{
    private float[] _zoomSteps;

    public Camera(float worldWidth, float worldHeight, IReadOnlyList<float> zoomSteps, float overscroll = 80f, float? southOverscroll = null)
    {
        if (zoomSteps.Count == 0) throw new ArgumentException("At least one zoom step is needed.", nameof(zoomSteps));
        WorldWidth = worldWidth;
        WorldHeight = worldHeight;
        Overscroll = overscroll;
        SouthOverscroll = southOverscroll ?? overscroll;
        _zoomSteps = zoomSteps.ToArray();
        ZoomIndex = Math.Min(3, _zoomSteps.Length - 1);
        Centre = new Vector2(worldWidth / 2, worldHeight / 2);
    }

    public float WorldWidth { get; }

    public float WorldHeight { get; }

    /// <summary>How far past each edge of the farm the view may be dragged, in world units.</summary>
    public float Overscroll { get; }

    /// <summary>The same for the southern edge, whose border is deeper.</summary>
    public float SouthOverscroll { get; }

    public float ViewWidth { get; private set; } = 915;

    public float ViewHeight { get; private set; } = 412;

    public int ZoomIndex { get; private set; }

    /// <summary>New zoom steps (the player may change them); the step in use stays.</summary>
    public void SetZoomSteps(IReadOnlyList<float> zoomSteps)
    {
        if (zoomSteps.Count == 0 || zoomSteps.SequenceEqual(_zoomSteps)) return;
        _zoomSteps = [.. zoomSteps];
        ZoomIndex = Math.Min(ZoomIndex, _zoomSteps.Length - 1);
    }

    public int ZoomStepCount => _zoomSteps.Length;

    /// <summary>Screen units per world unit.</summary>
    public float Zoom => _zoomSteps[ZoomIndex];

    /// <summary>The world point in the middle of the view.</summary>
    public Vector2 Centre { get; private set; }

    public bool CanZoomIn => ZoomIndex < _zoomSteps.Length - 1;

    public bool CanZoomOut => ZoomIndex > 0;

    public void SetView(float width, float height)
    {
        if (width <= 0 || height <= 0) return;
        ViewWidth = width;
        ViewHeight = height;
        Clamp();
    }

    /// <summary>The part of the world the view shows (may reach past the world's edges).</summary>
    public RectF VisibleWorld
    {
        get
        {
            float w = ViewWidth / Zoom, h = ViewHeight / Zoom;
            return new RectF(Centre.X - w / 2, Centre.Y - h / 2, w, h);
        }
    }

    public Vector2 WorldToScreen(Vector2 world) =>
        new((world.X - Centre.X) * Zoom + ViewWidth / 2, (world.Y - Centre.Y) * Zoom + ViewHeight / 2);

    public Vector2 ScreenToWorld(Vector2 screen) =>
        new((screen.X - ViewWidth / 2) / Zoom + Centre.X, (screen.Y - ViewHeight / 2) / Zoom + Centre.Y);

    /// <summary>A drag of the finger: the world moves with it.</summary>
    public void PanByScreen(float dx, float dy)
    {
        Centre -= new Vector2(dx, dy) / Zoom;
        Clamp();
    }

    /// <summary>Puts the view on a world point. <paramref name="tight"/> keeps the usual 80 units of room past the edge (the first view of a farm, so it opens on the farm and not on its padding).</summary>
    public void JumpTo(Vector2 world, bool tight = false)
    {
        Centre = world;
        if (tight) Clamp(MathF.Min(Overscroll, 80f), MathF.Min(SouthOverscroll, 80f));
        else Clamp();
    }

    /// <summary>Changes the zoom step, keeping the given screen point (default: the middle) over the same world point.</summary>
    public bool SetZoomIndex(int index, Vector2? screenAnchor = null)
    {
        index = Math.Clamp(index, 0, _zoomSteps.Length - 1);
        if (index == ZoomIndex) return false;

        var anchor = screenAnchor ?? new Vector2(ViewWidth / 2, ViewHeight / 2);
        var world = ScreenToWorld(anchor);
        ZoomIndex = index;
        // Put the same world point back under the anchor.
        Centre = world - (anchor - new Vector2(ViewWidth / 2, ViewHeight / 2)) / Zoom;
        Clamp();
        return true;
    }

    public bool ZoomIn(Vector2? screenAnchor = null) => SetZoomIndex(ZoomIndex + 1, screenAnchor);

    public bool ZoomOut(Vector2? screenAnchor = null) => SetZoomIndex(ZoomIndex - 1, screenAnchor);

    /// <summary>The zoom step closest to a free zoom value (the end of a pinch snaps to it).</summary>
    public int NearestStep(float zoom)
    {
        int best = 0;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < _zoomSteps.Length; i++)
        {
            float d = MathF.Abs(_zoomSteps[i] - zoom);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = i;
            }
        }
        return best;
    }

    /// <summary>
    /// Flies the view toward a world point (the walkthrough shows the cottage, the first field). Call each frame; the move is an
    /// exponential ease that is most of the way in about a third of a second, never overshoots, and stays inside the farm.
    /// Returns true while the view is still moving.
    /// </summary>
    public bool GlideToward(Vector2 target, float dtSeconds)
    {
        var before = Centre;
        float t = 1f - MathF.Exp(-6f * Math.Clamp(dtSeconds, 0f, 0.1f));
        Centre = Vector2.Lerp(Centre, target, t);
        Clamp();
        if (Vector2.Distance(Centre, target) < 0.5f)
        {
            Centre = target;
            Clamp();
        }
        return Vector2.DistanceSquared(before, Centre) > 1e-6f;
    }

    /// <summary>
    /// Eases the view so the farmer is in the middle of it (the owner's rule: after a tap on a building or on the ground the
    /// camera centres on the farmer as they walk). Call each frame while the farmer walks and until it settles, never during a
    /// drag. It trails a little behind a walking farmer and stays inside the farm. Returns true while the view is still moving.
    /// </summary>
    public bool CentreOn(Vector2 farmer, float dtSeconds)
    {
        var before = Centre;
        float t = 1f - MathF.Exp(-5f * Math.Clamp(dtSeconds, 0f, 0.1f));
        Centre = Vector2.Lerp(Centre, farmer, t);
        Clamp();
        if (Vector2.Distance(Centre, farmer) < 0.5f)
        {
            Centre = farmer;
            Clamp();
        }
        return Vector2.DistanceSquared(before, Centre) > 1e-6f;
    }

    /// <summary>Keeps the view within the world plus the overscroll; a view wider than that is centred.</summary>
    private void Clamp() => Clamp(Overscroll, SouthOverscroll);

    private void Clamp(float overscroll, float south)
    {
        Centre = new Vector2(ClampAxis(Centre.X, WorldWidth, ViewWidth / Zoom, overscroll, overscroll), ClampAxis(Centre.Y, WorldHeight, ViewHeight / Zoom, overscroll, south));
    }

    private static float ClampAxis(float centre, float world, float view, float before, float after)
    {
        float min = -before + view / 2, max = world + after - view / 2;
        return min > max ? world / 2 : Math.Clamp(centre, min, max);
    }
}
