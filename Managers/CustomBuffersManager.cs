using System.Collections.Generic;
using UnityEngine;

namespace IndustriesMeetsSunsetHarbor.Managers
{
    public static class CustomBuffersManager
    {
        public static Dictionary<ushort, CustomBuffer> CustomBuffers;

        public const int RESOURCE_COUNT = 62;

        public struct CustomBuffer
        {
            public float[] m_volumes;

            // Meal counters — not transfer reasons, just internal production tracking
            public float[] m_mealsSitDown;
            public float[] m_mealsDelivery;

            // new — keyed by (int)TransferReason → [low, medium, high]
            public Dictionary<int, int[]> m_qualityBuckets;

            public int m_animalVariationIndex;

            public readonly void Add(int materialId, float amount)
            {
                int idx = GetIndex(materialId);
                if (idx != -1) m_volumes[idx] += amount;
            }

            public readonly void Set(int materialId, float amount)
            {
                int idx = GetIndex(materialId);
                if (idx != -1) m_volumes[idx] = amount;
            }

            public readonly float Get(int materialId)
            {
                int idx = GetIndex(materialId);
                if (idx != -1) return m_volumes[idx];
                return 0;
            }

            // for the panels, gives empty buckets when there are none and changes nothing
            public readonly int[] ReadQualityBuckets(TransferManager.TransferReason reason)
            {
                if (m_qualityBuckets != null && m_qualityBuckets.TryGetValue((int)reason, out var buckets))
                {
                    return buckets;
                }
                return new int[3];
            }

            public readonly int[] GetQualityBuckets(TransferManager.TransferReason reason)
            {
                if (!m_qualityBuckets.TryGetValue((int)reason, out var buckets))
                {
                    buckets = new int[3];
                    m_qualityBuckets[(int)reason] = buckets;
                }
                return buckets;
            }

            public readonly void AddQuality(TransferManager.TransferReason reason, byte quality, int amount)
            {
                var buckets = GetQualityBuckets(reason);
                buckets[quality] = Mathf.Max(0, buckets[quality] + amount);
            }

            public readonly void RemoveQuality(TransferManager.TransferReason reason, byte quality, int amount)
            {
                var buckets = GetQualityBuckets(reason);
                int taken = Mathf.Min(buckets[quality], amount);
                buckets[quality] -= taken;
                amount -= taken;
                // one bucket can have less than a full truck, the rest comes from the others so that they still add up to the stock
                for (int q = 2; q >= 0 && amount > 0; q--)
                {
                    taken = Mathf.Min(buckets[q], amount);
                    buckets[q] -= taken;
                    amount -= taken;
                }
            }

            public readonly byte GetBestAvailableQuality(TransferManager.TransferReason reason, int threshold = 8000)
            {
                var buckets = GetQualityBuckets(reason);
                for (int q = 2; q >= 0; q--)
                {
                    if (buckets[q] >= threshold) return (byte)q;
                }
                // nothing reaches the threshold, use the bucket with the most stock
                int best = 0;
                for (int q = 1; q <= 2; q++)
                {
                    if (buckets[q] > buckets[best]) best = q;
                }
                return (byte)best;
            }
        }

        public static void Init()
        {
            CustomBuffers = [];
        }

        public static void Deinit()
        {
            CustomBuffers = [];
        }

        public static bool CustomBufferExist(ushort buildingID)
        {
            return CustomBuffers.ContainsKey(buildingID);
        }

        public static CustomBuffer GetCustomBuffer(ushort buildingID)
        {
            if(!CustomBuffers.TryGetValue(buildingID, out CustomBuffer buffer_struct))
            {
                buffer_struct = new CustomBuffer
                {
                    m_volumes = new float[RESOURCE_COUNT],
                    m_mealsSitDown = new float[4],
                    m_mealsDelivery = new float[4],
                    m_qualityBuckets = [],
                    m_animalVariationIndex = 0
                };
                CustomBuffers.Add(buildingID, buffer_struct);
            }
            else if (buffer_struct.m_qualityBuckets == null)
            {
                // the buffer is a copy, so store the new buckets in the dictionary too
                buffer_struct.m_qualityBuckets = [];
                CustomBuffers[buildingID] = buffer_struct;
            }
            return buffer_struct;
        }

        // Only for reading, adds nothing when the building has no buffer yet. The panels run on another thread than the simulation, so they use this one.
        public static CustomBuffer ReadCustomBuffer(ushort buildingID)
        {
            if (CustomBuffers.TryGetValue(buildingID, out CustomBuffer buffer_struct))
            {
                return buffer_struct;
            }
            return new CustomBuffer
            {
                m_volumes = new float[RESOURCE_COUNT],
                m_mealsSitDown = new float[4],
                m_mealsDelivery = new float[4],
                m_qualityBuckets = [],
                m_animalVariationIndex = 0
            };
        }

        public static void SetCustomBuffer(ushort buildingID, CustomBuffer buffer_struct)
        {
            CustomBuffers[buildingID] = buffer_struct;
        }

        public static void RemoveCustomBuffer(ushort buildingID)
        {
            CustomBuffers.Remove(buildingID);
        }

        // In the order of the material ids. The places are saved with the city, so once the mod is released only add new ones at the end.
        public static int GetIndex(int materialId)
        {
            return materialId switch
            {
                13 => 0, // Oil
                14 => 1, // Ore
                15 => 2, // Logs
                16 => 3, // Grain
                17 => 4, // Goods
                19 => 5, // Coal
                31 => 6, // Petrol
                32 => 7, // Food
                37 => 8, // Lumber
                97 => 9, // AnimalProducts (RedMeat)
                98 => 10, // Flours
                99 => 11, // Paper
                100 => 12, // PlanedTimber
                101 => 13, // Petroleum
                102 => 14, // Plastics
                103 => 15, // Glass
                104 => 16, // Metals
                105 => 17, // LuxuryProducts (Jewelry)
                108 => 18, // Fish
                153 => 19, // Anchovy
                154 => 20, // Salmon
                155 => 21, // Shellfish
                156 => 22, // Tuna
                157 => 23, // Algae
                158 => 24, // Seaweed
                159 => 25, // Mussels
                160 => 26, // Trout
                161 => 27, // Milk
                162 => 28, // RawHides
                163 => 29, // Pork
                164 => 30, // Fruits
                165 => 31, // Vegetables
                166 => 32, // Wool
                167 => 33, // Cotton
                168 => 34, // Cows
                169 => 35, // HighlandCows
                170 => 36, // Sheep
                171 => 37, // Pigs
                172 => 38, // ProcessedVegetableOil
                173 => 39, // LiquidConcentrates
                174 => 40, // FishMeal
                175 => 41, // FishOil
                176 => 42, // ChemicalProducts
                177 => 43, // Leather
                178 => 44, // FoodProducts
                179 => 45, // BeverageProducts
                180 => 46, // BakedGoods
                181 => 47, // CannedFish
                182 => 48, // Furnitures
                183 => 49, // ElectronicProducts
                184 => 50, // IndustrialSteel
                185 => 51, // Tupperware
                186 => 52, // Toys
                187 => 53, // PrintedProducts
                188 => 54, // TissuePaper
                189 => 55, // Cloths
                190 => 56, // PetroleumProducts
                191 => 57, // Cars
                192 => 58, // ElectricCars
                193 => 59, // Footwear
                194 => 60, // HouseParts
                195 => 61, // Ship
                _ => -1,
            };
        }
    }
    
}
