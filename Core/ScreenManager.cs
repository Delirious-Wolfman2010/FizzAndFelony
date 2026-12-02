using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace FizzAndFelony.Core;

public static class ScreenManager
{
    private static GraphicsDevice _graphicsDevice;
    private static GameWindow _window;
    private static RenderTarget2D _renderTarget;
    private static Rectangle _destinationRect;
    private static float _renderScale = 1.0f;

    public static int VirtualWidth { get; private set; }
    public static int VirtualHeight { get; private set; }
    public static float RenderScale => _renderScale;
    public static GraphicsDevice GraphicsDevice => _graphicsDevice;
    public static Rectangle DestinationRect => _destinationRect;

    public static void Initialize(GraphicsDevice graphicsDevice, GameWindow window, int virtualWidth, int virtualHeight)
    {
        _graphicsDevice = graphicsDevice;
        _window = window;
        VirtualWidth = virtualWidth;
        VirtualHeight = virtualHeight;

        RebuildRenderTarget(1.0f);
        CalculateDestinationRect();
    }

    public static void SetRenderScale(float scale)
    {
        scale = MathHelper.Clamp(scale, 0.4f, 1.5f);
        if (Math.Abs(scale - _renderScale) < 0.01f && _renderTarget != null)
            return;

        RebuildRenderTarget(scale);
    }

    private static void RebuildRenderTarget(float scale)
    {
        if (_graphicsDevice == null) return;

        _renderScale = scale;
        int targetW = Math.Max(320, (int)MathF.Round(VirtualWidth * _renderScale));
        int targetH = Math.Max(200, (int)MathF.Round(VirtualHeight * _renderScale));

        _renderTarget?.Dispose();
        _renderTarget = new RenderTarget2D(
            _graphicsDevice,
            targetW,
            targetH,
            false,
            SurfaceFormat.Color,
            DepthFormat.Depth24
        );
    }

    public static void CalculateDestinationRect()
    {
        if (_graphicsDevice == null) return;

        int backW = _graphicsDevice.PresentationParameters.BackBufferWidth;
        int backH = _graphicsDevice.PresentationParameters.BackBufferHeight;

        float scaleX = (float)backW / VirtualWidth;
        float scaleY = (float)backH / VirtualHeight;
        float scale = Math.Min(scaleX, scaleY);

        int finalWidth = (int)(VirtualWidth * scale);
        int finalHeight = (int)(VirtualHeight * scale);
        int posX = (backW - finalWidth) / 2;
        int posY = (backH - finalHeight) / 2;

        _destinationRect = new Rectangle(posX, posY, finalWidth, finalHeight);
    }

    public static Vector2 ScreenToVirtual(Vector2 screenPosition)
    {
        if (_destinationRect.Width == 0 || _destinationRect.Height == 0)
            return Vector2.Zero;

        // On macOS Retina, Mouse.GetState() is in Window.ClientBounds points while
        // PresentationParameters.BackBuffer is in physical pixels. Scale mouse to BackBuffer space first.
        float dpiScaleX = 1f;
        float dpiScaleY = 1f;
        if (_window != null && _window.ClientBounds.Width > 0 && _window.ClientBounds.Height > 0)
        {
            dpiScaleX = (float)_graphicsDevice.PresentationParameters.BackBufferWidth / _window.ClientBounds.Width;
            dpiScaleY = (float)_graphicsDevice.PresentationParameters.BackBufferHeight / _window.ClientBounds.Height;
        }

        float backMouseX = screenPosition.X * dpiScaleX;
        float backMouseY = screenPosition.Y * dpiScaleY;

        float virtualX = (backMouseX - _destinationRect.X) * ((float)VirtualWidth / _destinationRect.Width);
        float virtualY = (backMouseY - _destinationRect.Y) * ((float)VirtualHeight / _destinationRect.Height);

        return new Vector2(virtualX, virtualY);
    }

    public static Point ScreenToVirtual(Point screenPosition)
    {
        Vector2 virtualPos = ScreenToVirtual(new Vector2(screenPosition.X, screenPosition.Y));
        return new Point((int)virtualPos.X, (int)virtualPos.Y);
    }

    public static void BeginDraw()
    {
        CalculateDestinationRect();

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
