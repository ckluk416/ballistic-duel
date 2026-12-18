using System.Globalization;
using BallisticDuel.Numerik.Modul3;
using BallisticDuel.Numerik.Modul7;
using BallisticDuel.Numerik.Modul8;
using BallisticDuel.Numerik.Modul9;
using BallisticDuel.Numerik.Simulation;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var section = args.Length > 0 ? args[0] : "all";

if (section is "all" or "modul8")
{
    Console.WriteLine("== Modul 8: wind stations, seed 42 turn 1, AI uses the fitted profile (RK4 h=0.05, secant tol 0.05)");
    var baseWind = new Battle(BattleConfig.Default).Wind;
    foreach (var noise in new[] { 0.0, 1.0, 3.0 })
    {
        foreach (var stations in new[] { 3, 5, 9 })
        {
            foreach (var fit in new[] { FitMethod.Lagrange, FitMethod.LinearRegression, FitMethod.QuadraticLeastSquares })
            {
                var weather = new Weather(42, 1, baseWind, new WeatherSettings(fit, stations, noise));
                var belief = Arena.Model(baseWind) with { WindProfile = weather.Estimate };
                var truth = Arena.Model(baseWind) with { WindProfile = weather.True };
                var aim = AimSolver.Solve(belief, Arena.EnemyX, Arena.EnemyPower, -1, Arena.PlayerX,
                    IntegrationMethod.RungeKutta4, 0.05, new AimSettings(RootMethod.Secant, 0.05, 30));
                var shot = Trajectory.Simulate(truth, Arena.Muzzle(Arena.EnemyX, Arena.EnemyPower, aim.AngleDegrees, -1),
                    0.05, IntegrationMethod.RungeKutta4, Arena.Ground, 0, Arena.Width);
                var miss = Math.Abs(shot.ImpactX - Arena.PlayerX);
                Console.WriteLine(
                    $"  noise={noise,-4} n={stations} {fit,-22} rmse={weather.Rmse,7:F4} m/s  angle={aim.AngleDegrees,8:F4}  miss={miss,7:F3} m  damage={Arena.Damage(miss)}");
            }
        }
    }

    var sample = new Weather(42, 1, baseWind, new WeatherSettings(FitMethod.Lagrange, 5, 1.0));
    Console.WriteLine($"  base wind {baseWind}, shear {sample.Shear}");
    Console.WriteLine("  stations (n=5, noise 1.0): " + string.Join("  ", sample.Heights.Zip(sample.Readings, (h, r) => $"{h:F0}m:{r:F4}")));
    Console.WriteLine("  truth at stations:         " + string.Join("  ", sample.Heights.Select(h => $"{h:F0}m:{sample.True(h):F4}")));
    foreach (var fit in new[] { FitMethod.LinearRegression, FitMethod.QuadraticLeastSquares })
    {
        var w = new Weather(42, 1, baseWind, new WeatherSettings(fit, 5, 1.0));
        Console.WriteLine($"  {fit} coefficients (u): " + string.Join(", ", w.Fit.Coefficients.Select(c => c.ToString("F5"))));
    }
}

if (section is "all" or "modul9")
{
    Console.WriteLine();
    Console.WriteLine("== Modul 9: buried area of a crater disc (r = 4 m)");
    foreach (var (label, cx) in new[] { ("slope x=150", 150.0), ("peak x=200", 200.0), ("valley x=128", 128.0) })
    {
        var cy = Arena.Ground(cx);
        var reference = BlastArea.ReferenceArea(cx, cy, Arena.CraterRadius, Arena.Ground);
        Console.WriteLine($"{label}: reference area {reference:F4} m2, fraction {reference / (Math.PI * 16):F4}");
        foreach (var n in new[] { 100, 1000, 10000 })
        {
            foreach (var seed in new[] { 42, 7, 91 })
            {
                var est = BlastArea.MonteCarlo(cx, cy, Arena.CraterRadius, Arena.Ground, n, new Random(seed));
                Console.WriteLine(
                    $"  N={n,-6} seed={seed,-3} buried={est.Buried,5}  area={est.Area,8:F4}  error={Math.Abs(est.Area - reference),7:F4}  fraction={est.Fraction:F4}  multiplier={Arena.CraterMultiplier(est.Fraction):F4}");
            }
        }
    }
}

