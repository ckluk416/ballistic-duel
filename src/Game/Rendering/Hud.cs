using BallisticDuel.Numerik.Modul7;
using BallisticDuel.Numerik.Simulation;
using Raylib_cs;
using static Raylib_cs.Raylib;

namespace BallisticDuel.Game.Rendering;

public static class Hud
{
    public const int Width = 1280;
    public const int Height = 720;

    public static readonly Color SkyTop = new(14, 22, 38, 255);
    public static readonly Color SkyBottom = new(38, 70, 92, 255);
    public static readonly Color Soil = new(74, 58, 44, 255);
    public static readonly Color Grass = new(96, 150, 92, 255);
    public static readonly Color Ink = new(236, 242, 236, 255);
    public static readonly Color Muted = new(160, 182, 190, 255);
    public static readonly Color Mint = new(124, 240, 186, 255);
    public static readonly Color Coral = new(255, 128, 110, 255);
    public static readonly Color Gold = new(255, 198, 112, 255);
    public static readonly Color Panel = new(10, 18, 30, 215);
    public static readonly Color Edge = new(60, 92, 110, 255);

    public static void Draw(GameView view)
    {
        if (view.Screen == Screen.Menu)
        {
            DrawMenu(view.Settings);
            return;
        }

        var battle = view.Battle!;
        DrawHeader(view, battle);
        DrawShotPanel(view.LastPlayerShot, view.IsInFlight(view.LastPlayerShot), battle.Config.Method, 20, 128, "Tembakan pemain", Mint);
        DrawShotPanel(view.LastEnemyShot, view.IsInFlight(view.LastEnemyShot), battle.Config.Method, 650, 128, "Tembakan AI", Coral);
        var shownWeather = view.CurrentShot is null ? battle.Weather : view.CurrentShot.Weather;
        if (shownWeather is { } weather)
        {
            DrawWindGauge(weather, 1070, 296);
        }

        var latest = view.CurrentShot ?? view.LastEnemyShot ?? view.LastPlayerShot;
        if (latest?.Crater is { } crater && !view.ShellInFlight)
        {
            DrawCraterInset(view, crater, shownWeather is null ? 1070 : 870, 296);
        }

        if (view.Screen == Screen.Result)
        {
            DrawResult(battle);
        }
    }

    private static void DrawHeader(GameView view, Battle battle)
    {
        Typeface.Draw("BALLISTIC DUEL", 20, 12, 28, Ink, true);
        var s = view.Settings;
        var line = $"Integrator {GameSettings.MethodName(s.Method)}   h {GameSettings.Number(s.StepSize)} s   |   " +
                   $"AI {GameSettings.AimName(s.AimMethod)}   tol {GameSettings.Number(s.Tolerance)} m   budget {s.Budget}   |   seed {s.Seed}";
        if (s.Layered)
        {
            line += $"   |   angin {GameSettings.FitName(s.Fit)}, {s.Stations} stasiun, derau {GameSettings.Number(s.Noise)}";
        }

        if (s.CraterSamples > 0)
        {
            line += $"   |   MC N={s.CraterSamples}";
        }

        Typeface.Draw(line, 20, 46, 17, Muted);
        DrawHp("Pemain", view.VisibleHp(Side.Player), 20, 76, Mint);
        DrawHp("AI", view.VisibleHp(Side.Enemy), Width - 240, 76, Coral);

        var turn = view.CurrentShot?.Turn ?? battle.Turn;
        var wind = view.CurrentShot?.Wind ?? battle.Wind;
        var arrow = wind >= 0 ? "->" : "<-";
        var label = battle.Weather is null
            ? $"Giliran {turn}   Angin {GameSettings.Number(wind, "+0.0;-0.0;0.0")} m/s {arrow}"
            : $"Giliran {turn}   Angin berlapis (dasar {GameSettings.Number(wind, "+0.0;-0.0;0.0")} m/s)";
        Typeface.Draw(label, Width / 2 - Typeface.Measure(label, 22) / 2, 18, 22, Gold);

        if (view.Screen == Screen.PlayerAim)
        {
            var aim = $"Sudut {GameSettings.Number(view.Angle, "0.0")}°   Daya {GameSettings.Number(view.Power, "0.0")} m/s";
            Typeface.Draw(aim, Width / 2 - Typeface.Measure(aim, 22) / 2, 80, 22, Mint);
            const string help = "Kiri/Kanan sudut   Atas/Bawah daya   Spasi tembak   G jalur acuan   V 2D/3D   R menu";
            Typeface.Draw(help, Width / 2 - Typeface.Measure(help, 16) / 2, 108, 16, Muted);
        }
    }

