using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace YourProjectName.Core;

public static class SpriteGenerator
{
    public static Texture2D CreateCharacterSheet(
        GraphicsDevice device,
        Color coatColor,
        Color hairOrHatColor,
        bool isFemale = false,
        bool isFed = false,
        bool wearHat = false)
    {
        const int frameW = 64;
        const int frameH = 96;
        const int frames = 4;
        int totalW = frameW * frames;

        Texture2D sheet = new(device, totalW, frameH);
        Color[] data = new Color[totalW * frameH];

        Color skinBase = new(238, 198, 168);
        Color skinShadow = new(208, 162, 132);
        Color coatShadow = Color.Lerp(coatColor, Color.Black, 0.28f);
        Color coatHighlight = Color.Lerp(coatColor, Color.White, 0.18f);
        Color pantsColor = isFemale && !isFed ? new Color(45, 52, 72) : new Color(34, 36, 44);

        for (int f = 0; f < frames; f++)
        {
            int ox = f * frameW;
            int bob = (f == 1 || f == 3) ? 3 : 0;
            int leftLegShift = f == 1 ? -4 : (f == 3 ? 4 : 0);
            int rightLegShift = f == 1 ? 4 : (f == 3 ? -4 : 0);

            // Back hair for female characters
            if (isFemale && !isFed)
            {
                FillRoundedRect(data, totalW, ox + 17, 16 + bob, 30, 32, 8, Color.Lerp(hairOrHatColor, Color.Black, 0.2f));
            }

            // Legs & Shoes
            FillRoundedRect(data, totalW, ox + 21 + leftLegShift, 66, 8, 24, 3, pantsColor);
            FillRoundedRect(data, totalW, ox + 35 + rightLegShift, 66, 8, 24, 3, pantsColor);
            FillRoundedRect(data, totalW, ox + 20 + leftLegShift, 87, 11, 6, 2, new Color(25, 25, 28));
            FillRoundedRect(data, totalW, ox + 34 + rightLegShift, 87, 11, 6, 2, new Color(25, 25, 28));

            // Torso / Coat (tapered waist for female, broader shoulders for male)
            if (isFemale && !isFed)
            {
                FillRoundedRect(data, totalW, ox + 18, 36 + bob, 28, 18, 6, coatColor);
                FillRoundedRect(data, totalW, ox + 16, 50 + bob, 32, 20, 7, coatColor);
                FillRect(data, totalW, ox + 20, 50 + bob, 24, 3, coatShadow);
            }
            else
            {
                FillRoundedRect(data, totalW, ox + 15, 36 + bob, 34, 34, 7, coatColor);
                FillRect(data, totalW, ox + 16, 38 + bob, 4, 28, coatHighlight);
                FillRect(data, totalW, ox + 44, 38 + bob, 4, 28, coatShadow);
            }

            // Shirt / Lapel / Tie
            if (isFed)
            {
                FillRect(data, totalW, ox + 28, 37 + bob, 8, 20, Color.White);
                FillRect(data, totalW, ox + 31, 39 + bob, 3, 16, Color.Crimson);
            }
            else
            {
                FillRect(data, totalW, ox + 29, 37 + bob, 6, 16, Color.Lerp(coatColor, Color.White, 0.35f));
            }

            // Arms
            FillRoundedRect(data, totalW, ox + 11, 38 + bob - rightLegShift / 2, 6, 24, 3, coatShadow);
            FillRoundedRect(data, totalW, ox + 47, 38 + bob - leftLegShift / 2, 6, 24, 3, coatColor);
            FillCircle(data, totalW, ox + 14, 63 + bob - rightLegShift / 2, 3, skinShadow);
            FillCircle(data, totalW, ox + 50, 63 + bob - leftLegShift / 2, 3, skinBase);

            // Neck & Head
            FillRect(data, totalW, ox + 28, 30 + bob, 8, 7, skinShadow);
            FillCircle(data, totalW, ox + 32, 21 + bob, 12, skinBase);

            // Natural Eyes (White Sclera + Dark Iris + Eyebrows)
            if (isFed)
            {
                FillRoundedRect(data, totalW, ox + 24, 18 + bob, 18, 6, 2, new Color(18, 20, 24));
                FillRect(data, totalW, ox + 26, 19 + bob, 5, 2, new Color(60, 70, 85));
                FillRect(data, totalW, ox + 35, 19 + bob, 5, 2, new Color(60, 70, 85));
            }
            else
            {
                // Eyebrows
                FillRect(data, totalW, ox + 25, 15 + bob, 5, 1, Color.Lerp(hairOrHatColor, Color.Black, 0.4f));
                FillRect(data, totalW, ox + 35, 15 + bob, 5, 1, Color.Lerp(hairOrHatColor, Color.Black, 0.4f));

                // Left Eye (Sclera + Iris)
                FillRect(data, totalW, ox + 25, 18 + bob, 5, 4, Color.White);
                FillRect(data, totalW, ox + 27, 18 + bob, 3, 4, new Color(35, 28, 24));
                SetPixel(data, totalW, ox + 28, 19 + bob, Color.White);

                // Right Eye (Sclera + Iris)
                FillRect(data, totalW, ox + 35, 18 + bob, 5, 4, Color.White);
                FillRect(data, totalW, ox + 37, 18 + bob, 3, 4, new Color(35, 28, 24));
                SetPixel(data, totalW, ox + 38, 19 + bob, Color.White);

                // Subtle Nose & Smile
                FillRect(data, totalW, ox + 33, 22 + bob, 2, 3, skinShadow);
                FillRect(data, totalW, ox + 30, 27 + bob, 5, 1, new Color(175, 115, 105));
            }

            // Hair or Brewer Hat
            if (wearHat)
            {
                FillRoundedRect(data, totalW, ox + 16, 11 + bob, 32, 4, 2, hairOrHatColor);
                FillRoundedRect(data, totalW, ox + 21, 4 + bob, 22, 8, 4, hairOrHatColor);
            }
            else if (isFemale && !isFed)
            {
                FillRoundedRect(data, totalW, ox + 20, 8 + bob, 24, 8, 4, hairOrHatColor);
                FillRoundedRect(data, totalW, ox + 19, 12 + bob, 6, 22, 3, hairOrHatColor);
            }
            else
            {
                FillRoundedRect(data, totalW, ox + 20, 8 + bob, 24, 7, 4, hairOrHatColor);
            }
        }

        sheet.SetData(data);
        return sheet;
    }
    public static Texture2D CreateCauldronTexture(GraphicsDevice device)
    {
        const int w = 96;
        const int h = 96;
        Texture2D tex = new(device, w, h);
        Color[] data = new Color[w * h];

        Color ironDark = new(38, 42, 50);
        Color ironMid = new(58, 64, 74);
        Color ironLight = new(92, 100, 114);
        Color brewBright = new(95, 255, 85);
        Color brewDeep = new(30, 185, 55);

        // Glowing toxic bubbles floating above cauldron
        FillCircle(data, w, 36, 12, 5, brewBright);
        FillCircle(data, w, 34, 10, 2, Color.White);
        FillCircle(data, w, 58, 16, 4, brewDeep);
        FillCircle(data, w, 48, 7, 3, brewBright);

        // Cauldron Legs & Glowing Fire Embers
        FillRoundedRect(data, w, 22, 76, 10, 16, 3, ironDark);
        FillRoundedRect(data, w, 64, 76, 10, 16, 3, ironDark);
        FillCircle(data, w, 48, 86, 12, Color.OrangeRed);
        FillCircle(data, w, 48, 87, 7, Color.Gold);

        // Cast-Iron Pot Belly
        FillCircle(data, w, 48, 56, 30, ironDark);
        FillCircle(data, w, 45, 54, 26, ironMid);
        FillCircle(data, w, 36, 48, 8, ironLight);

        // Side Handles
        FillRoundedRect(data, w, 10, 44, 10, 14, 4, ironLight);
        FillRoundedRect(data, w, 76, 44, 10, 14, 4, ironLight);

        // Cauldron Rim & Overflowing Glowing Brew
        FillRoundedRect(data, w, 16, 26, 64, 9, 4, ironLight);
        FillRoundedRect(data, w, 20, 22, 56, 7, 3, brewBright);
        FillRoundedRect(data, w, 24, 28, 7, 16, 3, brewBright);
        FillRoundedRect(data, w, 64, 28, 6, 12, 3, brewDeep);

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateBrickTexture(GraphicsDevice device)
    {
        const int size = 128;
        Texture2D tex = new(device, size, size);
        Color[] data = new Color[size * size];

        Color mortar = new(58, 54, 56);
        Color brickA = new(132, 74, 66);
        Color brickB = new(114, 62, 56);

        for (int y = 0; y < size; y++)
        {
            int row = y / 16;
            bool isMortarY = (y % 16 < 2);
            int shift = (row % 2) * 16;

            for (int x = 0; x < size; x++)
            {
                bool isMortarX = ((x + shift) % 32 < 2);
                if (isMortarY || isMortarX)
                    data[y * size + x] = mortar;
                else
                    data[y * size + x] = ((x + shift) / 32 + row) % 2 == 0 ? brickA : brickB;
            }
        }

        // Smooth framed apartment windows
        DrawWindow(data, size, 18, 18, 26, 34, new Color(235, 200, 105));
        DrawWindow(data, size, 82, 74, 26, 34, new Color(95, 140, 185));

        tex.SetData(data);
        return tex;
    }

    private static void DrawWindow(Color[] data, int stride, int x, int y, int w, int h, Color glassColor)
    {
        FillRoundedRect(data, stride, x - 3, y - 3, w + 6, h + 6, 3, new Color(40, 44, 52));
        FillRect(data, stride, x, y, w, h, glassColor);
        FillRect(data, stride, x + w / 2 - 1, y, 2, h, new Color(40, 44, 52));
        FillRect(data, stride, x, y + h / 2 - 1, w, 2, new Color(40, 44, 52));
    }

    public static Texture2D CreateDoorTexture(GraphicsDevice device, bool isWarehouseDoor)
    {
        const int w = 64;
        const int h = 96;
        Texture2D tex = new(device, w, h);
        Color[] data = new Color[w * h];

        if (isWarehouseDoor)
        {
            FillRect(data, w, 0, 0, w, h, new Color(45, 220, 85));
            FillRect(data, w, 4, 4, w - 8, h - 4, new Color(75, 82, 92));
            for (int y = 12; y < h; y += 10)
                FillRect(data, w, 6, y, w - 12, 3, new Color(48, 54, 62));
        }
        else
        {
            FillRoundedRect(data, w, 0, 0, w, h, 4, new Color(48, 38, 32));
            FillRoundedRect(data, w, 5, 5, w - 10, h - 5, 3, new Color(118, 78, 52));
            FillRoundedRect(data, w, 14, 14, w - 28, 26, 3, new Color(175, 210, 225));
            FillCircle(data, w, w - 14, 54, 3, Color.Gold);
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateCrateTexture(GraphicsDevice device)
    {
        const int size = 64;
        Texture2D tex = new(device, size, size);
        Color[] data = new Color[size * size];

        Color woodDark = new(115, 78, 45);
        Color woodLight = new(160, 115, 70);

        FillRoundedRect(data, size, 0, 0, size, size, 4, woodDark);
        FillRect(data, size, 7, 7, size - 14, size - 14, woodLight);
        for (int i = 7; i < size - 7; i++)
        {
            FillRect(data, size, i - 2, i - 2, 4, 4, woodDark);
            FillRect(data, size, size - 1 - i - 2, i - 2, 4, 4, woodDark);
        }

        tex.SetData(data);
        return tex;
    }

    private static void FillCircle(Color[] data, int stride, int cx, int cy, int radius, Color color)
    {
        int rSq = radius * radius;
        for (int y = cy - radius; y <= cy + radius; y++)
            for (int x = cx - radius; x <= cx + radius; x++)
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= rSq)
                    SetPixel(data, stride, x, y, color);
    }

    private static void FillRoundedRect(Color[] data, int stride, int x, int y, int w, int h, int r, Color color)
    {
        for (int py = y; py < y + h; py++)
            for (int px = x; px < x + w; px++)
                SetPixel(data, stride, px, py, color);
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
