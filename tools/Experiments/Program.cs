using System.Globalization;
using BallisticDuel.Numerik.Modul3;
using BallisticDuel.Numerik.Modul7;
using BallisticDuel.Numerik.Simulation;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var section = args.Length > 0 ? args[0] : "all";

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
