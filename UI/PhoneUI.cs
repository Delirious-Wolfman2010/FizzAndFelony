using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using FizzAndFelony.Core;
using FizzAndFelony.Entities;
using FizzAndFelony.Scenes;
using FizzAndFelony.Systems;

namespace FizzAndFelony.UI;

public enum PhoneApp
{
    Home = 0,
    Messages = 1,
    Shop = 2,
    Stash = 3,
    Recipes = 4,
    Maps = 5,
    Settings = 6
}

public class PhoneUI
{
    public bool IsOpen { get; private set; }
    private PhoneApp _currentApp = PhoneApp.Home;
    private int _textCursor = 0;
    private int _shopScroll = 0;
    private int _recipeScroll = 0;
    private int _lastWheelValue = 0;
    private float _wheelAccumulator = 0f;
    private string _toast = "";
    private readonly int[] _cart = new int[RecipeMixer.Catalog.Length];

    private const int PhoneW = 360;
    private const int PhoneH = 660;

    private static Rectangle GetPhoneRect() => new(
        (ScreenManager.VirtualWidth - PhoneW) / 2,
        (ScreenManager.VirtualHeight - PhoneH) / 2,
        PhoneW,
        PhoneH
    );

    public void Toggle()
    {
        IsOpen = !IsOpen;
        _toast = "";
        if (IsOpen)
        {
            _lastWheelValue = Mouse.GetState().ScrollWheelValue;
            _wheelAccumulator = 0f;
            if (_currentApp == PhoneApp.Messages) InventorySystem.MarkAllMessagesRead();
            if (_currentApp == PhoneApp.Stash) InventorySystem.HasUnseenStash = false;
        }
    }

    private int GetCartTotalCost()
    {
        int total = 0;
        for (int i = 0; i < RecipeMixer.Catalog.Length && i < _cart.Length; i++)
            total += _cart[i] * RecipeMixer.Catalog[i].BuyCost;
        return total;
    }

    private int GetCartTotalItems()
    {
        int count = 0;
        for (int i = 0; i < _cart.Length; i++)
            count += _cart[i];
        return count;
    }

    private void ClearCart() => Array.Clear(_cart, 0, _cart.Length);
    private void CheckoutCart()
    {
        int totalItems = GetCartTotalItems();
        int totalCost = GetCartTotalCost();

        if (totalItems == 0) { _toast = "Cart is empty!"; return; }
        if (InventorySystem.Cash < totalCost)
        {
            _toast = $"Need ${totalCost} (short ${totalCost - InventorySystem.Cash})!";
            return;
        }

        int bought = 0;
        for (int i = 0; i < RecipeMixer.Catalog.Length && i < _cart.Length; i++)
        {
            var item = RecipeMixer.Catalog[i];
            for (int q = 0; q < _cart[i]; q++)
                if (InventorySystem.BuyIngredient(item)) bought++;
        }

        ClearCart();
        _toast = $"Purchased {bought} item{(bought == 1 ? "" : "s")} (-${totalCost})";
    }

    private static Rectangle GetAppIconRect(Rectangle phoneRect, int index)
    {
        int col = index % 2;
        int row = index / 2;
        const int iconSize = 112;
        const int gapX = 28;
        const int gapY = 22;
        int startX = phoneRect.X + (PhoneW - (iconSize * 2 + gapX)) / 2;
        int startY = phoneRect.Y + 102;
        return new Rectangle(startX + col * (iconSize + gapX), startY + row * (iconSize + gapY), iconSize, iconSize);
    }

    private void OpenApp(PhoneApp app)
    {
        _currentApp = app;
        _toast = "";
        if (app == PhoneApp.Messages) InventorySystem.MarkAllMessagesRead();
        if (app == PhoneApp.Stash) InventorySystem.HasUnseenStash = false;
    }

