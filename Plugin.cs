using BepInEx;
using BepInEx.Unity.IL2CPP;
using BepInEx.Logging;
using System.IO;
using BepInEx.Configuration;
using System.Reflection;


namespace DeathInsult
{
    [BepInPlugin("com.hitchsavan.deathinsult", "DeathInsult", "1.1.0")]
    [BepInDependency("com.sptushonka.core")]
    public class DeathScreenPlugin : BasePlugin
    {
        public static ManualLogSource LogSource;
        public static ConfigEntry<bool> configIsEnabled;
        public static ConfigEntry<float> configFadeInDuration;
        public static string ModDirectory { get; private set; }

        public override void Load()
        {
            configIsEnabled = Config.Bind("General",
                                          "Is active",
                                          true,
                                          "Enables this mod");
            configFadeInDuration = Config.Bind("General",
                                          "Fadein duration",
                                          2f,
                                          "Fadein duration in seconds");

            LogSource = Log;
            LogSource.LogInfo("plugin loaded!");
            ModDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

            new Patches.DeathScreenPatch().Enable();

            LogSource.LogInfo("mod loaded");
        }
    }
}