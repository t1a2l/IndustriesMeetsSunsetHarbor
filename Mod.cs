using CitiesHarmony.API;
using ColossalFramework.UI;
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

        public const float MinImportCost = 100f;

        public const float MaxImportCost = 300f;

        // What the city pays for imported special products, in % of their price
        public static float ImportCost = 200f;

        // Shops can import the special products that the city does not make itself
        public static bool ImportSpecialProducts = false;

        public const float MaxGoodsImportFee = 500f;

        // What the city pays for 8000 units of Goods that a shop imports
        public static float GoodsImportFee = 100f;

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
                RestaurantVehicleManager.Init();
                HatcheryManager.Init();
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
                RestaurantVehicleManager.Deinit();
                HatcheryManager.Deinit();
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
            ApplyImportSpecialProducts();
            CarTruckManager.Init();
            ResourceUnits.Register();
            FarmAppearanceManager.SetProducts();
            if (ColossalFramework.Singleton<TransferManager>.instance.m_properties != null)
            {
                ResourceColors.AddToGame(ref ColossalFramework.Singleton<TransferManager>.instance.m_properties.m_resourceColors);
            }
            FarmAppearanceManager.KeepGrainInOldWarehouses();
            ColossalFramework.Singleton<SimulationManager>.instance.AddAction(BuildingPartManager.MakeAllSelectable);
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
            ResourceUnits.Unregister();
            CarTruckManager.Deinit();
            AquacultureFarmManager.Deinit();
            AquacultureExtractorManager.Deinit();
            ResourceMarketManager.Deinit();
            CustomBuffersManager.Deinit();
            RestaurantManager.Deinit();
            FarmingParkDataManager.Deinit();
            ShopTypeManager.Deinit();
            RestaurantVehicleManager.Deinit();
            HatcheryManager.Deinit();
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

                group.AddCheckbox("Import special products (when the city does not make them itself)", ImportSpecialProducts, isChecked =>
                {
                    ImportSpecialProducts = isChecked;
                    ApplyImportSpecialProducts();
                    ModSettings.Save();
                });

                AddSliderWithValue(group, ImportCostText, MinImportCost, MaxImportCost, 10.0f, ImportCost, sel => ImportCost = sel);

                AddSliderWithValue(group, GoodsImportFeeText, 0f, MaxGoodsImportFee, 10.0f, GoodsImportFee, sel => GoodsImportFee = sel);
            }
            
        }

        // Transfer Manager Extended does the matching with outside connections
        private static void ApplyImportSpecialProducts()
        {
            TransferManagerCore.CustomManager.ImportProducts.ImportShopProducts = ImportSpecialProducts;
        }

        private static void AddSliderWithValue(UIHelperBase group, Func<string> getText, float min, float max, float step, float value, Action<float> setValue)
        {
            UISlider slider = null;
            slider = group.AddSlider(getText(), min, max, step, value, sel =>
            {
                setValue(sel);
                ModSettings.Save();
                UILabel label = slider?.parent?.Find<UILabel>("Label");
                label?.text = getText();
            }) as UISlider;
        }

        private static string ImportCostText() => "Import cost: " + ImportCost + "% of the price (special products, cars and construction materials)";

        private static string GoodsImportFeeText() => "Goods import fee of shops: " + GoodsImportFee + " for 8,000 units";

        private bool IsInGame()
        {
            return !SimulationManager.exists || SimulationManager.instance.m_metaData is {m_updateMode: SimulationManager.UpdateMode.LoadGame or SimulationManager.UpdateMode.NewGameFromMap or SimulationManager.UpdateMode.NewGameFromScenario};
        }

    }

}
