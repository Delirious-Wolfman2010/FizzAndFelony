using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace FizzAndFelony.Core;

public static class SpriteGenerator
{
    private static float Hash(int x, int y)
    {
        int n = x * 374761393 + y * 668265263;
        n = (n ^ (n >> 13)) * 1274126177;
        return ((n ^ (n >> 16)) & 0x7fffffff) / (float)int.MaxValue;
    }

    public static Texture2D CreateBrickTexture(GraphicsDevice device)
    {
        const int size = 256;
        Texture2D tex = new(device, size, size);
        Color[] data = new Color[size * size];

        Color mortarDark = new(44, 42, 46);
        Color mortarLight = new(68, 66, 70);

        for (int y = 0; y < size; y++)
        {
            int row = y / 16;
            int localY = y % 16;
            bool isMortarY = localY < 2;
            int shift = (row % 2) * 24;

            for (int x = 0; x < size; x++)
            {
                int sx = (x + shift) % size;
                int col = sx / 48;
                int localX = sx % 48;
                bool isMortarX = localX < 2;

                float noise = (Hash(x, y) - 0.5f) * 18f;

                if (isMortarY || isMortarX)
                {
                    Color m = localY == 0 ? mortarDark : mortarLight;
                    data[y * size + x] = ShiftColor(m, noise * 0.5f);
                    continue;
                }

                float brickVar = Hash(col * 17 + row, row * 31);
                Color baseBrick = brickVar < 0.33f
                    ? new Color(148, 76, 64)
                    : (brickVar < 0.66f ? new Color(128, 64, 56) : new Color(114, 58, 52));

                // Top bevel highlight and bottom shadow per brick
                if (localY == 2) noise += 16f;
                else if (localY == 15) noise -= 16f;
                if (localX == 2) noise += 10f;
                else if (localX == 47) noise -= 10f;

                data[y * size + x] = ShiftColor(baseBrick, noise);
            }
        }

        // Detailed recessed apartment windows
        DrawWindow(data, size, 32, 32, 52, 68, new Color(240, 205, 110));
        DrawWindow(data, size, 164, 144, 52, 68, new Color(85, 130, 175));

        tex.SetData(data);
        return tex;
    }

    private static void DrawWindow(Color[] data, int stride, int x, int y, int w, int h, Color glassColor)
    {
        FillRect(data, stride, x - 5, y - 5, w + 10, h + 10, new Color(36, 40, 48));
        FillRect(data, stride, x - 6, y + h + 2, w + 12, 5, new Color(85, 90, 100)); // Window sill
        FillRect(data, stride, x, y, w, h, glassColor);

        // Glass reflection gradient
        for (int py = 0; py < h; py++)
            for (int px = 0; px < w; px++)
                if (px + py < w * 0.55f)
                    SetPixel(data, stride, x + px, y + py, Color.Lerp(glassColor, Color.White, 0.18f));

        // Mullions
        FillRect(data, stride, x + w / 2 - 2, y, 4, h, new Color(36, 40, 48));
        FillRect(data, stride, x, y + h / 2 - 2, w, 4, new Color(36, 40, 48));
    }

