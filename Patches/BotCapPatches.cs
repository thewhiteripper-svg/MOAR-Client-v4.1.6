using System;
using System.Reflection;
using Comfort.Common;
using EFT;
using HarmonyLib;
using JsonType;
using SPTushonka.Reflection.Patching;

namespace MOAR.Patches
{
    internal static class BotCapState
    {
        public static int AppliedMaxBotCap { get; set; }
        public static string RaidLocationId { get; set; } = "";
    }

    public class RaidBotCapCapturePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(LocalGame), nameof(LocalGame.Create));
        }

        [PatchPrefix]
        private static void PatchPrefix(LocationSettings.Location location)
        {
            if (location == null)
                return;

            BotCapState.RaidLocationId = location.Id ?? "";
            BotCapState.AppliedMaxBotCap = location.BotMax;

            Plugin.LogSource?.LogInfo(
                $"MOAR: raid location {BotCapState.RaidLocationId} has BotMax={location.BotMax}, "
                    + $"MaxBotPerZone={location.MaxBotPerZone}"
            );
        }
    }

    public class BotCapSetSettingsPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(BotsController), nameof(BotsController.SetSettings));
        }

        [PatchPrefix]
        private static void PatchPrefix(ref int maxCount)
        {
            try
            {
                var cap = BotCapState.AppliedMaxBotCap;
                if (cap <= 0)
                    return;

                var original = maxCount;
                maxCount = cap;

                Plugin.LogSource?.LogInfo(
                    $"MOAR: applying saved BotMax {cap} as the live bot cap on "
                        + $"{BotCapState.RaidLocationId} (game default was {original})"
                );
            }
            catch (Exception ex)
            {
                Plugin.LogSource?.LogWarning(
                    $"MOAR: failed to set the live bot cap in SetSettings: {ex.Message}"
                );
            }
        }
    }

    public class BotCapStartPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GameWorld), nameof(GameWorld.OnGameStarted));
        }

        [PatchPostfix]
        private static void PatchPostfix()
        {
            try
            {
                var cap = BotCapState.AppliedMaxBotCap;
                if (cap <= 0)
                    return;

                var controller = Singleton<IBotGame>.Instance?.BotsController;
                if (controller == null)
                    return;

                var spawner = controller.BotSpawner;
                if (spawner != null && spawner.MaxBots != cap)
                {
                    spawner.SetMaxBots(cap);
                }

                if (controller._maxCount != cap)
                {
                    controller._maxCount = cap;
                }

                Plugin.LogSource?.LogInfo(
                    $"MOAR: live bot cap active: saved BotMax={cap}, controller={controller._maxCount}, "
                        + $"spawner={spawner?.MaxBots}"
                );
            }
            catch (Exception ex)
            {
                Plugin.LogSource?.LogWarning(
                    $"MOAR: failed to verify the live bot cap at raid start: {ex.Message}"
                );
            }
        }
    }
}
