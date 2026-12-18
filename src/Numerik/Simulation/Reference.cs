using BallisticDuel.Numerik.Modul7;

namespace BallisticDuel.Numerik.Simulation;

public static class Reference
{
    public const double FineStep = 1e-3;

    public static TrajectoryResult Impact(BallisticModel model, State start, Func<double, double> ground)
    {
        if (model.IsUniform)
        {
            return Analytic.Impact(model, start, ground, 0, Arena.Width);
        }

        var fine = Trajectory.Simulate(model, start, FineStep, IntegrationMethod.RungeKutta4, ground, 0, Arena.Width);
        var thinned = fine.Path.Where((_, i) => i % 50 == 0 || i == fine.Path.Count - 1).ToList();
        return fine with { Path = thinned };
    }
}
