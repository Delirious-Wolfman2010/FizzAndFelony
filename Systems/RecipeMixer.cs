using Microsoft.Xna.Framework;

namespace YourProjectName.Systems;

public enum DrinkEffect
{
    None,
    SuperSpeed,
    Levitate,
    RadioactiveGlow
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
        new("battery", "Battery Acid", "Volt", 20, 70, 32, Color.Yellow, DrinkEffect.SuperSpeed)
    };

    public static CustomSoda Brew(Ingredient baseItem, Ingredient additive)
    {
        Color mixedColor = Color.Lerp(baseItem.Tint, additive.Tint, 0.5f);
        DrinkEffect primaryEffect = additive.Effect != DrinkEffect.None ? additive.Effect : baseItem.Effect;

        return new CustomSoda
        {
            Name = $"{baseItem.Prefix} {additive.Prefix} Blast",
            Potency = baseItem.PotencyBonus + additive.PotencyBonus,
            StreetPrice = 15 + baseItem.PriceBonus + additive.PriceBonus,
            CanColor = mixedColor,
            SideEffect = primaryEffect
        };
    }
}
