using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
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

    public Game1()
    {
        _instance = this;
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1280,
            PreferredBackBufferHeight = 800
        };
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        Window.ClientSizeChanged += (_, _) => ScreenManager.CalculateDestinationRect();
    }

    protected override void Initialize()
    {
        SteamManager.Initialize();
        ScreenManager.Initialize(GraphicsDevice, virtualWidth: 1280, virtualHeight: 800);
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        FontManager.Initialize();
        ChangeScene(new TitleScene());
    }

    public static void ChangeScene(IScene newScene)
    {
        // Unlock cursor by default when switching scenes
        SetCursorLocked(false);

        _currentScene = newScene;
        _currentScene.LoadContent(_instance.Content);
    }

    public static void SetCursorLocked(bool locked)
    {
        if (_instance != null)
        {
            InputManager.SetCursorLocked(_instance, locked);
        }
    }

    protected override void Update(GameTime gameTime)
    {
        SteamManager.Update();
        InputManager.Update(this);
        _currentScene?.Update(gameTime);
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        ScreenManager.BeginDraw();

        _spriteBatch.Begin(samplerState: SamplerState.LinearClamp);
        _currentScene?.Draw(_spriteBatch);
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
