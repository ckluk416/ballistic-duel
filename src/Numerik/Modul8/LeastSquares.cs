namespace BallisticDuel.Numerik.Modul8;

public static class LeastSquares
{
    public static (double A, double B) Linear(IReadOnlyList<double> xs, IReadOnlyList<double> ys)
    {
        if (xs.Count < 2 || xs.Count != ys.Count)
        {
            throw new ArgumentException("Linear regression needs at least two paired points.");
        }

        double n = xs.Count, sx = 0, sy = 0, sxx = 0, sxy = 0;
        for (var i = 0; i < xs.Count; i++)
        {
            sx += xs[i];
            sy += ys[i];
            sxx += xs[i] * xs[i];
            sxy += xs[i] * ys[i];
        }

        var b = (n * sxy - sx * sy) / (n * sxx - sx * sx);
        return (sy / n - b * sx / n, b);
    }

    public static double[] Polynomial(IReadOnlyList<double> xs, IReadOnlyList<double> ys, int degree)
    {
        if (xs.Count != ys.Count || xs.Count <= degree)
        {
            throw new ArgumentException("Least squares needs more paired points than the polynomial degree.");
        }

        var size = degree + 1;
        var powerSums = new double[2 * degree + 1];
        var rhs = new double[size];
        for (var i = 0; i < xs.Count; i++)
        {
            var power = 1.0;
            for (var k = 0; k < powerSums.Length; k++)
            {
                powerSums[k] += power;
                if (k < size)
                {
                    rhs[k] += ys[i] * power;
                }

                power *= xs[i];
            }
        }

        var matrix = new double[size, size];
        for (var r = 0; r < size; r++)
        {
            for (var c = 0; c < size; c++)
            {
                matrix[r, c] = powerSums[r + c];
            }
        }

        return GaussianElimination.Solve(matrix, rhs);
    }

    public static double Evaluate(IReadOnlyList<double> coefficients, double x)
    {
        var result = 0.0;
        for (var i = coefficients.Count - 1; i >= 0; i--)
        {
            result = result * x + coefficients[i];
        }

        return result;
    }
}

public static class GaussianElimination
{
    public static double[] Solve(double[,] matrix, double[] rhs)
    {
        var n = rhs.Length;
        var a = new double[n, n + 1];
        for (var r = 0; r < n; r++)
        {
            for (var c = 0; c < n; c++)
            {
                a[r, c] = matrix[r, c];
            }

            a[r, n] = rhs[r];
        }

        for (var k = 0; k < n; k++)
        {
            var pivot = k;
            for (var r = k + 1; r < n; r++)
            {
                if (Math.Abs(a[r, k]) > Math.Abs(a[pivot, k]))
                {
                    pivot = r;
                }
            }

            if (Math.Abs(a[pivot, k]) < 1e-14)
            {
                throw new InvalidOperationException("The system is singular.");
            }

            for (var c = 0; c <= n; c++)
            {
                (a[k, c], a[pivot, c]) = (a[pivot, c], a[k, c]);
            }

            for (var r = k + 1; r < n; r++)
            {
                var factor = a[r, k] / a[k, k];
                for (var c = k; c <= n; c++)
                {
                    a[r, c] -= factor * a[k, c];
                }
            }
        }

        var x = new double[n];
        for (var r = n - 1; r >= 0; r--)
        {
            var sum = a[r, n];
            for (var c = r + 1; c < n; c++)
            {
                sum -= a[r, c] * x[c];
            }

            x[r] = sum / a[r, r];
        }

        return x;
    }
}
