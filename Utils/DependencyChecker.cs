using ColossalFramework.UI;

namespace IndustriesMeetsSunsetHarbor.Utils
{
    /// <summary>
    /// Tells the player when Transfer Manager Extended (TME) is missing or disabled.
    /// Do not use any TME types in this class, it has to work when TME is not installed.
    /// </summary>
    public static class DependencyChecker
    {
        private const string TMEAssemblyName = "TransferManagerExtended";

        /// <summary>
        /// Checks now if the main menu is already up, otherwise waits until the game finished loading all the mods.
        /// </summary>
        public static void CheckWhenReady()
        {
            if (UIView.GetAView() != null)
            {
                Check();
            }
            else
            {
                LoadingManager.instance.m_introLoaded -= Check;
                LoadingManager.instance.m_introLoaded += Check;
            }
        }

        public static void Cancel()
        {
            if (LoadingManager.exists)
            {
                LoadingManager.instance.m_introLoaded -= Check;
            }
        }

        public static void Check()
        {
            if (LoadingManager.exists)
            {
                LoadingManager.instance.m_introLoaded -= Check;
            }

            if (ModUtils.GetEnabledAssembly(TMEAssemblyName) != null) return;

            LogHelper.Error("Transfer Manager Extended is missing or disabled");

            UIView.library.ShowModal<ExceptionPanel>("ExceptionPanel").SetMessage(
                Mod.ModName,
                "This mod needs the Transfer Manager Extended mod, which is missing or disabled.\n\n" +
                "Please subscribe to Transfer Manager Extended, enable it in the Content Manager and restart the game.",
                false);
        }
    }
}
