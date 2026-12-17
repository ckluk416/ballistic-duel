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
    public void Every_shot_records_the_error_against_the_closed_form()
    {
        var battle = new Battle(BattleConfig.Default);
        var shot = battle.FirePlayer(40, 60);
        Assert.True(shot.Reference.Landed);
        Assert.InRange(shot.ErrorVsReference, 0, 0.05);
    }
}
