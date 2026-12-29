using System;
using System.Text.Json;
using BepInEx.Configuration;

namespace MOAR.Helpers
{
    internal class Routers
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            IncludeFields = true,
        };

        // Set to false after the first failed request so we don't spam the log every call.
        private static bool _serverAvailable = true;

        private static void LogServerUnavailable(Exception ex)
        {
            if (!_serverAvailable)
                return;
            _serverAvailable = false;
            Plugin.LogSource?.LogWarning(
                $"MOAR server mod not reachable ({ex.Message}). "
                    + "Continuing with offline defaults; preset/spawn server features are disabled."
            );
        }

        // Mirrors config/config.json in the MOAR server mod (used when the server mod is absent).
        private static ConfigSettings OfflineDefaults() =>
            new ConfigSettings
            {
                pmcDifficulty = 0.6,
                scavDifficulty = 0.4,
                scavWaveDistribution = 0.6,
                scavWaveQuantity = 1,
                startingPmcs = false,
                pmcWaveDistribution = 0.3,
                pmcWaveQuantity = 1,
                randomSpawns = false,
                spawnSmoothing = true,
                zombiesEnabled = false,
                zombieWaveDistribution = 0.8,
                zombieWaveQuantity = 1,
                zombieHealth = 1,
                maxBotCap = 28,
                maxBotPerZone = 7,
                sniperGroupChance = 0.2,
                scavGroupChance = 0.2,
                pmcGroupChance = 0.2,
                pmcMaxGroupSize = 4,
                scavMaxGroupSize = 3,
                sniperMaxGroupSize = 1,
                bossOpenZones = false,
                randomRaiderGroup = false,
                randomRaiderGroupChance = 10,
                randomRogueGroup = false,
                randomRogueGroupChance = 10,
                disableBosses = false,
                mainBossChanceBuff = 0,
                bossInvasion = false,
                bossInvasionSpawnChance = 5,
                gradualBossInvasion = true,
                debug = false,
            };

        // Mirrors MoarService.GetPresetList() in the server mod: PresetWeightings.json
        // keys (title-cased) in file order, with Random/Custom appended at the end.
        private static Preset[] OfflinePresets() =>
            new[]
            {
                new Preset { Name = "Live Like", Label = "live-like" },
                new Preset { Name = "Quiet Raids", Label = "quiet-raids" },
                new Preset { Name = "More Scavs", Label = "more-scavs" },
                new Preset { Name = "More Pmcs", Label = "more-pmcs" },
                new Preset { Name = "More Scavs And Pmcs", Label = "more-scavs-and-pmcs" },
                new Preset { Name = "Delayed Scavs", Label = "delayed-scavs" },
                new Preset { Name = "Delayed Pmcs", Label = "delayed-pmcs" },
                new Preset { Name = "Arrived Early", Label = "arrived-early" },
                new Preset { Name = "Rogue Invasion", Label = "rogue-invasion" },
                new Preset { Name = "Raider Invasion", Label = "raider-invasion" },
                new Preset { Name = "Insanity", Label = "insanity" },
                new Preset { Name = "Minor Boss Invasion", Label = "minor-boss-invasion" },
                new Preset { Name = "Less Pmcs Less Scavs Boss Invasion", Label = "less-pmcs-less-scavs-boss-invasion" },
                new Preset { Name = "Low Pmcs Low Scavs Major Boss Invasion", Label = "low-pmcs-low-scavs-major-boss-invasion" },
                new Preset { Name = "Main Boss Guaranteed", Label = "main-boss-guaranteed" },
                new Preset { Name = "Main Boss Guaranteed Roaming", Label = "main-boss-guaranteed-roaming" },
                new Preset { Name = "Sniper Buddies", Label = "sniper-buddies" },
                new Preset { Name = "Random", Label = "random" },
                new Preset { Name = "Custom", Label = "custom" },
            };

        public static string GetCurrentPresetLabel()
        {
            try
            {
                return SPTushonka.Common.Http.RequestHandler.GetJson("/moar/currentPreset");
            }
            catch (Exception ex)
            {
                LogServerUnavailable(ex);
                return "random";
            }
        }

        public static string AddBotSpawn(string type)
        {
            try
            {
                var request = Methods.GetPlayersCoordinatesAndLevel();
                request.type = type;

                var req = SPTushonka.Common.Http.RequestHandler.PostJson(
                    "/moar/addBotSpawn",
                    JsonSerializer.Serialize(request, JsonOptions)
                );

                return req.ToString(); // no need to parse bare strings
            }
            catch (Exception ex)
            {
                LogServerUnavailable(ex);
                return "";
            }
        }

        public static string DeleteBotSpawn(string type)
        {
            try
            {
                var request = Methods.GetPlayersCoordinatesAndLevel();
                request.type = type;
                var req = SPTushonka.Common.Http.RequestHandler.PostJson(
                    "/moar/deleteBotSpawn",
                    JsonSerializer.Serialize(request, JsonOptions)
                );

                return req.ToString(); // no need to parse bare strings
            }
            catch (Exception ex)
            {
                LogServerUnavailable(ex);
                return "";
            }
        }

        public static string GetAnnouncePresetLabel()
        {
            try
            {
                return SPTushonka.Common.Http.RequestHandler.GetJson("/moar/announcePreset");
            }
            catch (Exception ex)
            {
                LogServerUnavailable(ex);
                return "random";
            }
        }

        public static string GetAnnouncePresetName()
        {
            var preset = GetAnnouncePresetLabel();

            var result = Array.Find(Settings.PresetList, (item) => item.Label.Equals(preset))?.Name;

            return result;
        }

        public static string GetCurrentPresetName()
        {
            var preset = GetCurrentPresetLabel();

            var result = Array.Find(Settings.PresetList, (item) => item.Label.Equals(preset))?.Name;

            return result;
        }

        public static Preset[] GetPresetsList()
        {
            try
            {
                var presets =
                    JsonSerializer
                        .Deserialize<GetPresetsListResponse>(
                            SPTushonka.Common.Http.RequestHandler.GetJson("/moar/getPresets"),
                            JsonOptions
                        )
                        ?.data ?? [];
                return presets.Length > 0 ? presets : OfflinePresets();
            }
            catch (Exception ex)
            {
                LogServerUnavailable(ex);
                return OfflinePresets();
            }
        }

        public static ConfigSettings GetDefaultConfig()
        {
            try
            {
                return JsonSerializer.Deserialize<ConfigSettings>(
                    SPTushonka.Common.Http.RequestHandler.GetJson("/moar/getDefaultConfig"),
                    JsonOptions
                ) ?? OfflineDefaults();
            }
            catch (Exception ex)
            {
                LogServerUnavailable(ex);
                return OfflineDefaults();
            }
        }

        public static ConfigSettings GetServerConfigWithOverrides()
        {
            try
            {
                return JsonSerializer.Deserialize<ConfigSettings>(
                    SPTushonka.Common.Http.RequestHandler.GetJson("/moar/getServerConfigWithOverrides"),
                    JsonOptions
                ) ?? OfflineDefaults();
            }
            catch (Exception ex)
            {
                LogServerUnavailable(ex);
                return OfflineDefaults();
            }
        }

        public static string SetPreset(string preset)
        {
            try
            {
                var request = new SetPresetRequest { Preset = preset };

                var req = SPTushonka.Common.Http.RequestHandler.PostJson(
                    "/moar/setPreset",
                    JsonSerializer.Serialize(request, JsonOptions)
                );

                return req.ToString(); // no need to parse bare strings
            }
            catch (Exception ex)
            {
                LogServerUnavailable(ex);
                return "";
            }
        }

        public static bool SetOverrideConfig(ConfigSettings configs)
        {
            try
            {
                var req = SPTushonka.Common.Http.RequestHandler.PostJson(
                    "/moar/setOverrideConfig",
                    JsonSerializer.Serialize(configs, JsonOptions)
                );

                return true; // no need to parse bare strings
            }
            catch (Exception ex)
            {
                LogServerUnavailable(ex);
                return false;
            }
        }

        public static void Init(ConfigFile config) { }
    }
}
