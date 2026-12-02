using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using FizzAndFelony.Core;
using FizzAndFelony.Entities;
using FizzAndFelony.Integration;
using FizzAndFelony.Systems;
using FizzAndFelony.UI;

namespace FizzAndFelony.Scenes;

public class GameplayScene : IScene
{
    private Texture2D _pixel;
    private Texture2D _brickTex;
    private Texture2D _doorTex;
    private Texture2D _warehouseDoorTex;
    private Texture2D _crateTex;
    private Texture2D _concreteTex;
    private Texture2D _asphaltTex;

    private Camera3D _camera;
    private Renderer3D _renderer3D;
    private PhoneUI _phoneUI;

    private Player _player;
    private readonly List<TownNpc> _npcs = new();
    private readonly Random _rng = new(42);

    private bool _insideWarehouse = true;
    private int _ingredientIndex1 = 0;
    private int _ingredientIndex2 = 1;
    private float _fedAlertTimer = 0f;
    private float _timeOfDay = 0.28f;
    private float _cloudScroll = 0f;
    private GameTime _lastGameTime = new();
    private string _statusOverride;

    private const float DayCycleLengthSeconds = 1440f;

    private static string KeyLabel(GameAction action) => KeybindManager.GetControlLabel(action);

    private string GetDefaultLocationStatus()
    {
        string jumpBtn = InputManager.IsGamepadActive ? "A" : "SPACE";
        string povBtn = InputManager.IsGamepadActive ? "LB" : "V";
        return _insideWarehouse
            ? $"LOCATION: WAREHOUSE: [{jumpBtn}] Jump | [{povBtn}] POV | [{KeyLabel(GameAction.Interact)}] Interact | [{KeyLabel(GameAction.Phone)}] Phone"
            : $"LOCATION: TOWN: [{jumpBtn}] Jump | [{povBtn}] POV | [{KeyLabel(GameAction.Sell)}] Sell | [{KeyLabel(GameAction.Interact)}] Interact";
    }

    public void LoadContent(ContentManager content)
    {
        var gd = ScreenManager.GraphicsDevice;

        _pixel = new Texture2D(gd, 1, 1);
        _pixel.SetData(new[] { Color.White });

        _brickTex = SpriteGenerator.CreateBrickTexture(gd);
        _doorTex = SpriteGenerator.CreateDoorTexture(gd, isWarehouseDoor: false);
        _warehouseDoorTex = SpriteGenerator.CreateDoorTexture(gd, isWarehouseDoor: true);
        _crateTex = SpriteGenerator.CreateCrateTexture(gd);
        _concreteTex = SpriteGenerator.CreateConcreteTexture(gd);
        _asphaltTex = SpriteGenerator.CreateAsphaltTexture(gd);

        TownMap.Initialize();
        CustomerCatalog.Initialize();
        InventorySystem.InitializeStartingStock();

        float aspect = (float)ScreenManager.VirtualWidth / ScreenManager.VirtualHeight;
        _camera = new Camera3D(aspect);
        _renderer3D = new Renderer3D(gd);
        _phoneUI = new PhoneUI();

        _insideWarehouse = true;
        _player = new Player(new Vector3(0f, 0f, 1.5f));
        _statusOverride = null;

        SpawnTownPopulation(feds: 10);
        Game1.SetCursorLocked(true);
    }

    private void SpawnTownPopulation(int feds)
    {
        _npcs.Clear();

        foreach (var profile in CustomerCatalog.AllResidents)
        {
            Vector3 pos = FindValidSpawnPoint();
            _npcs.Add(new TownNpc(pos, isFed: false, _rng, profile));
        }

        for (int i = 0; i < feds; i++)
        {
            Vector3 pos = FindValidSpawnPoint();
            _npcs.Add(new TownNpc(pos, isFed: true, _rng));
        }
    }

