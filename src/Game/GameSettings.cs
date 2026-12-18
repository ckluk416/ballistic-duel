using System.Globalization;
using BallisticDuel.Numerik.Modul3;
using BallisticDuel.Numerik.Modul7;
using BallisticDuel.Numerik.Modul8;
using BallisticDuel.Numerik.Simulation;

namespace BallisticDuel.Game;

public sealed class GameSettings
{
    public static readonly double[] StepSizes = [0.5, 0.2, 0.1, 0.05, 0.01];
    public static readonly double[] Tolerances = [0.5, 0.05];
    public static readonly int[] IterationBudgets = [2, 4, 8, 30];
    public static readonly int[] Seeds = [42, 7, 91];
    public static readonly int[] StationCounts = [3, 5, 9];
    public static readonly double[] Noises = [0.0, 1.0, 3.0];
    public static readonly int[] CraterSampleOptions = [0, 100, 1000, 10000];

    public IntegrationMethod Method { get; set; } = IntegrationMethod.RungeKutta4;

    public int StepIndex { get; set; } = 3;

    public RootMethod AimMethod { get; set; } = RootMethod.Bisection;

    public int ToleranceIndex { get; set; }

    public int BudgetIndex { get; set; } = 1;

    public int SeedIndex { get; set; }

    public bool Layered { get; set; }

    public FitMethod Fit { get; set; } = FitMethod.Lagrange;

    public int StationIndex { get; set; } = 1;

    public int NoiseIndex { get; set; } = 1;

    public int CraterIndex { get; set; }

    public bool View3D { get; set; }

    public double StepSize => StepSizes[StepIndex];

    public double Tolerance => Tolerances[ToleranceIndex];

    public int Budget => IterationBudgets[BudgetIndex];

    public int Seed => Seeds[SeedIndex];

    public int Stations => StationCounts[StationIndex];

    public double Noise => Noises[NoiseIndex];

    public int CraterSamples => CraterSampleOptions[CraterIndex];

    public BattleConfig ToConfig() =>
        new(Method, StepSize, new AimSettings(AimMethod, Tolerance, Budget), Seed,
            Layered ? new WeatherSettings(Fit, Stations, Noise) : null, CraterSamples);

    public static string MethodName(IntegrationMethod method) =>
        method == IntegrationMethod.Euler ? "Euler" : "RK4";

    public static string AimName(RootMethod method) =>
        method == RootMethod.Bisection ? "Bagi dua" : "Secant";

    public static string FitName(FitMethod method) => method switch
    {
        FitMethod.Lagrange => "Lagrange",
        FitMethod.LinearRegression => "Regresi linear",
        _ => "Kuadrat terkecil orde 2",
    };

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
                    settings.Method = Is(value, "euler") ? IntegrationMethod.Euler : IntegrationMethod.RungeKutta4;
                    break;
                case "--h":
                    settings.StepIndex = IndexOf(StepSizes, Parse(value));
                    break;
                case "--aim":
                    settings.AimMethod = Is(value, "secant") ? RootMethod.Secant : RootMethod.Bisection;
                    break;
                case "--tol":
                    settings.ToleranceIndex = IndexOf(Tolerances, Parse(value));
                    break;
                case "--budget":
                    settings.BudgetIndex = Array.IndexOf(IterationBudgets, (int)Parse(value));
                    break;
                case "--seed":
                    settings.SeedIndex = Array.IndexOf(Seeds, (int)Parse(value));
                    break;
                case "--wind":
                    settings.Layered = Is(value, "layered");
                    break;
                case "--fit":
                    settings.Fit = Is(value, "linear") ? FitMethod.LinearRegression
                        : Is(value, "quadratic") ? FitMethod.QuadraticLeastSquares
                        : FitMethod.Lagrange;
                    break;
                case "--stations":
                    settings.StationIndex = Array.IndexOf(StationCounts, (int)Parse(value));
                    break;
                case "--noise":
                    settings.NoiseIndex = IndexOf(Noises, Parse(value));
                    break;
                case "--mc":
                    settings.CraterIndex = Array.IndexOf(CraterSampleOptions, (int)Parse(value));
                    break;
                case "--view":
                    settings.View3D = Is(value, "3d");
                    break;
            }
        }

        if (new[] { settings.StepIndex, settings.ToleranceIndex, settings.BudgetIndex, settings.SeedIndex,
                settings.StationIndex, settings.NoiseIndex, settings.CraterIndex }.Any(index => index < 0))
        {
            throw new ArgumentException("A command-line value is not one of the menu options.");
        }

        return settings;
    }

    private static bool Is(string value, string expected) => value.Equals(expected, StringComparison.OrdinalIgnoreCase);

    private static double Parse(string value) => double.Parse(value, CultureInfo.InvariantCulture);

    private static int IndexOf(double[] options, double value) =>
        Array.FindIndex(options, option => Math.Abs(option - value) < 1e-9);
}
