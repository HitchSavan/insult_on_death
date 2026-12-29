using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using System.Reflection;

namespace DeathInsult.Patches
{
    internal class DeathScreenPatch : ModulePatch // all patches must inherit ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Player), nameof(Player.OnGameSessionEnd));
        }

        [PatchPrefix]
        static bool Prefix(ExitStatus exitStatus, Player __instance)
        {
            DeathScreenPlugin.LogSource.LogInfo($"Raid finished {exitStatus}");
            if (exitStatus == ExitStatus.Killed ||
                exitStatus == ExitStatus.Left ||
                exitStatus == ExitStatus.MissingInAction)
            {
                DeathScreenPlugin.LogSource.LogDebug("You have died bro, not cool");
                __instance.gameObject.AddComponent<DeathInsultComponent>();
            }
            else
            {
                DeathScreenPlugin.LogSource.LogDebug("You have not died bro, cool");
            }
            return true;
        }
    }
}
