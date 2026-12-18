namespace BallisticDuel.Numerik.Modul7;

public sealed record TrajectoryResult(
    IReadOnlyList<State> Path,
    bool Landed,
    double ImpactX,
    double ImpactY,
    double ImpactTime,
    int Steps);

public static class Trajectory
{
    public static TrajectoryResult Simulate(
        BallisticModel model,
        State start,
        double h,
        IntegrationMethod method,
        Func<double, double> ground,
        double minX,
        double maxX,
        double maxTime = 60.0)
    {
        if (h <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(h), "Step size must be positive.");
        }

        var path = new List<State> { start };
        var current = start;
        var time = 0.0;
        var steps = 0;
        while (time < maxTime)
        {
            var next = Integrator.Step(method, model, current, h);
            steps++;
            if (FindCrossing(current, next, h, ground) is { } ratio)
            {
                var hit = Hermite(current, next, h, ratio);
                path.Add(hit);
                return new TrajectoryResult(path, true, hit.X, hit.Y, time + ratio * h, steps);
            }

            time += h;
            current = next;
            path.Add(current);
            if (current.X < minX || current.X > maxX)
            {
                break;
            }
        }

        var edge = Math.Clamp(current.X, minX, maxX);
        return new TrajectoryResult(path, false, edge, current.Y, time, steps);
    }

    public static State Hermite(State a, State b, double h, double s)
    {
        var s2 = s * s;
        var s3 = s2 * s;
        var h00 = 2 * s3 - 3 * s2 + 1;
        var h10 = s3 - 2 * s2 + s;
        var h01 = -2 * s3 + 3 * s2;
        var h11 = s3 - s2;
        return new State(
            h00 * a.X + h10 * h * a.Vx + h01 * b.X + h11 * h * b.Vx,
            h00 * a.Y + h10 * h * a.Vy + h01 * b.Y + h11 * h * b.Vy,
            a.Vx + s * (b.Vx - a.Vx),
            a.Vy + s * (b.Vy - a.Vy));
    }

    public const int CollisionSamples = 8;

    private static double? FindCrossing(State a, State b, double h, Func<double, double> ground)
    {
        if (a.Y - ground(a.X) <= 0)
        {
            return null;
        }

        for (var k = 1; k <= CollisionSamples; k++)
        {
            var s = (double)k / CollisionSamples;
            var p = Hermite(a, b, h, s);
            if (p.Y - ground(p.X) <= 0)
            {
                return LocateCrossing(a, b, h, ground, (double)(k - 1) / CollisionSamples, s);
            }
        }

        return null;
    }

    private static double LocateCrossing(State a, State b, double h, Func<double, double> ground, double lo, double hi)
    {
        for (var i = 0; i < 50; i++)
        {
            var mid = 0.5 * (lo + hi);
            var p = Hermite(a, b, h, mid);
            if (p.Y - ground(p.X) > 0)
            {
                lo = mid;
            }
            else
            {
                hi = mid;
            }
        }

        return 0.5 * (lo + hi);
    }
}