    private static void DrawHp(string name, int hp, int x, int y, Color color)
    {
        Typeface.Draw($"{name} {hp}/{Arena.MaxHp}", x, y, 18, Ink);
        DrawRectangle(x, y + 24, 220, 10, Edge);
        DrawRectangle(x, y + 24, (int)(220.0 * hp / Arena.MaxHp), 10, color);
    }

    private static void DrawShotPanel(ShotReport? shot, bool inFlight, IntegrationMethod method, int x, int y, string title, Color color)
    {
        DrawRectangle(x, y, 610, 150, Panel);
        DrawRectangleLines(x, y, 610, 150, Edge);
        Typeface.Draw(title, x + 12, y + 8, 22, color, true);
        if (shot is null)
        {
            Typeface.Draw("Belum ada tembakan.", x + 12, y + 40, 18, Muted);
            return;
        }

        var n = GameSettings.Number;
        var reference = shot.Weather is null ? "Analitik" : "Acuan RK4 h=0,001";
        Typeface.Draw($"Sudut {n(shot.AngleDegrees, "0.000")}°   Daya {n(shot.Power, "0.0")} m/s   Angin dasar {n(shot.Wind, "+0.0;-0.0;0.0")} m/s",
            x + 12, y + 36, 18, Ink);
        if (inFlight)
        {
            Typeface.Draw("Peluru masih di udara.", x + 12, y + 58, 18, Muted);
            return;
        }

        Typeface.Draw($"Jatuh x {n(shot.Numeric.ImpactX, "0.000")} m   {reference} {n(shot.Reference.ImpactX, "0.000")} m   Galat {n(shot.ErrorVsReference, "0.0000")} m",
            x + 12, y + 58, 18, Ink);
        var evals = shot.Numeric.Steps * Integrator.EvaluationsPerStep(method);
        Typeface.Draw($"Langkah {shot.Numeric.Steps}   Evaluasi f {evals}   Jarak ke target {n(shot.Distance, "0.00")} m   Damage {shot.Damage}",
            x + 12, y + 80, 18, Ink);
        var line = y + 102;
        if (shot.Aim is { } aim)
        {
            var status = aim.Root.Converged ? "konvergen" : "batas iterasi";
            Typeface.Draw($"Bidik: {aim.Root.Iterations} iterasi, {aim.Root.Evaluations} simulasi, sisa f {n(aim.PredictedMiss, "0.000")} m ({status})",
                x + 12, line, 17, Gold);
            line += 22;
        }

        if (shot.Crater is { } crater)
        {
            Typeface.Draw($"Kawah MC N={crater.Estimate.Samples}: luas {n(crater.Estimate.Area, "0.00")} m² (acuan {n(crater.ReferenceArea, "0.00")}), " +
                     $"terkubur {n(crater.Estimate.Fraction, "0.000")}, damage ×{n(crater.Multiplier, "0.00")}",
                x + 12, line, 17, Mint);
        }
    }

