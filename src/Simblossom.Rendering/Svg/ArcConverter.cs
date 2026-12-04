using System.Numerics;

namespace Simblossom.Rendering.Svg;

/// <summary>Turns an SVG elliptical arc (end-point form) into cubic Béziers, following the SVG implementation notes.</summary>
public static class ArcConverter
{
    /// <summary>Appends the arc from <paramref name="from"/> to <paramref name="to"/> as LineTo/CubicTo segments.</summary>
    public static void Append(List<PathSegment> output, Vector2 from, float rx, float ry, float xAxisRotationDegrees,
        bool largeArc, bool sweep, Vector2 to)
    {
        if (from == to) return; // SVG: identical end points draw nothing.

        rx = MathF.Abs(rx);
        ry = MathF.Abs(ry);
        if (rx < 1e-6f || ry < 1e-6f)
        {
            output.Add(PathSegment.Line(to)); // SVG: a zero radius is a straight line.
            return;
        }

        double phi = xAxisRotationDegrees * Math.PI / 180.0;
        double cosPhi = Math.Cos(phi), sinPhi = Math.Sin(phi);

        // Step 1: the start point in the ellipse's own (unrotated, centred on the chord's middle) frame.
        double dx2 = (from.X - to.X) / 2.0, dy2 = (from.Y - to.Y) / 2.0;
        double x1p = cosPhi * dx2 + sinPhi * dy2;
        double y1p = -sinPhi * dx2 + cosPhi * dy2;

        // Radii too small to reach: scale them up just enough.
        double rxd = rx, ryd = ry;
        double lambda = (x1p * x1p) / (rxd * rxd) + (y1p * y1p) / (ryd * ryd);
        if (lambda > 1)
        {
            double s = Math.Sqrt(lambda);
            rxd *= s;
            ryd *= s;
        }

        // Step 2: the centre in that frame.
        double rx2 = rxd * rxd, ry2 = ryd * ryd;
        double num = rx2 * ry2 - rx2 * y1p * y1p - ry2 * x1p * x1p;
        double den = rx2 * y1p * y1p + ry2 * x1p * x1p;
        double coef = den == 0 ? 0 : Math.Sqrt(Math.Max(0, num / den));
        if (largeArc == sweep) coef = -coef;
        double cxp = coef * (rxd * y1p / ryd);
        double cyp = coef * -(ryd * x1p / rxd);

        // Step 3: the centre in user space.
        double cx = cosPhi * cxp - sinPhi * cyp + (from.X + to.X) / 2.0;
        double cy = sinPhi * cxp + cosPhi * cyp + (from.Y + to.Y) / 2.0;

        // Step 4: start angle and sweep.
        double ux = (x1p - cxp) / rxd, uy = (y1p - cyp) / ryd;
        double vx = (-x1p - cxp) / rxd, vy = (-y1p - cyp) / ryd;
        double theta1 = Math.Atan2(uy, ux);
        double delta = Math.Atan2(ux * vy - uy * vx, ux * vx + uy * vy);
        if (!sweep && delta > 0) delta -= 2 * Math.PI;
        else if (sweep && delta < 0) delta += 2 * Math.PI;

        // Split into pieces of at most 90 degrees; each becomes one cubic.
        int pieces = Math.Max(1, (int)Math.Ceiling(Math.Abs(delta) / (Math.PI / 2) - 1e-9));
        double step = delta / pieces;
        double k = 4.0 / 3.0 * Math.Tan(step / 4.0);

        double angle = theta1;
        for (int i = 0; i < pieces; i++)
        {
            double a0 = angle, a1 = angle + step;
            double cos0 = Math.Cos(a0), sin0 = Math.Sin(a0), cos1 = Math.Cos(a1), sin1 = Math.Sin(a1);

            // Points on the unit circle, then scaled, rotated and moved.
            var c1 = Map(cos0 - k * sin0, sin0 + k * cos0);
            var c2 = Map(cos1 + k * sin1, sin1 - k * cos1);
            var end = i == pieces - 1 ? to : Map(cos1, sin1); // land exactly on the end point
            output.Add(PathSegment.Cubic(c1, c2, end));
            angle = a1;
        }

        Vector2 Map(double ux1, double uy1)
        {
            double x = rxd * ux1, y = ryd * uy1;
            return new Vector2((float)(cosPhi * x - sinPhi * y + cx), (float)(sinPhi * x + cosPhi * y + cy));
        }
    }
}
