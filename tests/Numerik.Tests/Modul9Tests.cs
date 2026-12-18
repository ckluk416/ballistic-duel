using BallisticDuel.Numerik.Modul9;
using BallisticDuel.Numerik.Simulation;

namespace BallisticDuel.Numerik.Tests;

public class Modul9Tests
{
    private static double Flat(double x) => 0.0;

    private sealed class ScriptedRandom(params double[] values) : Random
    {
        private int _next;

        public override double NextDouble() => values[_next++];
    }

    [Fact]
    public void Monte_carlo_matches_the_hand_counted_samples()
    {
        var random = new ScriptedRandom(0.5, 0.25, 0.5, 0.75, 0.9, 0.1, 0.25, 0.25);
        var estimate = BlastArea.MonteCarlo(0, 0, 1, Flat, 4, random);
        Assert.Equal(2, estimate.Buried);
        Assert.Equal(2.0, estimate.Area, 12);
        Assert.Equal(2.0 / Math.PI, estimate.Fraction, 12);
        Assert.Equal([true, false, false, true], estimate.Points.Select(p => p.Buried));
        Assert.Equal(0.0, estimate.Points[0].X, 12);
        Assert.Equal(-0.5, estimate.Points[0].Y, 12);
    }

    [Theory]
    [InlineData(0.0, 0.5)]
    [InlineData(-5.0, 1.0)]
    [InlineData(5.0, 0.0)]
    public void Reference_area_handles_half_full_and_empty_discs(double cy, double fraction)
    {
        var area = BlastArea.ReferenceArea(0, cy, 2, Flat);
        Assert.Equal(fraction * Math.PI * 4, area, 3);
    }

    [Fact]
    public void Large_samples_land_within_four_standard_errors_of_the_reference()
    {
        var reference = BlastArea.ReferenceArea(0, 0, 2, Flat);
        var estimate = BlastArea.MonteCarlo(0, 0, 2, Flat, 10000, new Random(1));
        var p = reference / 16;
        var standardError = 16 * Math.Sqrt(p * (1 - p) / 10000);
        Assert.InRange(Math.Abs(estimate.Area - reference), 0, 4 * standardError);
    }

    [Fact]
    public void Same_seed_gives_the_same_estimate()
    {
        var a = BlastArea.MonteCarlo(150, Arena.Ground(150), 4, Arena.Ground, 500, new Random(7));
        var b = BlastArea.MonteCarlo(150, Arena.Ground(150), 4, Arena.Ground, 500, new Random(7));
        Assert.Equal(a.Area, b.Area);
    }

    [Fact]
    public void Monte_carlo_rejects_a_non_positive_sample_count()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => BlastArea.MonteCarlo(0, 0, 1, Flat, 0, new Random(1)));
    }

    [Fact]
    public void Terrain_without_craters_is_the_base_ground()
    {
        var terrain = new Terrain();
        foreach (var x in new[] { 0.0, 50.0, 200.0, 350.0 })
        {
            Assert.Equal(Arena.Ground(x), terrain.Height(x));
        }
    }

    [Fact]
    public void A_crater_lowers_the_ground_by_its_depth_at_the_centre()
    {
        var terrain = new Terrain();
        var y = Arena.Ground(150);
        terrain.Add(new Crater(150, y, 4, 2));
        Assert.Equal(y - 2, terrain.Height(150), 12);
        Assert.Equal(Arena.Ground(160), terrain.Height(160));
        Assert.Equal(Arena.Ground(150), terrain.Height(150, 0));
    }

    [Fact]
    public void Shooting_into_an_existing_crater_buries_more_of_the_blast()
    {
        var terrain = new Terrain();
        var y = Arena.Ground(150);
        var before = BlastArea.ReferenceArea(150, y, 4, terrain.Height);
        terrain.Add(new Crater(150, y, 4, 2));
        var after = BlastArea.ReferenceArea(150, y - 2, 4, terrain.Height);
        Assert.True(after > before);
    }
}
