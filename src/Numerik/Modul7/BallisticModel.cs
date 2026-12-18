namespace BallisticDuel.Numerik.Modul7;

public sealed record BallisticModel(double Gravity, double Drag, double Wind, Func<double, double>? WindProfile = null)
{
    public bool IsUniform => WindProfile is null;

    public double WindAt(double y) => WindProfile is null ? Wind : WindProfile(y);

    public State Derivative(State s)
    {
        var w = WindAt(s.Y);
        return new(s.Vx, s.Vy, -Drag * (s.Vx - w), -Gravity - Drag * s.Vy);
    }
}