    private Vector3 FindValidSpawnPoint()
    {
        while (true)
        {
            float x = (float)(_rng.NextDouble() * (TownMap.HalfTownSize * 1.8f) - TownMap.HalfTownSize * 0.9f);
            float z = (float)(_rng.NextDouble() * (TownMap.HalfTownSize * 1.8f) - TownMap.HalfTownSize * 0.9f);
            Vector3 pos = new(x, 0f, z);

            if (TownMap.CollidesWithWall(pos, 0.6f, insideWarehouse: false)) continue;
            if (Vector3.Distance(pos, TownMap.WarehouseOutsideDoorPos) < 6f) continue;
            return pos;
        }
    }
    public void Update(GameTime gameTime)
    {
        _lastGameTime = gameTime;
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        _timeOfDay = (_timeOfDay + dt / DayCycleLengthSeconds) % 1f;
        _cloudScroll = (_cloudScroll + dt * 0.006f) % 1f;

        InventorySystem.UpdateOrders(dt);

        if (_fedAlertTimer > 0f)
            _fedAlertTimer -= dt;

        _phoneUI.Update();
        Game1.SetCursorLocked(!_phoneUI.IsOpen);

        if (KeybindManager.IsActionPressed(GameAction.Ingredient1))
            _ingredientIndex1 = (_ingredientIndex1 + 1) % RecipeMixer.Catalog.Length;
        if (KeybindManager.IsActionPressed(GameAction.Ingredient2))
            _ingredientIndex2 = (_ingredientIndex2 + 1) % RecipeMixer.Catalog.Length;
        if (KeybindManager.IsActionPressed(GameAction.CycleCan))
            InventorySystem.CycleEquippedCan();

        if (KeybindManager.IsActionPressed(GameAction.Interact))
        {
            if (_insideWarehouse)
            {
                if (Vector3.Distance(_player.Position, TownMap.CauldronPos) < 2.2f)
                {
                    var ing1 = RecipeMixer.Catalog[_ingredientIndex1];
                    var ing2 = RecipeMixer.Catalog[_ingredientIndex2];

                    if (InventorySystem.TryBrew(ing1, ing2, out var brewed))
                    {
                        SteamManager.UnlockAchievement("ACH_FIRST_BREW");
                        _statusOverride = $"Brewed {brewed.Name} ({brewed.SideEffect})! Use Door [{KeyLabel(GameAction.Interact)}] to exit.";
                    }
                    else
                    {
                        _statusOverride = "Out of ingredients! Order more on your phone!";
                    }
                }
                else if (Vector3.Distance(_player.Position, TownMap.WarehouseInsideExitPos) < 2.2f)
                {
                    _insideWarehouse = false;
                    _player.Position = TownMap.WarehouseOutsideDoorPos + new Vector3(0f, 0f, 1.5f);
                    _statusOverride = null;
                }
            }
            else if (Vector3.Distance(_player.Position, TownMap.WarehouseOutsideDoorPos) < 2.4f)
            {
                _insideWarehouse = true;
                _fedAlertTimer = 0f;
                _player.Position = TownMap.WarehouseInsideExitPos + new Vector3(0f, 0f, -1.5f);
                _statusOverride = null;
            }
        }

        if (KeybindManager.IsActionPressed(GameAction.Sell) && !_insideWarehouse && InventorySystem.EquippedCan != null)
        {
            TownNpc nearestResident = FindNearestResident(2.3f);
            if (nearestResident != null)
            {
                string resId = nearestResident.Profile.Id;
                string resName = nearestResident.Profile.Name;
                int earned = InventorySystem.SellEquippedCanToCustomer(resId, out var sold, out bool matched);
                nearestResident.DrinkSoda(sold);
                _fedAlertTimer = 8f;

                SteamManager.UnlockAchievement("ACH_FIRST_SALE");
                if (matched)
                    SteamManager.UnlockAchievement("ACH_ORDER_COMPLETE");
                if (InventorySystem.Cash >= 250)
                    SteamManager.UnlockAchievement("ACH_HIGH_ROLLER");

                _statusOverride = matched
                    ? $"ORDER COMPLETE FOR {resName.ToUpper()}! +${earned} (Bonus!)"
                    : $"Sold {sold.Name} to {resName} for +${earned}!";
            }
        }

        _player.Update(gameTime, _camera, lockMovement: _phoneUI.IsOpen, _insideWarehouse);
        _camera.Update(_player.Position, dt, _insideWarehouse, lockInput: _phoneUI.IsOpen);

        if (!_insideWarehouse)
        {
            bool fedsCanChase = _fedAlertTimer > 0f;
            for (int i = 0; i < _npcs.Count; i++)
            {
                _npcs[i].Update(gameTime, _player.Position, fedsCanChase, _rng, out bool busted);
                if (busted)
                {
                    int fine = Math.Min(InventorySystem.Cash, 25);
                    InventorySystem.Cash -= fine;
                    InventorySystem.BrewedCans.Clear();
                    _fedAlertTimer = 0f;
                    _insideWarehouse = true;
                    _player.Position = new Vector3(0f, 0f, 1.5f);
                    SteamManager.UnlockAchievement("ACH_BUSTED");
                    _statusOverride = $"BUSTED! Fined ${fine}, stash taken, dumped back at Warehouse!";
                    break;
                }
            }

            ResolveCharacterCollisions();
        }
    }
    private void ResolveCharacterCollisions()
    {
        const float minNpcPlayerDist = 0.78f;
        const float minNpcNpcDist = 0.72f;

        for (int i = 0; i < _npcs.Count; i++)
        {
            var npc = _npcs[i];
            if (npc.Position.Y > 0.8f) continue;

            Vector3 diff = _player.Position - npc.Position;
            diff.Y = 0f;
            float distSq = diff.LengthSquared();
            if (distSq > 0.0001f && distSq < minNpcPlayerDist * minNpcPlayerDist)
            {
                float dist = MathF.Sqrt(distSq);
                Vector3 push = (diff / dist) * ((minNpcPlayerDist - dist) * 0.5f);

                if (!TownMap.CollidesWithWall(_player.Position + push, 0.45f, insideWarehouse: false))
                    _player.Position += push;
                if (!TownMap.CollidesWithWall(npc.Position - push, 0.40f, insideWarehouse: false))
                    npc.Position -= push;
            }
        }

        for (int i = 0; i < _npcs.Count; i++)
        {
            for (int j = i + 1; j < _npcs.Count; j++)
            {
                var a = _npcs[i];
                var b = _npcs[j];
                if (MathF.Abs(a.Position.Y - b.Position.Y) > 0.8f) continue;

                Vector3 diff = a.Position - b.Position;
                diff.Y = 0f;
                float distSq = diff.LengthSquared();
                if (distSq > 0.0001f && distSq < minNpcNpcDist * minNpcNpcDist)
                {
                    float dist = MathF.Sqrt(distSq);
                    Vector3 push = (diff / dist) * ((minNpcNpcDist - dist) * 0.5f);

                    if (!TownMap.CollidesWithWall(a.Position + push, 0.40f, insideWarehouse: false))
                        a.Position += push;
                    if (!TownMap.CollidesWithWall(b.Position - push, 0.40f, insideWarehouse: false))
                        b.Position -= push;
                }
            }
        }
    }

