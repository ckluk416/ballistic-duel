namespace BallisticDuel.Numerik.Modul7;

public readonly record struct State(double X, double Y, double Vx, double Vy)
{
    public static State operator +(State a, State b) => new(a.X + b.X, a.Y + b.Y, a.Vx + b.Vx, a.Vy + b.Vy);

    public static State operator -(State a, State b) => new(a.X - b.X, a.Y - b.Y, a.Vx - b.Vx, a.Vy - b.Vy);

    public static State operator *(double s, State a) => new(s * a.X, s * a.Y, s * a.Vx, s * a.Vy);

    public static State Launch(double x, double y, double speed, double angleDegrees, int direction)
    {
        var radians = angleDegrees * Math.PI / 180.0;
        return new State(x, y, direction * speed * Math.Cos(radians), speed * Math.Sin(radians));
    }
}
