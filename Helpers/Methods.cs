using System;
using Comfort.Common;
using EFT;
using EFT.Communications;
using SPTushonka.Reflection.Il2Cpp;
using SPTushonka.Reflection.Utils;

namespace MOAR.Helpers
{
    public class Methods
    {
        public static void DisplayMessage(
            string message,
            ENotificationIconType notificationType = ENotificationIconType.Quest
        )
        {
            NotificationManager.DisplayMessageNotification(
                message,
                ENotificationDurationType.Long,
                notificationType,
                null,
                true
            );
        }

        public static async void RefreshLocationInfo()
        {
            try
            {
                var backEndSession = PatchConstants.BackEndSession;
                if (backEndSession != null)
                    await backEndSession.GetLevelSettings().AsManaged();
                // await PatchConstants.BackEndSession.GetWeatherAndTime();
            }
            catch (Exception ex)
            {
                Plugin.LogSource?.LogWarning($"RefreshLocationInfo failed: {ex.Message}");
            }
        }

        public static AddSpawnRequest GetPlayersCoordinatesAndLevel()
        {
            var position = Singleton<GameWorld>.Instance.MainPlayer.Position;
            var location = Singleton<GameWorld>.Instance.MainPlayer.Location;

            return new AddSpawnRequest
            {
                map = location,
                position = new Ixyz
                {
                    x = position.x,
                    y = position.y,
                    z = position.z,
                },
            };
        }
    }
}