    public void Update()
    {
        int currentWheel = Mouse.GetState().ScrollWheelValue;
        int wheelDelta = currentWheel - _lastWheelValue;
        _lastWheelValue = currentWheel;

        if (KeybindManager.IsActionPressed(GameAction.Phone) || InputManager.IsKeyPressed(Keys.Tab))
        {
            Toggle();
            return;
        }

        if (!IsOpen) return;

        if (InputManager.IsKeyPressed(Keys.Escape) || InputManager.IsButtonPressed(Buttons.B))
        {
            if (_currentApp != PhoneApp.Home) OpenApp(PhoneApp.Home);
            else Toggle();
            return;
        }

        Point mouse = InputManager.VirtualMousePosition;
        bool leftClick = InputManager.IsLeftMousePressed();
        Rectangle phoneRect = GetPhoneRect();

        int scrollSteps = 0;
        if (wheelDelta != 0 && phoneRect.Contains(mouse))
        {
            _wheelAccumulator += wheelDelta;
            while (_wheelAccumulator >= 40f)
            {
                scrollSteps--;
                _wheelAccumulator -= 40f;
            }
            while (_wheelAccumulator <= -40f)
            {
                scrollSteps++;
                _wheelAccumulator += 40f;
            }
        }
        if (leftClick && new Rectangle(phoneRect.Right - 44, phoneRect.Y + 42, 28, 24).Contains(mouse))
        {
            Toggle();
            return;
        }

        if (leftClick && new Rectangle(phoneRect.X + (PhoneW - 120) / 2, phoneRect.Bottom - 24, 120, 16).Contains(mouse))
        {
            if (_currentApp != PhoneApp.Home) OpenApp(PhoneApp.Home);
            else Toggle();
            return;
        }

        if (_currentApp != PhoneApp.Home && leftClick && new Rectangle(phoneRect.X + 16, phoneRect.Y + 42, 74, 24).Contains(mouse))
        {
            OpenApp(PhoneApp.Home);
            return;
        }

        if (_currentApp == PhoneApp.Home)
        {
            if (leftClick)
            {
                PhoneApp[] apps = { PhoneApp.Messages, PhoneApp.Shop, PhoneApp.Stash, PhoneApp.Recipes, PhoneApp.Maps, PhoneApp.Settings };
                for (int i = 0; i < apps.Length; i++)
                {
                    if (GetAppIconRect(phoneRect, i).Contains(mouse))
                    {
                        OpenApp(apps[i]);
                        return;
                    }
                }
            }
            return;
        }

        int bodyY = phoneRect.Y + 86;

        if (_currentApp == PhoneApp.Messages && InventorySystem.ActiveOrders.Count > 0)
        {
            if (_textCursor >= InventorySystem.ActiveOrders.Count) _textCursor = 0;

            for (int i = 0; i < InventorySystem.ActiveOrders.Count; i++)
            {
                if (leftClick && new Rectangle(phoneRect.X + 18, bodyY + 26 + i * 38, PhoneW - 36, 32).Contains(mouse))
                    _textCursor = i;
            }

            var selectedOrd = InventorySystem.ActiveOrders[_textCursor];
            if (selectedOrd.State == OrderThreadState.PendingOffer && leftClick)
            {
                int actionY = bodyY + 292;
                if (new Rectangle(phoneRect.X + 26, actionY, 142, 34).Contains(mouse))
                {
                    string name = selectedOrd.Profile.Name;
                    InventorySystem.DeclineOrder(selectedOrd);
                    _toast = $"Declined {name}'s request.";
                }
                else if (new Rectangle(phoneRect.Right - 168, actionY, 142, 34).Contains(mouse))
                {
                    InventorySystem.AcceptOrder(selectedOrd);
                    _toast = $"Accepted! Deliver to {selectedOrd.Profile.Name}.";
                }
            }
        }
        else if (_currentApp == PhoneApp.Shop)
        {
            const int visibleRows = 6;
            int maxScroll = Math.Max(0, RecipeMixer.Catalog.Length - visibleRows);

            if (leftClick && new Rectangle(phoneRect.Right - 72, bodyY - 2, 24, 20).Contains(mouse))
                scrollSteps--;
            if (leftClick && new Rectangle(phoneRect.Right - 44, bodyY - 2, 24, 20).Contains(mouse))
                scrollSteps++;

            if (scrollSteps != 0)
                _shopScroll = Math.Clamp(_shopScroll + scrollSteps, 0, maxScroll);
            for (int row = 0; row < visibleRows && _shopScroll + row < RecipeMixer.Catalog.Length; row++)
            {
                int idx = _shopScroll + row;
                Rectangle rowRect = new(phoneRect.X + 18, bodyY + 24 + row * 43, PhoneW - 36, 37);
                Rectangle minusBtn = new(rowRect.Right - 76, rowRect.Y + 5, 26, 26);
                Rectangle plusBtn = new(rowRect.Right - 32, rowRect.Y + 5, 26, 26);

                if (leftClick && rowRect.Contains(mouse))
                {
                    _toast = "";
                    if (minusBtn.Contains(mouse)) { if (_cart[idx] > 0) _cart[idx]--; }
                    else _cart[idx]++;
                }
            }

            int footerY = phoneRect.Bottom - 108;
            if (leftClick && new Rectangle(phoneRect.X + 18, footerY, 86, 34).Contains(mouse))
            {
                ClearCart();
                _toast = "Cart cleared.";
            }
            else if (leftClick && new Rectangle(phoneRect.X + 112, footerY, PhoneW - 130, 34).Contains(mouse))
            {
                CheckoutCart();
            }
        }
        else if (_currentApp == PhoneApp.Recipes)
        {
            if (leftClick && new Rectangle(phoneRect.Right - 72, bodyY - 2, 24, 20).Contains(mouse))
                scrollSteps--;
            if (leftClick && new Rectangle(phoneRect.Right - 44, bodyY - 2, 24, 20).Contains(mouse))
                scrollSteps++;

            if (scrollSteps != 0)
                _recipeScroll = Math.Clamp(_recipeScroll + scrollSteps, 0, 4);
        }
        else if (_currentApp == PhoneApp.Stash && leftClick)
        {
            for (int i = 0; i < InventorySystem.BrewedCans.Count; i++)
            {
                if (new Rectangle(phoneRect.X + 18, bodyY + 28 + i * 38, PhoneW - 36, 32).Contains(mouse))
                {
                    while (InventorySystem.EquippedCanIndex != i)
                        InventorySystem.CycleEquippedCan();
                }
            }
        }
        else if (_currentApp == PhoneApp.Settings && leftClick)
        {
            UpdateSettingsApp(phoneRect, bodyY, mouse);
        }
    }

