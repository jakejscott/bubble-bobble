using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;
using static Raylib_cs.KeyboardKey;

namespace BubbleBobble;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        SetConfigFlags(ConfigFlags.ResizableWindow);
        InitWindow(Game.Width * 3, Renderer.VisibleHeight * 3, "BubbleBobble");
        SetExitKey(Null);
        SetWindowMinSize(Game.Width, Renderer.VisibleHeight);
        SetTargetFPS(120);
        try
        {
            using var assets = new Assets();
            var game = new Game();
            game.Sound += assets.Play;
            var renderer = new Renderer(assets);
            var canvas = LoadRenderTexture(Game.Width, Game.Height);
            try { Loop(game, renderer, assets, canvas, args.Contains("--remix")); }
            finally { UnloadRenderTexture(canvas); }
        }
        finally { CloseWindow(); }
    }

    static Input Read(bool second, bool solo)
    {
        bool left = second ? IsKeyDown(A) : IsKeyDown(KeyboardKey.Left) || solo && IsKeyDown(A);
        bool right = second ? IsKeyDown(D) : IsKeyDown(KeyboardKey.Right) || solo && IsKeyDown(D);
        bool jump = second ? IsKeyDown(W) : IsKeyDown(Up) || solo && IsKeyDown(W);
        bool fire = second ? IsKeyDown(F) : IsKeyDown(Space) || IsKeyDown(J) || IsKeyDown(X);
        return new((right ? 1 : 0) - (left ? 1 : 0), jump, fire);
    }

    static void Loop(Game g, Renderer renderer, Assets assets, RenderTexture2D canvas, bool remix)
    {
        double due = 0;
        Input p1 = default, p2 = default;
        while (!WindowShouldClose())
        {
            int w = GetScreenWidth(), h = GetScreenHeight();
            int scale = Math.Max(1, Math.Min(w / Game.Width, h / Renderer.VisibleHeight));
            var view = new Rectangle((w - Game.Width * scale) / 2, (h - Renderer.VisibleHeight * scale) / 2, Game.Width * scale, Renderer.VisibleHeight * scale);
            var mouse = (GetMousePosition() - new Vector2(view.X, view.Y)) / scale;
            bool clicked = IsMouseButtonPressed(MouseButton.Left) && CheckCollisionPointRec(GetMousePosition(), view);
            bool ok = IsKeyPressed(Enter) || IsKeyPressed(Space);
            if (IsKeyPressed(M)) assets.Toggle();
            if (IsKeyPressed(Five) || IsKeyPressed(Six)) g.Coin();
            if (IsKeyPressed(Escape))
            {
                if (g.Scene == Scene.Title) break;
                if (g.Scene == Scene.Playing) g.Pause();
                else g.Title();
            }
            else if (g.Scene == Scene.Title)
            {
                if (IsKeyPressed(Two) || clicked && mouse.X >= 128) g.Start(2, remix);
                else if (IsKeyPressed(One) || ok || clicked) g.Start(1, remix);
            }
            else if (g.Scene == Scene.Select)
            {
                if (IsKeyPressed(Left) || IsKeyPressed(A)) g.SelectMode(false);
                if (IsKeyPressed(Right) || IsKeyPressed(D)) g.SelectMode(true);
                if (clicked && mouse.Y is >= 96 and < 128) g.SelectMode(mouse.X >= 128);
                if (ok || clicked || IsKeyPressed(Up) || IsKeyPressed(F)) g.Confirm();
            }
            else if (IsKeyPressed(P)) g.Pause();
            else if (g.CanJoin && IsKeyPressed(Two)) g.Start(2);
            else if (g.Scene != Scene.Playing && (ok || clicked)) g.Confirm();

            due += Math.Min(GetFrameTime(), 0.1f) * 60;
            if (g.Scene == Scene.Playing)
            {
                // Keep short taps across display frames that fall between ticks.
                p1 = Merge(p1, Read(false, g.Heroes.Length == 1));
                p2 = Merge(p2, Read(true, false));
                while (due >= 1)
                {
                    g.Step(p1, p2);
                    due -= 1;
                    p1 = due >= 1 ? Read(false, g.Heroes.Length == 1) : default;
                    p2 = due >= 1 ? Read(true, false) : default;
                }
                if (g.Scene != Scene.Playing) due = 0;
            }
            else
            {
                p1 = p2 = default;
                while (due >= 1) { g.AdvanceScreen(); due--; }
            }
            assets.Update();
            BeginTextureMode(canvas);
                renderer.Draw(g);
            EndTextureMode();
            BeginDrawing();
            ClearBackground(Color.Black);
            renderer.Present(canvas.Texture, view);
            EndDrawing();
        }
    }

    static Input Merge(Input old, Input fresh) => new(fresh.Move, old.Jump || fresh.Jump, old.Fire || fresh.Fire);
}
