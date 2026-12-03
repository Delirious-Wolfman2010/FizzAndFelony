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
            ExportTemplateGuideIfMissing(device, Path.Combine(outfitsDir, "_UV_TEMPLATE_MALE.png"), isFemale: false);
            ExportTemplateGuideIfMissing(device, Path.Combine(outfitsDir, "_UV_TEMPLATE_FEMALE.png"), isFemale: true);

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

    private static void ExportTemplateGuideIfMissing(GraphicsDevice device, string path, bool isFemale)
    {
        if (File.Exists(path)) return;

        const int w = 256;
        const int h = 256;
        using Texture2D guide = new(device, w, h);
        Color[] pixels = new Color[w * h];

        // Exact proportional width curve matching DrawUnifiedBody3D's ring circumference
        float GetTorsoHalfWidthU(float v)
        {
            if (v < 0.085f) return 0.075f; // Neck
            if (v < 0.16f)  return MathHelper.Lerp(0.075f, isFemale ? 0.225f : 0.250f, (v - 0.085f) / 0.075f); // Shoulders
            if (v < 0.36f)
            {
                float t = (v - 0.16f) / 0.20f;
                return isFemale
                    ? MathHelper.Lerp(0.235f, 0.175f, t) + MathF.Sin(t * MathHelper.Pi) * 0.022f // Bust -> cinched waist
                    : MathHelper.Lerp(0.250f, 0.200f, t);                                        // Chest -> waist
            }
            if (v < 0.53f)
            {
                float t = (v - 0.36f) / 0.17f;
                return isFemale
                    ? MathHelper.Lerp(0.175f, 0.248f, MathF.Sin(t * MathHelper.PiOver2)) // Waist -> curved hips
                    : MathHelper.Lerp(0.200f, 0.215f, t);
            }
            return isFemale ? 0.235f : 0.205f;
        }

        for (int y = 0; y < h; y++)
        {
            float v = (float)y / (h - 1);
            for (int x = 0; x < w; x++)
            {
                float u = (float)x / (w - 1);
                Color c = new(24, 26, 32, 85); // Outside UV islands (transparent in outfits)

                // 1. Torso Island (centered at U = 0.25, curved silhouette!)
                if (v <= 0.57f)
                {
                    float halfW = GetTorsoHalfWidthU(v);
                    float distFromFront = MathF.Abs(u - 0.25f);
                    if (distFromFront <= halfW)
                    {
                        if (v < 0.085f)
                            c = new Color(210, 170, 140, 130); // Neck (skin)
                        else if (distFromFront < (isFemale ? 0.052f : 0.040f) && v < (isFemale ? 0.145f : 0.125f))
                            c = new Color(210, 170, 140, 130); // Front neckline scoop
                        else if (v >= 0.53f)
                            c = isFemale ? new Color(220, 120, 165, 235) : new Color(160, 100, 60, 235); // Belt / Hip band
                        else if (distFromFront < 0.012f)
                            c = new Color(255, 85, 85, 245); // Front centerline (buttons/zipper)
                        else if (MathF.Abs(distFromFront - halfW) < 0.012f)
                            c = new Color(175, 130, 225, 235); // Back seam edge
                        else if (isFemale && v >= 0.21f && v <= 0.33f && MathF.Abs(distFromFront - 0.055f) < 0.030f)
                            c = new Color(255, 145, 190, 235); // Bust contour
                        else
                            c = new Color(240, 200, 90, 220); // Main shirt/jacket body
                    }
                }

                // 2. Tapered Leg & Shoe Island (centered at U = 0.61, V = 0.57..1.00)
                if (v >= 0.57f)
                {
                    float tLeg = (v - 0.57f) / 0.43f;
                    float legHalfW = tLeg > 0.82f ? 0.085f : MathHelper.Lerp(0.110f, 0.062f, tLeg);
                    if (MathF.Abs(u - 0.61f) <= legHalfW)
                        c = tLeg > 0.82f ? new Color(90, 90, 100, 240) : new Color(75, 130, 210, 230);
                }

                // 3. Tapered Sleeve & Forearm Island (centered at U = 0.87, V = 0.14..0.54)
                if (v >= 0.14f && v <= 0.54f)
                {
                    float tArm = (v - 0.14f) / 0.40f;
                    float armHalfW = MathHelper.Lerp(0.130f, 0.068f, tArm);
                    if (MathF.Abs(u - 0.87f) <= armHalfW)
                        c = v <= 0.34f ? new Color(80, 180, 255, 230) : new Color(210, 170, 140, 130);
                }

                if (x % 32 == 0 || y % 32 == 0)
                    c = new Color(255, 255, 255, 120);

                pixels[y * w + x] = c;
            }
        }

        guide.SetData(pixels);
        using FileStream fs = File.Create(path);
        guide.SaveAsPng(fs, w, h);
    }
    private static Texture2D BuildOutfitTexture(GraphicsDevice device, OutfitStyle style)
    {
        const int w = 128;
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
                bool isArmIsland = u >= 0.73f;

                if (isArmIsland)
                {
                    if (v >= 0.14f && v <= 0.34f && style != OutfitStyle.CasualTee)
                    {
                        c = style switch
                        {
                            OutfitStyle.FedSuit => new Color(36, 40, 50),
                            OutfitStyle.FlannelPlaid => ((x / 6 + y / 6) % 2 == 0) ? new Color(245, 245, 245) : new Color(155, 155, 165),
                            OutfitStyle.StreetHoodie => new Color(220, 224, 230),
                            _ => new Color(232, 235, 240)
                        };
                    }
                    else if (v >= 0.14f && v <= 0.25f && style == OutfitStyle.CasualTee)
                    {
                        c = new Color(238, 238, 242);
                    }
                }
                else
                {
                    if (v < 0.085f) c = Color.Transparent;
                    else if (v < 0.53f)
                    {
                        c = style switch
                        {
                            OutfitStyle.FedSuit => new Color(36, 40, 50),
                            OutfitStyle.FlannelPlaid => ((x / 6 + y / 6) % 2 == 0) ? new Color(245, 245, 245) : ((x / 6) % 2 == 0 ? new Color(175, 175, 182) : new Color(125, 125, 134)),
                            OutfitStyle.StreetHoodie => (v > 0.26f && v < 0.33f) ? new Color(248, 248, 250) : new Color(218, 222, 228),
                            OutfitStyle.CasualTee => new Color(238, 238, 242),
                            _ => new Color(232, 235, 240)
                        };

                        float frontDist = MathF.Abs(u - 0.25f);
                        if (style == OutfitStyle.FedSuit && frontDist < 0.045f && v > 0.09f && v < 0.42f)
                            c = frontDist < 0.014f ? Color.Crimson : Color.WhiteSmoke;
                        else if ((style == OutfitStyle.FlannelPlaid || style == OutfitStyle.PlayerWorkwear) && frontDist < 0.011f)
                            c = (y % 10 < 3) ? new Color(55, 55, 62) : new Color(190, 190, 196);
                    }
                    else if (v < 0.57f)
                    {
                        float frontDist = MathF.Abs(u - 0.25f);
                        c = (frontDist < 0.025f && style != OutfitStyle.StreetHoodie) ? new Color(225, 195, 95) : new Color(46, 36, 32);
                    }
                    else if (v < 0.92f)
                    {
                        if (style == OutfitStyle.FedSuit) c = darkSlacks;
                        else if (style == OutfitStyle.StreetHoodie) c = new Color(58, 62, 74);
                        else
                        {
                            int weave = ((x + y) % 3 == 0) ? 12 : 0;
                            c = new Color(denim.R + weave, denim.G + weave, denim.B + weave);
                            if (MathF.Abs(u - 0.12f) < 0.008f || MathF.Abs(u - 0.38f) < 0.008f)
                                c = new Color(205, 165, 80);
                        }
                    }
                    else
                    {
                        c = (style == OutfitStyle.StreetHoodie && v < 0.96f) ? sneakerWhite : shoeDark;
                    }
                }

                pixels[y * w + x] = c;
            }
        }

        tex.SetData(pixels);
        return tex;
    }
}
