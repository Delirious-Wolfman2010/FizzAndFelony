namespace YourProjectName.Integration;

public static class SteamManager
{
    public static bool Initialized { get; private set; } = false;

    public static void Initialize()
    {
        // Later: Initialize SteamAPI.Init() here
        Initialized = false;
    }

    public static void Update()
    {
        if (!Initialized) return;
        // Later: SteamAPI.RunCallbacks()
    }

    public static void Shutdown()
    {
        if (!Initialized) return;
        // Later: SteamAPI.Shutdown()
    }
}
