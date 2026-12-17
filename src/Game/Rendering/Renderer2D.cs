using System.Numerics;
using BallisticDuel.Numerik.Modul3;
using BallisticDuel.Numerik.Modul7;
using BallisticDuel.Numerik.Simulation;
using Raylib_cs;
using static Raylib_cs.Raylib;

namespace BallisticDuel.Game.Rendering;

public sealed class Renderer2D : IBattleRenderer
{
    public const int Width = 1280;
    public const int Height = 720;
    private const float Scale = 3.0f;
    private const float OriginX = 40f;
    private const float OriginY = 690f;

    private static readonly Color SkyTop = new(14, 22, 38, 255);
    private static readonly Color SkyBottom = new(38, 70, 92, 255);
    private static readonly Color Soil = new(74, 58, 44, 255);
    private static readonly Color Grass = new(96, 150, 92, 255);
    private static readonly Color Ink = new(236, 242, 236, 255);
    private static readonly Color Muted = new(160, 182, 190, 255);
    private static readonly Color Mint = new(124, 240, 186, 255);
    private static readonly Color Coral = new(255, 128, 110, 255);
    private static readonly Color Gold = new(255, 198, 112, 255);
    private static readonly Color Panel = new(10, 18, 30, 215);
    private static readonly Color Edge = new(60, 92, 110, 255);

    public void Draw(GameView view)
    {
        DrawSky();
        DrawTerrain();
        if (view.Screen == Screen.Menu)
        {
            DrawMenu(view.Settings);
            return;
        }

        var battle = view.Battle!;
        DrawTank(Arena.PlayerX, view.Angle, +1, Mint);
        DrawTank(Arena.EnemyX, view.LastEnemyShot?.AngleDegrees ?? 30, -1, Coral);
        DrawHeader(view, battle);

        if (view.Screen == Screen.PlayerAim && view.Preview is not null)
        {
            DrawPreview(view.Preview, battle.Config.StepSize);
        }

        if (view.CurrentShot is { } shot)
        {
            if (view.ShowReference)
            {
                DrawPath(shot.Reference.Path, new Color(255, 255, 255, 110), 1.5f, int.MaxValue);
            }

            var color = shot.Shooter == Side.Player ? Mint : Coral;
            var visible = (int)Math.Ceiling(view.FlightTime / battle.Config.StepSize) + 1;
            DrawPath(shot.Numeric.Path, color, 2.5f, visible);
            if (view.ProjectilePosition() is { } p && view.FlightTime < shot.Numeric.ImpactTime)
            {
                DrawCircleV(ToScreen(p.X, p.Y), 5, Gold);
            }
            else
            {
                DrawBlast(shot);
            }
        }

        DrawShotPanel(view.LastPlayerShot, battle.Config.Method, 20, 128, "Tembakan pemain", Mint);
        DrawShotPanel(view.LastEnemyShot, battle.Config.Method, 650, 128, "Tembakan AI", Coral);

        if (view.Screen == Screen.Result)
        {
            DrawResult(battle);
        }
    }

    private static Vector2 ToScreen(double x, double y) =>
        new(OriginX + (float)x * Scale, OriginY - (float)y * Scale);

    private static void DrawSky() =>
        DrawRectangleGradientV(0, 0, Width, Height, SkyTop, SkyBottom);

    private static void DrawTerrain()
    {
        for (var px = 0; px < Width; px++)
        {
            var x = (px - OriginX) / Scale;
            var top = ToScreen(x, Arena.Ground(Math.Clamp(x, 0, Arena.Width))).Y;
            DrawLine(px, (int)top, px, Height, Soil);
            DrawLine(px, (int)top, px, (int)top + 4, Grass);
        }
    }

