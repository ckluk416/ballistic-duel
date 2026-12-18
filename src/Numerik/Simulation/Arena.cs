using BallisticDuel.Numerik.Modul7;

namespace BallisticDuel.Numerik.Simulation;

public static class Arena
{
    public const double Width = 400.0;
    public const double Gravity = 9.81;
    public const double Drag = 0.06;
    public const double MaxWind = 6.0;
    public const double PlayerX = 50.0;
    public const double EnemyX = 350.0;
    public const double MuzzleHeight = 2.0;
    public const double BlastRadius = 6.0;
    public const double CraterRadius = 4.0;
    public const double CraterDepth = 2.0;
    public const int MaxDamage = 35;
    public const int MaxHp = 100;
    public const double MinAngle = 5.0;
    public const double MaxAngle = 85.0;
    public const double MinPower = 20.0;
    public const double MaxPower = 90.0;
    public const double EnemyPower = 70.0;

    public static double Ground(double x) =>
        25.0 + 14.0 * Math.Exp(-Math.Pow((x - 200.0) / 45.0, 2)) + 3.0 * Math.Sin(x / 23.0);

    public static BallisticModel Model(double wind) => new(Gravity, Drag, wind);

    public static State Muzzle(double x, double speed, double angleDegrees, int direction, Func<double, double>? ground = null) =>
        State.Launch(x, (ground ?? Ground)(x) + MuzzleHeight, speed, angleDegrees, direction);

    public static int Damage(double distance) =>
        distance >= BlastRadius ? 0 : (int)Math.Round(MaxDamage * (1.0 - distance / BlastRadius));

    public static double CraterMultiplier(double buriedFraction) => Math.Clamp(1.5 - buriedFraction, 0.5, 1.5);
}
