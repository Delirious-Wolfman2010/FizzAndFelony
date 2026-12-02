using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using FizzAndFelony.Core;
using FizzAndFelony.Integration;
using FizzAndFelony.Scenes;

namespace FizzAndFelony;

public class Game1 : Game
{
    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private static Game1 _instance;
    private static IScene _currentScene;

    private int _frameCount;
    private double _fpsTimer;
    private int _currentFps;

    public Game1()
    {
        _instance = this;
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1280,
            PreferredBackBufferHeight = 800,
            SynchronizeWithVerticalRetrace = false
        };
        IsFixedTimeStep = false;
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        Window.ClientSizeChanged += (_, _) => ScreenManager.CalculateDestinationRect();
    }

    protected override void Initialize()
    {
        SteamManager.Initialize();
        ScreenManager.Initialize(GraphicsDevice, Window, virtualWidth: 1280, virtualHeight: 800);
        SettingsManager.LoadFromSave();
        if (SteamManager.IsRunningOnSteamDeck)
            SettingsManager.DisplayMode = DisplayModeOption.WindowedFullscreen;
        SettingsManager.ApplyGraphics(this, _graphics);
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        FontManager.Initialize();
        ChangeScene(new TitleScene());
    }

    public static void ApplySettings()
    {
        if (_instance != null)
            SettingsManager.ApplyGraphics(_instance, _instance._graphics);
    }

    public static void ToggleFullscreen()
    {
        if (_instance != null)
            SettingsManager.ToggleQuickFullscreen(_instance, _instance._graphics);
    }

    public static void Quit()
    {
        _instance?.Exit();
    }

    public static void ChangeScene(IScene newScene)
    {
        SetCursorLocked(false);
        _currentScene = newScene;
        _currentScene.LoadContent(_instance.Content);
    }

    public static void SetCursorLocked(bool locked)
    {
        if (_instance != null)
            InputManager.SetCursorLocked(_instance, locked);
    }

    protected override void Update(GameTime gameTime)
    {
        SteamManager.Update();
        InputManager.Update(this);

        if (InputManager.IsKeyPressed(Keys.F11))
            ToggleFullscreen();

        _currentScene?.Update(gameTime);
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        _frameCount++;
        _fpsTimer += gameTime.ElapsedGameTime.TotalSeconds;
        if (_fpsTimer >= 0.5)
        {
            _currentFps = (int)(_frameCount / _fpsTimer);
            _frameCount = 0;
            _fpsTimer = 0.0;
        }

        ScreenManager.BeginDraw();

        _spriteBatch.Begin(
            samplerState: SamplerState.LinearClamp,
            transformMatrix: Matrix.CreateScale(ScreenManager.RenderScale)
        );
        _currentScene?.Draw(_spriteBatch);

        if (FontManager.IsLoaded)
            FontManager.DrawText(_spriteBatch, $"FPS: {_currentFps}", new Vector2(10, 4), 11, Color.Yellow);

        _spriteBatch.End();

        ScreenManager.EndDraw(_spriteBatch);
        base.Draw(gameTime);
    }

    protected override void OnExiting(object sender, ExitingEventArgs args)
    {
        SteamManager.Shutdown();
        base.OnExiting(sender, args);
    }
}
