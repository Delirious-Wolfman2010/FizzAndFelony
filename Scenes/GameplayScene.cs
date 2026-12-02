using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using FizzAndFelony.Core;
using FizzAndFelony.Entities;
using FizzAndFelony.Systems;
using FizzAndFelony.UI;

namespace FizzAndFelony.Scenes;

public class GameplayScene : IScene
{
    private Texture2D _pixel;
    private Texture2D _brickTex;
    private Texture2D _cauldronTex;
    private Texture2D _doorTex;
    private Texture2D _warehouseDoorTex;
    private Texture2D _crateTex;
    private Texture2D _playerSheet;
    private Texture2D _fedSheet;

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
    private GameTime _lastGameTime = new();
    private string _statusMessage = "LOCATION: WAREHOUSE: [E] Interact | [F] Phone";

    public void LoadContent(ContentManager content)
    {
        var gd = ScreenManager.GraphicsDevice;

        _pixel = new Texture2D(gd, 1, 1);
        _pixel.SetData(new[] { Color.White });

        _brickTex = SpriteGenerator.CreateBrickTexture(gd);
        _cauldronTex = SpriteGenerator.CreateCauldronTexture(gd);
        _doorTex = SpriteGenerator.CreateDoorTexture(gd, isWarehouseDoor: false);
        _warehouseDoorTex = SpriteGenerator.CreateDoorTexture(gd, isWarehouseDoor: true);
        _crateTex = SpriteGenerator.CreateCrateTexture(gd);

        _playerSheet = SpriteGenerator.CreateCharacterSheet(gd, new Color(45, 75, 135), new Color(30, 45, 85), isFemale: false, isFed: false, wearHat: true);
        _fedSheet = SpriteGenerator.CreateCharacterSheet(gd, new Color(25, 28, 35), Color.Black, isFemale: false, isFed: true);

        TownMap.Initialize();
        CustomerCatalog.Initialize();
        InventorySystem.InitializeStartingStock();

        float aspect = (float)ScreenManager.VirtualWidth / ScreenManager.VirtualHeight;
        _camera = new Camera3D(aspect);
        _renderer3D = new Renderer3D(gd);
        _phoneUI = new PhoneUI();

        _insideWarehouse = true;
        _player = new Player(new Vector3(0f, 0f, 1.5f));

        SpawnTownPopulation(gd, feds: 10);

        // Lock cursor for 3D camera mouse look
        Game1.SetCursorLocked(true);
    }

    private void SpawnTownPopulation(GraphicsDevice gd, int feds)
    {
        _npcs.Clear();

        foreach (var profile in CustomerCatalog.AllResidents)
        {
            Vector3 pos = FindValidSpawnPoint();
            Texture2D sheet = SpriteGenerator.CreateCharacterSheet(gd, profile.CoatColor, profile.HairColor, profile.IsFemale, isFed: false);
            _npcs.Add(new TownNpc(pos, isFed: false, sheet, _rng, profile));
        }

        for (int i = 0; i < feds; i++)
        {
            Vector3 pos = FindValidSpawnPoint();
            _npcs.Add(new TownNpc(pos, isFed: true, _fedSheet, _rng));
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

        InventorySystem.UpdateOrders(dt);

        if (_fedAlertTimer > 0f)
            _fedAlertTimer -= dt;

        _phoneUI.Update();

        // Unlock cursor when phone is open so player can click UI; lock it for 3D camera look otherwise
        Game1.SetCursorLocked(!_phoneUI.IsOpen);

        if (!_phoneUI.IsOpen)
        {
            if (InputManager.IsKeyPressed(Keys.D1))
                _ingredientIndex1 = (_ingredientIndex1 + 1) % RecipeMixer.Catalog.Length;
            if (InputManager.IsKeyPressed(Keys.D2))
                _ingredientIndex2 = (_ingredientIndex2 + 1) % RecipeMixer.Catalog.Length;
            if (InputManager.IsKeyPressed(Keys.C))
                InventorySystem.CycleEquippedCan();

            if (InputManager.IsKeyPressed(Keys.E))
            {
                if (_insideWarehouse)
                {
                    if (Vector3.Distance(_player.Position, TownMap.CauldronPos) < 2.2f)
                    {
                        var ing1 = RecipeMixer.Catalog[_ingredientIndex1];
                        var ing2 = RecipeMixer.Catalog[_ingredientIndex2];

                        if (InventorySystem.TryBrew(ing1, ing2, out var brewed))
                            _statusMessage = $"Brewed {brewed.Name} ({brewed.SideEffect})! Use Door [E] to exit.";
                        else
                            _statusMessage = "Out of ingredients! Order more on your phone!";
                    }
                    else if (Vector3.Distance(_player.Position, TownMap.WarehouseInsideExitPos) < 2.2f)
                    {
                        _insideWarehouse = false;
                        _player.Position = TownMap.WarehouseOutsideDoorPos + new Vector3(0f, 0f, 1.5f);
                        _statusMessage = "LOCATION: TOWN: [Q] Sell | [E] Interact | [F] Phone";
                    }
                }
                else if (Vector3.Distance(_player.Position, TownMap.WarehouseOutsideDoorPos) < 2.4f)
                {
                    _insideWarehouse = true;
                    _fedAlertTimer = 0f;
                    _player.Position = TownMap.WarehouseInsideExitPos + new Vector3(0f, 0f, -1.5f);
                    _statusMessage = "LOCATION: WAREHOUSE: [E] Interact | [F] Phone";
                }
            }

            if (InputManager.IsKeyPressed(Keys.Q) && !_insideWarehouse && InventorySystem.EquippedCan != null)
            {
                TownNpc nearestResident = FindNearestResident(2.3f);
                if (nearestResident != null)
                {
                    string resId = nearestResident.Profile.Id;
                    string resName = nearestResident.Profile.Name;
                    int earned = InventorySystem.SellEquippedCanToCustomer(resId, out var sold, out bool matched);
                    nearestResident.DrinkSoda(sold);
                    _fedAlertTimer = 8f;

                    _statusMessage = matched
                        ? $"ORDER COMPLETE FOR {resName.ToUpper()}! +${earned} (Bonus!)"
                        : $"Sold {sold.Name} to {resName} for +${earned}!";
                }
            }
        }
        _player.Update(gameTime, _camera, lockMovement: _phoneUI.IsOpen, _insideWarehouse);
        _camera.Update(_player.Position, dt, _insideWarehouse, lockInput: _phoneUI.IsOpen);

        bool fedsCanChase = !_insideWarehouse && _fedAlertTimer > 0f;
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
                _statusMessage = $"BUSTED! Fined ${fine}, stash taken, dumped back at Warehouse!";
                break;
            }
        }