    public static Texture2D CreateDoorTexture(GraphicsDevice device, bool isWarehouseDoor)
    {
        const int w = 96;
        const int h = 144;
        Texture2D tex = new(device, w, h);
        Color[] data = new Color[w * h];

        if (isWarehouseDoor)
        {
            FillRect(data, w, 0, 0, w, h, new Color(40, 210, 85));
            FillRect(data, w, 5, 5, w - 10, h - 5, new Color(68, 75, 86));
            for (int y = 14; y < h; y += 12)
            {
                FillRect(data, w, 8, y, w - 16, 3, new Color(42, 48, 56));
                FillRect(data, w, 8, y + 3, w - 16, 2, new Color(92, 100, 112));
            }
        }
        else
        {
            FillRect(data, w, 0, 0, w, h, new Color(42, 32, 26));
            FillRect(data, w, 6, 6, w - 12, h - 6, new Color(118, 76, 48));
            FillRect(data, w, 16, 16, w - 32, 38, new Color(175, 210, 225));
            FillRect(data, w, 16, 66, w - 32, 54, new Color(96, 60, 38));
            FillCircle(data, w, w - 16, 78, 4, Color.Gold);
        }

        tex.SetData(data);
        return tex;
    }
    public static Texture2D CreateCrateTexture(GraphicsDevice device)
    {
        const int size = 128;
        Texture2D tex = new(device, size, size);
        Color[] data = new Color[size * size];

        Color frameDark = new(96, 62, 34);
        Color plankBase = new(162, 114, 68);

        // Horizontal wood planks with subtle grain & plank seams
        for (int y = 0; y < size; y++)
        {
            int plank = y / 21;
            bool seam = (y % 21 == 0);
            float plankShade = (Hash(plank, 7) - 0.5f) * 14f;

            for (int x = 0; x < size; x++)
            {
                float grain = MathF.Sin(y * 0.7f + Hash(x / 4, y) * 1.5f) * 6f + (Hash(x, y) - 0.5f) * 10f;
                Color c = seam ? frameDark : ShiftColor(plankBase, plankShade + grain);
                data[y * size + x] = c;
            }
        }

        // Heavy outer wooden frame + diagonal brace
        FillRect(data, size, 0, 0, size, 12, frameDark);
        FillRect(data, size, 0, size - 12, size, 12, frameDark);
        FillRect(data, size, 0, 0, 12, size, frameDark);
        FillRect(data, size, size - 12, 0, 12, size, frameDark);

        for (int i = 12; i < size - 12; i++)
        {
            FillRect(data, size, i - 4, i - 4, 8, 8, frameDark);
        }

        // Dark iron corner brackets + rivets
        Color iron = new(44, 48, 56);
        FillRect(data, size, 0, 0, 18, 18, iron);
        FillRect(data, size, size - 18, 0, 18, 18, iron);
        FillRect(data, size, 0, size - 18, 18, 18, iron);
        FillRect(data, size, size - 18, size - 18, 18, 18, iron);

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateConcreteTexture(GraphicsDevice device)
    {
        const int size = 128;
        Texture2D tex = new(device, size, size);
        Color[] data = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            bool jointY = (y % 64 == 0);
            for (int x = 0; x < size; x++)
            {
                bool jointX = (x % 64 == 0);
                float speck = (Hash(x, y) - 0.5f) * 16f;
                Color baseCol = (jointX || jointY) ? new Color(46, 50, 56) : new Color(74, 80, 88);
                data[y * size + x] = ShiftColor(baseCol, speck);
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateAsphaltTexture(GraphicsDevice device)
    {
        const int size = 128;
        Texture2D tex = new(device, size, size);
        Color[] data = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float grit = (Hash(x, y) - 0.5f) * 20f;
                data[y * size + x] = ShiftColor(new Color(52, 56, 64), grit);
            }
        }

        tex.SetData(data);
        return tex;
    }

    private static Color ShiftColor(Color c, float delta)
    {
        int r = Math.Clamp((int)(c.R + delta), 0, 255);
        int g = Math.Clamp((int)(c.G + delta), 0, 255);
        int b = Math.Clamp((int)(c.B + delta), 0, 255);
        return new Color(r, g, b, c.A);
    }

    private static void FillCircle(Color[] data, int stride, int cx, int cy, int radius, Color color)
    {
        int rSq = radius * radius;
        for (int y = cy - radius; y <= cy + radius; y++)
            for (int x = cx - radius; x <= cx + radius; x++)
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= rSq)
                    SetPixel(data, stride, x, y, color);
    }

    private static void FillRect(Color[] data, int stride, int x, int y, int w, int h, Color color)
    {
        for (int py = y; py < y + h; py++)
            for (int px = x; px < x + w; px++)
                SetPixel(data, stride, px, py, color);
    }

    private static void SetPixel(Color[] data, int stride, int x, int y, Color color)
    {
        int maxH = data.Length / stride;
        if (x >= 0 && x < stride && y >= 0 && y < maxH)
            data[y * stride + x] = color;
    }
}
