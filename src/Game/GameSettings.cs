using System.Globalization;
using BallisticDuel.Numerik.Modul3;
using BallisticDuel.Numerik.Modul7;
using BallisticDuel.Numerik.Simulation;

namespace BallisticDuel.Game;

public sealed class GameSettings
{
    public static readonly double[] StepSizes = [0.5, 0.2, 0.1, 0.05, 0.01];
    public static readonly double[] Tolerances = [0.5, 0.05];
    public static readonly int[] IterationBudgets = [2, 4, 8, 30];
    public static readonly int[] Seeds = [42, 7, 91];

    public IntegrationMethod Method { get; set; } = IntegrationMethod.RungeKutta4;

    public int StepIndex { get; set; } = 3;

    public RootMethod AimMethod { get; set; } = RootMethod.Bisection;

    public int ToleranceIndex { get; set; }

    public int BudgetIndex { get; set; } = 1;

    public int SeedIndex { get; set; }

    public double StepSize => StepSizes[StepIndex];

    public double Tolerance => Tolerances[ToleranceIndex];

    public int Budget => IterationBudgets[BudgetIndex];

    public int Seed => Seeds[SeedIndex];

    public BattleConfig ToConfig() =>
        new(Method, StepSize, new AimSettings(AimMethod, Tolerance, Budget), Seed);

    public static string MethodName(IntegrationMethod method) =>
        method == IntegrationMethod.Euler ? "Euler" : "RK4";

    public static string Number(double value, string format = "0.###") =>
        value.ToString(format, CultureInfo.InvariantCulture).Replace('.', ',');

    public static GameSettings FromArgs(string[] args)
    {
        var settings = new GameSettings();
        for (var i = 0; i < args.Length - 1; i++)
        {
            var value = args[i + 1];
            switch (args[i])
            {
                case "--method":
                    settings.Method = value.Equals("euler", StringComparison.OrdinalIgnoreCase)
                        ? IntegrationMethod.Euler
                        : IntegrationMethod.RungeKutta4;
                    break;
                case "--h":
                    settings.StepIndex = IndexOf(StepSizes, double.Parse(value, CultureInfo.InvariantCulture));
                    break;
                case "--aim":
                    settings.AimMethod = value.Equals("secant", StringComparison.OrdinalIgnoreCase)
                        ? RootMethod.Secant
                        : RootMethod.Bisection;
                    break;
                case "--tol":
                    settings.ToleranceIndex = IndexOf(Tolerances, double.Parse(value, CultureInfo.InvariantCulture));
                    break;
                case "--budget":
                    settings.BudgetIndex = Array.IndexOf(IterationBudgets, int.Parse(value, CultureInfo.InvariantCulture));
                    break;
                case "--seed":
                    settings.SeedIndex = Array.IndexOf(Seeds, int.Parse(value, CultureInfo.InvariantCulture));
                    break;
            }
        }

        if (settings.StepIndex < 0 || settings.ToleranceIndex < 0 || settings.BudgetIndex < 0 || settings.SeedIndex < 0)
        {
            throw new ArgumentException("A command-line value is not one of the menu options.");
        }

        return settings;
    }

    private static int IndexOf(double[] options, double value) =>
        Array.FindIndex(options, option => Math.Abs(option - value) < 1e-9);
}
