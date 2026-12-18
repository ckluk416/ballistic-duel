using BallisticDuel.Numerik.Modul8;

namespace BallisticDuel.Numerik.Simulation;

public sealed record WeatherSettings(FitMethod Method, int Stations, double Noise);

public sealed class Weather
{
    public const double LowHeight = 20.0;
    public const double HighHeight = 120.0;
    public const double ShearCenter = 60.0;
    public const double ShearWidth = 20.0;
    public const double MaxShear = 6.0;
    public const int MaxStations = 9;

    public Weather(int seed, int turn, double baseWind, WeatherSettings settings)
    {
        if (settings.Stations < 2 || settings.Stations > MaxStations)
        {
            throw new ArgumentOutOfRangeException(nameof(settings), "Station count must be between 2 and 9.");
        }

        var random = new Random(unchecked(seed * 1009 + turn * 7919 + 17));
        BaseWind = baseWind;
        Settings = settings;
        Shear = Math.Round((random.NextDouble() * 2 - 1) * MaxShear, 1);
        var noise = new double[MaxStations];
        for (var i = 0; i < noise.Length; i++)
        {
            noise[i] = random.NextDouble() * 2 - 1;
        }

        var n = settings.Stations;
        Heights = Enumerable.Range(0, n).Select(i => LowHeight + (HighHeight - LowHeight) * i / (n - 1)).ToArray();
        Readings = Heights.Select((h, i) => True(h) + settings.Noise * noise[i]).ToArray();
        Fit = new WindFit(settings.Method, Heights, Readings);
        var squared = 0.0;
        const int samples = 201;
        for (var k = 0; k < samples; k++)
        {
            var y = LowHeight + (HighHeight - LowHeight) * k / (samples - 1);
            var e = Estimate(y) - True(y);
            squared += e * e;
        }

        Rmse = Math.Sqrt(squared / samples);
    }

    public double BaseWind { get; }

    public double Shear { get; }

    public WeatherSettings Settings { get; }

    public IReadOnlyList<double> Heights { get; }

    public IReadOnlyList<double> Readings { get; }

    public WindFit Fit { get; }

    public double Rmse { get; }

    public double True(double y) => BaseWind + Shear * Math.Tanh((y - ShearCenter) / ShearWidth);

    public double Estimate(double y) => Fit.Evaluate(y);
}
