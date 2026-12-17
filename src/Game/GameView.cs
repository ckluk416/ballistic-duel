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

    public State? ProjectilePosition()
    {
        if (CurrentShot is null)
        {
            return null;
        }

        var path = CurrentShot.Numeric.Path;
        var h = Battle!.Config.StepSize;
        var exact = FlightTime / h;
        var index = (int)Math.Floor(exact);
        if (index >= path.Count - 1)
        {
            return path[^1];
        }

        var fraction = exact - index;
        return path[index] + fraction * (path[index + 1] - path[index]);
    }
}
