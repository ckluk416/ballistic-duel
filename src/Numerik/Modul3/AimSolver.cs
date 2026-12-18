using BallisticDuel.Numerik.Modul7;
using BallisticDuel.Numerik.Simulation;

namespace BallisticDuel.Numerik.Modul3;

public sealed record AimSettings(
    RootMethod Method,
    double Tolerance,
    int MaxIterations,
    double LowAngle = 20.0,
    double HighAngle = 30.0);

public sealed record AimResult(
    double AngleDegrees,
    double PredictedMiss,
    RootResult Root);

public static class AimSolver
{
    public static Func<double, double> MissFunction(
        BallisticModel model,
        double shooterX,
        double power,
        int direction,
        double targetX,
        IntegrationMethod method,
        double stepSize,
        Func<double, double>? ground = null)
    {
        var terrain = ground ?? Arena.Ground;
        return angle =>
        {
            var clamped = Math.Clamp(angle, Arena.MinAngle, Arena.MaxAngle);
            var start = Arena.Muzzle(shooterX, power, clamped, direction, terrain);
            var shot = Trajectory.Simulate(model, start, stepSize, method, terrain, 0, Arena.Width);
            return direction * (shot.ImpactX - targetX);
        };
    }

    public static AimResult Solve(
        BallisticModel model,
        double shooterX,
        double power,
        int direction,
        double targetX,
        IntegrationMethod method,
        double stepSize,
        AimSettings settings,
        Func<double, double>? ground = null)
    {
        var f = MissFunction(model, shooterX, power, direction, targetX, method, stepSize, ground);
        var root = settings.Method == RootMethod.Bisection
            ? RootFinder.Bisection(f, settings.LowAngle, settings.HighAngle, settings.Tolerance, settings.MaxIterations)
            : RootFinder.Secant(f, settings.LowAngle, settings.HighAngle, settings.Tolerance, settings.MaxIterations);
        var angle = Math.Clamp(root.Root, Arena.MinAngle, Arena.MaxAngle);
        return new AimResult(angle, root.Residual, root);
    }
}
