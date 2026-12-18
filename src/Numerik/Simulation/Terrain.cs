namespace BallisticDuel.Numerik.Simulation;

public sealed record Crater(double X, double Y, double Radius);

public sealed class Terrain
{
    private readonly List<Crater> _craters = [];

    public IReadOnlyList<Crater> Craters => _craters;

    public double Height(double x) => Height(x, _craters.Count);

    public double Height(double x, int craterCount)
    {
        var height = Arena.Ground(x);
        for (var i = 0; i < craterCount; i++)
        {
            var crater = _craters[i];
            var dx = x - crater.X;
            if (Math.Abs(dx) < crater.Radius)
            {
                height = Math.Min(height, crater.Y - Math.Sqrt(crater.Radius * crater.Radius - dx * dx));
            }
        }

        return height;
    }

    public void Add(Crater crater) => _craters.Add(crater);
}
