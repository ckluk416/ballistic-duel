using System.Numerics;
using BallisticDuel.Numerik.Modul7;
using BallisticDuel.Numerik.Simulation;
using Raylib_cs;
using static Raylib_cs.Raylib;

namespace BallisticDuel.Game.Rendering;

public sealed class Renderer2D : IBattleRenderer
{
    private const float Scale = 3.0f;
    private const float OriginX = 40f;
    private const float OriginY = 690f;

    public void Draw(GameView view)
    {
        DrawRectangleGradientV(0, 0, Hud.Width, Hud.Height, Hud.SkyTop, Hud.SkyBottom);
        DrawTerrain(view);
        if (view.Screen != Screen.Menu)
        {
            DrawWorld(view);
        }

        Hud.Draw(view);
    }

    private static Vector2 ToScreen(double x, double y) =>
        new(OriginX + (float)x * Scale, OriginY - (float)y * Scale);

    private static void DrawTerrain(GameView view)
    {
        for (var px = 0; px < Hud.Width; px++)
        {
            var x = (px - OriginX) / Scale;
            var top = ToScreen(x, view.Ground(x)).Y;
            DrawLine(px, (int)top, px, Hud.Height, Hud.Soil);
            DrawLine(px, (int)top, px, (int)top + 4, Hud.Grass);
        }
    }

    private static void DrawWorld(GameView view)
    {
        var battle = view.Battle!;
        DrawTank(view, Arena.PlayerX, view.Angle, +1, Hud.Mint);
        DrawTank(view, Arena.EnemyX, view.LastEnemyShot?.AngleDegrees ?? 30, -1, Hud.Coral);

        if (view.Screen == Screen.PlayerAim && view.Preview is not null)
        {
            const double seconds = 1.2;
            var count = Math.Min(view.Preview.Path.Count, (int)(seconds / battle.Config.StepSize) + 1);
            for (var i = 0; i < count; i++)
            {
                DrawCircleV(ToScreen(view.Preview.Path[i].X, view.Preview.Path[i].Y), 2.5f, new Color(255, 255, 255, 190));
            }
        }

        if (view.CurrentShot is not { } shot)
        {
            return;
        }

        if (view.ShowReference)
        {
            DrawPath(shot.Reference.Path, new Color(255, 255, 255, 110), 1.5f, int.MaxValue);
        }

        var color = shot.Shooter == Side.Player ? Hud.Mint : Hud.Coral;
        var visible = (int)Math.Ceiling(view.FlightTime / battle.Config.StepSize) + 1;
        DrawPath(shot.Numeric.Path, color, 2.5f, visible);
        if (view.ShellInFlight && view.ProjectilePosition() is { } p)
        {
            DrawCircleV(ToScreen(p.X, p.Y), 5, Hud.Gold);
        }
        else
        {
            DrawBlast(shot);
        }
    }

    private static void DrawTank(GameView view, double x, double angle, int direction, Color color)
    {
        var baseY = view.Ground(x);
        var body = ToScreen(x, baseY);
        DrawRectangle((int)body.X - 14, (int)body.Y - 10, 28, 10, color);
        DrawCircle((int)body.X, (int)body.Y - 10, 7, color);
        var radians = angle * Math.PI / 180;
        var tip = ToScreen(x + direction * 5 * Math.Cos(radians), baseY + Arena.MuzzleHeight + 5 * Math.Sin(radians));
        DrawLineEx(new Vector2(body.X, body.Y - 12), tip, 4, color);
    }

    private static void DrawPath(IReadOnlyList<State> path, Color color, float thickness, int count)
    {
        var last = Math.Min(count, path.Count);
        for (var i = 1; i < last; i++)
        {
            DrawLineEx(ToScreen(path[i - 1].X, path[i - 1].Y), ToScreen(path[i].X, path[i].Y), thickness, color);
        }
    }

    private static void DrawBlast(ShotReport shot)
    {
        if (!shot.Numeric.Landed)
        {
            return;
        }

        var center = ToScreen(shot.Numeric.ImpactX, shot.Numeric.ImpactY);
        if (shot.Crater is { } crater)
        {
            foreach (var sample in crater.Estimate.Points.Take(2000))
            {
                var inside = (sample.X - crater.Crater.X) * (sample.X - crater.Crater.X) +
                             (sample.Y - crater.Crater.Y) * (sample.Y - crater.Crater.Y) <= crater.Crater.Radius * crater.Crater.Radius;
                var tone = sample.Buried ? Hud.Mint : inside ? Hud.Coral : new Color(160, 182, 190, 90);
                DrawPixelV(ToScreen(sample.X, sample.Y), tone);
            }

            DrawCircleLinesV(center, (float)crater.Crater.Radius * Scale, Hud.Ink);
        }

        DrawCircleLinesV(center, (float)Arena.BlastRadius * Scale, Hud.Gold);
        DrawCircleV(center, 4, Hud.Gold);
        if (shot.Reference.Landed)
        {
            var reference = ToScreen(shot.Reference.ImpactX, shot.Reference.ImpactY);
            DrawLineEx(reference + new Vector2(-6, -6), reference + new Vector2(6, 6), 2, Hud.Ink);
            DrawLineEx(reference + new Vector2(-6, 6), reference + new Vector2(6, -6), 2, Hud.Ink);
        }
    }
}
