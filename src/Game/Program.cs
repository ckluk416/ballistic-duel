using System.Globalization;
using BallisticDuel.Game;
using BallisticDuel.Game.Rendering;
using Raylib_cs;
using static Raylib_cs.Raylib;

var settings = GameSettings.FromArgs(args);
var captureIndex = Array.IndexOf(args, "--capture");

SetConfigFlags(ConfigFlags.Msaa4xHint);
InitWindow(Hud.Width, Hud.Height, "Ballistic Duel");
SetTargetFPS(60);
Typeface.Load();
try
{
    var app = new GameApp(settings, new Renderer2D(), new Renderer3D());
    if (captureIndex >= 0 && captureIndex + 1 < args.Length)
    {
        app.Capture(
            args[captureIndex + 1],
            Option("--angle", 40),
            Option("--power", 60),
            (int)Option("--turns", 2));
    }
    else
    {
        app.Run();
    }
}
finally
{
    Typeface.Unload();
    CloseWindow();
}

double Option(string name, double fallback)
{
    var i = Array.IndexOf(args, name);
    return i >= 0 && i + 1 < args.Length ? double.Parse(args[i + 1], CultureInfo.InvariantCulture) : fallback;
}
