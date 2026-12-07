using System.Numerics;

namespace Simblossom.Engine.Companions;

/// <summary>Where Grandpa is drawn right now: the ground point, which way he faces, and whether he is walking or sitting. Read every frame; not saved.</summary>
public readonly record struct CompanionPose(float X, float Y, bool FacingLeft, bool Walking, bool Sitting);

/// <summary>
/// P19 (OWN G29 to G33): Grandpa on the practice farm. He follows the farmer by walking the trail they have just walked, so he never cuts across
/// a fence or a building the farmer went round; he waits while the farmer is within <see cref="Lag"/> of him, sits beside them on the bench, and
/// faces them when he is standing. Pure rules driven by the farmer's position and the seconds that passed: no clock, no randomness.
/// </summary>
public sealed class CompanionFollower
{
    /// <summary>World units per second: a little faster than the farmer (180), so he never falls further behind.</summary>
    public float Speed { get; set; }

    /// <summary>How far behind along their trail he walks, and how near the farmer has to be for him to stand still.</summary>
    public const float Lag = 44f;

    /// <summary>How far to the side of the farmer he sits on the bench.</summary>
    public const float SeatOffset = 34f;

    private const float Crumb = 6f, Teleport = 120f, Keep = 50f, Slack = 0.5f;

    private readonly List<Vector2> _points = [];
    private readonly List<float> _arc = [];
    private float _s;
    private Vector2 _pos, _lastFarmer, _lastDir;
    private bool _left, _walking, _sitting, _onTrail;

    private CompanionFollower()
    {
    }

    public CompanionPose Pose => new(_pos.X, _pos.Y, _left, _walking, _sitting);

    /// <summary>Grandpa starts beside the farmer, on the side they are not facing.</summary>
    public static CompanionFollower Start(float farmerX, float farmerY, bool facingLeft, float speed)
    {
        var follower = new CompanionFollower { Speed = speed };
        follower.Reset(farmerX, farmerY, facingLeft);
        return follower;
    }

    /// <summary>The farmer was put somewhere else (a new farm, a load, a teleport): Grandpa is there beside them.</summary>
    public void Reset(float farmerX, float farmerY, bool facingLeft)
    {
        var farmer = new Vector2(farmerX, farmerY);
        _pos = farmer + new Vector2(facingLeft ? Lag : -Lag, 0);
        _left = facingLeft;
        _walking = _sitting = false;
        Rebase(farmer);
    }

    public void Tick(float seconds, float farmerX, float farmerY, bool farmerFacingLeft, bool farmerSitting)
    {
        var farmer = new Vector2(farmerX, farmerY);
        if (Vector2.Distance(_lastFarmer, farmer) > Teleport) Reset(farmerX, farmerY, farmerFacingLeft);
        var before = _pos;

        if (farmerSitting)
        {
            // Beside the farmer on the bench, on the side they are not facing; straight there, it is only a step or two.
            var seat = farmer + new Vector2(farmerFacingLeft ? SeatOffset : -SeatOffset, 0);
            _onTrail = false;
            float distance = Vector2.Distance(_pos, seat), step = Speed * seconds;
            if (distance <= step)
            {
                _pos = seat;
                _sitting = true;
            }
            else
            {
                _pos += (seat - _pos) / distance * step;
                _sitting = false;
            }
            _lastFarmer = farmer;
            _lastDir = Vector2.Zero;
        }
        else
        {
            _sitting = false;
            if (!_onTrail) Rebase(farmer);   // just got up: start a fresh trail from where he is
            Record(farmer);
            Follow(seconds, farmer);
        }

        float moved = Vector2.Distance(before, _pos);
        _walking = moved > 0.01f;
        if (_walking && MathF.Abs(_pos.X - before.X) > 0.001f) _left = _pos.X < before.X;
        else if (_sitting) _left = farmerFacingLeft;                       // side by side, looking the same way
        else if (MathF.Abs(farmer.X - _pos.X) > 1f) _left = farmer.X < _pos.X;   // standing: looks at the farmer
    }

    private void Rebase(Vector2 farmer)
    {
        _points.Clear();
        _arc.Clear();
        _points.Add(_pos);
        _arc.Add(0);
        _points.Add(farmer);
        _arc.Add(Vector2.Distance(_pos, farmer));
        _s = 0;
        _onTrail = true;
        _lastFarmer = farmer;
        _lastDir = Vector2.Zero;
    }

    /// <summary>Remembers where the farmer has been: a point about every 6 units, and one at every turn so a corner stays a corner.</summary>
    private void Record(Vector2 farmer)
    {
        if (farmer != _lastFarmer)
        {
            var dir = Vector2.Normalize(farmer - _lastFarmer);
            if (_lastDir != Vector2.Zero && Vector2.Dot(dir, _lastDir) < 0.98f && Vector2.Distance(_points[^1], _lastFarmer) > 0.01f) Add(_lastFarmer);
            _lastDir = dir;
        }
        if (Vector2.Distance(_points[^1], farmer) >= Crumb) Add(farmer);
        _lastFarmer = farmer;
    }

    private void Add(Vector2 point)
    {
        _arc.Add(_arc[^1] + Vector2.Distance(_points[^1], point));
        _points.Add(point);
    }

    private void Follow(float seconds, Vector2 farmer)
    {
        _pos = PositionAt(_s, farmer);
        if (Vector2.Distance(_pos, farmer) > Lag + Slack)
        {
            float head = _arc[^1] + Vector2.Distance(_points[^1], farmer);
            float advance = Math.Min(Speed * seconds, head - Lag - _s);
            if (advance > 0) _s += advance;
            _pos = PositionAt(_s, farmer);
        }
        while (_points.Count > 2 && _arc[1] <= _s - Keep)
        {
            _points.RemoveAt(0);
            _arc.RemoveAt(0);
        }
    }

    /// <summary>The point <paramref name="s"/> units along the trail, which ends at the farmer.</summary>
    private Vector2 PositionAt(float s, Vector2 farmer)
    {
        if (s <= _arc[0]) return _points[0];
        for (int i = 1; i < _points.Count; i++)
        {
            if (s > _arc[i]) continue;
            float length = _arc[i] - _arc[i - 1];
            return length <= 0.0001f ? _points[i] : Vector2.Lerp(_points[i - 1], _points[i], (s - _arc[i - 1]) / length);
        }
        var tail = farmer - _points[^1];
        float tailLength = tail.Length();
        return tailLength < 0.0001f ? _points[^1] : _points[^1] + tail / tailLength * Math.Min(s - _arc[^1], tailLength);
    }
}