    private TownNpc FindNearestResident(float maxRange)
    {
        TownNpc best = null;
        float bestDist = maxRange;

        foreach (var npc in _npcs)
        {
            if (npc.IsFed || npc.Profile == null) continue;
            float d = Vector3.Distance(_player.Position, npc.Position);
            if (d < bestDist)
            {
                bestDist = d;
                best = npc;
            }
        }
        return best;
    }

    private float GetDaylightFactor()
    {
        float sunHeight = MathF.Sin((_timeOfDay - 0.25f) * MathHelper.TwoPi);
        return MathHelper.Clamp(sunHeight * 0.65f + 0.5f, 0f, 1f);
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        float daylight = GetDaylightFactor();
        _renderer3D.Begin(_camera, daylight, _insideWarehouse);

        if (_insideWarehouse)
        {
            DrawWarehouseInterior();
        }
        else
        {
            Color daySky = new(115, 175, 235);
            Color duskSky = new(215, 115, 85);
            Color nightSky = new(14, 20, 38);

            Color skyTint = daylight > 0.45f
                ? Color.Lerp(duskSky, daySky, (daylight - 0.45f) / 0.55f)
                : Color.Lerp(nightSky, duskSky, daylight / 0.45f);

            Color cloudTint = Color.Lerp(new Color(45, 52, 75), Color.White, daylight);

            _renderer3D.DrawSkyBox3D(_camera, skyTint, cloudTint, _cloudScroll, _timeOfDay);
            DrawTownExterior();
        }

        _player.Draw(_renderer3D, InventorySystem.EquippedCan, _camera);

        if (!_insideWarehouse)
            DrawResidentNameTags(spriteBatch);

        var ingA = RecipeMixer.Catalog[_ingredientIndex1];
        var ingB = RecipeMixer.Catalog[_ingredientIndex2];
        int countA = InventorySystem.GetIngredientCount(ingA.Id);
        int countB = InventorySystem.GetIngredientCount(ingB.Id);

        string timePhase = daylight > 0.65f ? "DAY" : (daylight > 0.25f ? "DUSK/DAWN" : "NIGHT");
        string povTag = _camera.IsFirstPerson ? "1ST PERSON" : "3RD PERSON";
        string zoneTag = _insideWarehouse ? $"[WAREHOUSE • {povTag}]" : $"[STREETS • {timePhase} • {povTag}]";
        FontManager.DrawText(spriteBatch, $"CASH: ${InventorySystem.Cash} | CANS: {InventorySystem.BrewedCans.Count} [{KeyLabel(GameAction.CycleCan)}] | {zoneTag}", new Vector2(16, 26), 14, Color.LimeGreen);
        FontManager.DrawText(spriteBatch, $" [{KeyLabel(GameAction.Ingredient1)}] {ingA.Name} (x{countA}) + [{KeyLabel(GameAction.Ingredient2)}] {ingB.Name} (x{countB})", new Vector2(16, 50), 12, Color.White);

        if (_fedAlertTimer > 0f && !_insideWarehouse)
        {
            FontManager.DrawText(spriteBatch, $"!! FEDS ALERTED ({_fedAlertTimer:0.0}s) !!", new Vector2(16, 74), 14, Color.Crimson);
        }

        string topRightText = $"[{KeyLabel(GameAction.Phone)}] Phone ({InventorySystem.ActiveOrders.Count}) | [F11] Fullscreen";
        float topRightX = ScreenManager.VirtualWidth - 520;
        if (FontManager.IsLoaded)
        {
            var topFont = FontManager.GetFont(11);
            topRightX = ScreenManager.VirtualWidth - topFont.MeasureString(topRightText).X - 16;
        }
        FontManager.DrawText(spriteBatch, topRightText, new Vector2(topRightX, 14), 11, Color.Gold);

        string bottomText = _statusOverride ?? GetDefaultLocationStatus();
        FontManager.DrawText(spriteBatch, bottomText, new Vector2(16, ScreenManager.VirtualHeight - 28), 12, Color.Gold);

        _phoneUI.Draw(spriteBatch, _pixel, _timeOfDay, _player.Position, _player.FacingYaw, _npcs, _insideWarehouse);
    }