    private static void DrawCraterInset(GameView view, CraterReport crater, int x, int y)
    {
        const int size = 190;
        DrawRectangle(x, y, size, size + 56, Panel);
        DrawRectangleLines(x, y, size, size + 56, Edge);
        Typeface.Draw($"Sampel MC kawah (N={crater.Estimate.Samples})", x + 8, y + 8, 14, Ink);
        var r = crater.Crater.Radius;
        var left = x + 15;
        var top = y + 30;
        const float plot = size - 30;

        float Px(double wx) => (float)(left + (wx - crater.Crater.X + r) / (2 * r) * plot);
        float Py(double wy) => (float)(top + (crater.Crater.Y + r - wy) / (2 * r) * plot);

        DrawRectangleLines(left, top, (int)plot, (int)plot, Edge);
        foreach (var sample in crater.Estimate.Points.Take(3000))
        {
            var inside = (sample.X - crater.Crater.X) * (sample.X - crater.Crater.X) +
                         (sample.Y - crater.Crater.Y) * (sample.Y - crater.Crater.Y) <= r * r;
            var tone = sample.Buried ? Mint : inside ? Coral : new Color(160, 182, 190, 110);
            DrawCircleV(new(Px(sample.X), Py(sample.Y)), crater.Estimate.Samples > 1000 ? 1f : 2f, tone);
        }

        var visible = view.Battle!.Terrain.Craters.TakeWhile(c => c != crater.Crater).Count();
        for (var i = 1; i <= 60; i++)
        {
            var x0 = crater.Crater.X - r + 2 * r * (i - 1) / 60;
            var x1 = crater.Crater.X - r + 2 * r * i / 60;
            var g0 = Math.Clamp(view.Battle.Terrain.Height(x0, visible), crater.Crater.Y - r, crater.Crater.Y + r);
            var g1 = Math.Clamp(view.Battle.Terrain.Height(x1, visible), crater.Crater.Y - r, crater.Crater.Y + r);
            DrawLineEx(new(Px(x0), Py(g0)), new(Px(x1), Py(g1)), 2f, Grass);
        }

        DrawCircleLinesV(new(Px(crater.Crater.X), Py(crater.Crater.Y)), plot / 2, Gold);
        var n = GameSettings.Number;
        Typeface.Draw($"Luas {n(crater.Estimate.Area, "0.00")} m², acuan {n(crater.ReferenceArea, "0.00")}", x + 8, y + size + 4, 13, Ink);
        Typeface.Draw($"Galat {n(crater.AreaError, "0.00")} m², damage ×{n(crater.Multiplier, "0.00")}", x + 8, y + size + 22, 13, Mint);
    }

    private static void DrawWindGauge(Weather weather, int x, int y)
    {
        const int w = 190;
        const int h = 246;
        const double span = 12.0;
        DrawRectangle(x, y, w, h, Panel);
        DrawRectangleLines(x, y, w, h, Edge);
        Typeface.Draw("Profil angin (m/s)", x + 10, y + 8, 16, Ink);
        var left = x + 46;
        var right = x + w - 12;
        var top = y + 36;
        var bottom = y + h - 58;

        float Px(double wind) => (float)(left + (Math.Clamp(wind, -span, span) + span) / (2 * span) * (right - left));
        float Py(double height) => (float)(bottom - (height - Weather.LowHeight) / (Weather.HighHeight - Weather.LowHeight) * (bottom - top));

        DrawLine((int)Px(0), top, (int)Px(0), bottom, Edge);
        DrawLine(left, bottom, right, bottom, Edge);
        Typeface.Draw("-12", left - 8, bottom + 4, 12, Muted);
        Typeface.Draw("0", (int)Px(0) - 3, bottom + 4, 12, Muted);
        Typeface.Draw("12", right - 12, bottom + 4, 12, Muted);
        Typeface.Draw("120 m", x + 8, top - 6, 12, Muted);
        Typeface.Draw("20 m", x + 8, bottom - 6, 12, Muted);
        const int steps = 60;
        for (var i = 1; i <= steps; i++)
        {
            var y0 = Weather.LowHeight + (Weather.HighHeight - Weather.LowHeight) * (i - 1) / steps;
            var y1 = Weather.LowHeight + (Weather.HighHeight - Weather.LowHeight) * i / steps;
            DrawLineEx(new(Px(weather.True(y0)), Py(y0)), new(Px(weather.True(y1)), Py(y1)), 1.5f, new Color(255, 255, 255, 140));
            DrawLineEx(new(Px(weather.Estimate(y0)), Py(y0)), new(Px(weather.Estimate(y1)), Py(y1)), 2.5f, Gold);
        }

        for (var i = 0; i < weather.Heights.Count; i++)
        {
            DrawCircleV(new(Px(weather.Readings[i]), Py(weather.Heights[i])), 4, Mint);
        }

        Typeface.Draw(GameSettings.FitName(weather.Settings.Method), x + 10, y + h - 36, 14, Gold);
        Typeface.Draw($"{weather.Heights.Count} stasiun   RMSE {GameSettings.Number(weather.Rmse, "0.00")} m/s", x + 10, y + h - 18, 13, Ink);
    }

