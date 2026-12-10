using System.Diagnostics;
using System.Numerics;
using Simblossom.App.Debugging;
using Simblossom.Contracts;
using Simblossom.Engine;
using Simblossom.Rendering;
using Simblossom.Rendering.Assets;
using Simblossom.Rendering.Cache;
using Simblossom.Rendering.Svg;

namespace Simblossom.App.World;

/// <summary>
/// The farm's drawing surface: hosts the <see cref="FarmDrawable"/>, turns touches into camera moves and taps,
/// and runs a 60 Hz timer only while something is moving (SPEC §3.4 frame loop). It holds no game rules.
/// </summary>
public sealed class FarmCanvasView : GraphicsView
{
    private const float TapSlop = 10f;

    /// <summary>
    /// How far past each edge of the farm the view may be dragged, in world units: enough that the message card of the walkthrough (about a third of the
    /// screen) can sit beside the pond or the cottage with the thing it points at still in the clear, even at the edge of the map.
    /// </summary>
    private const float FarmOverscroll = 160f;

    /// <summary>Further to the south, so the deeper band of trees there can be seen.</summary>
    private const float FarmSouthOverscroll = 220f;

    private readonly FarmDrawable _drawable;
    private readonly MapTileRenderer _tiles;
    private readonly IFrameClock _timer;
    private readonly Stopwatch _clock = new();
    private GameSession? _session;

    private PointF _downPoint, _lastPoint;
    private bool _dragging, _pinching, _touchDown;
    private float _pinchStartDistance, _pinchStartZoom;
    private readonly PinchZoomTracker _pinchTracker = new();
    private int _lastTilesBucket = -1;
    private float _panDistance;
    private bool _panReported;
    private Vector2? _glideTarget;
    private bool _following, _wasWalking;

    // SB-25: the sitting view. The zoom step before sitting is put back on standing; the centre eases to the bench's look-at point.
    private bool _wasSitting;
    private int _preSitZoom;
    private Vector2 _sitFrom, _sitTo;
    private float _sitEase = -1;

    /// <summary>The farm (<paramref name="space"/> null) or one of the play spaces (32.5): the same view, camera, touch and frame loop on another ground.</summary>
    public FarmCanvasView(AssetCatalog catalog, BitmapCache cache, FarmLayout layout, PlaySpace? space = null)
    {
        float density = (float)DeviceDisplay.MainDisplayInfo.Density;
        Sprites = new SpriteStore(catalog, cache, density);
        // The maps and the trees round them are one picture, cut into tiles.
        PointF origin;
        string background;
        if (space is null)
        {
            var map = catalog.GetDrawList("scenes/farm_world_map_nobuildings");
            var east = layout.River is { } river ? catalog.GetDrawList(river.Map.Asset) : null;
            background = "#A5BF7A";
            _tiles = new MapTileRenderer(cache, "farm.ground",
                GroundScene.Farm(layout.Width, layout.Height, layout.Edge, map, east, key => catalog.GetDrawList(key), Color.FromArgb(background)));
            origin = new PointF(map.ViewBox.X, map.ViewBox.Y);
        }
        else
        {
            // A play space draws its ground in code (SpaceArt) and lays its backdrop over it, or draws its cliff in code too; all baked into tiles like the farm's.
            background = SpaceArt.BackgroundOf(space.Ground);
            var ground = DrawListCompiler.Compile(SvgParser.Parse(SpaceArt.GroundSvg(space)));
            var over = space.Backdrop is { } backdrop ? catalog.GetDrawList(backdrop)
                : space.Cliff is null ? null : DrawListCompiler.Compile(SvgParser.Parse(SpaceArt.CliffSvg(space)));
            _tiles = new MapTileRenderer(cache, "space." + space.Id,
                GroundScene.Space(layout.Width, layout.Height, layout.Edge, ground, over, key => catalog.GetDrawList(key), Color.FromArgb(background)));
            origin = default;
        }
        _tiles.Scheduler = new TileWorker();   // P30.21: missing ground tiles are painted off the UI thread
        Camera = new Camera(layout.Width, layout.Height, layout.ZoomSteps, FarmOverscroll, FarmSouthOverscroll);
        _drawable = new FarmDrawable(Sprites, _tiles, Camera, layout, origin) { Space = space };
        Drawable = _drawable;
        // Without this the ground stays partly unpainted on a farm nobody touches. Posted, so it is not asked for mid-draw.
        _drawable.AnotherFrameWanted = () => Dispatcher.Dispatch(Wake);
        BackgroundColor = Color.FromArgb(background);

        StartInteraction += OnStart;
        DragInteraction += OnDrag;
        EndInteraction += OnEnd;
        CancelInteraction += (_, _) =>
        {
            if (_pinching) ReportPinch();
            _touchDown = _dragging = _pinching = false;
        };
        SizeChanged += (_, _) =>
        {
            Camera.SetView((float)Width, (float)Height);
            CameraChanged?.Invoke();
            Invalidate();
        };

        _timer = FrameClocks.Create(Dispatcher);   // P30.13: the display's own beat on Android
        _timer.Tick += Frame;
    }

