using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace YourProjectName.Core;

public static class ScreenManager
{
    private static GraphicsDevice _graphicsDevice;
    private static RenderTarget2D _renderTarget;
    private static Rectangle _destinationRect;

    public static int VirtualWidth { get; private set; }
    public static int VirtualHeight { get; private set; }
    public static GraphicsDevice GraphicsDevice => _graphicsDevice;

    public static void Initialize(GraphicsDevice graphicsDevice, int virtualWidth, int virtualHeight)
    {
        _graphicsDevice = graphicsDevice;
        VirtualWidth = virtualWidth;
        VirtualHeight = virtualHeight;

        _renderTarget = new RenderTarget2D(
            _graphicsDevice,
            VirtualWidth,
            VirtualHeight,
            false,
            SurfaceFormat.Color,
            DepthFormat.Depth24
        );

        CalculateDestinationRect();
    }

    public static void CalculateDestinationRect()
    {
        int windowWidth = _graphicsDevice.PresentationParameters.BackBufferWidth;
        int windowHeight = _graphicsDevice.PresentationParameters.BackBufferHeight;

        float scaleX = (float)windowWidth / VirtualWidth;
        float scaleY = (float)windowHeight / VirtualHeight;
        float scale = Math.Min(scaleX, scaleY);

        int finalWidth = (int)(VirtualWidth * scale);
        int finalHeight = (int)(VirtualHeight * scale);
        int posX = (windowWidth - finalWidth) / 2;
        int posY = (windowHeight - finalHeight) / 2;

        _destinationRect = new Rectangle(posX, posY, finalWidth, finalHeight);
    }

    public static void BeginDraw()
    {
        _graphicsDevice.SetRenderTarget(_renderTarget);
        _graphicsDevice.Clear(new Color(28, 32, 44));
    }

    public static void EndDraw(SpriteBatch spriteBatch)
    {
        _graphicsDevice.SetRenderTarget(null);
        _graphicsDevice.Clear(Color.Black);

        spriteBatch.Begin(samplerState: SamplerState.LinearClamp);
        spriteBatch.Draw(_renderTarget, _destinationRect, Color.White);
        spriteBatch.End();
    }
}