if (section is "all" or "tuning")
{
    Console.WriteLine("== Tuning: enemy miss function at the bracket ends");
    foreach (var wind in new[] { -6.0, -3.0, 0.0, 3.0, 6.0 })
    {
        var f = AimSolver.MissFunction(Arena.Model(wind), Arena.EnemyX, Arena.EnemyPower, -1, Arena.PlayerX,
            IntegrationMethod.RungeKutta4, 0.01);
        Console.WriteLine($"wind {wind,5:F1}  f(10)={f(10),8:F2}  f(45)={f(45),8:F2}  f(60)={f(60),8:F2}");
    }
}

if (section is "all" or "modul7")
{
    Console.WriteLine();
    Console.WriteLine("== Modul 7: one shot, angle 45 deg, power 60 m/s, from the player position");
    foreach (var wind in new[] { 0.0, -4.0 })
    {
        var model = Arena.Model(wind);
        var start = Arena.Muzzle(Arena.PlayerX, 60, 45, +1);
        var reference = Analytic.Impact(model, start, Arena.Ground, 0, Arena.Width);
        Console.WriteLine($"wind {wind:F1}  analytic impact x = {reference.ImpactX:F4} m  t = {reference.ImpactTime:F4} s");
        foreach (var method in new[] { IntegrationMethod.Euler, IntegrationMethod.RungeKutta4 })
        {
            foreach (var h in new[] { 0.5, 0.2, 0.1, 0.05, 0.01 })
            {
                var shot = Trajectory.Simulate(model, start, h, method, Arena.Ground, 0, Arena.Width);
                var evals = shot.Steps * Integrator.EvaluationsPerStep(method);
                Console.WriteLine(
                    $"  {method,-12} h={h,-5} impact x={shot.ImpactX,10:F4}  error={Math.Abs(shot.ImpactX - reference.ImpactX),11:E3} m  steps={shot.Steps,5}  f-evals={evals,5}");
            }
        }
    }
}

if (section is "all" or "modul3")
{
    Console.WriteLine();
    Console.WriteLine("== Modul 3: enemy aim, seed 42 turn 1 wind, RK4 h=0.05, power 70 m/s");
    var battle = new Battle(BattleConfig.Default);
    var wind = battle.Wind;
    Console.WriteLine($"wind {wind:F1} m/s");
    foreach (var (method, tolerance, maxIterations) in new[]
             {
                 (RootMethod.Bisection, 0.5, 30), (RootMethod.Secant, 0.5, 30),
                 (RootMethod.Bisection, 0.05, 30), (RootMethod.Secant, 0.05, 30),
                 (RootMethod.Bisection, 0.5, 4), (RootMethod.Secant, 0.5, 4),
             })
    {
        var settings = new AimSettings(method, tolerance, maxIterations);
        var aim = AimSolver.Solve(Arena.Model(wind), Arena.EnemyX, Arena.EnemyPower, -1, Arena.PlayerX,
            IntegrationMethod.RungeKutta4, 0.05, settings);
        var shot = Trajectory.Simulate(Arena.Model(wind), Arena.Muzzle(Arena.EnemyX, Arena.EnemyPower, aim.AngleDegrees, -1),
            0.05, IntegrationMethod.RungeKutta4, Arena.Ground, 0, Arena.Width);
        var miss = Math.Abs(shot.ImpactX - Arena.PlayerX);
        Console.WriteLine(
            $"  {method,-9} tol={tolerance,-5} max={maxIterations,-3} angle={aim.AngleDegrees,9:F5}  iterations={aim.Root.Iterations,3}  evals={aim.Root.Evaluations,3}  converged={aim.Root.Converged,-5}  miss={miss,8:F3} m  damage={Arena.Damage(miss)}");
        foreach (var step in aim.Root.History)
        {
            Console.WriteLine($"      it {step.Iteration,2}: angle {step.X,10:F5}  f = {step.Fx,10:F4}");
        }
    }
}