    public Camera Camera { get; }

    public SpriteStore Sprites { get; }

    public FarmDrawable Scene => _drawable;

    /// <summary>A tap on the world (not a drag): the world point and the target under it, if any.</summary>
    public event Action<Vector2, WorldTarget?>? WorldTapped;

    /// <summary>The camera moved or zoomed: overlays reposition themselves.</summary>
    public event Action? CameraChanged;

    /// <summary>The player dragged the farm a clear distance (once per touch). The walkthrough waits for this.</summary>
    public event Action? Panned;

    /// <summary>The zoom step changed: +1 for closer, -1 for further away.</summary>
    public event Action<int>? Zoomed;

    /// <summary>Other animations (effects) that need the frame timer to keep running.</summary>
    public Func<float, bool>? AnimateEffects { get; set; }

    public void Attach(GameSession? session)
    {
        _session = session;
        _drawable.Session = session;
        if (session is not null) Camera.JumpTo(new Vector2(session.Farmer.X, session.Farmer.Y), tight: true);
        CameraChanged?.Invoke();
        Wake();
    }

    /// <summary>Redraws, and keeps the timer running while anything is animating.</summary>
    /// <summary>True while this view is not on screen: it neither draws nor ticks the game (two views over one session would walk the farmer twice as fast).</summary>
    public bool Suspended { get; set; }

    private bool Hidden => Suspended || Parent is VisualElement { IsVisible: false };

    /// <summary>Frees the ground tiles, for when a play space is left (32.5); they are painted again on the next visit.</summary>
    public int ReleaseGround() => _tiles.ReleaseAll();

    public void Wake()
    {
        if (Hidden) return;
        Invalidate();
        if (!_timer.IsRunning)
        {
            _clock.Restart();
            _timer.Start();
        }
    }

    /// <summary>Flies the camera to a world point (the walkthrough shows the cottage, then the first field). A touch on the farm stops it.</summary>
    public void GlideTo(Vector2 world)
    {
        _glideTarget = world;
        Wake();
    }

    /// <summary>
    /// The + button. Pressing it when the farm is already as close as it goes still counts as zooming in for the walkthrough: the player did
    /// what the step asked, and nothing else can happen.
    /// </summary>
    public void ZoomIn()
    {
        if (!ApplyZoom(Camera.ZoomIndex + 1, null)) Zoomed?.Invoke(1);
    }

    public void ZoomOut()
    {
        if (!ApplyZoom(Camera.ZoomIndex - 1, null)) Zoomed?.Invoke(-1);
    }

    public void JumpTo(Vector2 world)
    {
        Camera.JumpTo(world);
        CameraChanged?.Invoke();
        Wake();
    }

