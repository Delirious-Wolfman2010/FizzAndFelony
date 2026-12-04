using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace FizzAndFelony.Core;

public enum OutfitStyle
{
    PlayerWorkwear,
    FlannelPlaid,
    StreetHoodie,
    CasualTee,
    FedSuit
}

public enum OutfitGender
{
    Unisex,
    Male,
    Female
}

public readonly record struct RegisteredOutfit(string Name, Texture2D Texture, bool AllowColorTint, OutfitGender Gender);

public static class ClothingTextureGenerator
{
    private static readonly Texture2D[] _builtInCache = new Texture2D[5];
    private static readonly List<RegisteredOutfit> _maleNpcOutfits = new();
    private static readonly List<RegisteredOutfit> _femaleNpcOutfits = new();
    private static RegisteredOutfit? _playerMaleOutfit;
    private static RegisteredOutfit? _playerFemaleOutfit;
    private static RegisteredOutfit? _playerUnisexOutfit;
    private static RegisteredOutfit? _fedMaleOutfit;
    private static RegisteredOutfit? _fedFemaleOutfit;
    private static RegisteredOutfit? _fedUnisexOutfit;
    private static bool _scannedFolder;

    private static string GetOutfitsDirectory()
    {
        string projectOutfits = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Content", "Outfits"));
        string projectFile = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "FizzAndFelony.csproj"));
        if (File.Exists(projectFile))
            return projectOutfits;

        return Path.Combine(AppContext.BaseDirectory, "Content", "Outfits");
    }

    public static void EnsureLoaded(GraphicsDevice device)
    {
        if (_scannedFolder) return;
        _scannedFolder = true;

        string outfitsDir = GetOutfitsDirectory();
        try
        {
            Directory.CreateDirectory(outfitsDir);
            ExportTriangleTemplateIfMissing(device, Path.Combine(outfitsDir, "_UV_TEMPLATE_MALE.png"), isFemale: false);
            ExportTriangleTemplateIfMissing(device, Path.Combine(outfitsDir, "_UV_TEMPLATE_FEMALE.png"), isFemale: true);

            string[] files = Directory.GetFiles(outfitsDir, "*.png");
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            foreach (string file in files)
            {
                string fileName = Path.GetFileNameWithoutExtension(file);
                if (fileName.StartsWith("_")) continue;

                using FileStream fs = File.OpenRead(file);
                Texture2D tex = Texture2D.FromStream(device, fs);
                PremultiplyAlpha(tex);

                bool allowTint = !fileName.EndsWith("_notint", StringComparison.OrdinalIgnoreCase);
                string baseName = allowTint ? fileName : fileName[..^7];

                OutfitGender gender = OutfitGender.Unisex;
                if (baseName.EndsWith("_f", StringComparison.OrdinalIgnoreCase))
                {
                    gender = OutfitGender.Female;
                    baseName = baseName[..^2];
                }
                else if (baseName.EndsWith("_m", StringComparison.OrdinalIgnoreCase))
                {
                    gender = OutfitGender.Male;
                    baseName = baseName[..^2];
                }

                var entry = new RegisteredOutfit(baseName, tex, allowTint, gender);

                if (baseName.Equals("player", StringComparison.OrdinalIgnoreCase))
                {
                    if (gender == OutfitGender.Female) _playerFemaleOutfit = entry;
                    else if (gender == OutfitGender.Male) _playerMaleOutfit = entry;
                    else _playerUnisexOutfit = entry;
                }
                else if (baseName.Equals("fed", StringComparison.OrdinalIgnoreCase))
                {
                    if (gender == OutfitGender.Female) _fedFemaleOutfit = entry;
                    else if (gender == OutfitGender.Male) _fedMaleOutfit = entry;
                    else _fedUnisexOutfit = entry;
                }
                else
                {
                    if (gender is OutfitGender.Male or OutfitGender.Unisex) _maleNpcOutfits.Add(entry);
                    if (gender is OutfitGender.Female or OutfitGender.Unisex) _femaleNpcOutfits.Add(entry);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ClothingManager] Could not scan custom outfits: {ex.Message}");
        }
    }

    public static RegisteredOutfit ResolveOutfit(GraphicsDevice device, bool isFed, bool isPlayer, bool isFemale, Color seedColor)
    {
        EnsureLoaded(device);

        if (isFed)
        {
            var customFed = isFemale ? (_fedFemaleOutfit ?? _fedUnisexOutfit) : (_fedMaleOutfit ?? _fedUnisexOutfit);
            if (customFed.HasValue) return customFed.Value;
        }

        if (isPlayer)
        {
            var customPlayer = isFemale ? (_playerFemaleOutfit ?? _playerUnisexOutfit) : (_playerMaleOutfit ?? _playerUnisexOutfit);
            if (customPlayer.HasValue) return customPlayer.Value;
        }

        int hash = Math.Abs(seedColor.R * 31 + seedColor.G * 17 + seedColor.B * 13);
        var pool = isFemale ? _femaleNpcOutfits : _maleNpcOutfits;

        if (!isFed && !isPlayer && pool.Count > 0)
            return pool[hash % pool.Count];

        OutfitStyle fallbackStyle = isFed
            ? OutfitStyle.FedSuit
            : isPlayer
                ? OutfitStyle.PlayerWorkwear
                : (OutfitStyle)((hash % 3) + 1);

        return new RegisteredOutfit(fallbackStyle.ToString(), GetBuiltInTexture(device, fallbackStyle), AllowColorTint: !isFed, OutfitGender.Unisex);
    }

    public static Texture2D GetBuiltInTexture(GraphicsDevice device, OutfitStyle style)
    {
        int idx = (int)style;
        if (_builtInCache[idx] == null)
            _builtInCache[idx] = BuildOutfitTexture(device, style);
        return _builtInCache[idx];
    }

    private static void PremultiplyAlpha(Texture2D tex)
    {
        Color[] data = new Color[tex.Width * tex.Height];
        tex.GetData(data);
        for (int i = 0; i < data.Length; i++)
            data[i] = Color.FromNonPremultiplied(data[i].R, data[i].G, data[i].B, data[i].A);
        tex.SetData(data);
    }
    private static void ExportTriangleTemplateIfMissing(GraphicsDevice device, string path, bool isFemale)
    {
        if (File.Exists(path)) return;

        const int w = 512;
        const int h = 256;
        bool[] mask = new bool[w * h];

        HumanBodyMeshBuilder.BuildBodyMesh(isFemale, 0f, 0f, 0f, out var verts, out var indices);

        static float EdgeFn(Vector2 a, Vector2 b, Vector2 p) => (p.X - a.X) * (b.Y - a.Y) - (p.Y - a.Y) * (b.X - a.X);

        for (int i = 0; i < indices.Length; i += 3)
        {
            Vector2 uv0 = verts[indices[i]].TextureCoordinate;
            Vector2 uv1 = verts[indices[i + 1]].TextureCoordinate;
            Vector2 uv2 = verts[indices[i + 2]].TextureCoordinate;

            Vector2 p0 = new(uv0.X * (w - 1), uv0.Y * (h - 1));
            Vector2 p1 = new(uv1.X * (w - 1), uv1.Y * (h - 1));
            Vector2 p2 = new(uv2.X * (w - 1), uv2.Y * (h - 1));

            int minX = Math.Clamp((int)MathF.Floor(MathF.Min(p0.X, MathF.Min(p1.X, p2.X))), 0, w - 1);
            int maxX = Math.Clamp((int)MathF.Ceiling(MathF.Max(p0.X, MathF.Max(p1.X, p2.X))), 0, w - 1);
            int minY = Math.Clamp((int)MathF.Floor(MathF.Min(p0.Y, MathF.Min(p1.Y, p2.Y))), 0, h - 1);
            int maxY = Math.Clamp((int)MathF.Ceiling(MathF.Max(p0.Y, MathF.Max(p1.Y, p2.Y))), 0, h - 1);

            float area = EdgeFn(p0, p1, p2);
            if (MathF.Abs(area) < 1e-5f) continue;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 p = new(x + 0.5f, y + 0.5f);
                    float w0 = EdgeFn(p1, p2, p);
                    float w1 = EdgeFn(p2, p0, p);
                    float w2 = EdgeFn(p0, p1, p);
                    if ((w0 >= 0f && w1 >= 0f && w2 >= 0f) || (w0 <= 0f && w1 <= 0f && w2 <= 0f))
                        mask[y * w + x] = true;
                }
            }
        }

        Color[] pixels = new Color[w * h];
        Color bg = new(245, 246, 248, 255);
        Color fill = new(220, 224, 230, 255);
        Color outline = new(30, 34, 42, 255);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                if (!mask[y * w + x])
                {
                    pixels[y * w + x] = bg;
                    continue;
                }

                bool isBorder = false;
                for (int dy = -1; dy <= 1 && !isBorder; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx;
                        int ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h || !mask[ny * w + nx])
                        {
                            isBorder = true;
                            break;
                        }
                    }
                }
                pixels[y * w + x] = isBorder ? outline : fill;
            }
        }

        // Stamp crisp pixel-art labels above each distinct island
        DrawPixelLabel(pixels, w, h, 34, 8, "TORSO FRONT", outline);
        DrawPixelLabel(pixels, w, h, 168, 8, "TORSO BACK", outline);
        DrawPixelLabel(pixels, w, h, 286, 12, "L ARM", outline);
        DrawPixelLabel(pixels, w, h, 342, 12, "R ARM", outline);
        DrawPixelLabel(pixels, w, h, 404, 12, "L LEG", outline);
        DrawPixelLabel(pixels, w, h, 460, 12, "R LEG", outline);

        using Texture2D guide = new(device, w, h);
        guide.SetData(pixels);
        using FileStream fs = File.Create(path);
        guide.SaveAsPng(fs, w, h);
    }
    private static void DrawPixelLabel(Color[] pixels, int w, int h, int startX, int startY, string text, Color color)
    {
        static string[] Glyph(char ch) => ch switch
        {
            'A' => new[] { "010", "101", "111", "101", "101" },
            'B' => new[] { "110", "101", "110", "101", "110" },
            'C' => new[] { "011", "100", "100", "100", "011" },
            'E' => new[] { "111", "100", "110", "100", "111" },
            'F' => new[] { "111", "100", "110", "100", "100" },
            'G' => new[] { "011", "100", "101", "101", "011" },
            'K' => new[] { "101", "101", "110", "101", "101" },
            'L' => new[] { "100", "100", "100", "100", "111" },
            'M' => new[] { "101", "111", "111", "101", "101" },
            'N' => new[] { "101", "111", "111", "111", "101" },
            'O' => new[] { "111", "101", "101", "101", "111" },
            'R' => new[] { "110", "101", "110", "101", "101" },
            'S' => new[] { "011", "100", "010", "001", "110" },
            'T' => new[] { "111", "010", "010", "010", "010" },
            _ => new[] { "000", "000", "000", "000", "000" }
        };

        int cursorX = startX;
        foreach (char ch in text)
        {
            string[] g = Glyph(ch);
            for (int r = 0; r < 5; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    if (g[r][c] == '1')
                    {
                        int px = cursorX + c;
                        int py = startY + r;
                        if (px >= 0 && py >= 0 && px < w && py < h)
                            pixels[py * w + px] = color;
                    }
                }
            }
            cursorX += 4;
        }
    }

    private static Texture2D BuildOutfitTexture(GraphicsDevice device, OutfitStyle style)
    {
        const int w = 256;
        const int h = 128;
        Texture2D tex = new(device, w, h);
        Color[] pixels = new Color[w * h];

        Color denim = new(70, 96, 142);
        Color darkSlacks = new(42, 46, 58);
        Color shoeDark = new(44, 38, 36);
        Color sneakerWhite = new(235, 238, 242);

        for (int y = 0; y < h; y++)
        {
            float v = (float)y / (h - 1);
            for (int x = 0; x < w; x++)
            {
                float u = (float)x / (w - 1);
                Color c = Color.Transparent;

                if (u <= 0.54f)
                {
                    // Torso Front (0.02..0.26) & Torso Back (0.28..0.52)
                    if (v < 0.14f) c = Color.Transparent; // Neck stays skin
                    else if (v < 0.80f)
                    {
                        c = style switch
                        {
                            OutfitStyle.FedSuit => new Color(36, 40, 50),
                            OutfitStyle.FlannelPlaid => ((x / 5 + y / 5) % 2 == 0) ? new Color(245, 245, 245) : new Color(155, 155, 165),
                            OutfitStyle.StreetHoodie => (v > 0.40f && v < 0.50f) ? new Color(248, 248, 250) : new Color(218, 222, 228),
                            _ => new Color(234, 236, 240)
                        };

                        float frontCenterDist = MathF.Abs(u - 0.14f);
                        if (style == OutfitStyle.FedSuit && frontCenterDist < 0.028f && v < 0.65f)
                            c = frontCenterDist < 0.008f ? Color.Crimson : Color.WhiteSmoke;
                        else if ((style == OutfitStyle.FlannelPlaid || style == OutfitStyle.PlayerWorkwear) && frontCenterDist < 0.006f)
                            c = (y % 8 < 2) ? new Color(55, 55, 62) : new Color(190, 190, 196);
                    }
                    else
                    {
                        c = style == OutfitStyle.FedSuit ? darkSlacks : denim;
                    }
                }
                else if (u <= 0.77f)
                {
                    // Left & Right Arms (Upper sleeves V 0.10..0.38; lower forearms/hands stay transparent skin)
                    if (v >= 0.10f && v <= 0.38f && style != OutfitStyle.CasualTee)
                        c = style == OutfitStyle.FedSuit ? new Color(36, 40, 50) : new Color(230, 232, 238);
                    else if (v >= 0.10f && v <= 0.24f && style == OutfitStyle.CasualTee)
                        c = new Color(238, 238, 242);
                }
                else
                {
                    // Left & Right Legs (Pants V 0.10..0.85, Shoes V 0.85..0.95)
                    if (v >= 0.10f && v < 0.85f)
                        c = style == OutfitStyle.FedSuit ? darkSlacks : (style == OutfitStyle.StreetHoodie ? new Color(58, 62, 74) : denim);
                    else if (v >= 0.85f && v <= 0.96f)
                        c = (style == OutfitStyle.StreetHoodie && v < 0.91f) ? sneakerWhite : shoeDark;
                }

                pixels[y * w + x] = c;
            }
        }

        tex.SetData(pixels);
        return tex;
    }
}
