using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;
using static Raylib_cs.KeyboardKey;

namespace BubbleBobble;

static class Program
{
    [STAThread]
    static void Main()
    {
        SetConfigFlags(ConfigFlags.ResizableWindow);
        InitWindow(Game.Width * 3, Game.Height * 3, "BubbleBobble");
        SetExitKey(Null);
        SetWindowMinSize(Game.Width, Game.Height);
        SetTargetFPS(120);
        try
        {
            using var assets = new Assets();
            var game = new Game();
            game.Sound += assets.Play;
            var renderer = new Renderer(assets);
            var canvas = LoadRenderTexture(Game.Width, Game.Height);
            try { Loop(game, renderer, assets, canvas); }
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

    static void Loop(Game g, Renderer renderer, Assets assets, RenderTexture2D canvas)
    {
        int selected = 0;
        Campaign campaign = Campaign.Arcade;
        double due = 0;
        Input p1 = default, p2 = default;
        while (!WindowShouldClose())
        {
            int w = GetScreenWidth(), h = GetScreenHeight();
            int scale = Math.Max(1, Math.Min(w / Game.Width, h / Game.Height));
            var view = new Rectangle((w - Game.Width * scale) / 2, (h - Game.Height * scale) / 2, Game.Width * scale, Game.Height * scale);
            var mouse = (GetMousePosition() - new Vector2(view.X, view.Y)) / scale;
            bool clicked = IsMouseButtonPressed(MouseButton.Left);
            var play = g.Scene == Scene.Won && g.Room.Final ? Renderer.Replay : Renderer.Play;
            bool ok = IsKeyPressed(Enter) || clicked && CheckCollisionPointRec(mouse, play);
            if (IsKeyPressed(M)) assets.Toggle();
            if (IsKeyPressed(Escape))
            {
                if (g.Scene == Scene.Title) break;
                if (g.Scene == Scene.Playing) g.Pause();
                else g.Title();
            }
            else if (g.Scene == Scene.Title)
            {
                if (IsKeyPressed(Left) || IsKeyPressed(Right) || clicked && CheckCollisionPointRec(mouse, Renderer.Mode))
                {
                    bool back = IsKeyPressed(Left) || clicked && mouse.X < 128;
                    campaign = (Campaign)(((int)campaign + (back ? 2 : 1)) % 3);
                }
                if (IsKeyPressed(Up) || IsKeyPressed(Down)) selected ^= 1;
                if (GetMouseDelta() != Vector2.Zero || clicked)
                {
                    if (CheckCollisionPointRec(mouse, Renderer.Play)) selected = 0;
                    if (CheckCollisionPointRec(mouse, Renderer.Coop)) selected = 1;
                }
                if (ok || clicked && CheckCollisionPointRec(mouse, Renderer.Coop)) g.Begin(selected + 1, campaign: campaign);
            }
            else if (IsKeyPressed(P) || ok && g.Scene == Scene.Paused) g.Pause();
            else if (ok && g.Scene is Scene.Lost or Scene.Won) g.Begin(g.Heroes.Length, campaign: campaign);

            if (g.Scene == Scene.Playing)
            {
                // Keep short taps across display frames that fall between ticks.
                p1 = Merge(p1, Read(false, g.Heroes.Length == 1));
                p2 = Merge(p2, Read(true, false));
                due += Math.Min(GetFrameTime(), 0.1f) * 60;
                while (due >= 1)
                {
                    g.Step(p1, p2);
                    due -= 1;
                    p1 = due >= 1 ? Read(false, g.Heroes.Length == 1) : default;
                    p2 = due >= 1 ? Read(true, false) : default;
                }
                if (g.Scene != Scene.Playing) due = 0;
            }
            else { due = 0; p1 = p2 = default; }
            assets.Update();
            BeginTextureMode(canvas);
                renderer.Draw(g, (int)(GetTime() * 60), selected, campaign);
            EndTextureMode();
            BeginDrawing();
            ClearBackground(Color.Black);
            renderer.Present(canvas.Texture, view);
            EndDrawing();
        }
    }

    static Input Merge(Input old, Input fresh) => new(fresh.Move, old.Jump || fresh.Jump, old.Fire || fresh.Fire);
}
