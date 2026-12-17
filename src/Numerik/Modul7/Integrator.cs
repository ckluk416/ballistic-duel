namespace BallisticDuel.Numerik.Modul7;

public enum IntegrationMethod
{
    Euler,
    RungeKutta4,
}

public static class Integrator
{
    public static State EulerStep(BallisticModel model, State s, double h) =>
        s + h * model.Derivative(s);

    public static State Rk4Step(BallisticModel model, State s, double h)
    {
        var k1 = model.Derivative(s);
        var k2 = model.Derivative(s + (h / 2) * k1);
        var k3 = model.Derivative(s + (h / 2) * k2);
        var k4 = model.Derivative(s + h * k3);
        return s + (h / 6) * (k1 + 2 * k2 + 2 * k3 + k4);
    }

    public static State Step(IntegrationMethod method, BallisticModel model, State s, double h) =>
        method == IntegrationMethod.Euler ? EulerStep(model, s, h) : Rk4Step(model, s, h);

    public static int EvaluationsPerStep(IntegrationMethod method) =>
        method == IntegrationMethod.Euler ? 1 : 4;
}
