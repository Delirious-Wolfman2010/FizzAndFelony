using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using FizzAndFelony.Core;
using FizzAndFelony.Systems;

namespace FizzAndFelony.UI;

public class PhoneUI
{
    public bool IsOpen { get; private set; }
    private int _selectedTab = 0;
    private int _textCursor = 0;
    private int _shopCursor = 0;
    private string _toast = "";

    public void Toggle()
    {
        IsOpen = !IsOpen;
        _toast = "";
    }

    public void Update()
    {
        if (InputManager.IsKeyPressed(Keys.F) || InputManager.IsKeyPressed(Keys.Tab))
        {
            Toggle();
            return;
        }

        if (!IsOpen) return;

        if (InputManager.IsKeyPressed(Keys.Right) || InputManager.IsKeyPressed(Keys.D))
            _selectedTab = (_selectedTab + 1) % 3;
        if (InputManager.IsKeyPressed(Keys.Left) || InputManager.IsKeyPressed(Keys.A))
            _selectedTab = (_selectedTab + 2) % 3;

        if (_selectedTab == 0 && InventorySystem.ActiveOrders.Count > 0)
        {
            if (InputManager.IsKeyPressed(Keys.Down) || InputManager.IsKeyPressed(Keys.S))
                _textCursor = (_textCursor + 1) % InventorySystem.ActiveOrders.Count;
            if (InputManager.IsKeyPressed(Keys.Up) || InputManager.IsKeyPressed(Keys.W))
                _textCursor = (_textCursor + InventorySystem.ActiveOrders.Count - 1) % InventorySystem.ActiveOrders.Count;
        }
        else if (_selectedTab == 1)
        {
            if (InputManager.IsKeyPressed(Keys.Down) || InputManager.IsKeyPressed(Keys.S))
                _shopCursor = (_shopCursor + 1) % RecipeMixer.Catalog.Length;
            if (InputManager.IsKeyPressed(Keys.Up) || InputManager.IsKeyPressed(Keys.W))
                _shopCursor = (_shopCursor + RecipeMixer.Catalog.Length - 1) % RecipeMixer.Catalog.Length;

            if (InputManager.IsKeyPressed(Keys.Enter) || InputManager.IsKeyPressed(Keys.Space))
            {
                var item = RecipeMixer.Catalog[_shopCursor];
                _toast = InventorySystem.BuyIngredient(item)
                    ? $"Ordered {item.Name} (-${item.BuyCost})"
                    : "Not enough cash!";
            }
        }
    }

    public void Draw(SpriteBatch spriteBatch, Texture2D pixel)
    {
        if (!IsOpen) return;

        int phoneW = 300;
        int phoneH = 600;
        int x = ScreenManager.VirtualWidth - phoneW - 24;
        int y = (ScreenManager.VirtualHeight - phoneH) / 2 + 16;

        spriteBatch.Draw(pixel, new Rectangle(x - 5, y - 5, phoneW + 10, phoneH + 10), new Color(30, 34, 42));
        spriteBatch.Draw(pixel, new Rectangle(x, y, phoneW, phoneH), new Color(18, 28, 24));

        spriteBatch.Draw(pixel, new Rectangle(x, y, phoneW, 34), new Color(25, 45, 38));
        FontManager.DrawText(spriteBatch, $"FizzPhone    ${InventorySystem.Cash}", new Vector2(x + 14, y + 10), 14, Color.LimeGreen);

        string[] tabs = { "FizzMessage", "Shop", "Inventory" };
        for (int i = 0; i < tabs.Length; i++)
        {
            Color tabColor = i == _selectedTab ? Color.Gold : Color.Gray;
            FontManager.DrawText(spriteBatch, $"[{tabs[i]}]", new Vector2(x + 14 + i * 136, y + 46), 13, tabColor);
        }

        int bodyY = y + 82;

        if (_selectedTab == 0)
        {
            var orders = InventorySystem.ActiveOrders;
            FontManager.DrawText(spriteBatch, $"ACTIVE ORDERS ({orders.Count}/3) [W/S]:", new Vector2(x + 14, bodyY), 12, Color.Cyan);

            if (orders.Count == 0)
            {
                FontManager.DrawText(spriteBatch, "Waiting for texts...", new Vector2(x + 14, bodyY + 36), 12, Color.Gray);
            }
            else
            {
                if (_textCursor >= orders.Count) _textCursor = 0;

                for (int i = 0; i < orders.Count; i++)
                {
                    var ord = orders[i];
                    Color rowColor = i == _textCursor ? Color.Gold : Color.White;
                    string prefix = i == _textCursor ? ">" : " ";
                    Color timerColor = ord.TimeRemaining < 20f ? Color.Crimson : Color.LimeGreen;

                    FontManager.DrawText(spriteBatch, $"{prefix}{ord.Profile.Name}", new Vector2(x + 10, bodyY + 32 + i * 30), 12, rowColor);
                    FontManager.DrawText(spriteBatch, $"{(int)ord.TimeRemaining}s", new Vector2(x + phoneW - 64, bodyY + 32 + i * 30), 12, timerColor);
                }

                var selected = orders[_textCursor];
                int detailY = bodyY + 142;
                spriteBatch.Draw(pixel, new Rectangle(x + 14, detailY - 8, phoneW - 28, 2), Color.DarkSlateGray);
                FontManager.DrawText(spriteBatch, selected.Profile.RequestText, new Vector2(x + 14, detailY + 10), 10, Color.LightGreen);
                FontManager.DrawText(spriteBatch, $"Wants: {selected.Profile.WantedEffect}", new Vector2(x + 14, detailY + 42), 12, Color.Gold);
                FontManager.DrawText(spriteBatch, $"Bonus Tip: +${selected.Profile.BonusCash}", new Vector2(x + 14, detailY + 72), 12, Color.LimeGreen);
            }
        }
        else if (_selectedTab == 1)
        {
            FontManager.DrawText(spriteBatch, "W/S: Select | ENTER/SPACE: Buy", new Vector2(x + 14, bodyY), 11, Color.Gray);
            for (int i = 0; i < RecipeMixer.Catalog.Length; i++)
            {
                var item = RecipeMixer.Catalog[i];
                int owned = InventorySystem.GetIngredientCount(item.Id);
                Color rowColor = i == _shopCursor ? Color.Gold : Color.White;
                string prefix = i == _shopCursor ? ">" : " ";
                FontManager.DrawText(spriteBatch, $"{prefix}{item.Name} (${item.BuyCost}) x{owned}", new Vector2(x + 10, bodyY + 32 + i * 38), 11, rowColor);
            }
        }
        else
        {
            FontManager.DrawText(spriteBatch, $"BREWED CANS ({InventorySystem.BrewedCans.Count}):", new Vector2(x + 14, bodyY), 12, Color.Cyan);
            for (int i = 0; i < InventorySystem.BrewedCans.Count; i++)
            {
                var can = InventorySystem.BrewedCans[i];
                string marker = i == InventorySystem.EquippedCanIndex ? "*" : " ";
                FontManager.DrawText(spriteBatch, $"{marker}{can.Name} (${can.StreetPrice})", new Vector2(x + 10, bodyY + 32 + i * 32), 11, can.CanColor);
            }
        }

        if (!string.IsNullOrEmpty(_toast))
            FontManager.DrawText(spriteBatch, _toast, new Vector2(x + 14, y + phoneH - 54), 11, Color.Yellow);

        FontManager.DrawText(spriteBatch, "A/D: Switch App | F: Close", new Vector2(x + 14, y + phoneH - 26), 10, Color.Gray);
    }
}
