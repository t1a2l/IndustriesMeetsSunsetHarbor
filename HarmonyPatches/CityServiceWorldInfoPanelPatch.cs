using ColossalFramework.Globalization;
using ColossalFramework.UI;
using HarmonyLib;
using IndustriesMeetsSunsetHarbor.UI;
using IndustriesMeetsSunsetHarbor.AI;
using IndustriesMeetsSunsetHarbor.Managers;
using ColossalFramework;
using TransferManagerCore;
using IndustriesMeetsSunsetHarbor.Utils;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    [HarmonyPatch(typeof(CityServiceWorldInfoPanel))]
    public static class CityServiceWorldInfoPanelPatch
    {
        [HarmonyPatch(typeof(CityServiceWorldInfoPanel), "OnSetTarget")]
        [HarmonyPostfix]
        public static void PostSetTarget(CityServiceWorldInfoPanel __instance, ref InstanceID ___m_InstanceID, ref UIProgressBar ___m_inputBuffer, ref UILabel ___m_inputLabel, ref UISprite ___m_inputSprite, ref UIProgressBar ___m_outputBuffer, ref UILabel ___m_outputLabel, ref UISprite ___m_arrow1, ref UISprite ___m_arrow2, ref UISprite ___m_arrow3, ref UISprite ___m_outputSprite, ref UIButton ___m_ShowIndustryInfoButton, ref UIPanel ___m_outputSection, ref UIPanel ___m_inputOutputSection, ref UIPanel ___m_inputSection, ref UIPanel ___m_VariationPanel)
        {
            ushort building = ___m_InstanceID.Building;
	    Building data = Singleton<BuildingManager>.instance.m_buildings.m_buffer[building];
            AquacultureFarmAI m_aquacultureFarmAI = data.Info.GetAI() as AquacultureFarmAI;
            FishingHarborAI m_fishingHarborAI = data.Info.GetAI() as FishingHarborAI;
            FishFarmAI m_fishFarmAI = data.Info.GetAI() as FishFarmAI;
            ExtractingFacilityAI m_extractingFacilityAI = data.Info.GetAI() as ExtractingFacilityAI;
            ProcessingFacilityAI m_processingFacilityAI = data.Info.GetAI() as ProcessingFacilityAI;
            TransferManager.TransferReason outputResource = TransferManager.TransferReason.None;
            ___m_ShowIndustryInfoButton.isVisible = false;
            ___m_VariationPanel.isVisible = false;
            if (m_aquacultureFarmAI != null || m_fishingHarborAI != null || m_fishFarmAI != null)
            {
                ___m_inputSection.isVisible = false;
                ___m_outputSection.isVisible = true;
                ___m_inputOutputSection.isVisible = true;
                if (m_aquacultureFarmAI != null)
                {
                    outputResource = (TransferManager.TransferReason)m_aquacultureFarmAI.m_outputResource;
                }
                if (m_fishingHarborAI != null)
                {
                    outputResource = m_fishingHarborAI.m_outputResource;
                }
                if (m_fishFarmAI != null)
                {
                    outputResource = m_fishFarmAI.m_outputResource;
                }
                ___m_outputBuffer.progressColor = Managers.ResourceColors.Get(outputResource);
                string text = Locale.Get("WAREHOUSEPANEL_RESOURCE", outputResource.ToString());
                ___m_outputLabel.text = text;
                ___m_arrow3.tooltip = StringUtils.SafeFormat(Locale.Get("INDUSTRYBUILDING_EXTRACTINGTOOLTIP"), text);
                ___m_outputSprite.atlas = AtlasUtils.GetResourceAtlas((CustomTransferReason.Reason)outputResource);
                ___m_outputSprite.spriteName = AtlasUtils.GetSpriteName((CustomTransferReason.Reason)outputResource);
            }
            if (m_processingFacilityAI != null)
            {
                // the game only knows the names, colors and pictures of its own resources, and other buildings may have left another atlas on the sprites
                string input = ShowResource(m_processingFacilityAI.m_inputResource1, ___m_inputBuffer, ___m_inputLabel, ___m_inputSprite);
                string output = ShowResource(m_processingFacilityAI.m_outputResource, ___m_outputBuffer, ___m_outputLabel, ___m_outputSprite);
                string tooltip = StringUtils.SafeFormat(Locale.Get("INUDSTRYBUILDING_PROCESSINGTOOLTIP"), input, output);
                ___m_arrow1.tooltip = tooltip;
                ___m_arrow2.tooltip = tooltip;
                ___m_arrow3.tooltip = tooltip;
            }
            if (m_extractingFacilityAI != null)
            {
                ___m_outputBuffer.progressColor = Managers.ResourceColors.Get(m_extractingFacilityAI.m_outputResource);
                ___m_inputSection.isVisible = false;
                ___m_outputSection.isVisible = true;
                ___m_VariationPanel.isVisible = true;
                ___m_ShowIndustryInfoButton.isVisible = true;
            }
            if (AquacultureExtractorPanel._aquacultureExtractorPanel == null)
            {
                AquacultureExtractorPanel.Init();
            }
            AquacultureExtractorPanel.ExtractorDropdownCheck();
        }

        private static string ShowResource(TransferManager.TransferReason resource, UIProgressBar buffer, UILabel label, UISprite sprite)
        {
            string name = UILabelUtils.GetReadableName(UILabelUtils.GetResourceName((CustomTransferReason.Reason)resource));
            buffer.progressColor = Managers.ResourceColors.Get(resource);
            label.text = name;
            sprite.atlas = AtlasUtils.GetResourceAtlas((CustomTransferReason.Reason)resource);
            sprite.spriteName = AtlasUtils.GetSpriteName((CustomTransferReason.Reason)resource);
            return name;
        }

        [HarmonyPatch(typeof(CityServiceWorldInfoPanel), "UpdateBindings")]
        [HarmonyPostfix]
        public static void UpdateBindings(CityServiceWorldInfoPanel __instance, ref InstanceID ___m_InstanceID, ref UISprite ___m_BuildingService, ref UIProgressBar ___m_outputBuffer, ref UIPanel ___m_outputSection, ref UILabel ___m_outputLabel, ref UISprite ___m_arrow3, ref UISprite ___m_outputSprite)
        {
            if (Singleton<BuildingManager>.exists && ___m_InstanceID.Type == InstanceType.Building && ___m_InstanceID.Building != 0)
            {
                ushort building = ___m_InstanceID.Building;
                BuildingManager instance = Singleton<BuildingManager>.instance;
                Building building2 = instance.m_buildings.m_buffer[building];
                BuildingInfo info = building2.Info;
                BuildingAI buildingAI = info.m_buildingAI;
                AquacultureFarmAI m_aquacultureFarmAI = buildingAI as AquacultureFarmAI;
                FishingHarborAI m_fishingHarborAI = buildingAI as FishingHarborAI;
                FishFarmAI m_fishFarmAI = buildingAI as FishFarmAI;
                ExtractingFacilityAI m_extractingFacilityAI = buildingAI as ExtractingFacilityAI;
                ItemClass.Service service = info.GetService();
                ItemClass.SubService sub_service = info.GetSubService();
                if (service != ItemClass.Service.None)
                {
                    string text = ColossalFramework.Utils.GetNameByValue(service, "Game");
                    string spriteName = "ToolbarIcon" + text;
                    string id = "MAIN_TOOL";
                    if (service == ItemClass.Service.Fishing)
                    {
                        spriteName = ((!(m_fishFarmAI != null || m_aquacultureFarmAI != null) && !(m_fishingHarborAI != null)) ? "InfoIconFishing" : "UIFilterFishingExtractorBuildings");
                    }
                    ___m_BuildingService.spriteName = spriteName;
                    ___m_BuildingService.tooltip = Locale.Get(id, text);
                }
                if (m_aquacultureFarmAI != null || m_fishingHarborAI != null || m_fishFarmAI != null || m_extractingFacilityAI != null)
                {
                    int storageBufferSize = 0;
                    int num = building2.m_customBuffer2 * 100;
                    TransferManager.TransferReason outputResource = TransferManager.TransferReason.None;
                    if (m_aquacultureFarmAI != null)
                    {
                        outputResource = (TransferManager.TransferReason)m_aquacultureFarmAI.m_outputResource;
                        storageBufferSize = m_aquacultureFarmAI.GetStorageBufferSize(___m_InstanceID.Building, ref building2);
                    }
                    if (m_fishingHarborAI != null)
                    {
                        outputResource = m_fishingHarborAI.m_outputResource;
                        storageBufferSize = m_fishingHarborAI.m_storageBufferSize;
                    }
                    if (m_fishFarmAI != null)
                    {
                        outputResource = m_fishFarmAI.m_outputResource;
                        storageBufferSize = m_fishFarmAI.GetStorageBufferSize(___m_InstanceID.Building, ref building2);
                    }
                    if (m_extractingFacilityAI != null)
                    {
                        num = building2.m_customBuffer1;
                        outputResource = m_extractingFacilityAI.m_outputResource;
                        storageBufferSize = m_extractingFacilityAI.GetOutputBufferSize(___m_InstanceID.Building, ref building2);
                        ___m_outputSprite.atlas = AtlasUtils.GetResourceAtlas((CustomTransferReason.Reason)m_extractingFacilityAI.m_outputResource);
                        if (sub_service == ItemClass.SubService.PlayerIndustryFarming)
                        {
                            string text4 = Locale.Get("WAREHOUSEPANEL_RESOURCE", m_extractingFacilityAI.m_outputResource.ToString());
                            ___m_outputLabel.text = text4;
                            ___m_arrow3.tooltip = StringUtils.SafeFormat(Locale.Get("INDUSTRYBUILDING_EXTRACTINGTOOLTIP"), text4);
                            ___m_outputSprite.spriteName = AtlasUtils.GetSpriteName((CustomTransferReason.Reason)m_extractingFacilityAI.m_outputResource);
                        }
                    }
                    ___m_outputBuffer.progressColor = Managers.ResourceColors.Get(outputResource);
                    ___m_outputBuffer.value = IndustryWorldInfoPanel.SafelyNormalize(num, storageBufferSize);
                    ___m_outputSection.tooltip = StringUtils.SafeFormat(Locale.Get("INDUSTRYPANEL_BUFFERTOOLTIP"), IndustryWorldInfoPanel.FormatResource((uint)num), IndustryWorldInfoPanel.FormatResourceWithUnit((uint)storageBufferSize, outputResource));
                }
            }
        }

        [HarmonyPatch(typeof(CityServiceWorldInfoPanel), "OnVariationDropdownChanged")]
        [HarmonyPrefix]
        public static bool OnVariationDropdownChangedPre(CityServiceWorldInfoPanel __instance, UIComponent component, int value, ref InstanceID ___m_InstanceID, ref IndustryBuildingAI ___m_IndustryBuildingAI, ref UIDropDown ___m_VariationDropdown, ref UITextField ___m_NameField)
        {
            ushort buildingID = ___m_InstanceID.Building;
            UITextField nameField = ___m_NameField;
            BuildingInfo info = Singleton<BuildingManager>.instance.m_buildings.m_buffer[buildingID].Info;
            if (info.m_buildingAI is ExtractingFacilityAI && info.m_class.m_subService == ItemClass.SubService.PlayerIndustryFarming)
            {
                if (___m_IndustryBuildingAI.GetVariations(out var variations))
                {
                    InstanceID id = ___m_InstanceID;
                    AppearanceChanger.Change(buildingID, variations, ___m_VariationDropdown, () => nameField.text = GetName(id));
                }
                return false;
            }
            return true;
        }

        private static string GetName(InstanceID m_InstanceID)
        {
            if (m_InstanceID.Type == InstanceType.Building && m_InstanceID.Building != 0)
            {
                return Singleton<BuildingManager>.instance.GetBuildingName(m_InstanceID.Building, InstanceID.Empty);
            }
            return string.Empty;
        }

    }
}