    private void UpdateSettingsApp(Rectangle phoneRect, int bodyY, Point mouse)
    {
        int x = phoneRect.X;
        bool changed = false;

        if (new Rectangle(x + 200, bodyY + 34, 34, 28).Contains(mouse)) { SettingsManager.MasterVolume = Math.Max(0f, MathF.Round(SettingsManager.MasterVolume - 0.1f, 1)); changed = true; }
        if (new Rectangle(x + 296, bodyY + 34, 34, 28).Contains(mouse)) { SettingsManager.MasterVolume = Math.Min(1f, MathF.Round(SettingsManager.MasterVolume + 0.1f, 1)); changed = true; }

        if (new Rectangle(x + 200, bodyY + 84, 34, 28).Contains(mouse)) { SettingsManager.GameVolume = Math.Max(0f, MathF.Round(SettingsManager.GameVolume - 0.1f, 1)); changed = true; }
        if (new Rectangle(x + 296, bodyY + 84, 34, 28).Contains(mouse)) { SettingsManager.GameVolume = Math.Min(1f, MathF.Round(SettingsManager.GameVolume + 0.1f, 1)); changed = true; }

        if (new Rectangle(x + 200, bodyY + 134, 34, 28).Contains(mouse)) { SettingsManager.MouseSensitivity = Math.Max(0.2f, MathF.Round(SettingsManager.MouseSensitivity - 0.1f, 1)); changed = true; }
        if (new Rectangle(x + 296, bodyY + 134, 34, 28).Contains(mouse)) { SettingsManager.MouseSensitivity = Math.Min(2.0f, MathF.Round(SettingsManager.MouseSensitivity + 0.1f, 1)); changed = true; }

        if (changed)
        {
            SettingsManager.ApplyAudio();
            SettingsManager.SaveToDisk();
        }

        if (new Rectangle(x + 20, bodyY + 190, PhoneW - 40, 38).Contains(mouse))
            Game1.ToggleFullscreen();

        if (new Rectangle(x + 20, bodyY + 242, PhoneW - 40, 38).Contains(mouse))
        {
            SettingsManager.SaveToDisk();
            Game1.ChangeScene(new TitleScene());
        }
    }
    public void Draw(SpriteBatch spriteBatch, Texture2D pixel, float timeOfDay, Vector3 playerPos, float playerYaw, IReadOnlyList<TownNpc> npcs, bool insideWarehouse)
    {
        if (!IsOpen) return;

        Rectangle phoneRect = GetPhoneRect();
        int x = phoneRect.X;
        int y = phoneRect.Y;
        Point mouse = InputManager.VirtualMousePosition;

        spriteBatch.Draw(pixel, new Rectangle(x - 13, y + 115, 4, 36), new Color(75, 82, 95));
        spriteBatch.Draw(pixel, new Rectangle(x - 13, y + 162, 4, 36), new Color(75, 82, 95));
        spriteBatch.Draw(pixel, new Rectangle(x + PhoneW + 9, y + 140, 4, 54), new Color(75, 82, 95));

        DrawRoundedBox(spriteBatch, pixel, new Rectangle(x - 10, y - 10, PhoneW + 20, PhoneH + 20), 26, new Color(68, 74, 86));
        DrawRoundedBox(spriteBatch, pixel, new Rectangle(x - 6, y - 6, PhoneW + 12, PhoneH + 12), 22, new Color(10, 12, 16));
        DrawRoundedBox(spriteBatch, pixel, phoneRect, 18, new Color(16, 22, 28));

        int totalMinutes = (int)(timeOfDay * 24f * 60f) % (24 * 60);
        int hour24 = totalMinutes / 60;
        int minute = totalMinutes % 60;
        string amPm = hour24 >= 12 ? "PM" : "AM";
        int hour12 = hour24 % 12;
        if (hour12 == 0) hour12 = 12;
        FontManager.DrawText(spriteBatch, $"{hour12}:{minute:D2} {amPm}", new Vector2(x + 16, y + 10), 9, Color.White);

        Rectangle island = new(x + (PhoneW - 92) / 2 + 8, y + 8, 92, 18);
        DrawRoundedBox(spriteBatch, pixel, island, 9, Color.Black);
        spriteBatch.Draw(pixel, new Rectangle(island.X + 16, island.Y + 7, 40, 4), new Color(34, 38, 46));
        spriteBatch.Draw(pixel, new Rectangle(island.Right - 20, island.Y + 5, 8, 8), new Color(24, 54, 96));

        int sigX = phoneRect.Right - 64;
        for (int b = 0; b < 4; b++)
        {
            int bh = 4 + b * 2;
            spriteBatch.Draw(pixel, new Rectangle(sigX + b * 4, y + 19 - bh, 3, bh), Color.White);
        }
        spriteBatch.Draw(pixel, new Rectangle(phoneRect.Right - 42, y + 11, 20, 10), Color.White);
        spriteBatch.Draw(pixel, new Rectangle(phoneRect.Right - 22, y + 14, 2, 4), Color.White);
        spriteBatch.Draw(pixel, new Rectangle(phoneRect.Right - 40, y + 13, 15, 6), Color.LimeGreen);

        spriteBatch.Draw(pixel, new Rectangle(x + 12, y + 36, PhoneW - 24, 36), new Color(24, 34, 44));
        if (_currentApp == PhoneApp.Home)
        {
            FontManager.DrawText(spriteBatch, "FizzOS", new Vector2(x + 22, y + 45), 13, Color.White);
            FontManager.DrawText(spriteBatch, $"${InventorySystem.Cash}", new Vector2(x + 112, y + 45), 13, Color.LimeGreen);
        }
        else
        {
            Rectangle backRect = new(x + 16, y + 42, 74, 24);
            DrawRoundedBox(spriteBatch, pixel, backRect, 6, backRect.Contains(mouse) ? new Color(56, 72, 88) : new Color(36, 46, 58));
            FontManager.DrawText(spriteBatch, "< Home", new Vector2(backRect.X + 8, backRect.Y + 5), 9, Color.White);
            FontManager.DrawText(spriteBatch, $"${InventorySystem.Cash}", new Vector2(x + 104, y + 45), 12, Color.LimeGreen);
        }

        Rectangle closeRect = new(phoneRect.Right - 44, y + 42, 28, 24);
        DrawRoundedBox(spriteBatch, pixel, closeRect, 6, closeRect.Contains(mouse) ? Color.Crimson : new Color(44, 54, 66));
        FontManager.DrawText(spriteBatch, "X", new Vector2(closeRect.X + 8, closeRect.Y + 5), 10, Color.White);

        if (_currentApp == PhoneApp.Home)
        {
            DrawHomeScreen(spriteBatch, pixel, phoneRect, mouse);
            DrawFooterAndHomeBar(spriteBatch, pixel, x, y);
            DrawVirtualCursor(spriteBatch, pixel, mouse);
            return;
        }

        int bodyY = y + 86;

        if (_currentApp == PhoneApp.Messages)
            DrawMessagesApp(spriteBatch, pixel, phoneRect, bodyY, mouse);
        else if (_currentApp == PhoneApp.Shop)
            DrawShopApp(spriteBatch, pixel, phoneRect, bodyY, mouse);
        else if (_currentApp == PhoneApp.Stash)
            DrawStashApp(spriteBatch, pixel, phoneRect, bodyY);
        else if (_currentApp == PhoneApp.Recipes)
            DrawRecipesApp(spriteBatch, pixel, phoneRect, bodyY, mouse);
        else if (_currentApp == PhoneApp.Maps)
            DrawMapsApp(spriteBatch, pixel, phoneRect, bodyY, playerPos, playerYaw, npcs, insideWarehouse);
        else if (_currentApp == PhoneApp.Settings)
            DrawSettingsApp(spriteBatch, pixel, phoneRect, bodyY, mouse);

        DrawFooterAndHomeBar(spriteBatch, pixel, x, y);
        DrawVirtualCursor(spriteBatch, pixel, mouse);
    }