        if (InputManager.IsKeyPressed(Keys.Escape) && !_phoneUI.IsOpen)
            Game1.ChangeScene(new TitleScene());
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

    public void Draw(SpriteBatch spriteBatch)
    {
        _renderer3D.Begin(_camera);

        if (_insideWarehouse)
            DrawWarehouseInterior();
        else
            DrawTownExterior();

        _player.Draw(_renderer3D, _playerSheet, _camera);

        var equipped = InventorySystem.EquippedCan;
        if (equipped != null)
        {
            _renderer3D.DrawBillboard(_pixel, _player.Position + new Vector3(0f, 1.65f, 0f), new Vector2(0.32f, 0.45f), equipped.CanColor, _camera);
        }

        if (!_insideWarehouse)
            DrawResidentNameTags(spriteBatch);

        var ingA = RecipeMixer.Catalog[_ingredientIndex1];
        var ingB = RecipeMixer.Catalog[_ingredientIndex2];
        int countA = InventorySystem.GetIngredientCount(ingA.Id);
        int countB = InventorySystem.GetIngredientCount(ingB.Id);

        string zoneTag = _insideWarehouse ? "[WAREHOUSE]" : "[STREETS]";
        FontManager.DrawText(spriteBatch, $"CASH: ${InventorySystem.Cash} | CANS: {InventorySystem.BrewedCans.Count} [C] | {zoneTag}", new Vector2(16, 14), 14, Color.LimeGreen);
        FontManager.DrawText(spriteBatch, $" {ingA.Name} (x{countA}) + {ingB.Name} (x{countB})", new Vector2(16, 38), 12, Color.White);

        if (_fedAlertTimer > 0f && !_insideWarehouse)
        {
            FontManager.DrawText(spriteBatch, $"!! FEDS ALERTED ({_fedAlertTimer:0.0}s) !!", new Vector2(16, 62), 14, Color.Crimson);
        }

        FontManager.DrawText(spriteBatch, $"[F] Phone ({InventorySystem.ActiveOrders.Count})", new Vector2(ScreenManager.VirtualWidth - 195, 14), 14, Color.Gold);
        FontManager.DrawText(spriteBatch, _statusMessage, new Vector2(16, ScreenManager.VirtualHeight - 28), 12, Color.Gold);

        _phoneUI.Draw(spriteBatch, _pixel);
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

            Vector3 headWorld = npc.Position + new Vector3(0f, 1.75f, 0f);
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

        _renderer3D.DrawFloor(_pixel, Vector3.Zero, new Vector2(size, size), new Color(62, 68, 74));
        _renderer3D.DrawWall(_brickTex, new Vector3(0f, 0f, -TownMap.HalfWarehouseSize), new Vector2(size, 4f), 0f, new Color(135, 140, 145), tileScale: 2.6f);
        _renderer3D.DrawWall(_brickTex, new Vector3(0f, 0f, TownMap.HalfWarehouseSize), new Vector2(size, 4f), MathHelper.Pi, new Color(135, 140, 145), tileScale: 2.6f);
        _renderer3D.DrawWall(_brickTex, new Vector3(-TownMap.HalfWarehouseSize, 0f, 0f), new Vector2(size, 4f), -MathHelper.PiOver2, new Color(120, 125, 130), tileScale: 2.6f);
        _renderer3D.DrawWall(_brickTex, new Vector3(TownMap.HalfWarehouseSize, 0f, 0f), new Vector2(size, 4f), MathHelper.PiOver2, new Color(120, 125, 130), tileScale: 2.6f);

        _renderer3D.DrawDoor(_warehouseDoorTex, new Vector3(0f, 0f, TownMap.HalfWarehouseSize - 0.04f), MathHelper.Pi, Color.White, isWarehouseDoor: true);

        _renderer3D.DrawBillboard(_cauldronTex, TownMap.CauldronPos, new Vector2(1.45f, 1.45f), Color.White, _camera);
        foreach (var cratePos in TownMap.WarehouseCrates)
        {
            _renderer3D.DrawBillboard(_crateTex, cratePos, new Vector2(1.0f, 1.0f), Color.White, _camera);
        }
    }

    private void DrawTownExterior()
    {
        _renderer3D.DrawFloor(_pixel, Vector3.Zero, new Vector2(TownMap.HalfTownSize * 2f, TownMap.HalfTownSize * 2f), new Color(48, 52, 60));

        foreach (var b in TownMap.Buildings)
        {
            _renderer3D.DrawBuilding(_brickTex, _pixel, b.Center, b.Size, b.Tint);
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
