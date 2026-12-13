using Raylib_cs;
using static Raylib_cs.Raylib;

namespace BubbleBobble;

sealed class Assets : IDisposable
{
    static string FileAt(string path) => Path.Combine(AppContext.BaseDirectory, path);
    readonly Dictionary<int, Texture2D> textures = [];
    public const int ExtendGreen = 24, ExtendBlue = 25;
    public Texture2D Atlas(int palette)
    {
        if (!textures.TryGetValue(palette, out var art))
        {
            if (palette is ExtendGreen or ExtendBlue)
            {
                // During EXTEND the board swaps pens 11 and 0 in its two
                // temporary copies of the player palettes.
                bool green = palette == ExtendGreen;
                var image = LoadImageFromTexture(Atlas(green ? 7 : 8));
                Color yellow = new(255, 255, 0, 255);
                ImageColorReplace(ref image, green ? yellow : new Color(0, 255, 255, 255), new Color(255, 136, 0, 255));
                ImageColorReplace(ref image, Color.White, yellow);
                art = LoadTextureFromImage(image);
                UnloadImage(image);
            }
            else art = LoadTexture(FileAt($"assets/sprites/palette-{palette:00}.png"));
            if (art.Width != 1024 || art.Height != 768) throw new InvalidDataException("Invalid arcade palette page.");
            textures.Add(palette, art);
        }
        return art;
    }

    public readonly Texture2D Logo = LoadTexture(FileAt("assets/ui/title.png"));
    public readonly Texture2D Modes = LoadTexture(FileAt("assets/ui/select.png"));
    public readonly Texture2D Story = LoadTexture(FileAt("assets/ui/story.png"));
    public readonly Texture2D Record = LoadTexture(FileAt("assets/ui/record.png"));
    readonly Dictionary<Cue, Sound> sounds = [];
    readonly Music opening, theme, extend;
    bool playingOpening, playingExtend, pausedExtend;
    readonly bool ready;
    public bool Muted { get; private set; }

    public Assets(bool muted = false)
    {
        Muted = muted;
        if (Logo.Width != 176 || Modes.Width != 192 || Story.Width != 256 || Record.Width != 256)
            throw new InvalidDataException("Missing or invalid arcade interface artwork.");
        InitAudioDevice();
        ready = IsAudioDeviceReady();
        if (!ready) return;
        if (Muted) SetMasterVolume(0);
        foreach (var key in Enum.GetValues<Cue>())
        {
            string name = key switch
            {
                Cue.Clear => "power_up",
                Cue.Start => "coin",
                _ => key.ToString().ToLowerInvariant()
            };
            string file = FileAt($"assets/sounds/{name}.wav");
            if (!File.Exists(file)) continue;
            sounds[key] = LoadSound(file);
            SetSoundVolume(sounds[key], 0.52f);
        }
        opening = LoadMusicStream(FileAt("assets/music/opening.wav"));
        theme = LoadMusicStream(FileAt("assets/music/theme.wav"));
        extend = LoadMusicStream(FileAt("assets/music/extend.wav"));
        extend.Looping = false;
        SetMusicVolume(extend, 0.24f);
        opening.Looping = false;
        theme.Looping = true;
        SetMusicVolume(opening, 0.24f);
        SetMusicVolume(theme, 0.24f);
        playingOpening = true;
        PlayMusicStream(opening);
    }

    public void Play(Cue cue) { if (sounds.TryGetValue(cue, out var sound)) PlaySound(sound); }
    public void Update(Game game)
    {
        if (!ready) return;
        bool bonus = game.Extending && game.Scene is Scene.Playing or Scene.Paused;
        if (bonus != playingExtend)
        {
            var stage = playingOpening ? opening : theme;
            if (bonus)
            {
                PauseMusicStream(stage);
                PlayMusicStream(extend);
            }
            else
            {
                StopMusicStream(extend);
                ResumeMusicStream(stage);
            }
            playingExtend = bonus;
            pausedExtend = false;
        }
        if (bonus)
        {
            bool paused = game.Scene == Scene.Paused;
            if (paused && !pausedExtend) PauseMusicStream(extend);
            if (!paused && pausedExtend) ResumeMusicStream(extend);
            pausedExtend = paused;
            UpdateMusicStream(extend);
            return;
        }
        if (playingOpening)
        {
            UpdateMusicStream(opening);
            if (IsMusicStreamPlaying(opening)) return;
            playingOpening = false;
            PlayMusicStream(theme);
        }
        UpdateMusicStream(theme);
    }

    public void Toggle()
    {
        Muted = !Muted;
        if (ready) SetMasterVolume(Muted ? 0 : 1);
    }

    public void Dispose()
    {
        foreach (var texture in textures.Values) UnloadTexture(texture);
        UnloadTexture(Logo);
        UnloadTexture(Modes);
        UnloadTexture(Story);
        UnloadTexture(Record);
        if (!ready) return;
        foreach (var sound in sounds.Values) UnloadSound(sound);
        UnloadMusicStream(opening);
        UnloadMusicStream(theme);
        UnloadMusicStream(extend);
        CloseAudioDevice();
    }
}
