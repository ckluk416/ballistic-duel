using BallisticDuel.Numerik.Modul8;
using BallisticDuel.Numerik.Simulation;

namespace BallisticDuel.Numerik.Tests;

public class Modul8Tests
{
    [Theory]
    [InlineData(-1.0, 4.0)]
    [InlineData(1.0, 2.0)]
    [InlineData(3.0, 8.0)]
    public void Lagrange_reproduces_the_hand_calculated_parabola(double x, double expected)
    {
        double[] xs = [-1, 0, 2];
        double[] ys = [4, 2, 4];
        Assert.Equal(expected, Interpolation.Lagrange(xs, ys, x), 12);
    }

    [Fact]
    public void Linear_regression_matches_the_closed_form()
    {
        var (a, b) = LeastSquares.Linear([0, 1, 2], [1, 4, 3]);
        Assert.Equal(5.0 / 3.0, a, 12);
        Assert.Equal(1.0, b, 12);
    }

    [Fact]
    public void Quadratic_least_squares_matches_the_hand_calculated_coefficients()
    {
        var c = LeastSquares.Polynomial([-2, -1, 0, 1, 2], [4, -3, 7, -1, 8], 2);
        Assert.Equal(1.0, c[0], 10);
        Assert.Equal(1.0, c[1], 10);
        Assert.Equal(1.0, c[2], 10);
    }

    [Fact]
    public void Degree_one_least_squares_agrees_with_linear_regression()
    {
        double[] xs = [0.5, 1.0, 2.5, 4.0, 5.5];
        double[] ys = [1.2, 1.9, 4.1, 6.2, 8.4];
        var (a, b) = LeastSquares.Linear(xs, ys);
        var c = LeastSquares.Polynomial(xs, ys, 1);
        Assert.Equal(a, c[0], 10);
        Assert.Equal(b, c[1], 10);
    }

    [Fact]
    public void Gaussian_elimination_solves_the_textbook_system()
    {
        var x = GaussianElimination.Solve(new double[,] { { 2, 1, -1 }, { -3, -1, 2 }, { -2, 1, 2 } }, [8, -11, -3]);
        Assert.Equal(2.0, x[0], 12);
        Assert.Equal(3.0, x[1], 12);
        Assert.Equal(-1.0, x[2], 12);
    }

    [Fact]
    public void Gaussian_elimination_rejects_a_singular_system()
    {
        Assert.Throws<InvalidOperationException>(() =>
            GaussianElimination.Solve(new double[,] { { 1, 2 }, { 2, 4 } }, [1, 2]));
    }

    [Fact]
    public void Lagrange_wind_fit_passes_through_every_station()
    {
        double[] heights = [20, 45, 70, 95, 120];
        double[] readings = [5.1, 3.9, 0.9, -0.9, -0.4];
        var fit = new WindFit(FitMethod.Lagrange, heights, readings);
        for (var i = 0; i < heights.Length; i++)
        {
            Assert.Equal(readings[i], fit.Evaluate(heights[i]), 10);
        }
    }

    [Fact]
    public void Quadratic_wind_fit_recovers_a_quadratic_profile_exactly()
    {
        double[] heights = [20, 45, 70, 95, 120];
        var readings = heights.Select(h => 1.5 - 0.04 * h + 0.0002 * h * h).ToArray();
        var fit = new WindFit(FitMethod.QuadraticLeastSquares, heights, readings);
        Assert.Equal(1.5 - 0.04 * 83 + 0.0002 * 83 * 83, fit.Evaluate(83), 10);
    }

    [Fact]
    public void Wind_fit_holds_the_edge_value_outside_the_station_range()
    {
        var fit = new WindFit(FitMethod.Lagrange, [20, 70, 120], [3, 1, -2]);
        Assert.Equal(fit.Evaluate(120), fit.Evaluate(300), 12);
        Assert.Equal(fit.Evaluate(20), fit.Evaluate(-50), 12);
    }

    [Fact]
    public void Three_station_quadratic_fit_equals_lagrange_interpolation()
    {
        var weather = new Weather(42, 1, 2.0, new WeatherSettings(FitMethod.Lagrange, 3, 1.0));
        var quadratic = new WindFit(FitMethod.QuadraticLeastSquares, weather.Heights, weather.Readings);
        foreach (var y in new[] { 25.0, 60.0, 101.0 })
        {
            Assert.Equal(weather.Estimate(y), quadratic.Evaluate(y), 9);
        }
    }

    [Fact]
    public void More_noise_free_stations_improve_lagrange_and_noise_makes_it_overfit()
    {
        double Rmse(int stations, double noise) =>
            new Weather(42, 1, 2.0, new WeatherSettings(FitMethod.Lagrange, stations, noise)).Rmse;

        Assert.True(Rmse(9, 0) < Rmse(5, 0));
        Assert.True(Rmse(5, 0) < Rmse(3, 0));
        Assert.True(Rmse(9, 3) > Rmse(9, 0) * 10);
    }

    [Fact]
    public void Weather_is_reproducible_for_the_same_seed_and_turn()
    {
        var settings = new WeatherSettings(FitMethod.QuadraticLeastSquares, 5, 1.0);
        var a = new Weather(42, 3, -1.5, settings);
        var b = new Weather(42, 3, -1.5, settings);
        Assert.Equal(a.Readings, b.Readings);
        Assert.Equal(a.Shear, b.Shear);
        Assert.NotEqual(a.Readings, new Weather(42, 4, -1.5, settings).Readings);
    }
}
