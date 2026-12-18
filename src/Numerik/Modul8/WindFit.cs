namespace BallisticDuel.Numerik.Modul8;

public enum FitMethod
{
    Lagrange,
    LinearRegression,
    QuadraticLeastSquares,
}

public sealed class WindFit
{
    private readonly double[] _nodes;
    private readonly double[] _values;
    private readonly double _center;
    private readonly double _halfSpan;

    public WindFit(FitMethod method, IReadOnlyList<double> heights, IReadOnlyList<double> readings)
    {
        if (heights.Count < 2 || heights.Count != readings.Count)
        {
            throw new ArgumentException("A wind fit needs at least two stations with one reading each.");
        }

        Method = method;
        var low = heights.Min();
        var high = heights.Max();
        _center = (low + high) / 2;
        _halfSpan = high > low ? (high - low) / 2 : 1;
        _nodes = heights.Select(Normalize).ToArray();
        _values = readings.ToArray();
        if (method == FitMethod.LinearRegression)
        {
            var (a, b) = LeastSquares.Linear(_nodes, _values);
            Coefficients = [a, b];
        }
        else if (method == FitMethod.QuadraticLeastSquares)
        {
            Coefficients = LeastSquares.Polynomial(_nodes, _values, 2);
        }
        else
        {
            Coefficients = [];
        }
    }

    public FitMethod Method { get; }

    public IReadOnlyList<double> Coefficients { get; }

    public double Normalize(double height) => (height - _center) / _halfSpan;

    public double Evaluate(double height)
    {
        var u = Math.Clamp(Normalize(height), -1, 1);
        return Method == FitMethod.Lagrange
            ? Interpolation.Lagrange(_nodes, _values, u)
            : LeastSquares.Evaluate(Coefficients, u);
    }
}
