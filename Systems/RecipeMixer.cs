using Microsoft.Xna.Framework;

namespace FizzAndFelony.Systems;

public enum DrinkEffect
{
    None,
    SuperSpeed,
    Levitate,
    RadioactiveGlow,
    MegaSize,
    TinyShrink,
    DiscoRainbow
}

public record Ingredient(
    string Id,
    string Name,
    string Prefix,
    int BuyCost,
    int PotencyBonus,
    int PriceBonus,
    Color Tint,
    DrinkEffect Effect
);

public class CustomSoda
{
    public string Name { get; init; }
    public int Potency { get; init; }
    public int StreetPrice { get; init; }
    public Color CanColor { get; init; }
    public DrinkEffect SideEffect { get; init; }
}

public static class RecipeMixer
{
    public static readonly Ingredient[] Catalog =
    {
        new("espresso", "Espresso Dust", "Turbo", 8, 35, 14, Color.OrangeRed, DrinkEffect.SuperSpeed),
        new("glowworm", "Glow-Worm Goo", "Neon", 12, 45, 20, Color.LimeGreen, DrinkEffect.RadioactiveGlow),
        new("helium", "Helium Fizz", "Cloud-9", 15, 50, 24, Color.Cyan, DrinkEffect.Levitate),
        new("battery", "Battery Acid", "Volt", 20, 70, 32, Color.Yellow, DrinkEffect.SuperSpeed),
        new("titan", "Titan Whey", "Colossus", 24, 75, 36, Color.SandyBrown, DrinkEffect.MegaSize),
        new("pixie", "Pixie Powder", "Micro", 22, 68, 34, Color.HotPink, DrinkEffect.TinyShrink),
        new("prism", "Prism Syrup", "Disco", 28, 85, 42, Color.MediumPurple, DrinkEffect.DiscoRainbow),
        new("nitro", "Chili Nitro", "Inferno", 32, 95, 48, Color.Crimson, DrinkEffect.SuperSpeed)
    };

    public static CustomSoda Brew(Ingredient baseItem, Ingredient additive)
    {
        Color mixedColor = Color.Lerp(baseItem.Tint, additive.Tint, 0.5f);
        DrinkEffect primaryEffect = additive.Effect != DrinkEffect.None ? additive.Effect : baseItem.Effect;

        string specialName = GetSignatureRecipeName(baseItem.Id, additive.Id);
        int bonusPrice = specialName != null ? 18 : 0;

        return new CustomSoda
        {
            Name = specialName ?? $"{baseItem.Prefix} {additive.Prefix} Blast",
            Potency = baseItem.PotencyBonus + additive.PotencyBonus + (specialName != null ? 25 : 0),
            StreetPrice = 15 + baseItem.PriceBonus + additive.PriceBonus + bonusPrice,
            CanColor = mixedColor,
            SideEffect = primaryEffect
        };
    }

    private static string GetSignatureRecipeName(string idA, string idB)
    {
        bool HasPair(string x, string y) => (idA == x && idB == y) || (idA == y && idB == x);

        if (HasPair("espresso", "battery")) return "Heartstopper Surge";
        if (HasPair("glowworm", "prism")) return "Chernobyl Rave";
        if (HasPair("helium", "pixie")) return "Balloon Goblin";
        if (HasPair("titan", "nitro")) return "Kaiju Meltdown";
        if (HasPair("prism", "helium")) return "Aurora Skywalk";
        if (HasPair("titan", "pixie")) return "Paradox Punch";
        return null;
    }
}
