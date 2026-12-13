using System.IO.Compression;
using System.Text.Json;

namespace BubbleBobble;

sealed partial class Renderer
{
    // Shared maps of original 8x8 tiles, with separate player sprite paths.
    sealed record ExtendSprite(int Art, int X, int Y, int Palette, bool Flip);
    sealed record ExtendFrame(int Layout, ExtendSprite[] Sprites);
    sealed record ExtendArt(int[] Background, int[][] Layouts, ExtendFrame[][] Tracks);
    ExtendArt? extendArt;

    static ExtendArt ReadExtend()
    {
        using var file = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "assets/ui/extend.json.gz"));
        using var stream = new GZipStream(file, CompressionMode.Decompress);
        return JsonSerializer.Deserialize<ExtendArt>(stream) ?? throw new InvalidDataException("Missing EXTEND animation.");
    }

    void ExtendScreen(Game game)
    {
        extendArt ??= ReadExtend();
        var frames = extendArt.Tracks[game.ExtendPlayer!.Id];
        int index = game.ExtendTick - Game.ExtendStart;
        ScoreStrip(game);
        if (index >= frames.Length) return;
        var frame = frames[index];
        for (int i = 0; i < extendArt.Background.Length; i++)
            Tiles(0x2800 + extendArt.Background[i], 0, i % 32 * 8, 32 + i / 32 * 8, 8);
        bool flash = index >= 446 && (index - 446) / 5 % 2 == 0;
        int Palette(int slot) => slot switch
        {
            9 => flash ? Assets.ExtendGreen : 7,
            10 => flash ? Assets.ExtendBlue : 8,
            _ => slot
        };
        foreach (var s in frame.Sprites)
            Sprite(s.Art, s.X, s.Y, Palette(s.Palette), s.Flip);
        var layout = extendArt.Layouts[frame.Layout];
        for (int i = 0; i < layout.Length; i++)
        {
            int tile = layout[i];
            Tiles(0x2c00 + (tile & 1023), Palette(tile >> 10), i % 32 * 8, 104 + i / 32 * 8, 8);
        }
        Lives(game);
    }
}