    private static void DrawResult(Battle battle)
    {
        DrawRectangle(390, 300, 500, 150, Panel);
        DrawRectangleLines(390, 300, 500, 150, Gold);
        var title = battle.Winner == Side.Player ? "Pemain menang" : "AI menang";
        Typeface.Draw(title, 640 - Typeface.Measure(title, 40, true) / 2, 330, 40, Gold, true);
        const string hint = "Enter atau R untuk kembali ke menu";
        Typeface.Draw(hint, 640 - Typeface.Measure(hint, 20) / 2, 400, 20, Ink);
    }

    private static void DrawMenu(GameSettings s)
    {
        DrawRectangle(220, 30, 840, 640, Panel);
        DrawRectangleLines(220, 30, 840, 640, Edge);
        Typeface.Draw("BALLISTIC DUEL", 260, 48, 48, Ink, true);
        Typeface.Draw("Artileri bergiliran dengan metode numerik", 260, 104, 20, Muted);
        var rows = new (string Key, string Label, string Value)[]
        {
            ("1", "Integrator lintasan (Modul 7)", GameSettings.MethodName(s.Method)),
            ("2", "Ukuran langkah h", $"{GameSettings.Number(s.StepSize)} s"),
            ("3", "Metode bidik AI (Modul 3)", GameSettings.AimName(s.AimMethod)),
            ("4", "Toleransi AI", $"{GameSettings.Number(s.Tolerance)} m"),
            ("5", "Batas iterasi AI", s.Budget.ToString()),
            ("6", "Seed angin", s.Seed.ToString()),
            ("7", "Profil angin", s.Layered ? "Berlapis" : "Seragam"),
            ("8", "Estimasi angin (Modul 8)", GameSettings.FitName(s.Fit)),
            ("9", "Jumlah stasiun", s.Stations.ToString()),
            ("0", "Derau sensor", $"{GameSettings.Number(s.Noise)} m/s"),
            ("M", "Kawah Monte Carlo (Modul 9)", s.CraterSamples == 0 ? "Mati" : $"N = {s.CraterSamples}"),
            ("V", "Tampilan", s.View3D ? "3D" : "2D"),
        };
        for (var i = 0; i < rows.Length; i++)
        {
            var y = 150 + i * 38;
            var dimmed = (i is 7 or 8 or 9) && !s.Layered;
            Typeface.Draw(rows[i].Key, 270, y, 22, Gold);
            Typeface.Draw(rows[i].Label, 310, y, 22, dimmed ? Muted : Ink);
            Typeface.Draw(rows[i].Value, 760, y, 22, dimmed ? Muted : Mint);
        }

        Typeface.Draw("Tekan tombol untuk mengganti nilai. Enter untuk mulai, Esc untuk keluar.", 260, 620, 18, Muted);
    }
}
