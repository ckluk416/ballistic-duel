using BallisticDuel.Numerik.Modul3;
using BallisticDuel.Numerik.Modul7;

namespace BallisticDuel.Numerik.Simulation;

public enum Side
{
    Player,
    Enemy,
}

public sealed record BattleConfig(
    IntegrationMethod Method,
    double StepSize,
    AimSettings Aim,
    int Seed)
{
    public static BattleConfig Default => new(
        IntegrationMethod.RungeKutta4, 0.05, new AimSettings(RootMethod.Bisection, 0.5, 4), 42);
}

public sealed record ShotReport(
    Side Shooter,
    int Turn,
    double Wind,
    double AngleDegrees,
    double Power,
    TrajectoryResult Numeric,
    TrajectoryResult Reference,
    double TargetX,
    int Damage,
    AimResult? Aim)
{
    public double Distance => Math.Abs(Numeric.ImpactX - TargetX);

    public double ErrorVsReference => Math.Abs(Numeric.ImpactX - Reference.ImpactX);
}

public sealed class Battle
{
    private readonly Random _random;

    public Battle(BattleConfig config)
    {
        Config = config;
        _random = new Random(config.Seed);
        PlayerHp = Arena.MaxHp;
        EnemyHp = Arena.MaxHp;
        Turn = 1;
        Wind = DrawWind();
    }

    public BattleConfig Config { get; }

    public int PlayerHp { get; private set; }

    public int EnemyHp { get; private set; }

    public int Turn { get; private set; }

    public double Wind { get; private set; }

    public Side ToMove { get; private set; } = Side.Player;

    public List<ShotReport> History { get; } = [];

    public bool IsOver => PlayerHp <= 0 || EnemyHp <= 0;

    public Side? Winner => EnemyHp <= 0 ? Side.Player : PlayerHp <= 0 ? Side.Enemy : null;

    public ShotReport FirePlayer(double angleDegrees, double power)
    {
        if (IsOver || ToMove != Side.Player)
        {
            throw new InvalidOperationException("It is not the player's turn.");
        }

        var report = Fire(Side.Player, Arena.PlayerX, +1, Arena.EnemyX, angleDegrees, power, null);
        EnemyHp = Math.Max(0, EnemyHp - report.Damage);
        ToMove = Side.Enemy;
        return report;
    }

    public ShotReport FireEnemy()
    {
        if (IsOver || ToMove != Side.Enemy)
        {
            throw new InvalidOperationException("It is not the enemy's turn.");
        }

        var aim = AimSolver.Solve(Arena.Model(Wind), Arena.EnemyX, Arena.EnemyPower, -1, Arena.PlayerX,
            Config.Method, Config.StepSize, Config.Aim);
        var report = Fire(Side.Enemy, Arena.EnemyX, -1, Arena.PlayerX, aim.AngleDegrees, Arena.EnemyPower, aim);
        PlayerHp = Math.Max(0, PlayerHp - report.Damage);
        ToMove = Side.Player;
        Turn++;
        Wind = DrawWind();
        return report;
    }

    public TrajectoryResult Preview(double angleDegrees, double power) =>
        Trajectory.Simulate(Arena.Model(Wind), Arena.Muzzle(Arena.PlayerX, power, angleDegrees, +1),
            Config.StepSize, Config.Method, Arena.Ground, 0, Arena.Width);

    private ShotReport Fire(Side shooter, double x, int direction, double targetX, double angle, double power, AimResult? aim)
    {
        var model = Arena.Model(Wind);
        var start = Arena.Muzzle(x, power, angle, direction);
        var numeric = Trajectory.Simulate(model, start, Config.StepSize, Config.Method, Arena.Ground, 0, Arena.Width);
        var reference = Analytic.Impact(model, start, Arena.Ground, 0, Arena.Width);
        var damage = numeric.Landed ? Arena.Damage(Math.Abs(numeric.ImpactX - targetX)) : 0;
        var report = new ShotReport(shooter, Turn, Wind, angle, power, numeric, reference, targetX, damage, aim);
        History.Add(report);
        return report;
    }

    private double DrawWind() => Math.Round((_random.NextDouble() * 2 - 1) * Arena.MaxWind, 1);
}
