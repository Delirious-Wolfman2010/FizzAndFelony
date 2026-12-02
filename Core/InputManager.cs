using System;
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
    private static Vector2 _virtualCursor = new(640f, 400f);

    public static bool IsCursorLocked => _isCursorLocked;
    public static bool IsGamepadConnected => _currentPadState.IsConnected;
    public static bool IsGamepadActive { get; private set; }

    public static Vector2 LeftStick => _currentPadState.IsConnected ? ApplyDeadzone(_currentPadState.ThumbSticks.Left, 0.18f) : Vector2.Zero;
    public static Vector2 RightStick => _currentPadState.IsConnected ? ApplyDeadzone(_currentPadState.ThumbSticks.Right, 0.15f) : Vector2.Zero;
    public static float LeftTrigger => _currentPadState.IsConnected ? _currentPadState.Triggers.Left : 0f;
    public static float RightTrigger => _currentPadState.IsConnected ? _currentPadState.Triggers.Right : 0f;

    public static bool IsRightTriggerPressed() =>
        _currentPadState.IsConnected && _currentPadState.Triggers.Right > 0.45f && _previousPadState.Triggers.Right <= 0.45f;

    private static Vector2 ApplyDeadzone(Vector2 stick, float deadzone)
    {
        float len = stick.Length();
        if (len < deadzone) return Vector2.Zero;
        float scaled = (len - deadzone) / (1f - deadzone);
        return (stick / len) * Math.Clamp(scaled, 0f, 1f);
    }

    public static void Update(Game game)
    {
        float dt = (float)game.TargetElapsedTime.TotalSeconds;
        if (dt <= 0f || dt > 0.1f) dt = 1f / 60f;

        _previousKeyState = _currentKeyState;
        _currentKeyState = Keyboard.GetState();

        _previousPadState = _currentPadState;
        _currentPadState = GamePad.GetState(PlayerIndex.One, GamePadDeadZone.None);

        _previousMouseState = _currentMouseState;
        _currentMouseState = Mouse.GetState();

        // Detect active input device (Gamepad vs Keyboard/Mouse)
        bool padUsed = _currentPadState.IsConnected && (
            LeftStick != Vector2.Zero ||
            RightStick != Vector2.Zero ||
            _currentPadState.Triggers.Left > 0.2f ||
            _currentPadState.Triggers.Right > 0.2f ||
            _currentPadState.Buttons != _previousPadState.Buttons ||
            _currentPadState.DPad != _previousPadState.DPad
        );

        bool kbmUsed = _currentKeyState.GetPressedKeys().Length > 0 ||
                       _currentMouseState.LeftButton == ButtonState.Pressed ||
                       _currentMouseState.RightButton == ButtonState.Pressed ||
                       (!_isCursorLocked && (_currentMouseState.X != _previousMouseState.X || _currentMouseState.Y != _previousMouseState.Y));

        if (padUsed)
            IsGamepadActive = true;
        else if (kbmUsed)
            IsGamepadActive = false;

        if (_isCursorLocked && game.IsActive)
        {
            _lockedCenter = new Point(
                game.Window.ClientBounds.Width / 2,
                game.Window.ClientBounds.Height / 2
            );

            MouseDeltaX = _currentMouseState.X - _lockedCenter.X;
            MouseDeltaY = _currentMouseState.Y - _lockedCenter.Y;

            if (MouseDeltaX != 0 || MouseDeltaY != 0)
                IsGamepadActive = false;

            Mouse.SetPosition(_lockedCenter.X, _lockedCenter.Y);
            _currentMouseState = Mouse.GetState();
        }
        else
        {
            MouseDeltaX = _currentMouseState.X - _previousMouseState.X;
            MouseDeltaY = _currentMouseState.Y - _previousMouseState.Y;

            if (!IsGamepadActive)
            {
                Point p = ScreenManager.ScreenToVirtual(_currentMouseState.Position);
                _virtualCursor = new Vector2(p.X, p.Y);
            }
            else if (LeftStick != Vector2.Zero)
            {
                // Move virtual cursor smoothly with Left Stick on Steam Deck / Gamepad
                _virtualCursor.X = Math.Clamp(_virtualCursor.X + LeftStick.X * 620f * dt, 0f, ScreenManager.VirtualWidth);
                _virtualCursor.Y = Math.Clamp(_virtualCursor.Y - LeftStick.Y * 620f * dt, 0f, ScreenManager.VirtualHeight);
            }
        }
    }

    public static void SetCursorLocked(Game game, bool locked)
    {
        if (_isCursorLocked == locked) return;

        _isCursorLocked = locked;
        game.IsMouseVisible = !locked;

        if (!locked)
        {
            _virtualCursor = new Vector2(ScreenManager.VirtualWidth * 0.5f, ScreenManager.VirtualHeight * 0.5f);
        }
        else if (game.IsActive)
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
    public static bool IsButtonDown(Buttons button) => _currentPadState.IsConnected && _currentPadState.IsButtonDown(button);

    public static bool IsKeyPressed(Keys key) =>
        _currentKeyState.IsKeyDown(key) && _previousKeyState.IsKeyUp(key);

    public static bool IsButtonPressed(Buttons button) =>
        _currentPadState.IsConnected && _currentPadState.IsButtonDown(button) && _previousPadState.IsButtonUp(button);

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
        (_currentMouseState.LeftButton == ButtonState.Pressed && _previousMouseState.LeftButton == ButtonState.Released) ||
        (!_isCursorLocked && IsButtonPressed(Buttons.A));

    public static bool IsRightMouseDown() =>
        _currentMouseState.RightButton == ButtonState.Pressed;

    public static Point MousePosition => _currentMouseState.Position;
    public static int MouseX => _currentMouseState.X;
    public static int MouseY => _currentMouseState.Y;

    public static Point VirtualMousePosition => IsGamepadActive
        ? new Point((int)_virtualCursor.X, (int)_virtualCursor.Y)
        : ScreenManager.ScreenToVirtual(_currentMouseState.Position);

    public static int VirtualMouseX => VirtualMousePosition.X;
    public static int VirtualMouseY => VirtualMousePosition.Y;

    public static int MouseDeltaX { get; private set; }
    public static int MouseDeltaY { get; private set; }
    public static Vector2 MouseDelta => new Vector2(MouseDeltaX, MouseDeltaY);
}