    private static void DrawVirtualCursor(SpriteBatch sb, Texture2D pixel, Point mouse)
    {
        if (!InputManager.IsGamepadActive) return;
        DrawRoundedBox(sb, pixel, new Rectangle(mouse.X - 6, mouse.Y - 6, 12, 12), 6, Color.White);
        DrawRoundedBox(sb, pixel, new Rectangle(mouse.X - 4, mouse.Y - 4, 8, 8), 4, Color.DeepSkyBlue);
    }
    private static void DrawScrollArrowButtons(SpriteBatch sb, Texture2D pixel, Rectangle phoneRect, int bodyY, Point mouse)
    {
        Rectangle upBtn = new(phoneRect.Right - 72, bodyY - 2, 24, 20);
        Rectangle downBtn = new(phoneRect.Right - 44, bodyY - 2, 24, 20);
        DrawRoundedBox(sb, pixel, upBtn, 4, upBtn.Contains(mouse) ? new Color(64, 78, 94) : new Color(44, 54, 66));
        DrawRoundedBox(sb, pixel, downBtn, 4, downBtn.Contains(mouse) ? new Color(64, 78, 94) : new Color(44, 54, 66));

        // Exact mirror pixel triangles: Up Arrow (pointing up) and Down Arrow (pointing down)
        int ucx = upBtn.Center.X;
        int ucy = upBtn.Center.Y;
        sb.Draw(pixel, new Rectangle(ucx - 1, ucy - 3, 2, 2), Color.White);
        sb.Draw(pixel, new Rectangle(ucx - 3, ucy - 1, 6, 2), Color.White);
        sb.Draw(pixel, new Rectangle(ucx - 5, ucy + 1, 10, 2), Color.White);

        int dcx = downBtn.Center.X;
        int dcy = downBtn.Center.Y;
        sb.Draw(pixel, new Rectangle(dcx - 5, dcy - 3, 10, 2), Color.White);
        sb.Draw(pixel, new Rectangle(dcx - 3, dcy - 1, 6, 2), Color.White);
        sb.Draw(pixel, new Rectangle(dcx - 1, dcy + 1, 2, 2), Color.White);
    }

