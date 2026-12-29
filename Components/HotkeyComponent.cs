using System;
using Comfort.Common;
using EFT;
using MOAR.Helpers;
using UnityEngine;

namespace MOAR.Components;

public class HotkeyComponent : MonoBehaviour
{
    public HotkeyComponent(IntPtr pointer) : base(pointer) { }

    private void Update()
    {
        if (!Singleton<GameWorld>.Instantiated)
        {
            return;
        }

        if (Settings.DeleteSniperSpawn.Value.BetterIsDown())
        {
            if (Singleton<GameWorld>.Instance.MainPlayer != null)
            {
                Routers.DeleteBotSpawn("sniper");
                Methods.DisplayMessage(
                    "Deleted 1 sniper spawn point from "
                        + Singleton<GameWorld>.Instance.MainPlayer.Location,
                    EFT.Communications.ENotificationIconType.Default
                );
            }
        }
        if (Settings.DeletePmcSpawn.Value.BetterIsDown())
        {
            if (Singleton<GameWorld>.Instance.MainPlayer != null)
            {
                Routers.DeleteBotSpawn("pmc");
                Methods.DisplayMessage(
                    "Deleted 1 pmc spawn point from "
                        + Singleton<GameWorld>.Instance.MainPlayer.Location,
                    EFT.Communications.ENotificationIconType.Default
                );
            }
        }
        if (Settings.DeleteScavSpawn.Value.BetterIsDown())
        {
            if (Singleton<GameWorld>.Instance.MainPlayer != null)
            {
                Routers.DeleteBotSpawn("scav");
                Methods.DisplayMessage(
                    "Deleted 1 scav spawn point from "
                        + Singleton<GameWorld>.Instance.MainPlayer.Location,
                    EFT.Communications.ENotificationIconType.Default
                );
            }
        }
        if (Settings.DeletePlayerSpawn.Value.BetterIsDown())
        {
            if (Singleton<GameWorld>.Instance.MainPlayer != null)
            {
                Routers.DeleteBotSpawn("player");
                Methods.DisplayMessage(
                    "Deleted 1 player spawn point from "
                        + Singleton<GameWorld>.Instance.MainPlayer.Location,
                    EFT.Communications.ENotificationIconType.Default
                );
            }
        }

        if (Settings.AddPmcSpawn.Value.BetterIsDown())
        {
            if (Singleton<GameWorld>.Instance.MainPlayer != null)
            {
                Routers.AddBotSpawn("pmc");
                Methods.DisplayMessage(
                    "Added 1 pmc spawn point to "
                        + Singleton<GameWorld>.Instance.MainPlayer.Location,
                    EFT.Communications.ENotificationIconType.Default
                );
            }
        }

        if (Settings.AddScavSpawn.Value.BetterIsDown())
        {
            if (Singleton<GameWorld>.Instance.MainPlayer != null)
            {
                Routers.AddBotSpawn("scav");
                Methods.DisplayMessage(
                    "Added 1 scav spawn point to "
                        + Singleton<GameWorld>.Instance.MainPlayer.Location,
                    EFT.Communications.ENotificationIconType.Default
                );
            }
        }

        if (Settings.AddSniperSpawn.Value.BetterIsDown())
        {
            if (Singleton<GameWorld>.Instance.MainPlayer != null)
            {
                Routers.AddBotSpawn("sniper");
                Methods.DisplayMessage(
                    "Added 1 sniper spawn point to "
                        + Singleton<GameWorld>.Instance.MainPlayer.Location,
                    EFT.Communications.ENotificationIconType.Default
                );
            }
        }

        if (Settings.AddPlayerSpawn.Value.BetterIsDown())
        {
            if (Singleton<GameWorld>.Instance.MainPlayer != null)
            {
                Routers.AddBotSpawn("player");
                Methods.DisplayMessage(
                    "Added 1 player spawn point to "
                        + Singleton<GameWorld>.Instance.MainPlayer.Location,
                    EFT.Communications.ENotificationIconType.Default
                );
            }
        }

        if (Settings.AnnounceKey.Value.BetterIsDown())
        {
            Methods.DisplayMessage(
                "Current preset is " + Routers.GetAnnouncePresetName(),
                EFT.Communications.ENotificationIconType.EntryPoint
            );
        }
    }
}
