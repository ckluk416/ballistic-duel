namespace BallisticDuel.Numerik.Modul7;

public sealed record BallisticModel(double Gravity, double Drag, double Wind)
{
    public State Derivative(State s) =>
        new(s.Vx, s.Vy, -Drag * (s.Vx - Wind), -Gravity - Drag * s.Vy);
}
