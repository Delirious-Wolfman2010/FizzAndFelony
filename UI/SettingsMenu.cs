using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using FizzAndFelony.Core;
using FizzAndFelony.Scenes;

namespace FizzAndFelony.UI;

public class SettingsMenu
{
    public bool IsOpen { get; set; }
    private readonly bool _showQuitToTitle;
    private bool _inKeybindsTab;
    private GameAction? _listeningAction;

    private readonly Rectangle _panelRect = new(60, 50, 1160, 700);
    private readonly Rectangle _masterVolRect = new(700, 130, 460, 24);
    private readonly Rectangle _gameVolRect = new(700, 190, 460, 24);
    private readonly Rectangle _musicVolRect = new(700, 250, 460, 24);
    private readonly Rectangle _sensSliderRect = new(700, 310, 460, 24);
    private readonly Rectangle _fpsSliderRect = new(700, 370, 460, 24);
    private readonly Rectangle _vsyncBtnRect = new(700, 425, 460, 36);
    private readonly Rectangle _modeBtnRect = new(700, 480, 460, 36);
    private readonly Rectangle _resSliderRect = new(700, 545, 460, 24);

    private readonly Rectangle _keybindsBtnRect;
    private readonly Rectangle _closeBtnRect;
    private readonly Rectangle _quitBtnRect = new(765, 675, 250, 46);
    private readonly Rectangle _kbBackBtnRect = new(345, 675, 250, 46);
    private readonly Rectangle _kbResetBtnRect = new(665, 675, 270, 46);

    private bool _draggingMaster, _draggingGame, _draggingMusic;
    private bool _draggingSens, _draggingFps, _draggingRes;

    private static readonly GameAction[] AllActions = (GameAction[])Enum.GetValues(typeof(GameAction));

    public SettingsMenu(bool showQuitToTitle = false)
    {
        _showQuitToTitle = showQuitToTitle;
        if (showQuitToTitle)
        {
            _closeBtnRect = new Rectangle(225, 675, 230, 46);
            _keybindsBtnRect = new Rectangle(495, 675, 230, 46);
        }
        else
        {
            _closeBtnRect = new Rectangle(365, 675, 250, 46);
            _keybindsBtnRect = new Rectangle(665, 675, 250, 46);
        }
    }

    public void Update()
    {
        if (!IsOpen) return;

        if (_inKeybindsTab)
        {
            UpdateKeybindsTab();
            return;
        }

        if (InputManager.IsKeyPressed(Keys.Escape))
        {
            SettingsManager.SaveToDisk();
            IsOpen = false;
            return;
        }

        Point mouse = InputManager.VirtualMousePosition;
        bool leftDown = Mouse.GetState().LeftButton == ButtonState.Pressed;
        bool leftPressed = InputManager.IsLeftMousePressed();

        if (!leftDown)
        {
            if (_draggingMaster || _draggingGame || _draggingMusic || _draggingSens)
                SettingsManager.SaveToDisk();

            _draggingMaster = _draggingGame = _draggingMusic = false;
            _draggingSens = _draggingFps = _draggingRes = false;
        }

        if (leftPressed)
        {
            if (_masterVolRect.Contains(mouse)) _draggingMaster = true;
            else if (_gameVolRect.Contains(mouse)) _draggingGame = true;
            else if (_musicVolRect.Contains(mouse)) _draggingMusic = true;
            else if (_sensSliderRect.Contains(mouse)) _draggingSens = true;
            else if (_fpsSliderRect.Contains(mouse)) _draggingFps = true;
            else if (_resSliderRect.Contains(mouse) && SettingsManager.DisplayMode == DisplayModeOption.ExclusiveFullscreen)
                _draggingRes = true;
            else if (_vsyncBtnRect.Contains(mouse))
            {
                SettingsManager.VSync = !SettingsManager.VSync;
                Game1.ApplySettings();
            }
            else if (_modeBtnRect.Contains(mouse))
            {
                SettingsManager.DisplayMode = (DisplayModeOption)(((int)SettingsManager.DisplayMode + 1) % 3);
                Game1.ApplySettings();
            }
            else if (_keybindsBtnRect.Contains(mouse))
            {
                _inKeybindsTab = true;
                _listeningAction = null;
            }
            else if (_closeBtnRect.Contains(mouse))
            {
                SettingsManager.SaveToDisk();
                IsOpen = false;
            }
            else if (_showQuitToTitle && _quitBtnRect.Contains(mouse))
            {
                SettingsManager.SaveToDisk();
                IsOpen = false;
                Game1.ChangeScene(new TitleScene());
            }
        }

        UpdateSliders(mouse.X);
    }
    private void UpdateSliders(int mouseX)
    {
        if (_draggingMaster)
        {
            SettingsManager.MasterVolume = ReadSlider01(mouseX, _masterVolRect);
            SettingsManager.ApplyAudio();
        }
        if (_draggingGame)
            SettingsManager.GameVolume = ReadSlider01(mouseX, _gameVolRect);
        if (_draggingMusic)
            SettingsManager.MusicVolume = ReadSlider01(mouseX, _musicVolRect);

        if (_draggingSens)
        {
            float t = MathHelper.Clamp((mouseX - _sensSliderRect.X) / (float)_sensSliderRect.Width, 0f, 1f);
            float raw = MathHelper.Lerp(0.10f, 2.00f, t);
            SettingsManager.MouseSensitivity = MathF.Round(raw * 20f) / 20f;
        }

        if (_draggingFps)
        {
            float t = MathHelper.Clamp((mouseX - _fpsSliderRect.X) / (float)_fpsSliderRect.Width, 0f, 1f);
            int step = (int)MathF.Round(t * 23f);
            SettingsManager.TargetFps = step >= 23 ? 0 : 10 + step * 5;
            Game1.ApplySettings();
        }

        if (_draggingRes)
        {
            float t = MathHelper.Clamp((mouseX - _resSliderRect.X) / (float)_resSliderRect.Width, 0f, 1f);
            int maxIdx = SettingsManager.ExclusiveResolutions.Length - 1;
            int newIdx = (int)MathF.Round(t * maxIdx);
            if (newIdx != SettingsManager.ResolutionIndex)
            {
                SettingsManager.ResolutionIndex = newIdx;
                Game1.ApplySettings();
            }
        }
    }