    private void DrawResidentNameTags(SpriteBatch spriteBatch)
    {
        if (!FontManager.IsLoaded) return;
        var vp = new Viewport(0, 0, ScreenManager.VirtualWidth, ScreenManager.VirtualHeight);
        var font = FontManager.GetFont(11);

        foreach (var npc in _npcs)
        {
            if (npc.IsFed || npc.Profile == null) continue;

            var activeOrder = InventorySystem.GetOrderForCustomer(npc.Profile.Id);
            float distSq = Vector3.DistanceSquared(npc.Position, _player.Position);

            float maxDistSq = activeOrder != null ? 256f : 49f;
            if (distSq > maxDistSq) continue;

            Vector3 headWorld = npc.Position + new Vector3(0f, 1.95f, 0f);
            Vector3 projected = vp.Project(headWorld, _camera.Projection, _camera.View, Matrix.Identity);

            if (projected.Z > 1f) continue;

            string label = activeOrder != null
                ? $"! {npc.Profile.Name} ({(int)activeOrder.TimeRemaining}s)"
                : npc.Profile.Name;

            Color tagColor = activeOrder != null ? Color.Gold : Color.LightGray;
            Vector2 size = font.MeasureString(label);
            font.DrawText(spriteBatch, label, new Vector2(projected.X - size.X * 0.5f, projected.Y - size.Y), tagColor);
        }
    }

