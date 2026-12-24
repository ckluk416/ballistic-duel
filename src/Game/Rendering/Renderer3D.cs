using System.Numerics;
using BallisticDuel.Numerik.Modul7;
using BallisticDuel.Numerik.Simulation;
using Raylib_cs;
using static Raylib_cs.Raylib;

namespace BallisticDuel.Game.Rendering;

public sealed class Renderer3D : IBattleRenderer
{
    private const float Depth = 30f;
    private const float Step = 2f;
    private static readonly Vector3 Light = Vector3.Normalize(new Vector3(-0.35f, 0.85f, 0.4f));

    private float _focusX;

    public void Draw(GameView view)
    {
        DrawRectangleGradientV(0, 0, Hud.Width, Hud.Height, Hud.SkyTop, Hud.SkyBottom);
        var camera = CameraFor(view);
        BeginMode3D(camera);
        Rlgl.DisableBackfaceCulling();
        DrawTerrain(view);
        if (view.Screen != Screen.Menu)
        {
            DrawWorld(view);
        }

        Rlgl.EnableBackfaceCulling();
        EndMode3D();
        Hud.Draw(view);
    }

    private static Vector3 World(double x, double y, double z = 0) => new((float)(x - Arena.Width / 2), (float)y, (float)z);

    private Camera3D CameraFor(GameView view)
    {
        var target = 0f;
        if (view.ShellInFlight && view.ProjectilePosition() is { } p)
        {
            target = (float)(p.X - Arena.Width / 2) * 0.45f;
        }

        _focusX += (target - _focusX) * 0.08f;
        var focus = new Vector3(_focusX, 104, 0);
        var position = new Vector3(_focusX * 0.5f - 25, 112, 225);
        return new Camera3D(position, focus, Vector3.UnitY, 55f, CameraProjection.Perspective);
    }

    private static Color Shade(Color color, float brightness) =>
        new((byte)Math.Clamp(color.R * brightness, 0, 255), (byte)Math.Clamp(color.G * brightness, 0, 255),
            (byte)Math.Clamp(color.B * brightness, 0, 255), color.A);

    private static void DrawTerrain(GameView view)
    {
        for (var x0 = 0f; x0 < Arena.Width; x0 += Step)
        {
            var x1 = x0 + Step;
            var h0 = (float)view.Ground(x0);
            var h1 = (float)view.Ground(x1);
            var normal = Vector3.Normalize(new Vector3(-(h1 - h0) / Step, 1, 0));
            var top = Shade(Hud.Grass, 0.45f + 0.65f * Math.Max(0, Vector3.Dot(normal, Light)));
            var a = World(x0, h0, -Depth);
            var b = World(x1, h1, -Depth);
            var c = World(x1, h1, Depth);
            var d = World(x0, h0, Depth);
            DrawTriangle3D(a, c, b, top);
            DrawTriangle3D(a, d, c, top);
            var e = World(x0, 0, Depth);
            var f = World(x1, 0, Depth);
            DrawTriangle3D(e, f, c, Hud.Soil);
            DrawTriangle3D(e, c, d, Hud.Soil);
        }
    }

