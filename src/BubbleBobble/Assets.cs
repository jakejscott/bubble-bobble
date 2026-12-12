using Raylib_cs;
using static Raylib_cs.Raylib;

namespace BubbleBobble;

sealed class Assets : IDisposable
{
    static string FileAt(string path) => Path.Combine(AppContext.BaseDirectory, path);
    readonly Dictionary<int, Texture2D> textures = [];
    public Texture2D Atlas(int palette)
    {
        if (!textures.TryGetValue(palette, out var art))
        {
            art = LoadTexture(FileAt($"assets/sprites/palette-{palette:00}.png"));
            if (art.Width != 1024 || art.Height != 768) throw new InvalidDataException("Invalid arcade palette page.");
            textures.Add(palette, art);
        }
        return art;
    }

    public readonly Texture2D Letters = LoadTexture(FileAt("assets/fonts/letters.png"));
    public readonly Font Small = LoadFontEx(FileAt("assets/fonts/PixelOperator8.ttf"), 8, null!, 0);
    public readonly Shader Screen = LoadShader(null!, FileAt("assets/shaders/arcade.glsl"));
    readonly Dictionary<Cue, Sound> sounds = [];
    readonly Music opening, theme;
    bool playingOpening;
    readonly bool ready;
    public bool Muted { get; private set; }

    public Assets(bool muted = false)
    {
        Muted = muted;
        if (Letters.Width == 0) throw new FileNotFoundException("Missing or invalid assets/fonts/letters.png. Restore the file and rebuild.");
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
        opening.Looping = false;
        theme.Looping = true;
        SetMusicVolume(opening, 0.24f);
        SetMusicVolume(theme, 0.24f);
        playingOpening = true;
        PlayMusicStream(opening);
    }

    public void Play(Cue cue) { if (sounds.TryGetValue(cue, out var sound)) PlaySound(sound); }
    public void Update()
    {
        if (!ready) return;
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
        UnloadTexture(Letters);
        UnloadFont(Small);
        UnloadShader(Screen);
        if (!ready) return;
        foreach (var sound in sounds.Values) UnloadSound(sound);
        UnloadMusicStream(opening);
        UnloadMusicStream(theme);
        CloseAudioDevice();
    }
}