    private void DrawMessagesApp(SpriteBatch sb, Texture2D pixel, Rectangle phoneRect, int bodyY, Point mouse)
    {
        int x = phoneRect.X;
        var orders = InventorySystem.ActiveOrders;
        int pendingCount = InventorySystem.PendingOfferCount;
        string header = pendingCount > 0 ? $"MESSAGES ({pendingCount} UNANSWERED)" : $"MESSAGES ({orders.Count}/3)";
        FontManager.DrawText(sb, header, new Vector2(x + 20, bodyY), 9, pendingCount > 0 ? Color.Gold : Color.LightSkyBlue);

        if (orders.Count == 0)
        {
            DrawRoundedBox(sb, pixel, new Rectangle(x + 18, bodyY + 32, PhoneW - 36, 52), 10, new Color(26, 34, 44));
            FontManager.DrawText(sb, "No texts right now. Chill or brew...", new Vector2(x + 26, bodyY + 48), 9, Color.Gray);
            return;
        }

        if (_textCursor >= orders.Count) _textCursor = 0;

        for (int i = 0; i < orders.Count; i++)
        {
            var ord = orders[i];
            Rectangle rowRect = new(x + 18, bodyY + 26 + i * 38, PhoneW - 36, 32);
            bool selected = i == _textCursor;
            DrawRoundedBox(sb, pixel, rowRect, 8, selected ? new Color(38, 56, 72) : new Color(25, 33, 42));

            string badge = ord.State switch
            {
                OrderThreadState.PendingOffer => $"NEW {(int)ord.TimeRemaining}s",
                OrderThreadState.Accepted => $"ACTIVE {(int)ord.TimeRemaining}s",
                _ => "EXPIRED"
            };
            Color badgeColor = ord.State switch
            {
                OrderThreadState.PendingOffer => Color.Gold,
                OrderThreadState.Accepted => Color.LimeGreen,
                _ => Color.Crimson
            };

            FontManager.DrawText(sb, ord.Profile.Name, new Vector2(rowRect.X + 10, rowRect.Y + 8), 9, selected ? Color.Gold : Color.White);
            FontManager.DrawText(sb, badge, new Vector2(rowRect.Right - 88, rowRect.Y + 8), 8, badgeColor);
        }

        var selectedOrd = orders[_textCursor];
        int bubbleY = bodyY + 150;
        DrawRoundedBox(sb, pixel, new Rectangle(x + 18, bubbleY, PhoneW - 36, 134), 12, new Color(30, 44, 56));
        FontManager.DrawText(sb, $"From: {selectedOrd.Profile.Name}", new Vector2(x + 28, bubbleY + 10), 9, Color.LightSkyBlue);
        FontManager.DrawText(sb, $"\"{selectedOrd.Profile.RequestText}\"", new Vector2(x + 28, bubbleY + 34), 9, Color.White);
        FontManager.DrawText(sb, $"Effect: {selectedOrd.Profile.WantedEffect} (+${selectedOrd.Profile.BonusCash})", new Vector2(x + 28, bubbleY + 64), 9, Color.Gold);

        if (selectedOrd.State == OrderThreadState.PendingOffer)
        {
            FontManager.DrawText(sb, $"Reply before they bail: {(int)selectedOrd.TimeRemaining}s", new Vector2(x + 28, bubbleY + 96), 8, Color.Orange);

            int actionY = bodyY + 292;
            Rectangle declineBtn = new(x + 26, actionY, 142, 34);
            Rectangle acceptBtn = new(phoneRect.Right - 168, actionY, 142, 34);

            DrawRoundedBox(sb, pixel, declineBtn, 8, declineBtn.Contains(mouse) ? Color.Crimson : new Color(95, 38, 44));
            FontManager.DrawText(sb, "Decline", new Vector2(declineBtn.X + 38, declineBtn.Y + 9), 10, Color.White);

            DrawRoundedBox(sb, pixel, acceptBtn, 8, acceptBtn.Contains(mouse) ? Color.LimeGreen : new Color(40, 165, 88));
            FontManager.DrawText(sb, "Accept", new Vector2(acceptBtn.X + 42, acceptBtn.Y + 9), 10, acceptBtn.Contains(mouse) ? Color.Black : Color.White);
        }
        else
        {
            Color replyColor = selectedOrd.State == OrderThreadState.Rescinded ? Color.Salmon : Color.LightGreen;
            FontManager.DrawText(sb, selectedOrd.FollowUpText ?? "", new Vector2(x + 28, bubbleY + 96), 8, replyColor);
        }
    }
    private void DrawShopApp(SpriteBatch sb, Texture2D pixel, Rectangle phoneRect, int bodyY, Point mouse)
    {
        int x = phoneRect.X;
        FontManager.DrawText(sb, $"SUPPLY CART ({_shopScroll + 1}-{Math.Min(_shopScroll + 6, RecipeMixer.Catalog.Length)}/{RecipeMixer.Catalog.Length})", new Vector2(x + 20, bodyY), 9, Color.LightSkyBlue);
        DrawScrollArrowButtons(sb, pixel, phoneRect, bodyY, mouse);

        for (int row = 0; row < 6 && _shopScroll + row < RecipeMixer.Catalog.Length; row++)
        {
            int idx = _shopScroll + row;
            var item = RecipeMixer.Catalog[idx];
            int owned = InventorySystem.GetIngredientCount(item.Id);
            int inCart = _cart[idx];

            Rectangle rowRect = new(x + 18, bodyY + 24 + row * 43, PhoneW - 36, 37);
            DrawRoundedBox(sb, pixel, rowRect, 8, inCart > 0 ? new Color(34, 52, 68) : new Color(25, 33, 42));
            FontManager.DrawText(sb, $"{item.Name} (${item.BuyCost})", new Vector2(rowRect.X + 10, rowRect.Y + 4), 9, inCart > 0 ? Color.Gold : Color.White);
            FontManager.DrawText(sb, $"Owned: {owned} • {item.Effect}", new Vector2(rowRect.X + 10, rowRect.Y + 19), 7, Color.Gray);

            Rectangle minusBtn = new(rowRect.Right - 76, rowRect.Y + 5, 26, 26);
            Rectangle plusBtn = new(rowRect.Right - 32, rowRect.Y + 5, 26, 26);
            DrawRoundedBox(sb, pixel, minusBtn, 6, minusBtn.Contains(mouse) ? Color.Crimson : new Color(46, 56, 68));
            DrawRoundedBox(sb, pixel, plusBtn, 6, plusBtn.Contains(mouse) ? Color.LimeGreen : new Color(46, 56, 68));
            FontManager.DrawText(sb, "-", new Vector2(minusBtn.X + 9, minusBtn.Y + 5), 10, Color.White);
            FontManager.DrawText(sb, $"{inCart}", new Vector2(minusBtn.Right + 5, minusBtn.Y + 6), 10, inCart > 0 ? Color.Gold : Color.LightGray);
            FontManager.DrawText(sb, "+", new Vector2(plusBtn.X + 8, plusBtn.Y + 5), 10, plusBtn.Contains(mouse) ? Color.Black : Color.White);
        }

        int totalCost = GetCartTotalCost();
        int totalItems = GetCartTotalItems();
        bool canAfford = totalItems > 0 && InventorySystem.Cash >= totalCost;
        int footerY = phoneRect.Bottom - 108;

        Rectangle clearBtn = new(x + 18, footerY, 86, 34);
        Rectangle checkoutBtn = new(x + 112, footerY, PhoneW - 130, 34);
        DrawRoundedBox(sb, pixel, clearBtn, 8, clearBtn.Contains(mouse) ? new Color(90, 45, 50) : new Color(44, 52, 64));
        FontManager.DrawText(sb, "Clear", new Vector2(clearBtn.X + 20, clearBtn.Y + 9), 10, Color.White);

        Color checkoutBg = totalItems == 0 ? new Color(36, 44, 54) : (canAfford ? (checkoutBtn.Contains(mouse) ? Color.LimeGreen : new Color(45, 175, 95)) : new Color(130, 45, 45));
        DrawRoundedBox(sb, pixel, checkoutBtn, 8, checkoutBg);
        FontManager.DrawText(sb, totalItems == 0 ? "Cart Empty" : $"Buy ({totalItems}) • ${totalCost}", new Vector2(checkoutBtn.X + 16, checkoutBtn.Y + 9), 10, Color.White);
    }

