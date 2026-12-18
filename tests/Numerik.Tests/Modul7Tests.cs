using BallisticDuel.Numerik.Modul7;

namespace BallisticDuel.Numerik.Tests;

public class Modul7Tests
{
    private static readonly BallisticModel Model = new(9.81, 0.1, 2.0);
    private static readonly State Start = new(0, 0, 30, 30);

    private static double FlatGround(double x) => 0.0;

    [Fact]
    public void Derivative_matches_hand_calculation()
    {
        var d = Model.Derivative(Start);
        Assert.Equal(30.0, d.X, 12);
        Assert.Equal(30.0, d.Y, 12);
        Assert.Equal(-2.8, d.Vx, 12);
        Assert.Equal(-12.81, d.Vy, 12);
    }

    [Fact]
    public void Euler_step_matches_hand_calculation()
    {
        var next = Integrator.EulerStep(Model, Start, 0.1);
        Assert.Equal(3.0, next.X, 12);
        Assert.Equal(3.0, next.Y, 12);
        Assert.Equal(29.72, next.Vx, 12);
        Assert.Equal(28.719, next.Vy, 12);
    }

    [Fact]
    public void Rk4_step_matches_hand_calculation()
    {
        var next = Integrator.Rk4Step(Model, Start, 0.1);
        Assert.Equal(2.98604655, next.X, 9);
        Assert.Equal(2.93616296625, next.Y, 9);
        Assert.Equal(29.721395345, next.Vx, 9);
        Assert.Equal(28.725383703375, next.Vy, 9);
    }

    [Fact]
    public void Rk4_step_agrees_with_closed_form_to_fifth_order()
    {
        var numeric = Integrator.Rk4Step(Model, Start, 0.1);
        var exact = Analytic.At(Model, Start, 0.1);
        Assert.InRange(Math.Abs(numeric.X - exact.X), 0, 1e-7);
        Assert.InRange(Math.Abs(numeric.Y - exact.Y), 0, 1e-7);
        Assert.InRange(Math.Abs(numeric.Vy - exact.Vy), 0, 1e-7);
    }

    [Fact]
    public void Closed_form_without_drag_is_the_textbook_parabola()
    {
        var model = new BallisticModel(9.81, 0.0, 0.0);
        var s = Analytic.At(model, Start, 2.0);
        Assert.Equal(60.0, s.X, 12);
        Assert.Equal(60.0 - 0.5 * 9.81 * 4.0, s.Y, 12);
    }

    [Fact]
    public void Closed_form_with_small_drag_approaches_the_parabola()
    {
        var almost = Analytic.At(new BallisticModel(9.81, 1e-9, 0.0), Start, 2.0);
        var none = Analytic.At(new BallisticModel(9.81, 0.0, 0.0), Start, 2.0);
        Assert.Equal(none.X, almost.X, 5);
        Assert.Equal(none.Y, almost.Y, 5);
    }

    [Fact]
    public void Rk4_range_without_drag_matches_v_squared_sin_two_theta_over_g()
    {
        var model = new BallisticModel(9.81, 0.0, 0.0);
        var start = State.Launch(0, 0, 40, 30, +1);
        var shot = Trajectory.Simulate(model, start, 0.001, IntegrationMethod.RungeKutta4, FlatGround, -1, 1000);
        var expected = 40 * 40 * Math.Sin(Math.PI / 3) / 9.81;
        Assert.True(shot.Landed);
        Assert.Equal(expected, shot.ImpactX, 3);
    }

    [Theory]
    [InlineData(IntegrationMethod.Euler, 1.6, 2.4)]
    [InlineData(IntegrationMethod.RungeKutta4, 8.0, double.MaxValue)]
    public void Halving_the_step_shrinks_the_impact_error_by_the_method_order(IntegrationMethod method, double low, double high)
    {
        var start = State.Launch(0, 0, 60, 45, +1);
        var reference = Analytic.Impact(Model, start, FlatGround, -1, 2000);
        var coarse = Trajectory.Simulate(Model, start, 0.1, method, FlatGround, -1, 2000);
        var fine = Trajectory.Simulate(Model, start, 0.05, method, FlatGround, -1, 2000);
        var ratio = Math.Abs(coarse.ImpactX - reference.ImpactX) / Math.Abs(fine.ImpactX - reference.ImpactX);
        Assert.InRange(ratio, low, high);
    }

    [Theory]
    [InlineData(IntegrationMethod.Euler, 1.8, 2.2)]
    [InlineData(IntegrationMethod.RungeKutta4, 14.0, 18.0)]
    public void Halving_the_step_shrinks_the_state_error_at_fixed_time_by_two_to_the_order(IntegrationMethod method, double low, double high)
    {
        static double ErrorAt(IntegrationMethod method, double h)
        {
            var s = Start;
            var n = (int)Math.Round(2.0 / h);
            for (var i = 0; i < n; i++)
            {
                s = Integrator.Step(method, Model, s, h);
            }

            var exact = Analytic.At(Model, Start, 2.0);
            return Math.Sqrt(Math.Pow(s.X - exact.X, 2) + Math.Pow(s.Y - exact.Y, 2));
        }

        var ratio = ErrorAt(method, 0.1) / ErrorAt(method, 0.05);
        Assert.InRange(ratio, low, high);
    }

    [Fact]
    public void Simulation_stops_when_the_shell_leaves_the_arena()
    {
        var start = State.Launch(0, 0, 90, 45, +1);
        var shot = Trajectory.Simulate(Model, start, 0.05, IntegrationMethod.RungeKutta4, FlatGround, 0, 100);
        Assert.False(shot.Landed);
        Assert.Equal(100, shot.ImpactX);
    }

    [Fact]
    public void A_large_step_cannot_tunnel_through_a_thin_ridge()
    {
        static double Ridge(double x) => Math.Abs(x - 50) < 1.0 ? 40.0 : 0.0;
        var start = State.Launch(0, 1, 40, 30, +1);
        var shot = Trajectory.Simulate(Model, start, 0.5, IntegrationMethod.RungeKutta4, Ridge, -1, 1000);
        Assert.True(shot.Landed);
        Assert.InRange(shot.ImpactX, 48.9, 51.0);
    }

    [Fact]
    public void Simulation_rejects_a_non_positive_step()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Trajectory.Simulate(Model, Start, 0, IntegrationMethod.Euler, FlatGround, 0, 100));
    }
}
