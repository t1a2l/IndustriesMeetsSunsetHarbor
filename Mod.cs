using CitiesHarmony.API;
using ICities;
using System;
using IndustriesMeetsSunsetHarbor.Managers;
using IndustriesMeetsSunsetHarbor.Utils;
using IndustriesMeetsSunsetHarbor.Serializer;

namespace IndustriesMeetsSunsetHarbor
{
    public class Mod : LoadingExtensionBase, IUserMod
    {

        public static bool inGame = false;

        public static float DeliveryChance = 50f;

        public static float VisitChance = 50f;

        public static bool IsRealTimeEnabled = false;

        public static string ModName => "Industries meets Sunset Harbor Mod";

        public string Name => ModName;

        public string Description => "Mix Industries and Sunset Harbor together";

        public void OnEnabled()
        {
            DependencyChecker.CheckWhenReady();
            ModSettings.Load();
            AtlasUtils.CreateAtlas();
            HarmonyHelper.DoOnHarmonyReady(() => Patcher.PatchAll());
        }

        public void OnDisabled()
        {
            DependencyChecker.Cancel();
            if (HarmonyHelper.IsHarmonyInstalled) Patcher.UnpatchAll();
        }

        public override void OnCreated(ILoading loading)
        {
            base.OnCreated(loading);
            try
            {
                AquacultureFarmManager.Init();
                AquacultureExtractorManager.Init();
                ResourceMarketManager.Init();
                CustomBuffersManager.Init();
                RestaurantManager.Init();
                FarmingParkDataManager.Init();
                ShopTypeManager.Init();
            }
            catch (Exception e)
            {
                LogHelper.Error(e.ToString());
                AquacultureFarmManager.Deinit();
                AquacultureExtractorManager.Deinit();
                ResourceMarketManager.Deinit();
                CustomBuffersManager.Deinit();
                RestaurantManager.Deinit();
                FarmingParkDataManager.Deinit();
                ShopTypeManager.Deinit();
            }
        }

        public override void OnLevelLoaded(LoadMode mode)
        {
            if (mode != LoadMode.NewGame && mode != LoadMode.LoadGame)
            {
                return;
            }
            inGame = true;
            DependencyChecker.Check();
            FarmAppearanceManager.SetProducts();
            if (ColossalFramework.Singleton<TransferManager>.instance.m_properties != null)
            {
                ResourceColors.AddToGame(ref ColossalFramework.Singleton<TransferManager>.instance.m_properties.m_resourceColors);
            }
            FarmAppearanceManager.KeepGrainInOldWarehouses();
            var realTime = ModUtils.GetEnabledAssembly("RealTime");
            if(realTime != null)
            {
                IsRealTimeEnabled = true;
                ShopTypeManager.ConnectRealTime(realTime);
                LogHelper.Information("Real Time Detected, enabling Real Time support");
            }
            else
            {
                LogHelper.Information("Real Time Not Detected, skipping Real Time support");
            }
        }

        public override void OnLevelUnloading()
        {
            base.OnLevelUnloading();
            if (!inGame) return;
            inGame = false;
            AquacultureFarmManager.Deinit();
            AquacultureExtractorManager.Deinit();
            ResourceMarketManager.Deinit();
            CustomBuffersManager.Deinit();
            RestaurantManager.Deinit();
            FarmingParkDataManager.Deinit();
            ShopTypeManager.Deinit();
            LogHelper.Information("Unloading done!" + Environment.NewLine);
        }


        public void OnSettingsUI(UIHelperBase helper)
        {
            if (IsInGame())
            {
                var group = helper.AddGroup("Industries meets Sunset Harbor Mod");

                group.AddSlider("Delivery Chance", 0.0f, 100.0f, 5.0f, DeliveryChance, sel =>
                {
                    DeliveryChance = sel;
                    ModSettings.Save();
                });

                group.AddSlider("Visit Chance", 0.0f, 100.0f, 5.0f, VisitChance, sel =>
                {
                    VisitChance = sel;
                    ModSettings.Save();
                });

            }
            
        }

        private bool IsInGame()
        {
            return !SimulationManager.exists || SimulationManager.instance.m_metaData is {m_updateMode: SimulationManager.UpdateMode.LoadGame or SimulationManager.UpdateMode.NewGameFromMap or SimulationManager.UpdateMode.NewGameFromScenario};
        }

    }

}
