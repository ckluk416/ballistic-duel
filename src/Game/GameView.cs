using BallisticDuel.Numerik.Modul7;
using BallisticDuel.Numerik.Simulation;

namespace BallisticDuel.Game;

public enum Screen
{
    Menu,
    PlayerAim,
    Flight,
    Result,
}

public sealed class GameView
{
    public required GameSettings Settings { get; init; }

    public Battle? Battle { get; set; }

    public Screen Screen { get; set; } = Screen.Menu;

    public double Angle { get; set; } = 40;

    public double Power { get; set; } = 60;

    public bool ShowReference { get; set; } = true;

    public ShotReport? CurrentShot { get; set; }

    public double FlightTime { get; set; }

    public ShotReport? LastPlayerShot { get; set; }

    public ShotReport? LastEnemyShot { get; set; }

    public TrajectoryResult? Preview { get; set; }

    public bool ShellInFlight => CurrentShot is not null && FlightTime < CurrentShot.Numeric.ImpactTime;

    public bool IsInFlight(ShotReport? shot) => shot is not null && ShellInFlight && ReferenceEquals(shot, CurrentShot);

    public int VisibleHp(Side side)
    {
        var damage = Battle!.History.Where(shot => shot.Shooter != side && !IsInFlight(shot)).Sum(shot => shot.Damage);
        return Math.Max(0, Arena.MaxHp - damage);
    }

    public int VisibleCraters()
    {
        if (Battle is null)
        {
            return 0;
        }

        var pending = ShellInFlight && CurrentShot!.Crater is not null ? 1 : 0;
        return Battle.Terrain.Craters.Count - pending;
    }

    public double Ground(double x) =>
        Battle is null ? Arena.Ground(x) : Battle.Terrain.Height(Math.Clamp(x, 0, Arena.Width), VisibleCraters());

    public State? ProjectilePosition()
    {
        if (CurrentShot is null)
        {
            return null;
        }

        var path = CurrentShot.Numeric.Path;
        var exact = FlightTime / Battle!.Config.StepSize;
        var index = (int)Math.Floor(exact);
        if (index >= path.Count - 1)
        {
            return path[^1];
        }

        var fraction = exact - index;
        return path[index] + fraction * (path[index + 1] - path[index]);
    }
}
