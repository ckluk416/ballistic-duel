using BallisticDuel.Game.Rendering;
using BallisticDuel.Numerik.Modul3;
using BallisticDuel.Numerik.Modul7;
using BallisticDuel.Numerik.Simulation;
using Raylib_cs;
using static Raylib_cs.Raylib;

namespace BallisticDuel.Game;

public sealed class GameApp(GameSettings settings, IBattleRenderer renderer)
{
    private const double PlaybackSpeed = 2.5;
    private const double LandingPause = 0.8;

    private readonly GameView _view = new() { Settings = settings };

    public void Run()
    {
        while (!WindowShouldClose())
        {
            Update(GetFrameTime());
            BeginDrawing();
            ClearBackground(Color.Black);
            renderer.Draw(_view);
            EndDrawing();
        }
    }

    public void Capture(string directory, double angle, double power, int turns)
    {
        Directory.CreateDirectory(directory);
        SaveFrame(Path.Combine(directory, "menu.png"));
        StartBattle();
        for (var turn = 1; turn <= turns && !_view.Battle!.IsOver; turn++)
        {
            _view.Angle = angle;
            _view.Power = power;
            RefreshPreview();
            SaveFrame(Path.Combine(directory, $"turn{turn}_aim.png"));
            Show(_view.Battle.FirePlayer(angle, power));
            SaveFrame(Path.Combine(directory, $"turn{turn}_player.png"));
            if (_view.Battle.IsOver)
            {
                break;
            }

            Show(_view.Battle.FireEnemy());
            SaveFrame(Path.Combine(directory, $"turn{turn}_enemy.png"));
        }

        if (_view.Battle!.IsOver)
        {
            _view.Screen = Screen.Result;
            SaveFrame(Path.Combine(directory, "result.png"));
        }
    }

    private void Show(ShotReport shot)
    {
        _view.CurrentShot = shot;
        _view.FlightTime = shot.Numeric.ImpactTime;
        _view.Screen = Screen.Flight;
        if (shot.Shooter == Side.Player)
        {
            _view.LastPlayerShot = shot;
        }
        else
        {
            _view.LastEnemyShot = shot;
        }
    }

    private void SaveFrame(string path)
    {
        var target = LoadRenderTexture(Renderer2D.Width, Renderer2D.Height);
        BeginTextureMode(target);
        ClearBackground(Color.Black);
        renderer.Draw(_view);
        EndTextureMode();
        var image = LoadImageFromTexture(target.Texture);
        ImageFlipVertical(ref image);
        ExportImage(image, path);
        UnloadImage(image);
        UnloadRenderTexture(target);
        BeginDrawing();
        ClearBackground(Color.Black);
        renderer.Draw(_view);
        EndDrawing();
    }

    private void Update(float dt)
    {
        switch (_view.Screen)
        {
            case Screen.Menu:
                UpdateMenu();
                break;
            case Screen.PlayerAim:
                UpdateAim(dt);
                break;
            case Screen.Flight:
                UpdateFlight(dt);
                break;
            case Screen.Result:
                if (IsKeyPressed(KeyboardKey.Enter) || IsKeyPressed(KeyboardKey.R))
                {
                    _view.Screen = Screen.Menu;
                }

                break;
        }
    }

    private void UpdateMenu()
    {
        var s = _view.Settings;
        if (IsKeyPressed(KeyboardKey.One))
        {
            s.Method = s.Method == IntegrationMethod.Euler ? IntegrationMethod.RungeKutta4 : IntegrationMethod.Euler;
        }

        if (IsKeyPressed(KeyboardKey.Two))
        {
            s.StepIndex = (s.StepIndex + 1) % GameSettings.StepSizes.Length;
        }

        if (IsKeyPressed(KeyboardKey.Three))
        {
            s.AimMethod = s.AimMethod == RootMethod.Bisection ? RootMethod.Secant : RootMethod.Bisection;
        }

        if (IsKeyPressed(KeyboardKey.Four))
        {
            s.ToleranceIndex = (s.ToleranceIndex + 1) % GameSettings.Tolerances.Length;
        }

        if (IsKeyPressed(KeyboardKey.Five))
        {
            s.BudgetIndex = (s.BudgetIndex + 1) % GameSettings.IterationBudgets.Length;
        }

        if (IsKeyPressed(KeyboardKey.Six))
        {
            s.SeedIndex = (s.SeedIndex + 1) % GameSettings.Seeds.Length;
        }

        if (IsKeyPressed(KeyboardKey.Enter))
        {
            StartBattle();
        }
    }

    private void StartBattle()
    {
        _view.Battle = new Battle(_view.Settings.ToConfig());
        _view.CurrentShot = null;
        _view.LastPlayerShot = null;
        _view.LastEnemyShot = null;
        _view.Screen = Screen.PlayerAim;
        RefreshPreview();
    }

    private void UpdateAim(float dt)
    {
        var fast = IsKeyDown(KeyboardKey.LeftShift) ? 4.0 : 1.0;
        var changed = false;
        if (IsKeyDown(KeyboardKey.Left))
        {
            _view.Angle += 10 * dt * fast;
            changed = true;
        }

        if (IsKeyDown(KeyboardKey.Right))
        {
            _view.Angle -= 10 * dt * fast;
            changed = true;
        }

        if (IsKeyDown(KeyboardKey.Up))
        {
            _view.Power += 8 * dt * fast;
            changed = true;
        }

        if (IsKeyDown(KeyboardKey.Down))
        {
            _view.Power -= 8 * dt * fast;
            changed = true;
        }

        if (changed)
        {
            _view.Angle = Math.Clamp(_view.Angle, Arena.MinAngle, Arena.MaxAngle);
            _view.Power = Math.Clamp(_view.Power, Arena.MinPower, Arena.MaxPower);
            RefreshPreview();
        }

        if (IsKeyPressed(KeyboardKey.G))
        {
            _view.ShowReference = !_view.ShowReference;
        }

        if (IsKeyPressed(KeyboardKey.R))
        {
            _view.Screen = Screen.Menu;
            return;
        }

        if (IsKeyPressed(KeyboardKey.Space))
        {
            Launch(_view.Battle!.FirePlayer(_view.Angle, _view.Power));
        }
    }

    private void Launch(ShotReport shot)
    {
        Show(shot);
        _view.FlightTime = 0;
    }

    private void UpdateFlight(float dt)
    {
        var shot = _view.CurrentShot!;
        _view.FlightTime += dt * PlaybackSpeed;
        if (IsKeyPressed(KeyboardKey.G))
        {
            _view.ShowReference = !_view.ShowReference;
        }

        if (_view.FlightTime < shot.Numeric.ImpactTime + LandingPause * PlaybackSpeed)
        {
            return;
        }

        var battle = _view.Battle!;
        if (battle.IsOver)
        {
            _view.Screen = Screen.Result;
        }
        else if (shot.Shooter == Side.Player)
        {
            Launch(battle.FireEnemy());
        }
        else
        {
            _view.CurrentShot = null;
            _view.Screen = Screen.PlayerAim;
            RefreshPreview();
        }
    }

    private void RefreshPreview() =>
        _view.Preview = _view.Battle!.Preview(_view.Angle, _view.Power);
}
