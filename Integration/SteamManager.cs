using System;
using System.Collections.Generic;
using System.Text;
#if USE_STEAMWORKS
using Steamworks;
using Steamworks.Data;
#endif

namespace FizzAndFelony.Integration;

public static class SteamManager
{
    public const uint AppId = 480;

    public static bool Initialized { get; private set; }
    public static bool IsRunningOnSteamDeck { get; private set; }
    public static string PlayerName { get; private set; } = "Local Player";
    private static readonly HashSet<string> _localUnlocked = new();

    public static void Initialize()
    {
#if USE_STEAMWORKS
        try
        {
            SteamClient.Init(AppId, asyncCallbacks: false);
            Initialized = SteamClient.IsValid;
            if (Initialized)
            {
                SteamUserStats.RequestCurrentStats();
                PlayerName = SteamClient.Name;
                IsRunningOnSteamDeck = SteamUtils.IsRunningOnSteamDeck;
            }
            if (Initialized)
            {
                PlayerName = SteamClient.Name;
                IsRunningOnSteamDeck = SteamUtils.IsRunningOnSteamDeck;
                Console.WriteLine($"[SteamManager] Initialized for {PlayerName} (AppID {AppId}, SteamDeck: {IsRunningOnSteamDeck}).");
            }
        }
        catch (Exception ex)
        {
            Initialized = false;
            IsRunningOnSteamDeck = false;
            Console.WriteLine($"[SteamManager] Steam client not running ({ex.Message}); running in offline mode.");
        }
#else
        Initialized = false;
        IsRunningOnSteamDeck = false;
        Console.WriteLine("[SteamManager] Running in local dev mode (add Facepunch DLLs to Libs/ to enable Steam).");
#endif
    }

    public static void Update()
    {
#if USE_STEAMWORKS
        if (!Initialized) return;
        SteamClient.RunCallbacks();
#endif
    }

    public static void Shutdown()
    {
#if USE_STEAMWORKS
        if (!Initialized) return;
        SteamClient.Shutdown();
        Initialized = false;
#endif
    }

    public static void UnlockAchievement(string achievementId)
    {
        if (string.IsNullOrWhiteSpace(achievementId)) return;

        if (_localUnlocked.Add(achievementId))
            Console.WriteLine($"[SteamManager] Achievement Triggered: {achievementId}");

#if USE_STEAMWORKS
        if (!Initialized) return;

        var ach = new Achievement(achievementId);
        if (!ach.State)
        {
            ach.Trigger();
            SteamUserStats.StoreStats();
        }
#endif
    }

    public static bool IsAchievementUnlocked(string achievementId)
    {
        if (string.IsNullOrWhiteSpace(achievementId)) return false;

#if USE_STEAMWORKS
        if (Initialized)
            return new Achievement(achievementId).State;
#endif
        return _localUnlocked.Contains(achievementId);
    }

    public static void ResetAllAchievements()
    {
        _localUnlocked.Clear();
#if USE_STEAMWORKS
        if (!Initialized) return;
        SteamUserStats.ResetAll(includeAchievements: true);
        SteamUserStats.StoreStats();
#endif
    }

    public static bool WriteCloudFile(string fileName, string content)
    {
#if USE_STEAMWORKS
        if (!Initialized || !SteamRemoteStorage.IsCloudEnabled || !SteamRemoteStorage.IsCloudEnabledForApp)
            return false;

        if (string.IsNullOrWhiteSpace(fileName) || content == null)
            return false;

        byte[] data = Encoding.UTF8.GetBytes(content);
        return SteamRemoteStorage.FileWrite(fileName, data);
#else
        return false;
#endif
    }

    public static bool TryReadCloudFile(string fileName, out string content)
    {
        content = null;
#if USE_STEAMWORKS
        if (!Initialized || !SteamRemoteStorage.IsCloudEnabled || !SteamRemoteStorage.IsCloudEnabledForApp)
            return false;

        if (string.IsNullOrWhiteSpace(fileName) || !SteamRemoteStorage.FileExists(fileName))
            return false;

        byte[] buffer = SteamRemoteStorage.FileRead(fileName);
        if (buffer == null || buffer.Length == 0)
            return false;

        content = Encoding.UTF8.GetString(buffer);
        return true;
#else
        return false;
#endif
    }
}