    private void DrawWarehouseInterior()
    {
        float size = TownMap.HalfWarehouseSize * 2f;
        float timeSec = (float)_lastGameTime.TotalGameTime.TotalSeconds;

        _renderer3D.DrawFloor(_concreteTex, Vector3.Zero, new Vector2(size, size), Color.White, tileScale: 2.0f);
        _renderer3D.DrawWall(_brickTex, new Vector3(0f, 0f, -TownMap.HalfWarehouseSize), new Vector2(size, 4f), 0f, new Color(165, 170, 175), tileScale: 3.2f);
        _renderer3D.DrawWall(_brickTex, new Vector3(0f, 0f, TownMap.HalfWarehouseSize), new Vector2(size, 4f), MathHelper.Pi, new Color(165, 170, 175), tileScale: 3.2f);
        _renderer3D.DrawWall(_brickTex, new Vector3(-TownMap.HalfWarehouseSize, 0f, 0f), new Vector2(size, 4f), -MathHelper.PiOver2, new Color(150, 155, 160), tileScale: 3.2f);
        _renderer3D.DrawWall(_brickTex, new Vector3(TownMap.HalfWarehouseSize, 0f, 0f), new Vector2(size, 4f), MathHelper.PiOver2, new Color(150, 155, 160), tileScale: 3.2f);

        _renderer3D.DrawDoor(_warehouseDoorTex, new Vector3(0f, 0f, TownMap.HalfWarehouseSize - 0.04f), MathHelper.Pi, Color.White, isWarehouseDoor: true);

        _renderer3D.DrawCauldron3D(TownMap.CauldronPos, timeSec);
        foreach (var cratePos in TownMap.WarehouseCrates)
        {
            _renderer3D.DrawCrate3D(cratePos, _crateTex);
        }
    }

    private void DrawTownExterior()
    {
        float townSpan = TownMap.HalfTownSize * 2f;

        _renderer3D.DrawFloor(_asphaltTex, Vector3.Zero, new Vector2(townSpan, townSpan), Color.White, tileScale: 2.5f);

        Color borderTint = new(135, 142, 152);
        _renderer3D.DrawWall(_concreteTex, new Vector3(0f, 0f, -TownMap.HalfTownSize), new Vector2(townSpan, 1.6f), 0f, borderTint, tileScale: 2.0f);
        _renderer3D.DrawWall(_concreteTex, new Vector3(0f, 0f, TownMap.HalfTownSize), new Vector2(townSpan, 1.6f), MathHelper.Pi, borderTint, tileScale: 2.0f);
        _renderer3D.DrawWall(_concreteTex, new Vector3(-TownMap.HalfTownSize, 0f, 0f), new Vector2(townSpan, 1.6f), -MathHelper.PiOver2, borderTint, tileScale: 2.0f);
        _renderer3D.DrawWall(_concreteTex, new Vector3(TownMap.HalfTownSize, 0f, 0f), new Vector2(townSpan, 1.6f), MathHelper.PiOver2, borderTint, tileScale: 2.0f);

        foreach (var b in TownMap.Buildings)
        {
            _renderer3D.DrawBuilding(_brickTex, _concreteTex, b.Center, b.Size, b.Tint);
        }

        foreach (var d in TownMap.Doors)
        {
            Texture2D tex = d.IsWarehouseDoor ? _warehouseDoorTex : _doorTex;
            _renderer3D.DrawDoor(tex, d.Position, d.RotationY, Color.White, d.IsWarehouseDoor);
        }

        for (int i = 0; i < _npcs.Count; i++)
        {
            _npcs[i].Draw(_renderer3D, _camera, _lastGameTime);
        }
    }
}
