using System;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using MOAR.Components;
using MOAR.Helpers;
using MOAR.Patches;
using SPTushonka.Reflection.Il2Cpp;
using SPTushonka.Reflection.Patching;

namespace MOAR
{
    [
        BepInPlugin("com.dewardiandev.moar", "MOAR", "5.0.1"),
        BepInDependency("com.sptushonka.core", "~5.0.0"),
        BepInDependency("com.fika.core", BepInDependency.DependencyFlags.SoftDependency)
    ]
    public class Plugin : BasePlugin
    {
        public static ManualLogSource LogSource;

        public override void Load()
        {
            LogSource = Log;

            // Register MOAR's MonoBehaviour classes (HotkeyComponent, BotZoneRenderer)
            // with IL2CPP before any of them are added to a game object.
            Il2CppInjection.RegisterAll(Assembly.GetExecutingAssembly(), LogSource);

            Settings.Init(Config);
            Routers.Init(Config);

            EnablePatch(new NoTeleportPatch());
            EnablePatch(new SniperPatch());
            EnablePatch(new AddEnemyPatch());
            EnablePatch(new RefreshLocation());
            if (Settings.enablePointOverlay.Value)
            {
                EnablePatch(new OnGameStartedPatch());
            }
            EnablePatch(new NotificationPatch());
            EnablePatch(new RaidBotCapCapturePatch());
            EnablePatch(new BotCapSetSettingsPatch());
            EnablePatch(new BotCapStartPatch());

            // BasePlugin is not a Unity component: hotkey polling lives in a MonoBehaviour.
            AddComponent<HotkeyComponent>();

            ModulePatch.Summarise("MOAR");
        }

        private static void EnablePatch(ModulePatch patch)
        {
            try
            {
                patch.Enable();
            }
            catch (Exception ex)
            {
                LogSource?.LogWarning(
                    $"MOAR: failed to enable patch {patch.GetType().Name}: {ex.Message}"
                );
            }
        }
    };
}
