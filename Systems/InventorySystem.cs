using System.Collections.Generic;
using System.Linq;

namespace FizzAndFelony.Systems;

public class ActiveCustomerOrder
{
    public ResidentProfile Profile { get; init; }
    public float TimeRemaining { get; set; }
}

public static class InventorySystem
{
    public static int Cash { get; set; } = 60;
    public static Dictionary<string, int> Ingredients { get; } = new();
    public static List<CustomSoda> BrewedCans { get; } = new();
    public static int EquippedCanIndex { get; set; } = 0;

    public static List<ActiveCustomerOrder> ActiveOrders { get; } = new();
    private static int _nextProfileCursor = 0;
    private static float _orderSpawnCooldown = 0f;

    public static CustomSoda EquippedCan =>
        BrewedCans.Count > 0 && EquippedCanIndex >= 0 && EquippedCanIndex < BrewedCans.Count
            ? BrewedCans[EquippedCanIndex]
            : null;

    public static void InitializeStartingStock()
    {
        Cash = 100;
        Ingredients.Clear();
        BrewedCans.Clear();
        ActiveOrders.Clear();
        _nextProfileCursor = 0;

        foreach (var item in RecipeMixer.Catalog)
            Ingredients[item.Id] = 0;

        Ingredients["espresso"] = 0;
        Ingredients["glowworm"] = 0;
        Ingredients["helium"] = 0;
        Ingredients["battery"] = 0;

        EnqueueNextOrder();
        EnqueueNextOrder();
        EnqueueNextOrder();
    }

    public static void UpdateOrders(float dt)
    {
        for (int i = ActiveOrders.Count - 1; i >= 0; i--)
        {
            ActiveOrders[i].TimeRemaining -= dt;
            if (ActiveOrders[i].TimeRemaining <= 0f)
            {
                ActiveOrders.RemoveAt(i);
            }
        }

        if (ActiveOrders.Count < 3)
        {
            _orderSpawnCooldown -= dt;
            if (_orderSpawnCooldown <= 0f)
            {
                EnqueueNextOrder();
                _orderSpawnCooldown = 5f;
            }
        }
    }

    private static void EnqueueNextOrder()
    {
        if (ActiveOrders.Count >= 3 || CustomerCatalog.AllResidents.Count == 0) return;

        for (int attempts = 0; attempts < CustomerCatalog.AllResidents.Count; attempts++)
        {
            var candidate = CustomerCatalog.AllResidents[_nextProfileCursor];
            _nextProfileCursor = (_nextProfileCursor + 7) % CustomerCatalog.AllResidents.Count;

            if (!ActiveOrders.Any(o => o.Profile.Id == candidate.Id))
            {
                ActiveOrders.Add(new ActiveCustomerOrder
                {
                    Profile = candidate,
                    TimeRemaining = candidate.DurationSeconds
                });
                return;
            }
        }
    }

    public static ActiveCustomerOrder GetOrderForCustomer(string customerId) =>
        ActiveOrders.FirstOrDefault(o => o.Profile.Id == customerId);

    public static int GetIngredientCount(string id) =>
        Ingredients.TryGetValue(id, out int count) ? count : 0;

    public static bool BuyIngredient(Ingredient item)
    {
        if (Cash < item.BuyCost) return false;
        Cash -= item.BuyCost;
        Ingredients[item.Id] = GetIngredientCount(item.Id) + 1;
        return true;
    }

    public static bool TryBrew(Ingredient ing1, Ingredient ing2, out CustomSoda brewedSoda)
    {
        brewedSoda = null;
        if (ing1.Id == ing2.Id)
        {
            if (GetIngredientCount(ing1.Id) < 2) return false;
            Ingredients[ing1.Id] -= 2;
        }
        else
        {
            if (GetIngredientCount(ing1.Id) < 1 || GetIngredientCount(ing2.Id) < 1) return false;
            Ingredients[ing1.Id] -= 1;
            Ingredients[ing2.Id] -= 1;
        }

        brewedSoda = RecipeMixer.Brew(ing1, ing2);
        BrewedCans.Add(brewedSoda);
        EquippedCanIndex = BrewedCans.Count - 1;
        return true;
    }

    public static void CycleEquippedCan()
    {
        if (BrewedCans.Count == 0) return;
        EquippedCanIndex = (EquippedCanIndex + 1) % BrewedCans.Count;
    }

    public static int SellEquippedCanToCustomer(string customerId, out CustomSoda soldCan, out bool matchedOrder)
    {
        soldCan = EquippedCan;
        matchedOrder = false;
        if (soldCan == null) return 0;

        int payout = soldCan.StreetPrice;
        var order = GetOrderForCustomer(customerId);

        if (order != null && soldCan.SideEffect == order.Profile.WantedEffect)
        {
            payout += order.Profile.BonusCash;
            matchedOrder = true;
            ActiveOrders.Remove(order);
            _orderSpawnCooldown = 4f;
        }

        Cash += payout;
        BrewedCans.RemoveAt(EquippedCanIndex);
        if (EquippedCanIndex >= BrewedCans.Count)
            EquippedCanIndex = BrewedCans.Count - 1;

        return payout;
    }
}
