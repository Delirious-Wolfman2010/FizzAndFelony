using System;
using System.IO;
using FizzAndFelony.Integration;
#if USE_STEAMWORKS
using Steamworks;
#endif

#if USE_STEAMWORKS
string appIdPath = Path.Combine(AppContext.BaseDirectory, "steam_appid.txt");
if (!File.Exists(appIdPath) && SteamClient.RestartAppIfNecessary(SteamManager.AppId))
{
    return;
}
#endif

using var game = new FizzAndFelony.Game1();
game.Run();
