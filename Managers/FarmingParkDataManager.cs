using System.Collections.Generic;
using ColossalFramework;
using TransferManagerCore;

namespace IndustriesMeetsSunsetHarbor.Managers
{
    public static class FarmingParkDataManager
    {
        public static Dictionary<byte, FarmingParkData> FarmingParks;

        public struct FarmingParkData
        {
            // Raw materials
            public DistrictAreaResourceData m_fruitsData;
            public DistrictAreaResourceData m_vegetablesData;
            public DistrictAreaResourceData m_cottonData;

            // Animals
            public DistrictAreaResourceData m_cowsData;
            public DistrictAreaResourceData m_highlandCowsData;
            public DistrictAreaResourceData m_sheepData;
            public DistrictAreaResourceData m_pigsData;

            // Products
            public DistrictAreaResourceData m_milkData;
            public DistrictAreaResourceData m_woolData;
            public DistrictAreaResourceData m_porkData;

            public void AddTotals(ref FarmingParkData other)
            {
                m_fruitsData.Add(ref other.m_fruitsData);
                m_vegetablesData.Add(ref other.m_vegetablesData);
                m_cottonData.Add(ref other.m_cottonData);
                m_cowsData.Add(ref other.m_cowsData);
                m_highlandCowsData.Add(ref other.m_highlandCowsData);
                m_sheepData.Add(ref other.m_sheepData);
                m_pigsData.Add(ref other.m_pigsData);
                m_milkData.Add(ref other.m_milkData);
                m_woolData.Add(ref other.m_woolData);
                m_porkData.Add(ref other.m_porkData);
            }

            // what was counted becomes the result, and the count starts again
            public void UpdateTotals()
            {
                m_fruitsData.Update();
                m_vegetablesData.Update();
                m_cottonData.Update();
                m_cowsData.Update();
                m_highlandCowsData.Update();
                m_sheepData.Update();
                m_pigsData.Update();
                m_milkData.Update();
                m_woolData.Update();
                m_porkData.Update();

                m_fruitsData.Reset();
                m_vegetablesData.Reset();
                m_cottonData.Reset();
                m_cowsData.Reset();
                m_highlandCowsData.Reset();
                m_sheepData.Reset();
                m_pigsData.Reset();
                m_milkData.Reset();
                m_woolData.Reset();
                m_porkData.Reset();
            }

            public void ResetBuffers()
            {
                m_fruitsData.ResetBuffers();
                m_vegetablesData.ResetBuffers();
                m_cottonData.ResetBuffers();
                m_cowsData.ResetBuffers();
                m_highlandCowsData.ResetBuffers();
                m_sheepData.ResetBuffers();
                m_pigsData.ResetBuffers();
                m_milkData.ResetBuffers();
                m_woolData.ResetBuffers();
                m_porkData.ResetBuffers();
            }
        }

        public static void Init()
        {
            FarmingParks = [];
        }

        public static void Deinit()
        {
            FarmingParks = [];
        }

        public static FarmingParkData GetFarmingPark(byte parkID)
        {
            if (!FarmingParks.TryGetValue(parkID, out FarmingParkData farmingPark_struct))
            {
                FarmingParks.Add(parkID, farmingPark_struct);
            }
            return farmingPark_struct;
        }

        public static void SetCustomBuffer(byte parkID, FarmingParkData farmingPark_struct)
        {
            FarmingParks[parkID] = farmingPark_struct;
        }

        // only reads, so that the panel can use it while the simulation is running
        public static DistrictAreaResourceData GetResourceData(byte parkID, CustomTransferReason.Reason material)
        {
            FarmingParks.TryGetValue(parkID, out FarmingParkData data);
            return material switch
            {
                CustomTransferReason.Reason.Fruits => data.m_fruitsData,
                CustomTransferReason.Reason.Vegetables => data.m_vegetablesData,
                CustomTransferReason.Reason.Cotton => data.m_cottonData,
                CustomTransferReason.Reason.Cows => data.m_cowsData,
                CustomTransferReason.Reason.HighlandCows => data.m_highlandCowsData,
                CustomTransferReason.Reason.Sheep => data.m_sheepData,
                CustomTransferReason.Reason.Pigs => data.m_pigsData,
                CustomTransferReason.Reason.Milk => data.m_milkData,
                CustomTransferReason.Reason.Wool => data.m_woolData,
                CustomTransferReason.Reason.Pork => data.m_porkData,
                CustomTransferReason.Reason.Crops => Singleton<DistrictManager>.instance.m_parks.m_buffer[parkID].m_grainData,
                CustomTransferReason.Reason.AnimalProducts => Singleton<DistrictManager>.instance.m_parks.m_buffer[parkID].m_animalProductsData,
                CustomTransferReason.Reason.Flours => Singleton<DistrictManager>.instance.m_parks.m_buffer[parkID].m_floursData,
                _ => default
            };
        }
    }
}
