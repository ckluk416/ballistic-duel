using System.Numerics;
using Raylib_cs;
using static Raylib_cs.Raylib;

namespace BallisticDuel.Game.Rendering;

public static class Typeface
{
    private const int BaseSize = 64;
    private static readonly int[] Codepoints =
        [.. Enumerable.Range(32, 95), 0xB0, 0xB2, 0xB7, 0xD7, 0x2013, 0x2212];

    private static Font _regular;
    private static Font _bold;

    public static void Load()
    {
        _regular = LoadStyle("AtkinsonHyperlegible-Regular.ttf");
        _bold = LoadStyle("AtkinsonHyperlegible-Bold.ttf");
    }

    public static void Unload()
    {
        UnloadFont(_regular);
        UnloadFont(_bold);
    }

    public static void Draw(string text, int x, int y, int size, Color color, bool bold = false) =>
        DrawTextEx(bold ? _bold : _regular, text, new Vector2(x, y), size, 0, color);

    public static int Measure(string text, int size, bool bold = false) =>
        (int)MeasureTextEx(bold ? _bold : _regular, text, size, 0).X;

    private static Font LoadStyle(string file)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "assets", "fonts", file);
        var font = LoadFontEx(path, BaseSize, Codepoints, Codepoints.Length);
        GenTextureMipmaps(ref font.Texture);
        SetTextureFilter(font.Texture, TextureFilter.Trilinear);
        return font;
    }
}
