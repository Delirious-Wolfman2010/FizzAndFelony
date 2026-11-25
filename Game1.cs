using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using YourProjectName.Core;
using YourProjectName.Integration;
using YourProjectName.Scenes;

namespace YourProjectName;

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
            PreferredBackBufferHeight = 720
        };
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        Window.ClientSizeChanged += (_, _) => ScreenManager.CalculateDestinationRect();
    }

    protected override void Initialize()
    {
        SteamManager.Initialize();
        ScreenManager.Initialize(GraphicsDevice, virtualWidth: 1280, virtualHeight: 720);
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
        _currentScene = newScene;
        _currentScene.LoadContent(_instance.Content);
    }

    protected override void Update(GameTime gameTime)
    {
        SteamManager.Update();
        InputManager.Update();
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
