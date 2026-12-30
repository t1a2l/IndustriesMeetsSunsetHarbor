using ColossalFramework;
using HarmonyLib;
using IndustriesMeetsSunsetHarbor.Utils;
using TransferManagerCore;

namespace IndustriesMeetsSunsetHarbor.HarmonyPatches
{
    // The game has no text for the added products, like "Delivering Toys to"
    [HarmonyPatch(typeof(CargoTruckAI), "GetLocalizedStatus")]
    public static class CargoTruckStatusPatch
    {
        [HarmonyPrefix]
        public static bool Prefix(ushort vehicleID, ref Vehicle data, ref InstanceID target, ref string __result)
        {
            if (!ModUtils.IsInCity)
            {
                return true;
            }

            if ((data.m_flags & Vehicle.Flags.TransferToTarget) != 0)
            {
                ushort targetBuilding = data.m_targetBuilding;
                if ((data.m_flags & Vehicle.Flags.GoingBack) != 0)
                {
                    target = InstanceID.Empty;
                    return true;
                }
                if ((data.m_flags & Vehicle.Flags.WaitingTarget) != 0)
                {
                    target = InstanceID.Empty;
                    return true;
                }
                if (targetBuilding != 0)
                {
                    Building.Flags flags = Singleton<BuildingManager>.instance.m_buildings.m_buffer[targetBuilding].m_flags;
                    if (data.m_transferType >= (int)CustomTransferReason.Reason.Anchovy && data.m_transferType <= (int)CustomTransferReason.Reason.HouseParts)
                    {
                        CustomTransferReason.Reason transferReason = (CustomTransferReason.Reason)data.m_transferType;
                        if ((data.m_flags & Vehicle.Flags.Exporting) != 0 || (flags & Building.Flags.IncomingOutgoing) != 0)
                        {
                            target = InstanceID.Empty;
                            __result = "Exporting " + transferReason.ToString();
                            return false;
                        }
                        if ((data.m_flags & Vehicle.Flags.Importing) != 0)
                        {
                            target = InstanceID.Empty;
                            target.Building = targetBuilding;
                            __result = "Importing " + transferReason.ToString() + " to";
                            return false;
                        }
                        target = InstanceID.Empty;
                        target.Building = targetBuilding;
                        __result = "Delivering " + transferReason.ToString() + " to";
                        return false;
                    }
                    else
                    {
                        return true;
                    }
                }
            }
            return true;
        }
    }
}
