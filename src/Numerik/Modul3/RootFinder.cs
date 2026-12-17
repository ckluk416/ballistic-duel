namespace BallisticDuel.Numerik.Modul3;

public enum RootMethod
{
    Bisection,
    Secant,
}

public readonly record struct RootStep(int Iteration, double X, double Fx);

public sealed record RootResult(
    double Root,
    double Residual,
    int Iterations,
    int Evaluations,
    bool Converged,
    IReadOnlyList<RootStep> History);

public static class RootFinder
{
    public static RootResult Bisection(Func<double, double> f, double a, double b, double tolerance, int maxIterations)
    {
        var fa = f(a);
        var fb = f(b);
        var history = new List<RootStep>();
        if (Math.Abs(fa) <= tolerance)
        {
            return new RootResult(a, fa, 0, 2, true, history);
        }

        if (Math.Abs(fb) <= tolerance)
        {
            return new RootResult(b, fb, 0, 2, true, history);
        }

        if (fa * fb > 0)
        {
            var best = Math.Abs(fa) < Math.Abs(fb) ? (a, fa) : (b, fb);
            return new RootResult(best.Item1, best.Item2, 0, 2, false, history);
        }

        var c = a;
        var fc = fa;
        for (var i = 1; i <= maxIterations; i++)
        {
            c = 0.5 * (a + b);
            fc = f(c);
            history.Add(new RootStep(i, c, fc));
            if (Math.Abs(fc) <= tolerance)
            {
                return new RootResult(c, fc, i, i + 2, true, history);
            }

            if (fa * fc < 0)
            {
                b = c;
            }
            else
            {
                a = c;
                fa = fc;
            }
        }

        return new RootResult(c, fc, maxIterations, maxIterations + 2, false, history);
    }

    public static RootResult Secant(Func<double, double> f, double x0, double x1, double tolerance, int maxIterations)
    {
        var f0 = f(x0);
        var f1 = f(x1);
        var history = new List<RootStep>();
        if (Math.Abs(f1) <= tolerance)
        {
            return new RootResult(x1, f1, 0, 2, true, history);
        }

        for (var i = 1; i <= maxIterations; i++)
        {
            if (f1 == f0)
            {
                return new RootResult(x1, f1, i - 1, i + 1, false, history);
            }

            var x2 = x1 - f1 * (x1 - x0) / (f1 - f0);
            var f2 = f(x2);
            history.Add(new RootStep(i, x2, f2));
            if (Math.Abs(f2) <= tolerance)
            {
                return new RootResult(x2, f2, i, i + 2, true, history);
            }

            (x0, f0, x1, f1) = (x1, f1, x2, f2);
        }

        return new RootResult(x1, f1, maxIterations, maxIterations + 2, false, history);
    }
}
