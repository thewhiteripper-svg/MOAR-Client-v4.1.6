using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using EFT;
using EFT.Game.Spawning;
using EFT.UI.Matchmaker;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MOAR.Helpers;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace MOAR.Patches
{
    internal class NoTeleportPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(BotMover),
                nameof(BotMover.GoToPoint),
                new[]
                {
                    typeof(Vector3),
                    typeof(bool),
                    typeof(float),
                    typeof(bool),
                    typeof(bool),
                    typeof(bool),
                    typeof(bool),
                }
            );
        }

        [PatchPrefix]
        public static void PatchPrefix(ref bool mustHaveWay)
        {
            mustHaveWay = false;
        }
    }

    // MatchMakerAcceptScreen: refresh the backend's level settings when the
    // matchmaker screen opens (4.1 patched MatchMakerAcceptScreen.Add; 5.0 has
    // no such method on the screen - Show(IEftSession, RaidSettings, RaidSettings)
    // is the screen's entry point now).
    public class RefreshLocation : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(MatchMakerAcceptScreen),
                nameof(MatchMakerAcceptScreen.Show),
                new[] { typeof(IEftSession), typeof(RaidSettings), typeof(RaidSettings) }
            );
        }

        [PatchPrefix]
        public static bool Prefix()
        {
            Methods.RefreshLocationInfo();
            return true;
        }
    }

    public class MarkerDumper : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(LocationScene), nameof(LocationScene.Awake));
        }

        [PatchPostfix]
        public static void Postfix(LocationScene __instance)
        {
            foreach (var marker in __instance.SpawnPointMarkers)
            {
                if ((marker.SpawnPoint.Categories & ESpawnCategoryMask.Player) != 0)
                    Logger.LogInfo(
                        $"marker name: {marker.SpawnPoint.Position} ID: {marker.SpawnPoint.Id}"
                    );
            }
        }
    }

    // 4.1 patched BotsGroup.AddEnemy(IPlayer, EBotEnemyCause). Both the method
    // and EBotEnemyCause are gone in 5.0; hostility is resolved by
    // BotGroupHostility, and AddEnemyAction is where a player is committed to
    // the group's enemy list. Skipping it keeps same-side AI PMCs from becoming
    // enemies of each other.
    public class AddEnemyPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(BotGroupHostility),
                nameof(BotGroupHostility.AddEnemyAction)
            );
        }

        [PatchPrefix]
        protected static bool PatchPrefix(BotGroupHostility __instance, IPlayer player)
        {
            if (player == null || !player.IsAI)
                return true;

            var group = __instance.OwnedGroup;
            if (group == null)
                return true;

            if (
                group.Side != player.Side
                || player.Side == EPlayerSide.Savage
                || group.Side == EPlayerSide.Savage
            )
            {
                return true;
            }

            // Plugin.LogSource.LogWarning("--------" + Settings.factionAggression.Value);
            if (Settings.factionAggression.Value || group.MembersCount == 1)
                return false;

            // Plugin.LogSource.LogWarning("--------");
            return true;
        }
    }

    public class SniperPatch : ModulePatch
    {
        private static double Sq(double n)
        {
            return n * n;
        }

        private static double Pt(double a, double b)
        {
            return Math.Sqrt(Sq(a) + Sq(b));
        }

        public static double GetDistance(
            double x,
            double y,
            double z,
            double mX,
            double mY,
            double mZ
        )
        {
            x = Math.Abs(x - mX);
            y = Math.Abs(y - mY);
            z = Math.Abs(z - mZ);

            return Pt(Pt(x, z), y);
        }

        public static double GetVectorDistance(Vector3 v1, Vector3 v2)
        {
            return GetDistance(v1.x, v1.y, v1.z, v2.x, v2.y, v2.z);
        }

        public static BotZone FindFarthestZone(List<BotZone> botZones, Vector3 referencePoint)
        {
            if (botZones == null || botZones.Count == 0)
            {
                throw new ArgumentException("The botZones list cannot be null or empty.");
            }

            // Order the zones by distance in descending order
            var orderedZones = botZones
                .OrderBy(botZone => GetVectorDistance(botZone.CenterOfSpawnPoints, referencePoint))
                .ToList();

            // Get the last half of the list
            int halfCount = orderedZones.Count / 2;
            var lastHalfZones = orderedZones.Skip(halfCount).ToList();

            // Select a random zone from the last half
            System.Random random = new();
            int randomIndex = random.Next(lastHalfZones.Count);

            return lastHalfZones[randomIndex];
        }

        static BotZone GetNearestZone(List<BotZone> zones, string name)
        {
            foreach (BotZone zone in zones)
            {
                if (zone.NameZone == name)
                {
                    return zone;
                }
            }
            System.Random random = new();
            // Generate a random index between 0 and the count of the list (exclusive)
            int randomIndex = random.Next(zones.Count);

            // Return the element at the random index
            return zones[randomIndex];
        }

        static PatrolWay GetRandomPatrol(PatrolWay[] patrol)
        {
            // Create a random number generator
            System.Random random = new();

            // Generate a random index between 0 and the count of the list (exclusive)
            int randomIndex = random.Next(patrol.Length);

            // Return the element at the random index
            return patrol[randomIndex];
        }

        static bool IsNameInBotzones(List<BotZone> zones, string name)
        {
            // Create a random number generator
            System.Random random = new();

            foreach (BotZone zone in zones)
            {
                if (zone.NameZone == name)
                {
                    return true;
                }
            }
            // Generate a random index between 0 and the count of the list (exclusive)

            return false;
        }

        static bool HasPlayerCategory(ESpawnCategoryMask categories) =>
            (categories & ESpawnCategoryMask.Player) != 0;

        static bool HasBotPmcCategory(ESpawnCategoryMask categories) =>
            (categories & ESpawnCategoryMask.BotPmc) != 0;

        public static string GetBotZoneNameById(
            Il2CppReferenceArray<SpawnPointParams> spawnPoints,
            string id
        )
        {
            foreach (var spawnPoint in spawnPoints)
            {
                if (spawnPoint.Id != null && spawnPoint.BotZoneName != null && spawnPoint.Id == id)
                {
                    return spawnPoint.BotZoneName;
                }
            }
            return ""; // Return null if the ID is not found
        }

        public static void SetBotZoneName(
            Il2CppReferenceArray<SpawnPointParams> spawnPoints,
            string id,
            string newName
        )
        {
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                if (spawnPoints[i].Id == id)
                {
                    spawnPoints[i].BotZoneName = newName;
                }
            }
        }

        private static void AssignMarkerToZone(SpawnPointMarker marker, BotZone zone)
        {
            marker.BotZone = zone;
            // In Tarkov the AI spawner enumerates zone.SpawnPointMarkers,
            // so list membership is required in addition to the BotZone reference.
            var markers = zone.SpawnPointMarkers;
            if (markers != null && !markers.Contains(marker))
            {
                markers.Add(marker);
            }
        }

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(SpawnPointsCollection),
                nameof(SpawnPointsCollection.FixSpawns)
            );
        }

        // BotOwner.StartCorePoint is resolved from the spawn point's
        // CorePointId via AICorePointsHolder.GetCorePoint(...), and PMC cover
        // search dereferences it (BotCoverSearchInfo.ConnectionGroupId), so
        // an unmatched id throws inside PmcBearLayer/PmcUsecLayer.GetDecision
        // and the bot freezes in place. MOAR's PMC points originate from
        // Coop/player points whose scene CorePointId is 0 (no such core
        // point), and vanilla FixParams never overwrites CorePointId from
        // the backend params, so assign the nearest scene core point here.
        private static void FixBotPmcCorePointIds(Il2CppReferenceArray<SpawnPointMarker> markers)
        {
            try
            {
                var corePoints = UnityEngine.Object.FindObjectsByType<AICorePoint>(
                    FindObjectsSortMode.None
                );
                if (corePoints == null || corePoints.Length == 0)
                    return;

                var validIds = new HashSet<int>();
                foreach (var corePoint in corePoints)
                    validIds.Add(corePoint.Id);

                var fixedCount = 0;
                foreach (var marker in markers)
                {
                    var spawnPoint = marker == null ? null : marker.SpawnPoint;
                    if (spawnPoint == null)
                        continue;
                    if (!HasBotPmcCategory(spawnPoint.Categories))
                        continue;
                    if (validIds.Contains(spawnPoint.CorePointId))
                        continue;

                    AICorePoint nearest = null;
                    var bestDistSqr = float.MaxValue;
                    foreach (var corePoint in corePoints)
                    {
                        var distSqr = (corePoint.Position - spawnPoint.Position).sqrMagnitude;
                        if (distSqr < bestDistSqr)
                        {
                            bestDistSqr = distSqr;
                            nearest = corePoint;
                        }
                    }

                    if (nearest == null)
                        continue;

                    spawnPoint.CorePointId = nearest.Id;
                    fixedCount++;
                }

                if (fixedCount > 0)
                {
                    Plugin.LogSource.LogInfo(
                        $"MOAR: assigned nearest scene CorePointId to {fixedCount} BotPmc spawn points"
                    );
                }
            }
            catch (Exception ex)
            {
                Plugin.LogSource.LogWarning(
                    $"MOAR: BotPmc CorePointId fixup failed: {ex.Message}"
                );
            }
        }

        [PatchPostfix]
        static void Postfix(
            ref Il2CppReferenceArray<SpawnPointMarker> __result,
            Il2CppReferenceArray<SpawnPointParams> parameters
        )
        {
            Plugin.LogSource.LogInfo("Attempting spawnzone updates");
            if (__result == null || __result.Length == 0)
            {
                Plugin.LogSource.LogInfo("MOAR: We hit the error case, skipping implementation");
                return;
            }

            FixBotPmcCorePointIds(__result);

            if (parameters == null || parameters.Length == 0)
            {
                Plugin.LogSource.LogInfo("MOAR: We hit the error case, skipping implementation");
                return;
            }

            List<BotZone> snipeZones = new List<BotZone>();
            List<BotZone> botZones = new List<BotZone>();

            foreach (SpawnPointMarker zone in __result)
            {
                if (zone == null)
                    continue;
                var botzoneExists = zone.BotZone != null;
                if (botzoneExists)
                {
                    if (zone.BotZone.SnipeZone)
                    {
                        snipeZones.Add(zone.BotZone);
                    }
                    else
                    {
                        botZones.Add(zone.BotZone);
                    }
                }
            }
            // Plugin.LogSource.LogInfo("1");
            if (botZones.Count == 0 || snipeZones.Count == 0)
                return;

            List<BotZone> nonSniperZones = botZones.Where(zone => !zone.SnipeZone).ToList();

            for (int index = 0; index < __result.Length; index++)
            {
                SpawnPointMarker zone = __result[index];
                if (zone == null || zone.SpawnPoint == null)
                    continue;

                if (
                    zone.SpawnPoint.Categories == ESpawnCategoryMask.None
                    || HasPlayerCategory(zone.SpawnPoint.Categories)
                )
                {
                    if (
                        HasPlayerCategory(zone.SpawnPoint.Categories)
                        && zone.BotZone != null
                    )
                    {
                        var markers = zone.BotZone.SpawnPointMarkers;
                        if (markers != null)
                        {
                            markers.Remove(zone);
                        }
                        zone.BotZone = null;
                    }
                    continue;
                }

                // Plugin.LogSource.LogInfo("3");
                var botzoneDoesNotExist = zone.BotZone == null;
                // Plugin.LogSource.LogInfo("4");
                string botZoneName = GetBotZoneNameById(parameters, zone.Id);
                // bool isPmc = botZoneName.Contains("pmc");

                if (botzoneDoesNotExist)
                {
                    if (
                        IsNameInBotzones(snipeZones, botZoneName)
                        || botZoneName.ToLower().Contains("custom_snipe")
                    )
                    {
                        if (botZoneName.ToLower().Contains("custom_snipe"))
                        {
                            SetBotZoneName(parameters, zone.Id, "");
                            botZoneName = "";
                        }

                        BotZone RandomBotZone = GetNearestZone(snipeZones, botZoneName);

                        RandomBotZone._maxPersons =
                            RandomBotZone.MaxPersons > 0 ? RandomBotZone.MaxPersons + 1 : 5;

                        AssignMarkerToZone(zone, RandomBotZone);
                    }
                    else
                    {
                        BotZone RandomBotZone = GetNearestZone(nonSniperZones, botZoneName);

                        if (RandomBotZone.MaxPersons != -1)
                        {
                            RandomBotZone._maxPersons = -1;
                        }

                        AssignMarkerToZone(zone, RandomBotZone);
                    }
                }
            }
            Plugin.LogSource.LogInfo("Spawnszone updates complete");
        }
    }

    public class NotificationPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GameWorld), nameof(GameWorld.OnGameStarted));
        }

        [PatchPrefix]
        static bool Prefix()
        {
            if (!Settings.ShowPresetOnRaidStart.Value)
                return false;

            List<string> messages =
            [
                ", good luck!",
                ", may the bots ever be in your favour.",
                ", you're probably screwed.",
                ", may your raids be bug-free.",
                ", enjoy the dumpster fire.",
                ", hope you brought snacks.",
                ", good luck, seriously.",
                ", prepare to be crushed.",
                ", you’re about to get wrecked.",
                ", enjoy the show.",
                ", good luck, you'll need it.",
                ", enjoy the carnage.",
                ", try not to rage-quit.",
                ", don’t say I didn’t warn you.",
                ", best of luck surviving that.",
                ", it’s going to be a long day for you.",
                ", be water my friend.",
                ", let the feelings of dread pass over you.",
                ", black a leg!",
                ", it's about to get ugly. Enjoy.",
            ];

            System.Random randNum = new();

            int aRandomPos = randNum.Next(messages.Count);

            string currName = messages[aRandomPos];

            Methods.DisplayMessage(
                "Current preset is " + Routers.GetAnnouncePresetName() + currName,
                EFT.Communications.ENotificationIconType.EntryPoint
            );

            return true;
        }
    }
}
