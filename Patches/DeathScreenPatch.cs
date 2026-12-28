using EFT;
using HarmonyLib;
using SPT.Reflection.Patching;
using System.Reflection;

namespace DeathInsult.ExamplePatches
{
    internal class DeathScreenPatch : ModulePatch // all patches must inherit ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player), nameof(Player.OnGameSessionEnd));
        }

        [PatchPrefix]
        static bool Prefix(ExitStatus exitStatus, float pastTime, string locationId, string exitName)
        {
            DeathScreenPlugin.LogSource.LogInfo($"Raid finished {exitStatus}");
            if (exitStatus == ExitStatus.Killed ||
                exitStatus == ExitStatus.Left ||
                exitStatus == ExitStatus.MissingInAction)
            {
                DeathScreenPlugin.LogSource.LogDebug("You have died bro, not cool");
                DeathScreenPlugin.Play();
                DeathScreenPlugin.LogSource.LogDebug("end video");
            }
            else
            {
                DeathScreenPlugin.LogSource.LogDebug("You have not died bro, cool");
            }
            return true;
        }

        [PatchPostfix]
        static void Postfix()
        {
            DeathScreenPlugin.LogSource.LogError("Exit screen");
        }
    }
}
