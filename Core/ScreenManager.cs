using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace FizzAndFelony.Core;

public static class ScreenManager
{
    private static GraphicsDevice _graphicsDevice;
    private static RenderTarget2D _renderTarget;
    private static Rectangle _destinationRect;

    public static int VirtualWidth { get; private set; }
    public static int VirtualHeight { get; private set; }
    public static GraphicsDevice GraphicsDevice => _graphicsDevice;
    public static Rectangle DestinationRect => _destinationRect;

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

    public static Vector2 ScreenToVirtual(Vector2 screenPosition)
    {
        if (_destinationRect.Width == 0 || _destinationRect.Height == 0)
            return Vector2.Zero;

        float virtualX = (screenPosition.X - _destinationRect.X) * ((float)VirtualWidth / _destinationRect.Width);
        float virtualY = (screenPosition.Y - _destinationRect.Y) * ((float)VirtualHeight / _destinationRect.Height);

        return new Vector2(virtualX, virtualY);
    }

    public static Point ScreenToVirtual(Point screenPosition)
    {
        Vector2 virtualPos = ScreenToVirtual(new Vector2(screenPosition.X, screenPosition.Y));
        return new Point((int)virtualPos.X, (int)virtualPos.Y);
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
