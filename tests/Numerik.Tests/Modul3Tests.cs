using BallisticDuel.Numerik.Modul3;
using BallisticDuel.Numerik.Modul7;
using BallisticDuel.Numerik.Simulation;

namespace BallisticDuel.Numerik.Tests;

public class Modul3Tests
{
    private static double Square(double x) => x * x - 2.0;

    [Fact]
    public void Bisection_follows_the_hand_calculated_midpoints()
    {
        var result = RootFinder.Bisection(Square, 1.0, 2.0, 1e-3, 30);
        Assert.Equal(1.5, result.History[0].X, 12);
        Assert.Equal(1.25, result.History[1].X, 12);
        Assert.Equal(1.375, result.History[2].X, 12);
        Assert.Equal(1.4375, result.History[3].X, 12);
        Assert.True(result.Converged);
        Assert.InRange(Math.Abs(result.Residual), 0, 1e-3);
        Assert.Equal(Math.Sqrt(2), result.Root, 3);
    }

    [Fact]
    public void Secant_follows_the_hand_calculated_iterates()
    {
        var result = RootFinder.Secant(Square, 1.0, 2.0, 1e-6, 30);
        Assert.Equal(4.0 / 3.0, result.History[0].X, 12);
        Assert.Equal(1.4, result.History[1].X, 12);
        Assert.Equal(1.4146341463, result.History[2].X, 9);
        Assert.True(result.Converged);
        Assert.Equal(Math.Sqrt(2), result.Root, 6);
    }

    [Fact]
    public void Secant_needs_fewer_iterations_than_bisection_for_the_same_tolerance()
    {
        var bisection = RootFinder.Bisection(Square, 1.0, 2.0, 1e-6, 60);
        var secant = RootFinder.Secant(Square, 1.0, 2.0, 1e-6, 60);
        Assert.True(secant.Iterations < bisection.Iterations);
    }

    [Fact]
    public void Bisection_reports_failure_without_a_sign_change()
    {
        var result = RootFinder.Bisection(Square, 2.0, 3.0, 1e-6, 30);
        Assert.False(result.Converged);
        Assert.Equal(0, result.Iterations);
    }

    [Fact]
    public void Root_finders_stop_at_the_iteration_budget()
    {
        var bisection = RootFinder.Bisection(Square, 1.0, 2.0, 1e-12, 4);
        var secant = RootFinder.Secant(Square, 1.0, 2.0, 1e-15, 2);
        Assert.False(bisection.Converged);
        Assert.Equal(4, bisection.Iterations);
        Assert.Equal(2, secant.Iterations);
    }

    [Theory]
    [InlineData(RootMethod.Bisection)]
    [InlineData(RootMethod.Secant)]
    public void Aim_solver_angle_hits_the_target_within_tolerance(RootMethod method)
    {
        var model = Arena.Model(2.0);
        var settings = new AimSettings(method, 0.5, 30);
        var aim = AimSolver.Solve(model, Arena.EnemyX, Arena.EnemyPower, -1, Arena.PlayerX,
            IntegrationMethod.RungeKutta4, 0.05, settings);
        var shot = Trajectory.Simulate(model, Arena.Muzzle(Arena.EnemyX, Arena.EnemyPower, aim.AngleDegrees, -1),
            0.05, IntegrationMethod.RungeKutta4, Arena.Ground, 0, Arena.Width);
        Assert.True(aim.Root.Converged);
        Assert.InRange(Math.Abs(shot.ImpactX - Arena.PlayerX), 0, 0.5);
    }

    [Theory]
    [InlineData(-6.0)]
    [InlineData(0.0)]
    [InlineData(6.0)]
    public void Aim_bracket_contains_a_sign_change_for_every_wind(double wind)
    {
        var f = AimSolver.MissFunction(Arena.Model(wind), Arena.EnemyX, Arena.EnemyPower, -1, Arena.PlayerX,
            IntegrationMethod.RungeKutta4, 0.05);
        Assert.True(f(20) < 0);
        Assert.True(f(30) > 0);
    }
}