    private static void DrawWorld(GameView view)
    {
        var battle = view.Battle!;
        DrawTank(view, Arena.PlayerX, view.Angle, +1, Hud.Mint);
        DrawTank(view, Arena.EnemyX, view.LastEnemyShot?.AngleDegrees ?? 30, -1, Hud.Coral);
        if ((view.CurrentShot is { } shown ? shown.Weather : battle.Weather) is { } weather)
        {
            DrawWindStations(weather);
        }

        if (view.Screen == Screen.PlayerAim && view.Preview is not null)
        {
            var count = Math.Min(view.Preview.Path.Count, (int)(1.2 / battle.Config.StepSize) + 1);
            for (var i = 0; i < count; i++)
            {
                DrawSphere(World(view.Preview.Path[i].X, view.Preview.Path[i].Y), 0.6f, new Color(255, 255, 255, 200));
            }
        }

        if (view.CurrentShot is not { } shot)
        {
            return;
        }

        if (view.ShowReference)
        {
            DrawPath(shot.Reference.Path, new Color(255, 255, 255, 150), 0f, int.MaxValue);
        }

        var visible = (int)Math.Ceiling(view.FlightTime / battle.Config.StepSize) + 1;
        DrawPath(shot.Numeric.Path, shot.Shooter == Side.Player ? Hud.Mint : Hud.Coral, 0.45f, visible);
        if (view.ShellInFlight && view.ProjectilePosition() is { } p)
        {
            DrawSphere(World(p.X, p.Y), 1.6f, Hud.Gold);
        }
        else if (shot.Numeric.Landed)
        {
            DrawBlast(shot);
        }
    }

    private static void DrawTank(GameView view, double x, double angle, int direction, Color color)
    {
        var ground = view.Ground(x);
        DrawCube(World(x, ground + 1.6), 12f, 3.2f, 8f, Shade(color, 0.8f));
        DrawCubeWires(World(x, ground + 1.6), 12f, 3.2f, 8f, Shade(color, 0.5f));
        DrawSphere(World(x, ground + 3.4), 2.7f, color);
        var radians = angle * Math.PI / 180;
        var start = World(x, ground + Arena.MuzzleHeight + 0.6);
        var end = World(x + direction * 6 * Math.Cos(radians), ground + Arena.MuzzleHeight + 0.6 + 6 * Math.Sin(radians));
        DrawCylinderEx(start, end, 0.55f, 0.45f, 8, color);
    }

    private static void DrawPath(IReadOnlyList<State> path, Color color, float radius, int count)
    {
        var last = Math.Min(count, path.Count);
        for (var i = 1; i < last; i++)
        {
            var a = World(path[i - 1].X, path[i - 1].Y);
            var b = World(path[i].X, path[i].Y);
            if (radius > 0)
            {
                DrawCylinderEx(a, b, radius, radius, 6, color);
            }
            else
            {
                DrawLine3D(a, b, color);
            }
        }
    }

    private static void DrawBlast(ShotReport shot)
    {
        var center = World(shot.Numeric.ImpactX, shot.Numeric.ImpactY);
        DrawSphereWires(center, (float)Arena.BlastRadius, 8, 12, new Color(255, 198, 112, 140));
        if (shot.Crater is { } crater)
        {
            foreach (var sample in crater.Estimate.Points.Take(1500))
            {
                var tone = sample.Buried ? Hud.Mint : new Color(255, 128, 110, 120);
                DrawCube(World(sample.X, sample.Y, 0), 0.25f, 0.25f, 0.25f, tone);
            }
        }

        if (shot.Reference.Landed)
        {
            var reference = World(shot.Reference.ImpactX, shot.Reference.ImpactY + 0.5);
            DrawCylinderEx(reference, reference + new Vector3(0, 8, 0), 0.25f, 0.25f, 6, Hud.Ink);
        }
    }

    private static void DrawWindStations(Weather weather)
    {
        const double mastX = 120;
        var baseY = Arena.Ground(mastX);
        DrawCylinderEx(World(mastX, baseY, -Depth + 2), World(mastX, Weather.HighHeight, -Depth + 2), 0.4f, 0.4f, 6, Hud.Muted);
        for (var i = 0; i < weather.Heights.Count; i++)
        {
            var h = weather.Heights[i];
            if (h < baseY)
            {
                continue;
            }

            var reading = weather.Readings[i];
            var origin = World(mastX, h, -Depth + 2);
            var tip = origin + new Vector3((float)(reading * 2.5), 0, 0);
            DrawCylinderEx(origin, tip, 0.35f, 0.35f, 6, Hud.Mint);
            DrawSphere(tip, 0.9f, Hud.Mint);
        }
    }
}