    private void UpdateKeybindsTab()
    {
        if (_listeningAction.HasValue)
        {
            if (InputManager.IsKeyPressed(Keys.Escape))
            {
                _listeningAction = null;
                return;
            }

            Keys pressed = InputManager.GetNewlyPressedKey();
            if (pressed != Keys.None)
            {
                KeybindManager.Rebind(_listeningAction.Value, pressed);
                _listeningAction = null;
            }
            return;
        }

        if (InputManager.IsKeyPressed(Keys.Escape))
        {
            _inKeybindsTab = false;
            return;
        }

        if (!InputManager.IsLeftMousePressed()) return;
        Point mouse = InputManager.VirtualMousePosition;

        if (_kbBackBtnRect.Contains(mouse))
        {
            _inKeybindsTab = false;
            return;
        }

        if (_kbResetBtnRect.Contains(mouse))
        {
            KeybindManager.ResetToDefaults();
            return;
        }

        for (int i = 0; i < AllActions.Length; i++)
        {
            if (GetKeybindButtonRect(i).Contains(mouse))
            {
                _listeningAction = AllActions[i];
                return;
            }
        }
    }

    private static Rectangle GetKeybindButtonRect(int index)
    {
        int col = index / 8;
        int row = index % 8;
        int btnX = col == 0 ? 430 : 995;
        int y = 128 + row * 64;
        return new Rectangle(btnX, y, 185, 42);
    }

    private static float ReadSlider01(int mouseX, Rectangle rect)
    {
        float t = MathHelper.Clamp((mouseX - rect.X) / (float)rect.Width, 0f, 1f);
        return MathF.Round(t * 20f) / 20f;
    }

    public void Draw(SpriteBatch sb, Texture2D pixel)
    {
        if (!IsOpen) return;

        sb.Draw(pixel, new Rectangle(0, 0, 1280, 800), Color.Black * 0.78f);
        sb.Draw(pixel, _panelRect, new Color(28, 32, 44));
        DrawBorder(sb, pixel, _panelRect, 2, Color.Gold);

        if (_inKeybindsTab)
        {
            DrawKeybindsTab(sb, pixel);
            return;
        }

        FontManager.DrawText(sb, "SETTINGS", new Vector2(_panelRect.X + 36, _panelRect.Y + 26), 20, Color.Gold);
        int labelX = _panelRect.X + 36;

        int masterPct = (int)MathF.Round(SettingsManager.MasterVolume * 100f);
        FontManager.DrawText(sb, $"Master Volume: {masterPct}%", new Vector2(labelX, 132), 14, Color.White);
        DrawSlider(sb, pixel, _masterVolRect, SettingsManager.MasterVolume, true);

        int gamePct = (int)MathF.Round(SettingsManager.GameVolume * 100f);
        FontManager.DrawText(sb, $"Game Volume: {gamePct}%", new Vector2(labelX, 192), 14, Color.White);
        DrawSlider(sb, pixel, _gameVolRect, SettingsManager.GameVolume, true);

        int musicPct = (int)MathF.Round(SettingsManager.MusicVolume * 100f);
        FontManager.DrawText(sb, $"Music Volume: {musicPct}%", new Vector2(labelX, 252), 14, Color.White);
        DrawSlider(sb, pixel, _musicVolRect, SettingsManager.MusicVolume, true);

        int sensPct = (int)MathF.Round(SettingsManager.MouseSensitivity * 100f);
        FontManager.DrawText(sb, $"Mouse Sensitivity: {sensPct}%", new Vector2(labelX, 312), 14, Color.White);
        DrawSlider(sb, pixel, _sensSliderRect, (SettingsManager.MouseSensitivity - 0.10f) / 1.90f, true);

        FontManager.DrawText(sb, $"FPS Limit: {SettingsManager.TargetFpsLabel}", new Vector2(labelX, 372), 14, Color.White);
        float fpsNorm = SettingsManager.TargetFps <= 0 ? 1f : (SettingsManager.TargetFps - 10f) / 115f;
        DrawSlider(sb, pixel, _fpsSliderRect, fpsNorm, true);

        FontManager.DrawText(sb, "VSync:", new Vector2(labelX, 433), 14, Color.White);
        DrawButton(sb, pixel, _vsyncBtnRect, SettingsManager.VSync ? "ON" : "OFF", SettingsManager.VSync ? Color.LimeGreen : Color.LightGray);

        FontManager.DrawText(sb, "Display Mode:", new Vector2(labelX, 488), 14, Color.White);
        DrawButton(sb, pixel, _modeBtnRect, SettingsManager.DisplayModeLabel, Color.White);

        bool isExclusive = SettingsManager.DisplayMode == DisplayModeOption.ExclusiveFullscreen;
        FontManager.DrawText(sb, $"Fullscreen Res: {SettingsManager.CurrentResolutionLabel}", new Vector2(labelX, 547), 14, isExclusive ? Color.White : Color.Gray);
        DrawSlider(sb, pixel, _resSliderRect, SettingsManager.ResolutionIndex / (float)(SettingsManager.ExclusiveResolutions.Length - 1), isExclusive);

        if (!isExclusive)
            FontManager.DrawText(sb, "(Exclusive Fullscreen only)", new Vector2(_resSliderRect.X, 578), 10, Color.Gray);

        DrawButton(sb, pixel, _closeBtnRect, "DONE [ESC]", Color.Gold);
        DrawButton(sb, pixel, _keybindsBtnRect, "KEYBINDS", Color.Cyan);
        if (_showQuitToTitle)
            DrawButton(sb, pixel, _quitBtnRect, "QUIT TO TITLE", Color.Crimson);
    }