    private static void DrawStashApp(SpriteBatch sb, Texture2D pixel, Rectangle phoneRect, int bodyY)
    {
        int x = phoneRect.X;
        FontManager.DrawText(sb, $"EQUIPPED STASH ({InventorySystem.BrewedCans.Count})", new Vector2(x + 20, bodyY), 10, Color.LightSkyBlue);
        if (InventorySystem.BrewedCans.Count == 0)
        {
            DrawRoundedBox(sb, pixel, new Rectangle(x + 18, bodyY + 32, PhoneW - 36, 52), 10, new Color(26, 34, 44));
            FontManager.DrawText(sb, "No brewed cans yet. Hit the cauldron!", new Vector2(x + 26, bodyY + 48), 9, Color.Gray);
            return;
        }
        for (int i = 0; i < InventorySystem.BrewedCans.Count; i++)
        {
            var can = InventorySystem.BrewedCans[i];
            Rectangle rowRect = new(x + 18, bodyY + 28 + i * 38, PhoneW - 36, 32);
            bool equipped = i == InventorySystem.EquippedCanIndex;
            DrawRoundedBox(sb, pixel, rowRect, 8, equipped ? new Color(38, 56, 72) : new Color(25, 33, 42));
            string tag = equipped ? "[EQUIPPED] " : "";
            FontManager.DrawText(sb, $"{tag}{can.Name} (${can.StreetPrice})", new Vector2(rowRect.X + 10, rowRect.Y + 8), 9, can.CanColor);
        }
    }

