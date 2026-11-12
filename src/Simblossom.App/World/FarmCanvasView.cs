using System.Diagnostics;
using System.Numerics;
using Simblossom.App.Debugging;
using Simblossom.Contracts;
using Simblossom.Engine;
using Simblossom.Rendering;
using Simblossom.Rendering.Assets;
using Simblossom.Rendering.Cache;

namespace Simblossom.App.World;

/// <summary>
/// The farm's drawing surface: hosts the <see cref="FarmDrawable"/>, turns touches into camera moves and taps,
/// and runs a 60 Hz timer only while something is moving (SPEC §3.4 frame loop). It holds no game rules.
/// </summary>
public sealed class FarmCanvasView : GraphicsView
{
    private const float TapSlop = 10f;

    private readonly FarmDrawable _drawable;
    private readonly MapTileRenderer _tiles;
    private readonly IDispatcherTimer _timer;
    private readonly Stopwatch _clock = new();
    private GameSession? _session;

    private PointF _downPoint, _lastPoint;
    private bool _dragging, _pinching, _touchDown;
    private float _pinchStartDistance, _pinchStartZoom;
    private int _lastTilesBucket = -1;
    private float _panDistance;
    private bool _panReported;
    private Vector2? _glideTarget;

    public FarmCanvasView(AssetCatalog catalog, BitmapCache cache, FarmLayout layout)
    {
        float density = (float)DeviceDisplay.MainDisplayInfo.Density;
        Sprites = new SpriteStore(catalog, cache, density);
        _tiles = new MapTileRenderer(catalog, cache, "scenes/farm_world_map_nobuildings");
        Camera = new Camera(layout.Width, layout.Height, layout.ZoomSteps);
        _drawable = new FarmDrawable(Sprites, _tiles, Camera, layout);
        Drawable = _drawable;
        BackgroundColor = Color.FromArgb("#A5BF7A");

        StartInteraction += OnStart;
        DragInteraction += OnDrag;
        EndInteraction += OnEnd;
        CancelInteraction += (_, _) => _touchDown = _dragging = _pinching = false;
        SizeChanged += (_, _) =>
        {
            Camera.SetView((float)Width, (float)Height);
            CameraChanged?.Invoke();
            Invalidate();
        };

        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(16);
        _timer.Tick += (_, _) => Frame();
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
        if (session is not null) Camera.JumpTo(new Vector2(session.Farmer.X, session.Farmer.Y));
        CameraChanged?.Invoke();
        Wake();
    }

    /// <summary>Redraws, and keeps the timer running while anything is animating.</summary>
    public void Wake()
    {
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

    public void ZoomIn() => ApplyZoom(Camera.ZoomIndex + 1, null);

    public void ZoomOut() => ApplyZoom(Camera.ZoomIndex - 1, null);

    public void JumpTo(Vector2 world)
    {
        Camera.JumpTo(world);
        CameraChanged?.Invoke();
        Wake();
    }

    private void ApplyZoom(int index, Vector2? anchor)
    {
        int before = Camera.ZoomIndex;
        if (!Camera.SetZoomIndex(index, anchor)) return;
        Zoomed?.Invoke(Camera.ZoomIndex > before ? 1 : -1);
        CameraChanged?.Invoke();
        UiProbe.Note($"farm zoom step={Camera.ZoomIndex + 1} zoom={Camera.Zoom.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
        Wake();
    }

    /// <summary>One frame of animation: move the walk, follow with the camera, redraw. Stops itself when idle.</summary>
    private void Frame()
    {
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
            busy = _session.Tick(TimeSpan.FromSeconds(dt));
            if (_session.IsWalking)
            {
                _drawable.Time += dt;
                if (!_touchDown && Camera.Follow(new Vector2(_session.Farmer.X, _session.Farmer.Y), dt)) CameraChanged?.Invoke();
            }
        }
        if (AnimateEffects is not null && AnimateEffects(dt)) busy = true;
        if (_drawable.NeedsAnotherFrame) busy = true;

        Invalidate();

        // Once the zoom has settled, keep only this zoom level's map tiles.
        int bucket = ScaleBuckets.Bucket(Camera.ZoomIndex, Sprites.Density);
        if (!busy && bucket != _lastTilesBucket)
        {
            _tiles.ReleaseOtherScales(bucket);
            _lastTilesBucket = bucket;
        }

        if (!busy && !_touchDown) _timer.Stop();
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

        if (e.Touches.Length >= 2)
        {
            if (!_pinching) BeginPinch(e.Touches);
            float distance = e.Touches[0].Distance(e.Touches[1]);
            if (_pinchStartDistance > 1)
            {
                // The pinch snaps to the nearest of the five steps as it goes.
                int step = Camera.NearestStep(_pinchStartZoom * distance / _pinchStartDistance);
                var mid = new Vector2((e.Touches[0].X + e.Touches[1].X) / 2, (e.Touches[0].Y + e.Touches[1].Y) / 2);
                ApplyZoom(step, mid);
            }
            return;
        }
        if (_pinching) return; // one finger lifted: wait for the gesture to end

        var p = e.Touches[0];
        if (!_dragging && p.Distance(_downPoint) > TapSlop) _dragging = true;
        if (_dragging)
        {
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
        _touchDown = false;
        _dragging = false;
        _pinching = false;
        if (!wasTap || _session is null) return;

        var world = Camera.ScreenToWorld(new Vector2(_downPoint.X, _downPoint.Y));
        WorldTapped?.Invoke(world, _session.TargetAt(world.X, world.Y));
    }

    private void BeginPinch(PointF[] touches)
    {
        _pinching = true;
        _dragging = false;
        _pinchStartDistance = touches[0].Distance(touches[1]);
        _pinchStartZoom = Camera.Zoom;
    }
}
