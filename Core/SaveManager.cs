using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework.Input;
using FizzAndFelony.Integration;

namespace FizzAndFelony.Core;

public class SaveData
{
    public int HighScore { get; set; } = 0;

    public float MasterVolume { get; set; } = 1.0f;
    public float GameVolume { get; set; } = 1.0f;
    public float MusicVolume { get; set; } = 1.0f;

    public float MouseSensitivity { get; set; } = 1.0f;
    public bool VSync { get; set; } = false;
    public int TargetFps { get; set; } = 0;
    public DisplayModeOption DisplayMode { get; set; } = DisplayModeOption.Windowed;
    public int ResolutionIndex { get; set; } = 1;

    public Dictionary<string, Keys> Keybinds { get; set; } = new();
}

public static class SaveManager
{
    private const string CloudFileName = "savegame.json";

    private static readonly string SaveDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "FizzAndFelony"
    );

    private static readonly string SaveFilePath = Path.Combine(SaveDirectory, CloudFileName);
    private static SaveData _cachedData;

    public static SaveData Data => _cachedData ??= Load();

    public static void Save(SaveData data)
    {
        _cachedData = data;
        Directory.CreateDirectory(SaveDirectory);
        string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });

        File.WriteAllText(SaveFilePath, json);
        SteamManager.WriteCloudFile(CloudFileName, json);
    }

    public static SaveData Load()
    {
        if (SteamManager.TryReadCloudFile(CloudFileName, out string cloudJson))
        {
            _cachedData = JsonSerializer.Deserialize<SaveData>(cloudJson) ?? new SaveData();
            Directory.CreateDirectory(SaveDirectory);
            File.WriteAllText(SaveFilePath, cloudJson);
            return _cachedData;
        }

        if (!File.Exists(SaveFilePath))
        {
            _cachedData = new SaveData();
            return _cachedData;
        }

        string json = File.ReadAllText(SaveFilePath);
        _cachedData = JsonSerializer.Deserialize<SaveData>(json) ?? new SaveData();
        return _cachedData;
    }
}