    private void DrawRecipesApp(SpriteBatch sb, Texture2D pixel, Rectangle phoneRect, int bodyY, Point mouse)
    {
        int x = phoneRect.X;
        FontManager.DrawText(sb, "SIGNATURE MIXES", new Vector2(x + 20, bodyY), 9, Color.LightSkyBlue);
        DrawScrollArrowButtons(sb, pixel, phoneRect, bodyY, mouse);

        (string Title, string Combo, string Effect, Color Accent)[] guides =
        {
            ("Heartstopper Surge", "Espresso Dust + Battery Acid", "Super Speed", Color.OrangeRed),
            ("Chernobyl Rave", "Glow-Worm Goo + Prism Syrup", "Disco Rainbow", Color.MediumPurple),
            ("Balloon Goblin", "Helium Fizz + Pixie Powder", "Tiny Shrink", Color.HotPink),
            ("Kaiju Meltdown", "Titan Whey + Chili Nitro", "Super Speed", Color.Crimson),
            ("Aurora Skywalk", "Prism Syrup + Helium Fizz", "Levitate", Color.Cyan),
            ("Paradox Punch", "Titan Whey + Pixie Powder", "Tiny Shrink", Color.SandyBrown),
            ("Neon Base", "Glow-Worm Goo + Any Mixer", "Radioactive Glow", Color.LimeGreen),
            ("Titan Base", "Titan Whey + Any Mixer", "Mega Size", Color.Gold)
        };

        for (int row = 0; row < 4 && _recipeScroll + row < guides.Length; row++)
        {
            var g = guides[_recipeScroll + row];
            Rectangle card = new(x + 18, bodyY + 26 + row * 82, PhoneW - 36, 72);
            DrawRoundedBox(sb, pixel, card, 10, new Color(25, 33, 42));
            FontManager.DrawText(sb, g.Title, new Vector2(card.X + 12, card.Y + 8), 10, g.Accent);
            FontManager.DrawText(sb, g.Combo, new Vector2(card.X + 12, card.Y + 29), 8, Color.White);
            FontManager.DrawText(sb, $"Effect: {g.Effect}", new Vector2(card.X + 12, card.Y + 48), 8, Color.LightGray);
        }
    }
    private static void DrawMapsApp(SpriteBatch sb, Texture2D pixel, Rectangle phoneRect, int bodyY, Vector3 playerPos, float playerYaw, IReadOnlyList<TownNpc> npcs, bool insideWarehouse)
    {
        int x = phoneRect.X;
        FontManager.DrawText(sb, insideWarehouse ? "TOWN MAP (IN WAREHOUSE)" : "TOWN MAP (LIVE GPS)", new Vector2(x + 20, bodyY), 8, Color.LightSkyBlue);

        int mapSize = PhoneW - 44;
        Rectangle mapRect = new(x + 22, bodyY + 26, mapSize, mapSize);
        DrawRoundedBox(sb, pixel, mapRect, 10, new Color(28, 34, 42));

        float span = TownMap.HalfTownSize * 2f;
        Vector2 WorldToMap(Vector3 world)
        {
            float nx = (world.X + TownMap.HalfTownSize) / span;
            float nz = (world.Z + TownMap.HalfTownSize) / span;
            return new Vector2(mapRect.X + nx * mapSize, mapRect.Y + nz * mapSize);
        }

        foreach (var b in TownMap.Buildings)
        {
            Vector2 tl = WorldToMap(new Vector3(b.Center.X - b.Size.X * 0.5f, 0f, b.Center.Z - b.Size.Z * 0.5f));
            int bw = Math.Max(4, (int)(b.Size.X / span * mapSize));
            int bh = Math.Max(4, (int)(b.Size.Z / span * mapSize));
            sb.Draw(pixel, new Rectangle((int)tl.X, (int)tl.Y, bw, bh), b.IsWarehouse ? new Color(45, 185, 95) : new Color(75, 84, 98));
        }

        if (npcs != null)
        {
            foreach (var npc in npcs)
            {
                if (npc.IsFed || npc.Profile == null || InventorySystem.GetOrderForCustomer(npc.Profile.Id) == null) continue;
                Vector2 p = WorldToMap(npc.Position);
                sb.Draw(pixel, new Rectangle((int)p.X - 5, (int)p.Y - 5, 10, 10), Color.Gold);
                FontManager.DrawText(sb, npc.Profile.Name.Split(' ')[0], new Vector2(p.X - 16, p.Y - 18), 7, Color.Gold);
            }
        }

        Vector2 me = WorldToMap(insideWarehouse ? TownMap.WarehouseOutsideDoorPos : playerPos);
        sb.Draw(pixel, new Rectangle((int)me.X - 5, (int)me.Y - 5, 10, 10), Color.Cyan);
        Vector2 dirDot = me + new Vector2(-MathF.Sin(playerYaw) * 8f, -MathF.Cos(playerYaw) * 8f);
        sb.Draw(pixel, new Rectangle((int)dirDot.X - 2, (int)dirDot.Y - 2, 5, 5), Color.White);

        int legY = mapRect.Bottom + 14;
        sb.Draw(pixel, new Rectangle(x + 24, legY + 3, 10, 10), Color.Cyan);
        FontManager.DrawText(sb, "You", new Vector2(x + 40, legY), 9, Color.White);
        sb.Draw(pixel, new Rectangle(x + 105, legY + 3, 10, 10), new Color(45, 185, 95));
        FontManager.DrawText(sb, "Warehouse", new Vector2(x + 121, legY), 9, Color.White);
        sb.Draw(pixel, new Rectangle(x + 225, legY + 3, 10, 10), Color.Gold);
        FontManager.DrawText(sb, "Customer", new Vector2(x + 241, legY), 9, Color.White);
    }

    private static void DrawSettingsApp(SpriteBatch sb, Texture2D pixel, Rectangle phoneRect, int bodyY, Point mouse)
    {
        int x = phoneRect.X;
        FontManager.DrawText(sb, "DEVICE & GAME SETTINGS", new Vector2(x + 20, bodyY), 9, Color.LightSkyBlue);

        void DrawStepper(string label, string valText, int rowY)
        {
            DrawRoundedBox(sb, pixel, new Rectangle(x + 18, rowY, PhoneW - 36, 40), 8, new Color(25, 33, 42));
            FontManager.DrawText(sb, label, new Vector2(x + 28, rowY + 12), 9, Color.White);
            Rectangle minusR = new(x + 200, rowY + 6, 34, 28);
            Rectangle plusR = new(x + 296, rowY + 6, 34, 28);
            DrawRoundedBox(sb, pixel, minusR, 6, minusR.Contains(mouse) ? Color.Crimson : new Color(46, 56, 68));
            DrawRoundedBox(sb, pixel, plusR, 6, plusR.Contains(mouse) ? Color.LimeGreen : new Color(46, 56, 68));
            FontManager.DrawText(sb, "-", new Vector2(minusR.X + 12, minusR.Y + 6), 10, Color.White);
            FontManager.DrawText(sb, valText, new Vector2(minusR.Right + 10, rowY + 12), 9, Color.Gold);
            FontManager.DrawText(sb, "+", new Vector2(plusR.X + 11, plusR.Y + 6), 10, plusR.Contains(mouse) ? Color.Black : Color.White);
        }

        DrawStepper("Master Vol", $"{(int)(SettingsManager.MasterVolume * 100)}%", bodyY + 28);
        DrawStepper("SFX Vol", $"{(int)(SettingsManager.GameVolume * 100)}%", bodyY + 78);
        DrawStepper("Mouse Sens", $"{SettingsManager.MouseSensitivity:0.0}x", bodyY + 128);

        Rectangle fsRect = new(x + 20, bodyY + 190, PhoneW - 40, 38);
        DrawRoundedBox(sb, pixel, fsRect, 8, fsRect.Contains(mouse) ? new Color(56, 76, 98) : new Color(36, 48, 62));
        FontManager.DrawText(sb, SettingsManager.DisplayMode == DisplayModeOption.Windowed ? "Fullscreen: OFF" : "Fullscreen: ON", new Vector2(fsRect.X + 82, fsRect.Y + 11), 10, Color.White);

        Rectangle quitRect = new(x + 20, bodyY + 242, PhoneW - 40, 38);
        DrawRoundedBox(sb, pixel, quitRect, 8, quitRect.Contains(mouse) ? Color.Crimson : new Color(135, 42, 48));
        FontManager.DrawText(sb, "Save & Quit to Title", new Vector2(quitRect.X + 62, quitRect.Y + 11), 10, Color.White);
    }

