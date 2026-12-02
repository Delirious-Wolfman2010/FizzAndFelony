using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace FizzAndFelony.Core;

public static class InputManager
{
    private static KeyboardState _currentKeyState;
    private static KeyboardState _previousKeyState;
    private static GamePadState _currentPadState;
    private static GamePadState _previousPadState;
    private static MouseState _currentMouseState;
    private static MouseState _previousMouseState;

    private static bool _isCursorLocked;
    private static Point _lockedCenter;

    public static bool IsCursorLocked => _isCursorLocked;

    public static void Update(Game game)
    {
        _previousKeyState = _currentKeyState;
        _currentKeyState = Keyboard.GetState();

        _previousPadState = _currentPadState;
        _currentPadState = GamePad.GetState(PlayerIndex.One);

        _previousMouseState = _currentMouseState;
        _currentMouseState = Mouse.GetState();

        if (_isCursorLocked && game.IsActive)
        {
            _lockedCenter = new Point(
                game.Window.ClientBounds.Width / 2,
                game.Window.ClientBounds.Height / 2
            );

            MouseDeltaX = _currentMouseState.X - _lockedCenter.X;
            MouseDeltaY = _currentMouseState.Y - _lockedCenter.Y;

            Mouse.SetPosition(_lockedCenter.X, _lockedCenter.Y);
            _currentMouseState = Mouse.GetState();
        }
        else
        {
            MouseDeltaX = _currentMouseState.X - _previousMouseState.X;
            MouseDeltaY = _currentMouseState.Y - _previousMouseState.Y;
        }
    }

    public static void SetCursorLocked(Game game, bool locked)
    {
        if (_isCursorLocked == locked) return;

        _isCursorLocked = locked;
        game.IsMouseVisible = !locked;

        if (locked && game.IsActive)
        {
            _lockedCenter = new Point(
                game.Window.ClientBounds.Width / 2,
                game.Window.ClientBounds.Height / 2
            );
            Mouse.SetPosition(_lockedCenter.X, _lockedCenter.Y);
            _currentMouseState = Mouse.GetState();
            _previousMouseState = _currentMouseState;
            MouseDeltaX = 0;
            MouseDeltaY = 0;
        }
    }

    public static bool IsKeyDown(Keys key) => _currentKeyState.IsKeyDown(key);
    public static bool IsButtonDown(Buttons button) => _currentPadState.IsButtonDown(button);

    public static bool IsKeyPressed(Keys key) =>
        _currentKeyState.IsKeyDown(key) && _previousKeyState.IsKeyUp(key);

    public static bool IsButtonPressed(Buttons button) =>
        _currentPadState.IsButtonDown(button) && _previousPadState.IsButtonUp(button);

    public static Keys GetNewlyPressedKey()
    {
        foreach (Keys key in _currentKeyState.GetPressedKeys())
        {
            if (_previousKeyState.IsKeyUp(key))
                return key;
        }
        return Keys.None;
    }

    public static bool IsLeftMousePressed() =>
        _currentMouseState.LeftButton == ButtonState.Pressed &&
        _previousMouseState.LeftButton == ButtonState.Released;

    public static bool IsRightMouseDown() =>
        _currentMouseState.RightButton == ButtonState.Pressed;

    public static Point MousePosition => _currentMouseState.Position;
    public static int MouseX => _currentMouseState.X;
    public static int MouseY => _currentMouseState.Y;

    public static Point VirtualMousePosition => ScreenManager.ScreenToVirtual(_currentMouseState.Position);
    public static int VirtualMouseX => VirtualMousePosition.X;
    public static int VirtualMouseY => VirtualMousePosition.Y;

    public static int MouseDeltaX { get; private set; }
    public static int MouseDeltaY { get; private set; }
    public static Vector2 MouseDelta => new Vector2(MouseDeltaX, MouseDeltaY);
}
