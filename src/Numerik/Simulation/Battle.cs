using BallisticDuel.Numerik.Modul3;
using BallisticDuel.Numerik.Modul7;
using BallisticDuel.Numerik.Modul9;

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
    int Seed,
    WeatherSettings? Weather = null,
    int CraterSamples = 0)
{
    public static BattleConfig Default => new(
        IntegrationMethod.RungeKutta4, 0.05, new AimSettings(RootMethod.Bisection, 0.5, 4), 42);
}

public sealed record CraterReport(Crater Crater, BlastEstimate Estimate, double ReferenceArea, double Multiplier)
{
    public double ReferenceFraction => ReferenceArea / (Math.PI * Crater.Radius * Crater.Radius);

    public double AreaError => Math.Abs(Estimate.Area - ReferenceArea);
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
    int BaseDamage,
    int Damage,
    AimResult? Aim,
    Weather? Weather,
    CraterReport? Crater)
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
        StartTurn();
    }

    public BattleConfig Config { get; }

    public Terrain Terrain { get; } = new();

    public int PlayerHp { get; private set; }

    public int EnemyHp { get; private set; }

    public int Turn { get; private set; }

    public double Wind { get; private set; }

    public Weather? Weather { get; private set; }

    public BallisticModel TrueModel { get; private set; } = Arena.Model(0);

    public BallisticModel BeliefModel { get; private set; } = Arena.Model(0);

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

        var aim = AimSolver.Solve(BeliefModel, Arena.EnemyX, Arena.EnemyPower, -1, Arena.PlayerX,
            Config.Method, Config.StepSize, Config.Aim, Terrain.Height);
        var report = Fire(Side.Enemy, Arena.EnemyX, -1, Arena.PlayerX, aim.AngleDegrees, Arena.EnemyPower, aim);
        PlayerHp = Math.Max(0, PlayerHp - report.Damage);
        ToMove = Side.Player;
        Turn++;
        StartTurn();
        return report;
    }

    public TrajectoryResult Preview(double angleDegrees, double power) =>
        Trajectory.Simulate(BeliefModel, Arena.Muzzle(Arena.PlayerX, power, angleDegrees, +1, Terrain.Height),
            Config.StepSize, Config.Method, Terrain.Height, 0, Arena.Width);

    private void StartTurn()
    {
        Wind = Math.Round((_random.NextDouble() * 2 - 1) * Arena.MaxWind, 1);
        Weather = Config.Weather is null ? null : new Weather(Config.Seed, Turn, Wind, Config.Weather);
        TrueModel = Weather is null ? Arena.Model(Wind) : Arena.Model(Wind) with { WindProfile = Weather.True };
        BeliefModel = Weather is null ? TrueModel : Arena.Model(Wind) with { WindProfile = Weather.Estimate };
    }

    private ShotReport Fire(Side shooter, double x, int direction, double targetX, double angle, double power, AimResult? aim)
    {
        var start = Arena.Muzzle(x, power, angle, direction, Terrain.Height);
        var numeric = Trajectory.Simulate(TrueModel, start, Config.StepSize, Config.Method, Terrain.Height, 0, Arena.Width);
        var reference = Reference.Impact(TrueModel, start, Terrain.Height);
        var baseDamage = numeric.Landed ? Arena.Damage(Math.Abs(numeric.ImpactX - targetX)) : 0;
        var damage = baseDamage;
        CraterReport? crater = null;
        if (numeric.Landed && Config.CraterSamples > 0)
        {
            var hole = new Crater(numeric.ImpactX, numeric.ImpactY, Arena.CraterRadius, Arena.CraterDepth);
            var random = new Random(unchecked(Config.Seed * 7919 + Turn * 2 + (int)shooter + 3));
            var estimate = BlastArea.MonteCarlo(hole.X, hole.Y, hole.Radius, Terrain.Height, Config.CraterSamples, random);
            var referenceArea = BlastArea.ReferenceArea(hole.X, hole.Y, hole.Radius, Terrain.Height);
            var multiplier = Arena.CraterMultiplier(estimate.Fraction);
            damage = (int)Math.Round(baseDamage * multiplier);
            crater = new CraterReport(hole, estimate, referenceArea, multiplier);
            Terrain.Add(hole);
        }

        var report = new ShotReport(shooter, Turn, Wind, angle, power, numeric, reference, targetX,
            baseDamage, damage, aim, Weather, crater);
        History.Add(report);
        return report;
    }
}
