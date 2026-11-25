using System;
using System.IO;
using System.Text.Json;

namespace YourProjectName.Core;

public class SaveData
{
    public int HighScore { get; set; } = 0;
    public float MasterVolume { get; set; } = 1.0f;
}

public static class SaveManager
{
    private static readonly string SaveDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "YourProjectName"
    );

    private static readonly string SaveFilePath = Path.Combine(SaveDirectory, "savegame.json");

    public static void Save(SaveData data)
    {
        Directory.CreateDirectory(SaveDirectory);
        string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(SaveFilePath, json);
    }

    public static SaveData Load()
    {
        if (!File.Exists(SaveFilePath))
            return new SaveData();

        string json = File.ReadAllText(SaveFilePath);
        return JsonSerializer.Deserialize<SaveData>(json) ?? new SaveData();
    }
}
