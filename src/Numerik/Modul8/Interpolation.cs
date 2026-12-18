namespace BallisticDuel.Numerik.Modul8;

public static class Interpolation
{
    public static double Lagrange(IReadOnlyList<double> xs, IReadOnlyList<double> ys, double x)
    {
        if (xs.Count == 0 || xs.Count != ys.Count)
        {
            throw new ArgumentException("Nodes and values must have the same non-zero length.");
        }

        var sum = 0.0;
        for (var i = 0; i < xs.Count; i++)
        {
            var basis = 1.0;
            for (var j = 0; j < xs.Count; j++)
            {
                if (j != i)
                {
                    basis *= (x - xs[j]) / (xs[i] - xs[j]);
                }
            }

            sum += ys[i] * basis;
        }

        return sum;
    }
}
