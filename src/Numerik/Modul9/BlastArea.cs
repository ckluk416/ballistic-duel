namespace BallisticDuel.Numerik.Modul9;

public readonly record struct BlastSample(double X, double Y, bool Buried);

public sealed record BlastEstimate(double Area, double Fraction, int Buried, int Samples, IReadOnlyList<BlastSample> Points);

public static class BlastArea
{
    public static bool IsBuried(double x, double y, double cx, double cy, double radius, Func<double, double> ground) =>
        (x - cx) * (x - cx) + (y - cy) * (y - cy) <= radius * radius && y <= ground(x);

    public static BlastEstimate MonteCarlo(
        double cx,
        double cy,
        double radius,
        Func<double, double> ground,
        int samples,
        Random random)
    {
        if (samples <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(samples), "The sample count must be positive.");
        }

        var points = new List<BlastSample>(samples);
        var buried = 0;
        for (var i = 0; i < samples; i++)
        {
            var x = cx + radius * (2 * random.NextDouble() - 1);
            var y = cy + radius * (2 * random.NextDouble() - 1);
            var hit = IsBuried(x, y, cx, cy, radius, ground);
            buried += hit ? 1 : 0;
            points.Add(new BlastSample(x, y, hit));
        }

        var area = 4 * radius * radius * buried / samples;
        return new BlastEstimate(area, area / (Math.PI * radius * radius), buried, samples, points);
    }

    public static double ReferenceArea(double cx, double cy, double radius, Func<double, double> ground, int slices = 20000)
    {
        var dx = 2 * radius / slices;
        var sum = 0.0;
        for (var i = 0; i < slices; i++)
        {
            var x = cx - radius + (i + 0.5) * dx;
            var half = Math.Sqrt(Math.Max(0, radius * radius - (x - cx) * (x - cx)));
            var bottom = cy - half;
            sum += Math.Clamp(ground(x) - bottom, 0, 2 * half) * dx;
        }

        return sum;
    }
}