    private static void DrawHomeScreen(SpriteBatch sb, Texture2D pixel, Rectangle phoneRect, Point mouse)
    {
        string[] labels = { "Messages", "Supply", "Stash", "Recipes", "Maps", "Settings" };
        Color[] bgColors = { new(42, 168, 92), new(52, 130, 215), new(215, 140, 42), new(148, 78, 198), new(38, 165, 155), new(88, 98, 115) };
        bool[] hasBadge = { InventorySystem.HasUnreadMessages, false, InventorySystem.HasUnseenStash, false, false, false };

        for (int i = 0; i < labels.Length; i++)
        {
            Rectangle tile = GetAppIconRect(phoneRect, i);
            Color baseCol = tile.Contains(mouse) ? Color.Lerp(bgColors[i], Color.White, 0.18f) : bgColors[i];
            DrawRoundedBox(sb, pixel, tile, 20, baseCol);

            int cx = tile.Center.X, cy = tile.Y + 42;
            if (i == 0) { DrawRoundedBox(sb, pixel, new Rectangle(cx - 20, cy - 13, 40, 26), 8, Color.White); sb.Draw(pixel, new Rectangle(cx - 10, cy + 11, 9, 6), Color.White); }
            else if (i == 1) { DrawRoundedBox(sb, pixel, new Rectangle(cx - 16, cy - 13, 32, 26), 4, Color.White); sb.Draw(pixel, new Rectangle(cx - 16, cy - 2, 32, 4), baseCol); sb.Draw(pixel, new Rectangle(cx - 2, cy - 13, 4, 26), baseCol); }
            else if (i == 2) { DrawRoundedBox(sb, pixel, new Rectangle(cx - 11, cy - 16, 22, 32), 6, Color.White); sb.Draw(pixel, new Rectangle(cx - 9, cy - 11, 18, 4), baseCol); }
            else if (i == 3) { DrawRoundedBox(sb, pixel, new Rectangle(cx - 15, cy - 16, 30, 32), 5, Color.White); sb.Draw(pixel, new Rectangle(cx - 9, cy - 7, 18, 3), baseCol); sb.Draw(pixel, new Rectangle(cx - 9, cy, 18, 3), baseCol); sb.Draw(pixel, new Rectangle(cx - 9, cy + 7, 12, 3), baseCol); }
            else if (i == 4) { DrawRoundedBox(sb, pixel, new Rectangle(cx - 16, cy - 15, 32, 30), 6, Color.White); sb.Draw(pixel, new Rectangle(cx - 4, cy - 4, 8, 8), Color.Crimson); }
            else { DrawRoundedBox(sb, pixel, new Rectangle(cx - 15, cy - 15, 30, 30), 15, Color.White); DrawRoundedBox(sb, pixel, new Rectangle(cx - 6, cy - 6, 12, 12), 6, baseCol); }

            FontManager.DrawText(sb, labels[i], new Vector2(tile.X + 16, tile.Bottom - 24), 9, Color.White);
            if (hasBadge[i])
            {
                DrawRoundedBox(sb, pixel, new Rectangle(tile.Right - 16, tile.Y - 4, 20, 20), 10, Color.White);
                DrawRoundedBox(sb, pixel, new Rectangle(tile.Right - 14, tile.Y - 2, 16, 16), 8, Color.Crimson);
            }
        }
    }

    private void DrawFooterAndHomeBar(SpriteBatch sb, Texture2D pixel, int x, int y)
    {
        if (!string.IsNullOrEmpty(_toast))
        {
            DrawRoundedBox(sb, pixel, new Rectangle(x + 24, y + PhoneH - 64, PhoneW - 48, 28), 8, new Color(35, 50, 40));
            FontManager.DrawText(sb, _toast, new Vector2(x + 34, y + PhoneH - 57), 9, Color.Yellow);
        }
        DrawRoundedBox(sb, pixel, new Rectangle(x + (PhoneW - 110) / 2, y + PhoneH - 18, 110, 5), 2, new Color(180, 190, 205));
    }

    private static void DrawRoundedBox(SpriteBatch sb, Texture2D pixel, Rectangle rect, int radius, Color color)
    {
        int r = Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2);
        sb.Draw(pixel, new Rectangle(rect.X + r, rect.Y, rect.Width - r * 2, rect.Height), color);
        sb.Draw(pixel, new Rectangle(rect.X, rect.Y + r, rect.Width, rect.Height - r * 2), color);
        sb.Draw(pixel, new Rectangle(rect.X + 2, rect.Y + 2, rect.Width - 4, rect.Height - 4), color);
    }
}
