using System;
using System.IO;
using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace YourProjectName.Core;

public static class FontManager
{
    private static FontSystem _fontSystem;
    public static bool IsLoaded => _fontSystem != null;

    public static void Initialize()
    {
        const string fontPath = "Content/Fonts/MainFont.ttf";
        if (!File.Exists(fontPath))
            return;

        try
        {
            var settings = new FontSystemSettings
            {
                FontResolutionFactor = 2,
                KernelWidth = 2,
                KernelHeight = 2
            };

            var system = new FontSystem(settings);
            system.AddFont(File.ReadAllBytes(fontPath));
            _fontSystem = system;
        }
        catch (Exception)
        {
            _fontSystem = null;
        }
    }

    public static SpriteFontBase GetFont(float size) => _fontSystem?.GetFont(size);

    public static void DrawText(SpriteBatch spriteBatch, string text, Vector2 position, float size, Color color)
    {
        if (!IsLoaded) return;
        SpriteFontBase font = _fontSystem.GetFont(size);
        font.DrawText(spriteBatch, text, position, color);
    }
}
