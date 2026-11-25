using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace YourProjectName.Systems;

public record ResidentProfile(
    string Id,
    string Name,
    bool IsFemale,
    Color CoatColor,
    Color HairColor,
    string RequestText,
    DrinkEffect WantedEffect,
    int BonusCash,
    float DurationSeconds
);

public static class CustomerCatalog
{
    public static readonly List<ResidentProfile> AllResidents = new();

    private static readonly (string Name, bool IsFemale)[] ResidentsData =
    {
        ("Kev Miller", false), ("Maya Chen", true), ("Leo Vance", false), ("Nina Rossi", true),
        ("Toby Brooks", false), ("Zoe Hayes", true), ("Jax Cruz", false), ("Eve Diaz", true),
        ("Gusto Park", false), ("Aria Shaw", true), ("Sam Cole", false), ("Ruby Reed", true),
        ("Owen Ward", false), ("Iris Fox", true), ("Max Stone", false), ("Cleo Bell", true),
        ("Cole West", false), ("Luna Gray", true), ("Finn Hart", false), ("Cora Lane", true),
        ("Jude Miller", false), ("Jade Chen", true), ("Milo Vance", false), ("Nova Rossi", true),
        ("Eli Brooks", false), ("Vera Hayes", true), ("Ezra Cruz", false), ("Sage Diaz", true),
        ("Theo Park", false), ("Wren Shaw", true), ("Kai Cole", false), ("Skye Reed", true),
        ("Ash Ward", false), ("Faye Fox", true), ("Beau Stone", false), ("Tess Bell", true),
        ("Remy West", false), ("Lola Gray", true), ("Dax Hart", false), ("Rory Lane", true),
        ("Nico Miller", false), ("Gwen Chen", true), ("Zane Vance", false), ("Nora Rossi", true),
        ("Kip Brooks", false), ("Pip Hayes", true), ("Bram Cruz", false), ("Fern Diaz", true),
        ("Otis Park", false), ("Dawn Shaw", true), ("Hank Cole", false), ("Bree Reed", true),
        ("Walt Ward", false), ("Joy Fox", true), ("Lou Stone", false), ("Mona Bell", true),
        ("Mack West", false), ("Tara Gray", true), ("Clint Hart", false), ("Liv Lane", true)
    };

    private static readonly Color[] CoatPalette =
    {
        new(195, 65, 55), new(55, 165, 95), new(65, 115, 205), new(215, 165, 50),
        new(155, 75, 185), new(220, 115, 55), new(70, 175, 185), new(180, 85, 125),
        new(115, 145, 75), new(95, 105, 130), new(205, 195, 180), new(135, 80, 60)
    };

    private static readonly Color[] HairPalette =
    {
        new(42, 32, 26), new(95, 62, 38), new(185, 140, 65), new(145, 55, 38),
        new(30, 30, 35), new(165, 160, 155), new(115, 75, 45), new(75, 45, 32)
    };

    public static void Initialize()
    {
        AllResidents.Clear();

        for (int i = 0; i < ResidentsData.Length; i++)
        {
            var (fullName, isFemale) = ResidentsData[i];
            Color coat = CoatPalette[i % CoatPalette.Length];
            Color hair = HairPalette[(i * 3) % HairPalette.Length];

            DrinkEffect effect = (i % 3) switch
            {
                0 => DrinkEffect.SuperSpeed,
                1 => DrinkEffect.RadioactiveGlow,
                _ => DrinkEffect.Levitate
            };

            string line = effect switch
            {
                DrinkEffect.SuperSpeed => "Need a speed boost ASAP!",
                DrinkEffect.RadioactiveGlow => "Hook me up with that neon glow!",
                _ => "I wanna float off the sidewalk!"
            };

            int bonus = 20 + (i % 4) * 5;
            float duration = 85f + (i % 5) * 10f;

            AllResidents.Add(new ResidentProfile(
                $"res_{i}",
                fullName,
                isFemale,
                coat,
                hair,
                line,
                effect,
                bonus,
                duration
            ));
        }
    }
}
