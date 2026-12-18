namespace BallisticDuel.Numerik.Modul7;

public static class Analytic
{
    public static State At(BallisticModel model, State start, double t)
    {
        if (!model.IsUniform)
        {
            throw new InvalidOperationException("The closed form needs a uniform wind.");
        }

        var u = model.Drag * t;
        var decay = Math.Exp(-u);
        var growth = t * Relaxation(u);
        var sag = model.Gravity * t * t * Sag(u);
        return new State(
            start.X + model.Wind * t + (start.Vx - model.Wind) * growth,
            start.Y + start.Vy * growth - sag,
            model.Wind + (start.Vx - model.Wind) * decay,
            start.Vy * decay - model.Gravity * growth);
    }

    public static double Relaxation(double u) =>
        Math.Abs(u) < 1e-4 ? 1 - u / 2 + u * u / 6 - u * u * u / 24 : -double.ExpM1(-u) / u;

    public static double Sag(double u) =>
        Math.Abs(u) < 1e-3 ? 0.5 - u / 6 + u * u / 24 - u * u * u / 120 : (double.ExpM1(-u) + u) / (u * u);

    public static TrajectoryResult Impact(
        BallisticModel model,
        State start,
        Func<double, double> ground,
        double minX,
        double maxX,
        double sampleDt = 1e-3,
        double maxTime = 60.0)
    {
        var path = new List<State> { start };
        var t0 = 0.0;
        var s0 = start;
        var samples = 0;
        while (t0 < maxTime)
        {
            var t1 = t0 + sampleDt;
            var s1 = At(model, start, t1);
            var above = s0.Y - ground(s0.X);
            var below = s1.Y - ground(s1.X);
            if (above > 0 && below <= 0)
            {
                var lo = t0;
                var hi = t1;
                for (var i = 0; i < 60; i++)
                {
                    var mid = 0.5 * (lo + hi);
                    var s = At(model, start, mid);
                    if (s.Y - ground(s.X) > 0)
                    {
                        lo = mid;
                    }
                    else
                    {
                        hi = mid;
                    }
                }

                var time = 0.5 * (lo + hi);
                var hit = At(model, start, time);
                path.Add(hit);
                return new TrajectoryResult(path, true, hit.X, hit.Y, time, 0);
            }

            if (++samples % 50 == 0)
            {
                path.Add(s1);
            }

            t0 = t1;
            s0 = s1;
            if (s0.X < minX || s0.X > maxX)
            {
                break;
            }
        }

        return new TrajectoryResult(path, false, Math.Clamp(s0.X, minX, maxX), s0.Y, t0, 0);
    }
}
