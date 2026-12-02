using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Input;

namespace FizzAndFelony.Core;

public enum GameAction
{
    MoveForward,
    MoveBackward,
    MoveLeft,
    MoveRight,
    Sprint,
    Interact,
    Sell,
    Phone,
    CycleCan,
    Ingredient1,
    Ingredient2,
    CameraLeft,
    CameraRight,
    CameraUp,
    CameraDown
}

public static class KeybindManager
{
    private static readonly Dictionary<GameAction, Keys> _defaults = new()
    {
        { GameAction.MoveForward, Keys.W },
        { GameAction.MoveBackward, Keys.S },
        { GameAction.MoveLeft, Keys.A },
        { GameAction.MoveRight, Keys.D },
        { GameAction.Sprint, Keys.LeftShift },
        { GameAction.Interact, Keys.E },
        { GameAction.Sell, Keys.Q },
        { GameAction.Phone, Keys.F },
        { GameAction.CycleCan, Keys.C },
        { GameAction.Ingredient1, Keys.D1 },
        { GameAction.Ingredient2, Keys.D2 },
        { GameAction.CameraLeft, Keys.Left },
        { GameAction.CameraRight, Keys.Right },
        { GameAction.CameraUp, Keys.Up },
        { GameAction.CameraDown, Keys.Down }
    };

    private static readonly Dictionary<GameAction, Keys> _bindings = new(_defaults);

    public static Keys GetKey(GameAction action) =>
        _bindings.TryGetValue(action, out Keys key) ? key : _defaults[action];

    public static bool IsActionDown(GameAction action) =>
        InputManager.IsKeyDown(GetKey(action)) || IsGamepadActionDown(action);

    public static bool IsActionPressed(GameAction action) =>
        InputManager.IsKeyPressed(GetKey(action)) || IsGamepadActionPressed(action);

    private static bool IsGamepadActionDown(GameAction action) => action switch
    {
        GameAction.Sprint => InputManager.LeftTrigger > 0.35f || InputManager.IsButtonDown(Buttons.LeftStick),
        _ => false
    };

    private static bool IsGamepadActionPressed(GameAction action) => action switch
    {
        GameAction.Interact => InputManager.IsButtonPressed(Buttons.X),
        GameAction.Sell => InputManager.IsButtonPressed(Buttons.Y) || InputManager.IsRightTriggerPressed(),
        GameAction.Phone => InputManager.IsButtonPressed(Buttons.Back) || InputManager.IsButtonPressed(Buttons.Start),
        GameAction.CycleCan => InputManager.IsButtonPressed(Buttons.RightShoulder),
        GameAction.Ingredient1 => InputManager.IsButtonPressed(Buttons.DPadLeft),
        GameAction.Ingredient2 => InputManager.IsButtonPressed(Buttons.DPadRight),
        _ => false
    };

    public static string GetControlLabel(GameAction action)
    {
        if (InputManager.IsGamepadActive)
        {
            return action switch
            {
                GameAction.Sprint => "LT",
                GameAction.Interact => "X",
                GameAction.Sell => "Y / RT",
                GameAction.Phone => "Menu",
                GameAction.CycleCan => "RB",
                GameAction.Ingredient1 => "D-Left",
                GameAction.Ingredient2 => "D-Right",
                _ => GetKeyName(GetKey(action))
            };
        }
        return GetKeyName(GetKey(action));
    }

    public static void Rebind(GameAction action, Keys newKey)
    {
        if (newKey == Keys.None || newKey == Keys.Escape || newKey == Keys.F11)
            return;

        Keys previousKey = GetKey(action);

        foreach (var kvp in _bindings)
        {
            if (kvp.Key != action && kvp.Value == newKey)
            {
                _bindings[kvp.Key] = previousKey;
                break;
            }
        }

        _bindings[action] = newKey;
        SaveToDisk();
    }

    public static void ResetToDefaults()
    {
        _bindings.Clear();
        foreach (var kvp in _defaults)
            _bindings[kvp.Key] = kvp.Value;

        SaveToDisk();
    }

    public static void LoadFromSave(Dictionary<string, Keys> saved)
    {
        _bindings.Clear();
        foreach (var kvp in _defaults)
            _bindings[kvp.Key] = kvp.Value;

        if (saved == null) return;

        foreach (var kvp in saved)
        {
            if (Enum.TryParse(kvp.Key, out GameAction action) && kvp.Value != Keys.None)
                _bindings[action] = kvp.Value;
        }
    }

    public static void SaveToDisk()
    {
        var dict = new Dictionary<string, Keys>();
        foreach (var kvp in _bindings)
            dict[kvp.Key.ToString()] = kvp.Value;

        SaveManager.Data.Keybinds = dict;
        SaveManager.Save(SaveManager.Data);
    }

    public static string GetActionLabel(GameAction action) => action switch
    {
        GameAction.MoveForward => "Move Forward",
        GameAction.MoveBackward => "Move Backward",
        GameAction.MoveLeft => "Move Left",
        GameAction.MoveRight => "Move Right",
        GameAction.Sprint => "Sprint",
        GameAction.Interact => "Interact / Brew",
        GameAction.Sell => "Sell Soda",
        GameAction.Phone => "Toggle Phone",
        GameAction.CycleCan => "Cycle Can",
        GameAction.Ingredient1 => "Ingredient 1",
        GameAction.Ingredient2 => "Ingredient 2",
        GameAction.CameraLeft => "Camera Left",
        GameAction.CameraRight => "Camera Right",
        GameAction.CameraUp => "Camera Up",
        GameAction.CameraDown => "Camera Down",
        _ => action.ToString()
    };

    public static string GetKeyName(Keys key) => key switch
    {
        Keys.D0 => "0",
        Keys.D1 => "1",
        Keys.D2 => "2",
        Keys.D3 => "3",
        Keys.D4 => "4",
        Keys.D5 => "5",
        Keys.D6 => "6",
        Keys.D7 => "7",
        Keys.D8 => "8",
        Keys.D9 => "9",
        Keys.LeftShift => "L-SHIFT",
        Keys.RightShift => "R-SHIFT",
        Keys.LeftControl => "L-CTRL",
        Keys.RightControl => "R-CTRL",
        Keys.LeftAlt => "L-ALT",
        Keys.RightAlt => "R-ALT",
        Keys.OemPeriod => ".",
        Keys.OemComma => ",",
        Keys.OemMinus => "-",
        Keys.OemPlus => "=",
        _ => key.ToString().ToUpper()
    };
}
