using System;
using ColossalFramework;
using ColossalFramework.Threading;
using ColossalFramework.UI;
using IndustriesMeetsSunsetHarbor.AI;
using IndustriesMeetsSunsetHarbor.Utils;
using TransferManagerCore;

namespace IndustriesMeetsSunsetHarbor.Managers
{
    /// <summary>
    /// Changes the appearance of a field or an animal pasture. When the new one gives something else, what is stored is removed, so the player is asked first.
    /// </summary>
    public static class AppearanceChanger
    {
        public static void Change(ushort buildingID, FastList<IndustryBuildingAI> variations, UIDropDown dropdown, Action onChanged)
        {
            int index = dropdown.selectedIndex;
            BuildingInfo oldInfo = Singleton<BuildingManager>.instance.m_buildings.m_buffer[buildingID].Info;
            // opening the panel also selects an entry, the one that the building already has
            if (index < 0 || index >= variations.m_size || variations[index].m_info == oldInfo)
            {
                return;
            }
            string message = GetLossMessage(buildingID, ref Singleton<BuildingManager>.instance.m_buildings.m_buffer[buildingID], oldInfo.m_buildingAI, variations[index]);
            if (message == null)
            {
                Apply(buildingID, oldInfo, variations[index], index, onChanged);
                return;
            }
            ConfirmPanel.ShowModal("Change appearance", message, delegate (UIComponent component, int result)
            {
                if (result == 1)
                {
                    Apply(buildingID, oldInfo, variations[index], index, onChanged);
                    return;
                }
                // back to the appearance that the building still has
                for (int i = 0; i < variations.m_size; i++)
                {
                    if (variations[i].m_info == oldInfo)
                    {
                        dropdown.selectedIndex = i;
                        break;
                    }
                }
            });
        }

        // null when nothing would be removed
        public static string GetLossMessage(ushort buildingID, ref Building building, BuildingAI oldAI, BuildingAI newAI)
        {
            string lost = string.Empty;
            foreach (CustomTransferReason.Reason reason in GetProducts(oldAI))
            {
                int amount = GetStock(buildingID, ref building, oldAI, reason);
                if (amount > 0 && Array.IndexOf(GetProducts(newAI), reason) < 0)
                {
                    lost += (lost.Length == 0 ? string.Empty : " and ") + UILabelUtils.GetResourceName(reason) + ": " + IndustryWorldInfoPanel.FormatResourceWithUnit((uint)amount, (TransferManager.TransferReason)reason);
                }
            }
            if (lost.Length == 0)
            {
                return null;
            }
            return "This building will produce " + UILabelUtils.GetResourceName(GetProducts(newAI)[0]) + " instead of " + UILabelUtils.GetResourceName(GetProducts(oldAI)[0])
                + ".\n\nThe current inventory will be removed (" + lost + ").\n\nDo you want to continue?";
        }

        private static void Apply(ushort buildingID, BuildingInfo oldInfo, IndustryBuildingAI newAI, int index, Action onChanged)
        {
            Singleton<SimulationManager>.instance.AddAction(delegate
            {
                ref Building building = ref Singleton<BuildingManager>.instance.m_buildings.m_buffer[buildingID];
                if ((building.m_flags & Building.Flags.Created) == Building.Flags.None || building.Info != oldInfo)
                {
                    return;
                }
                Singleton<BuildingManager>.instance.UpdateBuildingInfo(buildingID, newAI.m_info);
                RemoveOldStock(buildingID, ref building, oldInfo.m_buildingAI, newAI);
                newAI.SetLastVariationIndex(index);
                ThreadHelper.dispatcher.Dispatch(onChanged);
            });
        }

        public static void RemoveOldStock(ushort buildingID, ref Building building, BuildingAI oldAI, BuildingAI newAI)
        {
            foreach (CustomTransferReason.Reason reason in GetProducts(oldAI))
            {
                if (reason == CustomTransferReason.Reason.None || Array.IndexOf(GetProducts(newAI), reason) >= 0)
                {
                    continue;
                }
                if (oldAI is ExtractingFacilityAI)
                {
                    building.m_customBuffer1 = 0;
                }
                else
                {
                    var custom_buffers = CustomBuffersManager.GetCustomBuffer(buildingID);
                    custom_buffers.Set((int)reason, 0);
                    CustomBuffersManager.SetCustomBuffer(buildingID, custom_buffers);
                }
            }
        }

        private static int GetStock(ushort buildingID, ref Building building, BuildingAI ai, CustomTransferReason.Reason reason)
        {
            if (reason == CustomTransferReason.Reason.None)
            {
                return 0;
            }
            return ai is ExtractingFacilityAI ? building.m_customBuffer1 : (int)CustomBuffersManager.ReadCustomBuffer(buildingID).Get((int)reason);
        }

        private static CustomTransferReason.Reason[] GetProducts(BuildingAI ai)
        {
            return ai switch
            {
                ExtractingFacilityAI field => [(CustomTransferReason.Reason)field.m_outputResource],
                ExtendedProcessingFacilityAI pasture => [pasture.m_outputResource1, pasture.m_outputResource2],
                _ => [CustomTransferReason.Reason.None]
            };
        }
    }
}
