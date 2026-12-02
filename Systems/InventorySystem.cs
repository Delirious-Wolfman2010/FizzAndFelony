using System;
using System.Collections.Generic;
using System.Linq;

namespace FizzAndFelony.Systems;

public enum OrderThreadState
{
    PendingOffer,
    Accepted,
    Rescinded
}

public class ActiveCustomerOrder
{
    public ResidentProfile Profile { get; init; }
    public OrderThreadState State { get; set; } = OrderThreadState.PendingOffer;
    public float TimeRemaining { get; set; }
    public string FollowUpText { get; set; }
    public bool IsUnread { get; set; } = true;
}

public static class InventorySystem
{
    public static int Cash { get; set; } = 60;
    public static Dictionary<string, int> Ingredients { get; } = new();
    public static List<CustomSoda> BrewedCans { get; } = new();
    public static int EquippedCanIndex { get; set; } = 0;
    public static bool HasUnseenStash { get; set; } = false;

    public static List<ActiveCustomerOrder> ActiveOrders { get; } = new();

    private static readonly Dictionary<string, float> _customerCooldowns = new();
    private static readonly Random _rng = new();
    private static float _nextOfferTimer = 8f;

    private static readonly string[] RescindLines =
    {
        "Nevermind, took too long. Found someone else.",
        "Forget it, my break is over anyway.",
        "Hello?? Nvm, I'll hit someone else up.",
        "Too slow man, deal's off."
    };

    public static CustomSoda EquippedCan =>
        BrewedCans.Count > 0 && EquippedCanIndex >= 0 && EquippedCanIndex < BrewedCans.Count
            ? BrewedCans[EquippedCanIndex]
            : null;

    public static bool HasUnreadMessages =>
        ActiveOrders.Any(o => o.IsUnread);

    public static int PendingOfferCount =>
        ActiveOrders.Count(o => o.State == OrderThreadState.PendingOffer);

    public static int AcceptedOrderCount =>
        ActiveOrders.Count(o => o.State == OrderThreadState.Accepted);

    public static void MarkAllMessagesRead()
    {
        foreach (var ord in ActiveOrders)
            ord.IsUnread = false;
    }

    public static void InitializeStartingStock()
    {
        Cash = 100;
        Ingredients.Clear();
        BrewedCans.Clear();
        ActiveOrders.Clear();
        _customerCooldowns.Clear();
        HasUnseenStash = false;

        foreach (var item in RecipeMixer.Catalog)
            Ingredients[item.Id] = 0;

        _nextOfferTimer = 8f;
    }

    public static void UpdateOrders(float dt)
    {
        if (_customerCooldowns.Count > 0)
        {
            var keys = _customerCooldowns.Keys.ToList();
            foreach (var k in keys)
            {
                _customerCooldowns[k] -= dt;
                if (_customerCooldowns[k] <= 0f)
                    _customerCooldowns.Remove(k);
            }
        }

        for (int i = ActiveOrders.Count - 1; i >= 0; i--)
        {
            var ord = ActiveOrders[i];
            ord.TimeRemaining -= dt;

            if (ord.TimeRemaining <= 0f)
            {
                if (ord.State == OrderThreadState.PendingOffer)
                {
                    ord.State = OrderThreadState.Rescinded;
                    ord.FollowUpText = RescindLines[_rng.Next(RescindLines.Length)];
                    ord.TimeRemaining = 14f;
                    ord.IsUnread = true;
                    _customerCooldowns[ord.Profile.Id] = 240f;
                }
                else
                {
                    _customerCooldowns[ord.Profile.Id] = 180f;
                    ActiveOrders.RemoveAt(i);
                }
            }
        }

        int liveThreads = ActiveOrders.Count(o => o.State != OrderThreadState.Rescinded);
        if (liveThreads < 3)
        {
            _nextOfferTimer -= dt;
            if (_nextOfferTimer <= 0f)
            {
                TrySpawnNewOffer();
                _nextOfferTimer = 28f + (float)_rng.NextDouble() * 20f;
            }
        }
    }

    private static void TrySpawnNewOffer()
    {
        if (CustomerCatalog.AllResidents.Count == 0) return;

        var eligible = CustomerCatalog.AllResidents
            .Where(r => !ActiveOrders.Any(o => o.Profile.Id == r.Id) && !_customerCooldowns.ContainsKey(r.Id))
            .ToList();

        if (eligible.Count == 0) return;

        var chosen = eligible[_rng.Next(eligible.Count)];
        ActiveOrders.Add(new ActiveCustomerOrder
        {
            Profile = chosen,
            State = OrderThreadState.PendingOffer,
            TimeRemaining = 45f,
            IsUnread = true
        });
    }

    public static bool AcceptOrder(ActiveCustomerOrder order)
    {
        if (order == null || order.State != OrderThreadState.PendingOffer)
            return false;

        order.State = OrderThreadState.Accepted;
        order.TimeRemaining = order.Profile.DurationSeconds;
        order.FollowUpText = "Bet, meet me on the block. Don't get caught.";
        order.IsUnread = false;
        return true;
    }

    public static void DeclineOrder(ActiveCustomerOrder order)
    {
        if (order == null) return;
        _customerCooldowns[order.Profile.Id] = 210f;
        ActiveOrders.Remove(order);
    }

    public static ActiveCustomerOrder GetOrderForCustomer(string customerId) =>
        ActiveOrders.FirstOrDefault(o => o.Profile.Id == customerId && o.State == OrderThreadState.Accepted);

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
        HasUnseenStash = true;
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
            _customerCooldowns[customerId] = 240f;
            ActiveOrders.Remove(order);
        }

        Cash += payout;
        BrewedCans.RemoveAt(EquippedCanIndex);
        if (EquippedCanIndex >= BrewedCans.Count)
            EquippedCanIndex = BrewedCans.Count - 1;

        return payout;
    }
}