    private void DrawKeybindsTab(SpriteBatch sb, Texture2D pixel)
    {
        FontManager.DrawText(sb, "KEYBINDS (CLICK TO REBIND)", new Vector2(_panelRect.X + 36, _panelRect.Y + 26), 18, Color.Gold);

        for (int i = 0; i < AllActions.Length; i++)
        {
            GameAction action = AllActions[i];
            int col = i / 8;
            int row = i % 8;
            int labelX = col == 0 ? 96 : 655;
            int y = 138 + row * 64;

            FontManager.DrawText(sb, KeybindManager.GetActionLabel(action), new Vector2(labelX, y), 12, Color.White);

            Rectangle btnRect = GetKeybindButtonRect(i);
            bool isListening = _listeningAction == action;
            string keyLabel = isListening ? "PRESS KEY..." : KeybindManager.GetKeyName(KeybindManager.GetKey(action));
            DrawButton(sb, pixel, btnRect, keyLabel, isListening ? Color.Gold : Color.LimeGreen);
        }

        DrawButton(sb, pixel, _kbBackBtnRect, "BACK [ESC]", Color.Gold);
        DrawButton(sb, pixel, _kbResetBtnRect, "RESET DEFAULTS", Color.Orange);
    }

    private static void DrawSlider(SpriteBatch sb, Texture2D pixel, Rectangle rect, float normalized, bool enabled)
    {
        sb.Draw(pixel, rect, enabled ? new Color(55, 62, 80) : new Color(40, 44, 54));
        int fillW = (int)(rect.Width * MathHelper.Clamp(normalized, 0f, 1f));
        sb.Draw(pixel, new Rectangle(rect.X, rect.Y, fillW, rect.Height), enabled ? Color.Gold : Color.DimGray);
        sb.Draw(pixel, new Rectangle(rect.X + fillW - 6, rect.Y - 3, 12, rect.Height + 6), enabled ? Color.White : Color.Gray);
    }

    private static void DrawButton(SpriteBatch sb, Texture2D pixel, Rectangle rect, string text, Color textColor)
    {
        bool hover = rect.Contains(InputManager.VirtualMousePosition);
        sb.Draw(pixel, rect, hover ? new Color(68, 76, 98) : new Color(48, 54, 70));
        DrawBorder(sb, pixel, rect, 1, hover ? Color.Gold : Color.Gray);
        FontManager.DrawText(sb, text, new Vector2(rect.X + 12, rect.Y + 11), 12, textColor);
    }

    private static void DrawBorder(SpriteBatch sb, Texture2D pixel, Rectangle r, int t, Color c)
    {
        sb.Draw(pixel, new Rectangle(r.X, r.Y, r.Width, t), c);
        sb.Draw(pixel, new Rectangle(r.X, r.Bottom - t, r.Width, t), c);
        sb.Draw(pixel, new Rectangle(r.X, r.Y, t, r.Height), c);
        sb.Draw(pixel, new Rectangle(r.Right - t, r.Y, t, r.Height), c);
    }
}