    /// <summary>Moves the zoom. A button press reports the direction at once; a pinch (<paramref name="report"/> false) reports once, when it ends. Returns whether the zoom changed.</summary>
    private bool ApplyZoom(int index, Vector2? anchor, bool report = true)
    {
        int before = Camera.ZoomIndex;
        if (!Camera.SetZoomIndex(index, anchor)) return false;
        if (report) Zoomed?.Invoke(Camera.ZoomIndex > before ? 1 : -1);
        CameraChanged?.Invoke();
        UiProbe.Note($"farm zoom step={Camera.ZoomIndex + 1} zoom={Camera.Zoom.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
        Wake();
        return true;
    }

    /// <summary>The pinch is over: tell the walkthrough where it ended up (in, out, or nothing when it came back to where it began).</summary>
    private void ReportPinch()
    {
        if (_pinchTracker.End(Camera.ZoomIndex) is var net and not 0) Zoomed?.Invoke(net);
    }

    /// <summary>One frame of animation: move the walk, follow with the camera, redraw. Stops itself when idle.</summary>
    private int _frameFailures;

    /// <summary>SB-35: one bad frame is logged and counted instead of ending the game; three in a row are not a hiccup, so the exception goes on (and is reported).</summary>
    private void Frame()
    {
        try
        {
            FrameCore();
            _frameFailures = 0;
        }
        catch (Exception e) when (++_frameFailures < 3)
        {
            Diagnostics.Error($"Frame failed ({_frameFailures})", e);
            Diagnostics.Crumb($"frame failure {_frameFailures}: {e.GetType().Name}");
        }
    }

    private void FrameCore()
    {
        if (Hidden)
        {
            _timer.Stop();
            return;
        }
        long update = Debugging.Perf.Start();
        float dt = (float)Math.Min(_clock.Elapsed.TotalSeconds, 0.1);
        _clock.Restart();

        bool busy = false;
        if (_glideTarget is { } glide)
        {
            if (Camera.GlideToward(glide, dt)) CameraChanged?.Invoke();
            else _glideTarget = null;
            busy = _glideTarget is not null;
        }
        if (_session is not null)
        {
            long tick = Debugging.Perf.Start();
            if (_session.Tick(TimeSpan.FromSeconds(dt))) busy = true;
            Debugging.Perf.Add("farm: game tick", tick);
            bool sitting = _session.Farmer.Sitting;
            if (sitting && !_wasSitting) BeginSitView();
            else if (!sitting && _wasSitting) EndSitView();
            _wasSitting = sitting;
            if (_sitEase >= 0 && AdvanceSitEase(dt)) busy = true;
            bool walking = _session.IsWalking;
            if (_session.FishingActive) _drawable.Time += dt;
            if (walking)
            {
                if (!_session.FishingActive) _drawable.Time += dt;
                if (!_wasWalking) _following = true; // a walk has just begun (a tap on a building, a plot or the ground)
            }
            _wasWalking = walking;

            // The camera centres on the farmer while they walk, and finishes centring after they arrive. A drag lets go of it
            // until the next walk; the walkthrough's own camera move comes first.
            if (_following && !_touchDown && _glideTarget is null)
            {
                bool moved = Camera.CentreOn(new Vector2(_session.Farmer.X, _session.Farmer.Y), dt);
                if (moved) CameraChanged?.Invoke();
                if (!walking && !moved) _following = false;
                if (_following) busy = true;
            }
        }
        if (AnimateEffects is not null && AnimateEffects(dt)) busy = true;
        if (_drawable.NeedsAnotherFrame) busy = true;

        Debugging.Perf.Add("farm: update before a frame", update);
        Invalidate();

        // Once the zoom has settled, keep only this zoom level's map tiles.
        int bucket = ScaleBuckets.Bucket(Camera.ZoomIndex, Sprites.Density);
        if (!busy && bucket != _lastTilesBucket)
        {
            _tiles.ReleaseOtherScales(bucket);
            MemoryRelief.AfterRelease(Sprites.Cache);
            _lastTilesBucket = bucket;
        }

        if (!busy && !_touchDown) _timer.Stop();
    }

    // ---- the sitting view ----

    private void BeginSitView()
    {
        var rules = _session!.Content.Bench.Camera;
        _preSitZoom = Camera.ZoomIndex;
        if (Camera.SetZoomIndex(Camera.NearestStep(rules.Zoom))) CameraChanged?.Invoke();
        var layout = _session.World?.Layout;
        var look = layout?.BenchPlace?.LookAt;
        _following = false;
        if (look is null || layout is null || _session.Bench is not { } bench) return;
        _sitFrom = Camera.Centre;
        // Every bench looks the way the cottage bench does: the look-at point is an offset from the seat in use.
        _sitTo = new Vector2(look.Value.X + bench.AnchorX - layout.Bench.X, look.Value.Y + bench.AnchorY - layout.Bench.Y);
        _sitEase = 0;
        if (_drawable.ReducedEffects || rules.EaseSeconds <= 0) AdvanceSitEase(float.MaxValue);
    }

    /// <summary>Eases the centre to the look-at point over the content's seconds (instant with Reduced effects). Returns true while moving.</summary>
    private bool AdvanceSitEase(float dt)
    {
        float duration = _session!.Content.Bench.Camera.EaseSeconds;
        _sitEase = _drawable.ReducedEffects || duration <= 0 ? 1 : Math.Min(1f, _sitEase + dt / duration);
        float t = _sitEase * _sitEase * (3 - 2 * _sitEase); // smoothstep
        Camera.JumpTo(Vector2.Lerp(_sitFrom, _sitTo, t));
        CameraChanged?.Invoke();
        if (_sitEase < 1) return true;
        _sitEase = -1;
        return false;
    }

    private void EndSitView()
    {
        _sitEase = -1;
        if (Camera.SetZoomIndex(_preSitZoom)) CameraChanged?.Invoke();
        _following = true; // the camera comes back to the farmer
    }

    // ---- touch ----

    private void OnStart(object? sender, TouchEventArgs e)
    {
        if (e.Touches.Length == 0) return;
        _touchDown = true;
        _glideTarget = null;
        _panDistance = 0;
        _panReported = false;
        _dragging = false;
        _downPoint = _lastPoint = e.Touches[0];
        if (e.Touches.Length >= 2) BeginPinch(e.Touches);
    }

    private void OnDrag(object? sender, TouchEventArgs e)
    {
        if (e.Touches.Length == 0) return;
        if (_session?.Farmer.Sitting == true) return; // drags are ignored while sitting

        if (e.Touches.Length >= 2)
        {
            if (!_pinching) BeginPinch(e.Touches);
            float distance = e.Touches[0].Distance(e.Touches[1]);
            if (_pinchStartDistance > 1)
            {
                // The pinch snaps to the nearest of the five steps as it goes.
                int step = Camera.NearestStep(_pinchStartZoom * distance / _pinchStartDistance);
                var mid = new Vector2((e.Touches[0].X + e.Touches[1].X) / 2, (e.Touches[0].Y + e.Touches[1].Y) / 2);
                ApplyZoom(step, mid, report: false);
            }
            return;
        }
        if (_pinching) return; // one finger lifted: wait for the gesture to end

        var p = e.Touches[0];
        if (!_dragging && p.Distance(_downPoint) > TapSlop) _dragging = true;
        if (_dragging)
        {
            _following = false; // the player is looking around: the camera stays where they put it until the next walk
            _panDistance += MathF.Sqrt((p.X - _lastPoint.X) * (p.X - _lastPoint.X) + (p.Y - _lastPoint.Y) * (p.Y - _lastPoint.Y));
            Camera.PanByScreen(p.X - _lastPoint.X, p.Y - _lastPoint.Y);
            if (!_panReported && _panDistance >= 60f)
            {
                _panReported = true;
                Panned?.Invoke();
            }
            CameraChanged?.Invoke();
            Invalidate();
        }
        _lastPoint = p;
    }

    private void OnEnd(object? sender, TouchEventArgs e)
    {
        bool wasTap = _touchDown && !_dragging && !_pinching;
        if (_pinching) ReportPinch();
        _touchDown = false;
        _dragging = false;
        _pinching = false;
        if (!wasTap || _session is null) return;

        var world = Camera.ScreenToWorld(new Vector2(_downPoint.X, _downPoint.Y));
        WorldTapped?.Invoke(world, _session.TargetAt(world.X, world.Y));
        if (_session.IsWalking) _following = true; // the tap sent the farmer somewhere (also when they were already walking)
    }

    private void BeginPinch(PointF[] touches)
    {
        _pinching = true;
        _dragging = false;
        _pinchStartDistance = touches[0].Distance(touches[1]);
        _pinchStartZoom = Camera.Zoom;
        _pinchTracker.Begin(Camera.ZoomIndex);
    }
}
