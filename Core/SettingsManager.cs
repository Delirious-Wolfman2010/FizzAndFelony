using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;

namespace FizzAndFelony.Core;

public enum DisplayModeOption
{
    Windowed,
    WindowedFullscreen,
    ExclusiveFullscreen
}

public static class SettingsManager
{
    public static float MasterVolume { get; set; } = 1.0f;
    public static float GameVolume { get; set; } = 1.0f;
    public static float MusicVolume { get; set; } = 1.0f;

    public static float EffectiveGameVolume => MathHelper.Clamp(MasterVolume * GameVolume, 0f, 1f);
    public static float EffectiveMusicVolume => MathHelper.Clamp(MasterVolume * MusicVolume, 0f, 1f);

    public static float MouseSensitivity { get; set; } = 1.0f;
    public static bool VSync { get; set; } = false;
    public static int TargetFps { get; set; } = 0;
    public static DisplayModeOption DisplayMode { get; set; } = DisplayModeOption.Windowed;
    public static int ResolutionIndex { get; set; } = 1;

    private static DisplayModeOption? _lastAppliedMode;
    private static Point? _lastAppliedBackBuffer;
    private static bool? _lastAppliedVSync;

    public static readonly Point[] ExclusiveResolutions =
    {
        new(1280, 720),
        new(1280, 800),
        new(1440, 900),
        new(1728, 1117),
        new(1920, 1080),
        new(1920, 1200),
        new(2560, 1440),
        new(2560, 1600),
        new(3440, 1440),
        new(3840, 2160)
    };

    public static string CurrentResolutionLabel =>
        $"{ExclusiveResolutions[ResolutionIndex].X}x{ExclusiveResolutions[ResolutionIndex].Y}";

    public static string TargetFpsLabel =>
        TargetFps <= 0 ? "Unlimited" : $"{TargetFps} FPS";

    public static string DisplayModeLabel => DisplayMode switch
    {
        DisplayModeOption.Windowed => "Windowed",
        DisplayModeOption.WindowedFullscreen => "Windowed Fullscreen",
        DisplayModeOption.ExclusiveFullscreen => "Exclusive Fullscreen",
        _ => "Windowed"
    };

    public static void ApplyAudio()
    {
        SoundEffect.MasterVolume = MathHelper.Clamp(MasterVolume, 0f, 1f);
    }

    public static void LoadFromSave()
    {
        SaveData data = SaveManager.Load();
        MasterVolume = MathHelper.Clamp(data.MasterVolume, 0f, 1f);
        GameVolume = MathHelper.Clamp(data.GameVolume, 0f, 1f);
        MusicVolume = MathHelper.Clamp(data.MusicVolume, 0f, 1f);
        MouseSensitivity = MathHelper.Clamp(data.MouseSensitivity, 0.10f, 2.00f);
        VSync = data.VSync;
        TargetFps = data.TargetFps;
        DisplayMode = data.DisplayMode;
        ResolutionIndex = Math.Clamp(data.ResolutionIndex, 0, ExclusiveResolutions.Length - 1);
        KeybindManager.LoadFromSave(data.Keybinds);
        ApplyAudio();
    }

    public static void SaveToDisk()
    {
        SaveData data = SaveManager.Data;
        data.MasterVolume = MasterVolume;
        data.GameVolume = GameVolume;
        data.MusicVolume = MusicVolume;
        data.MouseSensitivity = MouseSensitivity;
        data.VSync = VSync;
        data.TargetFps = TargetFps;
        data.DisplayMode = DisplayMode;
        data.ResolutionIndex = ResolutionIndex;
        SaveManager.Save(data);
    }

    public static void ApplyGraphics(Game game, GraphicsDeviceManager graphics)
    {
        if (TargetFps <= 0)
        {
            game.IsFixedTimeStep = false;
        }
        else
        {
            game.IsFixedTimeStep = true;
            game.TargetElapsedTime = TimeSpan.FromSeconds(1.0 / TargetFps);
        }

        bool isMac = OperatingSystem.IsMacOS();
        int maxW = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Width;
        int maxH = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Height;

        Point targetSize;
        bool targetFullscreen;
        bool targetHardwareSwitch;
        float renderScale = 1.0f;

        switch (DisplayMode)
        {
            case DisplayModeOption.WindowedFullscreen:
                targetFullscreen = true;
                targetHardwareSwitch = false;
                targetSize = new Point(maxW, maxH);
                renderScale = 1.0f;
                break;

            case DisplayModeOption.ExclusiveFullscreen:
                Point requested = ExclusiveResolutions[ResolutionIndex];
                targetFullscreen = true;
                targetHardwareSwitch = !isMac;
                targetSize = isMac ? new Point(maxW, maxH) : requested;
                renderScale = isMac
                    ? MathHelper.Clamp((float)requested.Y / maxH, 0.5f, 1.5f)
                    : 1.0f;
                break;

            default:
                targetFullscreen = false;
                targetHardwareSwitch = false;
                targetSize = new Point(1280, 800);
                renderScale = 1.0f;
                break;
        }

        ScreenManager.SetRenderScale(renderScale);

        bool needsApply = _lastAppliedMode != DisplayMode ||
                          _lastAppliedBackBuffer != targetSize ||
                          _lastAppliedVSync != VSync;

        if (needsApply)
        {
            graphics.SynchronizeWithVerticalRetrace = VSync;
            graphics.HardwareModeSwitch = targetHardwareSwitch;
            graphics.IsFullScreen = targetFullscreen;
            graphics.PreferredBackBufferWidth = targetSize.X;
            graphics.PreferredBackBufferHeight = targetSize.Y;

            graphics.ApplyChanges();

            _lastAppliedMode = DisplayMode;
            _lastAppliedBackBuffer = targetSize;
            _lastAppliedVSync = VSync;
        }

        ScreenManager.CalculateDestinationRect();
        SaveToDisk();
    }

    public static void ToggleQuickFullscreen(Game game, GraphicsDeviceManager graphics)
    {
        DisplayMode = DisplayMode == DisplayModeOption.Windowed
            ? DisplayModeOption.WindowedFullscreen
            : DisplayModeOption.Windowed;

        ApplyGraphics(game, graphics);
    }
}
