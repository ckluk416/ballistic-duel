namespace BallisticDuel.Numerik.Simulation;

public sealed record Crater(double X, double Y, double Radius, double Depth);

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
            var u = (x - crater.X) / crater.Radius;
            if (Math.Abs(u) < 1)
            {
                height = Math.Min(height, crater.Y - crater.Depth * Math.Sqrt(1 - u * u));
            }
        }

        return height;
    }

    public void Add(Crater crater) => _craters.Add(crater);
}
