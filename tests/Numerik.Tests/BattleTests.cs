using BallisticDuel.Numerik.Simulation;

namespace BallisticDuel.Numerik.Tests;

public class BattleTests
{
    [Fact]
    public void Same_seed_replays_the_same_wind_and_shots()
    {
        var a = new Battle(BattleConfig.Default);
        var b = new Battle(BattleConfig.Default);
        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(a.Wind, b.Wind);
            var shotA = a.FirePlayer(40, 60);
            var shotB = b.FirePlayer(40, 60);
            Assert.Equal(shotA.Numeric.ImpactX, shotB.Numeric.ImpactX);
            Assert.Equal(a.FireEnemy().AngleDegrees, b.FireEnemy().AngleDegrees);
        }
    }

    [Fact]
    public void Damage_falls_linearly_to_zero_at_the_blast_radius()
    {
        Assert.Equal(Arena.MaxDamage, Arena.Damage(0));
        Assert.Equal(0, Arena.Damage(Arena.BlastRadius));
        Assert.Equal((int)Math.Round(Arena.MaxDamage * 0.5), Arena.Damage(Arena.BlastRadius / 2));
    }

    [Fact]
    public void Turns_alternate_between_player_and_enemy()
    {
        var battle = new Battle(BattleConfig.Default);
        Assert.Throws<InvalidOperationException>(() => battle.FireEnemy());
        battle.FirePlayer(40, 60);
        Assert.Throws<InvalidOperationException>(() => battle.FirePlayer(40, 60));
        battle.FireEnemy();
        Assert.Equal(2, battle.Turn);
    }

    [Fact]
    public void Default_configuration_reproduces_the_proposal_numbers()
    {
        var battle = new Battle(BattleConfig.Default);
        Assert.Equal(2.0, battle.Wind);
        var player = battle.FirePlayer(30.2, 65);
        Assert.Equal(0.163, player.Distance, 3);
        Assert.Equal(34, player.Damage);
        var enemy = battle.FireEnemy();
        Assert.Equal(24.375, enemy.AngleDegrees, 12);
        Assert.Equal(2.026, enemy.Distance, 3);
        Assert.Equal(23, enemy.Damage);
        Assert.Empty(battle.Terrain.Craters);
    }

    [Fact]
    public void Layered_wind_keeps_the_same_base_wind_sequence()
    {
        var uniform = new Battle(BattleConfig.Default);
        var layered = new Battle(BattleConfig.Default with
        {
            Weather = new WeatherSettings(Modul8.FitMethod.Lagrange, 5, 1.0),
        });
        Assert.Equal(uniform.Wind, layered.Wind);
        Assert.NotNull(layered.Weather);
        Assert.False(layered.TrueModel.IsUniform);
        var shot = layered.FirePlayer(30.2, 65);
        Assert.True(shot.Reference.Landed);
        Assert.InRange(shot.ErrorVsReference, 0, 0.01);
    }

    [Fact]
    public void Monte_carlo_craters_deform_the_terrain_and_scale_the_damage()
    {
        var battle = new Battle(BattleConfig.Default with { CraterSamples = 1000 });
        var shot = battle.FirePlayer(30.2, 65);
        Assert.NotNull(shot.Crater);
        Assert.Single(battle.Terrain.Craters);
        Assert.Equal(1000, shot.Crater!.Estimate.Samples);
        Assert.Equal((int)Math.Round(shot.BaseDamage * shot.Crater.Multiplier), shot.Damage);
        Assert.True(battle.Terrain.Height(shot.Numeric.ImpactX) < Arena.Ground(shot.Numeric.ImpactX));
    }

    [Fact]
    public void Every_shot_records_the_error_against_the_closed_form()
    {
        var battle = new Battle(BattleConfig.Default);
        var shot = battle.FirePlayer(40, 60);
        Assert.True(shot.Reference.Landed);
        Assert.InRange(shot.ErrorVsReference, 0, 0.05);
    }
}
