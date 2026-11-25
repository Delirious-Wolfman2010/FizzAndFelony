using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace YourProjectName.Core;

public static class InputManager
{
    private static KeyboardState _currentKeyState;
    private static KeyboardState _previousKeyState;
    private static GamePadState _currentPadState;
    private static GamePadState _previousPadState;
    private static MouseState _currentMouseState;
    private static MouseState _previousMouseState;

    public static void Update()
    {
        _previousKeyState = _currentKeyState;
        _currentKeyState = Keyboard.GetState();

        _previousPadState = _currentPadState;
        _currentPadState = GamePad.GetState(PlayerIndex.One);

        _previousMouseState = _currentMouseState;
        _currentMouseState = Mouse.GetState();
    }

    // Held down (continuous movement)
    public static bool IsKeyDown(Keys key) => _currentKeyState.IsKeyDown(key);
    public static bool IsButtonDown(Buttons button) => _currentPadState.IsButtonDown(button);

    // Single press (jumping, shooting, menu selection)
    public static bool IsKeyPressed(Keys key) =>
        _currentKeyState.IsKeyDown(key) && _previousKeyState.IsKeyUp(key);

    public static bool IsButtonPressed(Buttons button) =>
        _currentPadState.IsButtonDown(button) && _previousPadState.IsButtonUp(button);

    public static bool IsLeftMousePressed() =>
        _currentMouseState.LeftButton == ButtonState.Pressed &&
        _previousMouseState.LeftButton == ButtonState.Released;

    public static Point MousePosition => _currentMouseState.Position;
}