    private static void DrawTank(double x, double angle, int direction, Color color)
    {
        var baseY = Arena.Ground(x);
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

    private static void DrawPreview(TrajectoryResult preview, double stepSize)
    {
        const double seconds = 1.2;
        var count = Math.Min(preview.Path.Count, (int)(seconds / stepSize) + 1);
        for (var i = 0; i < count; i++)
        {
            DrawCircleV(ToScreen(preview.Path[i].X, preview.Path[i].Y), 2.5f, new Color(255, 255, 255, 190));
        }
    }

    private static void DrawBlast(ShotReport shot)
    {
        if (!shot.Numeric.Landed)
        {
            return;
        }

        var center = ToScreen(shot.Numeric.ImpactX, shot.Numeric.ImpactY);
        DrawCircleLinesV(center, (float)Arena.BlastRadius * Scale, Gold);
        DrawCircleV(center, 4, Gold);
        if (shot.Reference.Landed)
        {
            var reference = ToScreen(shot.Reference.ImpactX, shot.Reference.ImpactY);
            DrawLineEx(reference + new Vector2(-6, -6), reference + new Vector2(6, 6), 2, Ink);
            DrawLineEx(reference + new Vector2(-6, 6), reference + new Vector2(6, -6), 2, Ink);
        }
    }

    private static void DrawHeader(GameView view, Battle battle)
    {
        DrawText("BALLISTIC DUEL", 20, 14, 26, Ink);
        var s = view.Settings;
        DrawText($"Integrator {GameSettings.MethodName(s.Method)}   h {GameSettings.Number(s.StepSize)} s   |   " +
                 $"AI {AimName(s.AimMethod)}   tol {GameSettings.Number(s.Tolerance)} m   budget {s.Budget}   |   seed {s.Seed}",
            20, 46, 18, Muted);
        DrawHp("Pemain", battle.PlayerHp, 20, 76, Mint);
        DrawHp("AI", battle.EnemyHp, Width - 240, 76, Coral);

        var wind = battle.Wind;
        var arrow = wind >= 0 ? "->" : "<-";
        var label = $"Giliran {battle.Turn}   Angin {GameSettings.Number(wind, "+0.0;-0.0;0.0")} m/s {arrow}";
        DrawText(label, Width / 2 - MeasureText(label, 22) / 2, 18, 22, Gold);

        if (view.Screen == Screen.PlayerAim)
        {
            var aim = $"Sudut {GameSettings.Number(view.Angle, "0.0")} deg   Daya {GameSettings.Number(view.Power, "0.0")} m/s";
            DrawText(aim, Width / 2 - MeasureText(aim, 22) / 2, 80, 22, Mint);
            const string help = "Kiri/Kanan sudut   Atas/Bawah daya   Spasi tembak   G jalur analitik   R menu";
            DrawText(help, Width / 2 - MeasureText(help, 16) / 2, 108, 16, Muted);
        }
    }

    private static void DrawHp(string name, int hp, int x, int y, Color color)
    {
        DrawText($"{name} {hp}/{Arena.MaxHp}", x, y, 18, Ink);
        DrawRectangle(x, y + 24, 220, 10, Edge);
        DrawRectangle(x, y + 24, (int)(220.0 * hp / Arena.MaxHp), 10, color);
    }

    private static void DrawShotPanel(ShotReport? shot, IntegrationMethod method, int x, int y, string title, Color color)
    {
        DrawRectangle(x, y, 610, 120, Panel);
        DrawRectangleLines(x, y, 610, 120, Edge);
        DrawText(title, x + 12, y + 10, 20, color);
        if (shot is null)
        {
            DrawText("Belum ada tembakan.", x + 12, y + 40, 18, Muted);
            return;
        }

        var n = GameSettings.Number;
        DrawText($"Sudut {n(shot.AngleDegrees, "0.000")} deg   Daya {n(shot.Power, "0.0")} m/s   Angin {n(shot.Wind, "+0.0;-0.0;0.0")} m/s",
            x + 12, y + 36, 17, Ink);
        DrawText($"Jatuh x {n(shot.Numeric.ImpactX, "0.000")} m   Analitik {n(shot.Reference.ImpactX, "0.000")} m   Galat {n(shot.ErrorVsReference, "0.0000")} m",
            x + 12, y + 58, 17, Ink);
        var evals = shot.Numeric.Steps * Integrator.EvaluationsPerStep(method);
        DrawText($"Langkah {shot.Numeric.Steps}   Evaluasi f {evals}   Jarak ke target {n(shot.Distance, "0.00")} m   Damage {shot.Damage}",
            x + 12, y + 80, 17, Ink);
        if (shot.Aim is { } aim)
        {
            var status = aim.Root.Converged ? "konvergen" : "batas iterasi";
            DrawText($"{aim.Root.Iterations} iterasi, {aim.Root.Evaluations} simulasi, sisa f {n(aim.PredictedMiss, "0.000")} m ({status})",
                x + 12, y + 100, 16, Gold);
        }
    }

    private static void DrawResult(Battle battle)
    {
        DrawRectangle(390, 220, 500, 150, Panel);
        DrawRectangleLines(390, 220, 500, 150, Gold);
        var title = battle.Winner == Side.Player ? "Pemain menang" : "AI menang";
        DrawText(title, 640 - MeasureText(title, 40) / 2, 250, 40, Gold);
        const string hint = "Enter atau R untuk kembali ke menu";
        DrawText(hint, 640 - MeasureText(hint, 20) / 2, 320, 20, Ink);
    }

    private static void DrawMenu(GameSettings s)
    {
        DrawRectangle(240, 90, 800, 470, Panel);
        DrawRectangleLines(240, 90, 800, 470, Edge);
        DrawText("BALLISTIC DUEL", 280, 120, 44, Ink);
        DrawText("Artileri bergiliran dengan Euler/RK4 dan AI pencari akar", 280, 172, 20, Muted);
        var rows = new (string Key, string Label, string Value)[]
        {
            ("1", "Integrator lintasan (Modul 7)", GameSettings.MethodName(s.Method)),
            ("2", "Ukuran langkah h", $"{GameSettings.Number(s.StepSize)} s"),
            ("3", "Metode bidik AI (Modul 3)", AimName(s.AimMethod)),
            ("4", "Toleransi AI", $"{GameSettings.Number(s.Tolerance)} m"),
            ("5", "Batas iterasi AI", s.Budget.ToString()),
            ("6", "Seed angin", s.Seed.ToString()),
        };
        for (var i = 0; i < rows.Length; i++)
        {
            var y = 225 + i * 42;
            DrawText(rows[i].Key, 290, y, 24, Gold);
            DrawText(rows[i].Label, 330, y, 24, Ink);
            DrawText(rows[i].Value, 760, y, 24, Mint);
        }

        DrawText("Tekan angka untuk mengganti nilai. Enter untuk mulai, Esc untuk keluar.", 280, 500, 20, Muted);
    }

    private static string AimName(RootMethod method) => method == RootMethod.Bisection ? "Bagi dua" : "Secant";
}
