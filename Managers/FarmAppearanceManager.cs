using ColossalFramework;
using ColossalFramework.Globalization;
using IndustriesMeetsSunsetHarbor.AI;
using IndustriesMeetsSunsetHarbor.Utils;
using TransferManagerCore;

namespace IndustriesMeetsSunsetHarbor.Managers
{
    /// <summary>
    /// What fields and animal pastures give depends on their appearance. Each appearance is a building type of its own and the game saves
    /// which one a building has, so giving every type its product once, when a city is loaded, is enough to keep the choice.
    /// </summary>
    public static class FarmAppearanceManager
    {
        public static void SetProducts()
        {
            for (uint i = 0; i < PrefabCollection<BuildingInfo>.LoadedCount(); i++)
            {
                BuildingInfo info = PrefabCollection<BuildingInfo>.GetLoaded(i);
                if (info == null || info.m_class == null || info.m_class.m_subService != ItemClass.SubService.PlayerIndustryFarming
                    || info.m_buildingAI is not IndustryBuildingAI ai || !ai.GetVariations(out _))
                {
                    continue;
                }
                string appearance = info.name + " " + GetAppearanceName(info);
                if (ai is ExtractingFacilityAI field)
                {
                    field.m_outputResource = (TransferManager.TransferReason)GetFieldProduct(appearance);
                    LogHelper.Information(appearance + " gives " + GetFieldProduct(appearance));
                }
                else if (ai is ExtendedProcessingFacilityAI pasture && info.name.Contains("Animal Pasture"))
                {
                    pasture.m_outputResource1 = GetPastureProduct(appearance);
                    pasture.m_outputResource2 = pasture.m_outputResource1 == CustomTransferReason.Reason.Sheep ? CustomTransferReason.Reason.Wool : CustomTransferReason.Reason.None;
                    LogHelper.Information(appearance + " gives " + pasture.m_outputResource1);
                }
            }
        }

        public static CustomTransferReason.Reason GetFieldProduct(string appearance)
        {
            if (appearance.Contains("Corn") || appearance.Contains("Potato") || appearance.Contains("Green House") || appearance.Contains("Greenhouse"))
            {
                return CustomTransferReason.Reason.Vegetables;
            }
            if (appearance.Contains("Cotton"))
            {
                return CustomTransferReason.Reason.Cotton;
            }
            if (appearance.Contains("Wheat"))
            {
                return CustomTransferReason.Reason.Crops;
            }
            return CustomTransferReason.Reason.Fruits;
        }

        public static CustomTransferReason.Reason GetPastureProduct(string appearance)
        {
            if (appearance.Contains("Sheep"))
            {
                return CustomTransferReason.Reason.Sheep;
            }
            if (appearance.Contains("Highland"))
            {
                return CustomTransferReason.Reason.HighlandCows;
            }
            if (appearance.Contains("Pig"))
            {
                return CustomTransferReason.Reason.Pigs;
            }
            return CustomTransferReason.Reason.Cows;
        }

        // Grain silos and barns were made for grain only. The ones from before that choice still hold grain, so they keep it.
        public static void KeepGrainInOldWarehouses()
        {
            Building[] buildings = Singleton<BuildingManager>.instance.m_buildings.m_buffer;
            for (int i = 1; i < buildings.Length; i++)
            {
                ref Building building = ref buildings[i];
                if ((building.m_flags & Building.Flags.Created) != Building.Flags.None && building.m_customBuffer1 != 0 && building.m_adults == byte.MaxValue
                    && building.Info?.m_buildingAI is WarehouseAI warehouse && warehouse.m_storageType == TransferManager.TransferReason.None
                    && building.Info.m_class.m_subService == ItemClass.SubService.PlayerIndustryFarming)
                {
                    building.m_adults = (byte)TransferManager.TransferReason.Grain;
                    if (building.m_seniors == byte.MaxValue)
                    {
                        building.m_seniors = (byte)TransferManager.TransferReason.Grain;
                    }
                }
            }
        }

        // the name in the appearance dropdown
        private static string GetAppearanceName(BuildingInfo info)
        {
            string id = "FIELDVARIATION_" + Singleton<SimulationManager>.instance.m_metaData.m_environment.ToUpper();
            if (Locale.Exists(id, info.name))
            {
                return Locale.Get(id, info.name);
            }
            return Locale.Exists("FIELDVARIATION", info.name) ? Locale.Get("FIELDVARIATION", info.name) : info.GetUncheckedLocalizedTitle();
        }
    }
}
