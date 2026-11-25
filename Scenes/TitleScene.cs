using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using YourProjectName.Core;

namespace YourProjectName.Scenes;

public class TitleScene : IScene
{
    private const string GameTitle = "YOUR PROJECT NAME";
    private const string StartPrompt = "PRESS ENTER OR START";

    public void LoadContent(ContentManager content)
    {
    }

    public void Update(GameTime gameTime)
    {
        if (InputManager.IsKeyPressed(Keys.Enter) ||
            InputManager.IsKeyPressed(Keys.Space) ||
            InputManager.IsButtonPressed(Buttons.A) ||
            InputManager.IsButtonPressed(Buttons.Start))
        {
            Game1.ChangeScene(new GameplayScene());
        }
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        DrawCenteredText(spriteBatch, GameTitle, y: 260, size: 32, Color.Gold);
        DrawCenteredText(spriteBatch, StartPrompt, y: 380, size: 16, Color.White);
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
