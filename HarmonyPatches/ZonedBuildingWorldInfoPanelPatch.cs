using System;
using System.Linq;
using System.Reflection;
using ColossalFramework;
using ColossalFramework.UI;
using HarmonyLib;
using IndustriesMeetsSunsetHarbor.Managers;
using IndustriesMeetsSunsetHarbor.UI;
using IndustriesMeetsSunsetHarbor.Utils;
using TransferManagerCore;
using UnityEngine;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    // The "Sells" dropdown of shops. It is in a strip below the panel, as other mods already use the free places in it.
    [HarmonyPatch]
    public static class ZonedBuildingWorldInfoPanelPatch
    {
        private static UIPanel m_strip;

        private static UIDropDown m_dropDown;

        // the event is also sent when the panel itself selects the type of the shop
        private static bool m_isUpdating;

        private static ushort m_buildingID;

        private static MethodBase TargetMethod() => AccessTools.Method(typeof(ZonedBuildingWorldInfoPanel), "OnSetTarget");

        // without the method there is only no dropdown, the rest of the mod still works
        private static bool Prepare() => TargetMethod() != null;

        [HarmonyPostfix]
        public static void OnSetTarget(ZonedBuildingWorldInfoPanel __instance, InstanceID ___m_InstanceID)
        {
            try
            {
                m_buildingID = ___m_InstanceID.Building;
                BuildingInfo info = m_buildingID != 0 ? Singleton<BuildingManager>.instance.m_buildings.m_buffer[m_buildingID].Info : null;
                bool isShop = ShopTypeManager.IsShop(info);
                if (m_strip == null && isShop)
                {
                    CreateUI(__instance.component);
                }
                if (m_strip == null)
                {
                    return;
                }
                m_strip.isVisible = isShop;
                if (isShop)
                {
                    MoveBelowPanel(__instance.component);
                    m_isUpdating = true;
                    m_dropDown.items = ShopTypeManager.Names;
                    m_dropDown.selectedIndex = (int)ShopTypeManager.GetShopType(m_buildingID, info);
                    SetTooltip();
                }
            }
            catch (Exception e)
            {
                LogHelper.Error("ZonedBuildingWorldInfoPanelPatch Error: {0}", e);
            }
            finally
            {
                m_isUpdating = false;
            }
        }

        private static void CreateUI(UIComponent panel)
        {
            m_strip = panel.AddUIComponent<UIPanel>();
            m_strip.name = "IMSHShopType";
            m_strip.atlas = UITextures.InGameAtlas;
            m_strip.backgroundSprite = "MenuPanel2";
            m_strip.size = new Vector2(320f, 40f);
            m_dropDown = UIDropDowns.AddLabelledDropDown(m_strip, 12f, 8f, "Sells:", 220f);
            m_dropDown.eventSelectedIndexChanged += OnSelectedIndexChanged;
            panel.eventSizeChanged += (component, size) => MoveBelowPanel(component);
        }

        private static void MoveBelowPanel(UIComponent panel)
        {
            m_strip.relativePosition = new Vector3(0f, panel.height);
        }

        private static void OnSelectedIndexChanged(UIComponent component, int value)
        {
            if (m_isUpdating || m_buildingID == 0 || value < 0 || value >= ShopTypeManager.Names.Length)
            {
                return;
            }
            SetTooltip();
            ushort buildingID = m_buildingID;
            Singleton<SimulationManager>.instance.AddAction(() => ShopTypeManager.SetShopType(buildingID, (ShopTypeManager.ShopType)value));
        }

        private static void SetTooltip()
        {
            var products = ShopTypeManager.GetProducts((ShopTypeManager.ShopType)m_dropDown.selectedIndex);
            m_dropDown.tooltip = "Orders these besides Goods: " + string.Join(", ", [.. products.Select(product => TransferManagerUtils.GetTransferReasonName((int)product))]);
        }
    }
}
