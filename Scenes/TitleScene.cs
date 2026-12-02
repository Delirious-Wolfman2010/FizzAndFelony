using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using FizzAndFelony.Core;
using FizzAndFelony.UI;

namespace FizzAndFelony.Scenes;

public class TitleScene : IScene
{
    private const string GameTitle = "FIZZ & FELONY";
    private const string StartPrompt = "By: StriderTheLiar";

    private Texture2D _pixel;
    private SettingsMenu _settingsMenu;

    private readonly Rectangle _playBtnRect = new(500, 395, 280, 48);
    private readonly Rectangle _settingsBtnRect = new(500, 460, 280, 48);
    private readonly Rectangle _fullscreenBtnRect = new(500, 525, 280, 48);
    private readonly Rectangle _quitBtnRect = new(500, 590, 280, 48);

    public void LoadContent(ContentManager content)
    {
        var gd = ScreenManager.GraphicsDevice;
        _pixel = new Texture2D(gd, 1, 1);
        _pixel.SetData(new[] { Color.White });

        _settingsMenu = new SettingsMenu();
    }

    public void Update(GameTime gameTime)
    {
        if (_settingsMenu.IsOpen)
        {
            _settingsMenu.Update();
            return;
        }

        Point mouse = InputManager.VirtualMousePosition;
        bool leftClick = InputManager.IsLeftMousePressed();

        if (InputManager.IsButtonPressed(Buttons.A) ||
            InputManager.IsButtonPressed(Buttons.Start) ||
            (leftClick && _playBtnRect.Contains(mouse)))
        {
            Game1.ChangeScene(new GameplayScene());
            return;
        }

        if (leftClick && _settingsBtnRect.Contains(mouse))
        {
            _settingsMenu.IsOpen = true;
            return;
        }

        if (leftClick && _fullscreenBtnRect.Contains(mouse))
        {
            Game1.ToggleFullscreen();
            return;
        }

        if (leftClick && _quitBtnRect.Contains(mouse))
        {
            Game1.Quit();
        }
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        DrawCenteredText(spriteBatch, GameTitle, y: 200, size: 32, Color.Gold);
        DrawCenteredText(spriteBatch, StartPrompt, y: 320, size: 14, Color.LightGray);

        DrawMenuButton(spriteBatch, _playBtnRect, "PLAY", Color.LimeGreen);
        DrawMenuButton(spriteBatch, _settingsBtnRect, "SETTINGS", Color.White);

        string fsLabel = SettingsManager.DisplayMode == DisplayModeOption.Windowed
            ? "FULLSCREEN: OFF"
            : "FULLSCREEN: ON";
        DrawMenuButton(spriteBatch, _fullscreenBtnRect, fsLabel, Color.Gold);

        DrawMenuButton(spriteBatch, _quitBtnRect, "QUIT GAME", Color.Crimson);

        _settingsMenu.Draw(spriteBatch, _pixel);
    }

    private void DrawMenuButton(SpriteBatch sb, Rectangle rect, string text, Color textColor)
    {
        bool hover = rect.Contains(InputManager.VirtualMousePosition);
        sb.Draw(_pixel, rect, hover ? new Color(58, 66, 86) : new Color(38, 44, 58));

        Color border = hover ? Color.Gold : Color.Gray;
        sb.Draw(_pixel, new Rectangle(rect.X, rect.Y, rect.Width, 2), border);
        sb.Draw(_pixel, new Rectangle(rect.X, rect.Bottom - 2, rect.Width, 2), border);
        sb.Draw(_pixel, new Rectangle(rect.X, rect.Y, 2, rect.Height), border);
        sb.Draw(_pixel, new Rectangle(rect.Right - 2, rect.Y, 2, rect.Height), border);

        if (!FontManager.IsLoaded) return;
        var font = FontManager.GetFont(14);
        Vector2 size = font.MeasureString(text);
        Vector2 pos = new(rect.X + (rect.Width - size.X) / 2f, rect.Y + (rect.Height - size.Y) / 2f);
        font.DrawText(sb, text, pos, textColor);
    }

    private static void DrawCenteredText(SpriteBatch spriteBatch, string text, float y, float size, Color color)
    {
        if (!FontManager.IsLoaded) return;

        var font = FontManager.GetFont(size);
        Vector2 textSize = font.MeasureString(text);
        float x = (ScreenManager.VirtualWidth - textSize.X) / 2f;

        font.DrawText(spriteBatch, text, new Vector2(x, y), color);
    }
}
