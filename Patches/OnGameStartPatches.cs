using System.Reflection;
using EFT;
using HarmonyLib;
using MOAR.Components;
using SPTushonka.Reflection.Patching;

namespace MOAR.Patches;

public class OnGameStartedPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(GameWorld), nameof(GameWorld.OnGameStarted));
    }

    [PatchPrefix]
    private static void PatchPrefix(GameWorld __instance)
    {
        if (__instance.GetComponent<BotZoneRenderer>() == null)
        {
            __instance.gameObject.AddComponent<BotZoneRenderer>();
        }
    }
}
