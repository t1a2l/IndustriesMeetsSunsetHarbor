using ColossalFramework;
using ColossalFramework.DataBinding;
using ColossalFramework.Math;
using System;
using UnityEngine;
using IndustriesMeetsSunsetHarbor.Managers;
using ICities;
using System.Linq;
using TransferManagerCore;
using IndustriesMeetsSunsetHarbor.Utils;

namespace IndustriesMeetsSunsetHarbor.AI
{
    public class RestaurantAI : PlayerBuildingAI
    {
        [CustomizableProperty("Uneducated Workers", "Workers", 0)]
        public int m_workPlaceCount0 = 3;

        [CustomizableProperty("Educated Workers", "Workers", 1)]
        public int m_workPlaceCount1 = 2;

        [CustomizableProperty("Well Educated Workers", "Workers", 2)]
        public int m_workPlaceCount2 = 3;

        [CustomizableProperty("Highly Educated Workers", "Workers", 3)]
        public int m_workPlaceCount3 = 2;

        [CustomizableProperty("Low Wealth", "Visitors", 0)]
        public int m_visitPlaceCount0 = 10;

        [CustomizableProperty("Medium Wealth", "Visitors", 1)]
        public int m_visitPlaceCount1 = 10;

        [CustomizableProperty("High Wealth", "Visitors", 2)]
        public int m_visitPlaceCount2 = 10;

        [CustomizableProperty("Delivery Vehicle Count")]
        public int m_DeliveryVehicleCount = 4;

        [CustomizableProperty("Restaurant Accumulation")]
        public int m_restaurantAccumulation = 100;

        [CustomizableProperty("Noise Accumulation")]
        public int m_noiseAccumulation;

        [CustomizableProperty("Restaurant Radius")]
        public float m_restaurantRadius = 400f;

        [CustomizableProperty("Noise Radius")]
        public float m_noiseRadius = 200f;

        [CustomizableProperty("Input Resource Capacity 1")]
        public float m_inputCapacity1 = 100;

        [CustomizableProperty("Input Resource Capacity 2")]
        public float m_inputCapacity2 = 100;

        [CustomizableProperty("Input Resource Capacity 3")]
        public float m_inputCapacity3 = 50;

        [CustomizableProperty("Input Resource Capacity 4")]
        public float m_inputCapacity4 = 50;

        [CustomizableProperty("Input Resource Capacity 5")]
        public float m_inputCapacity5 = 50;

        [CustomizableProperty("Input Resource Capacity 6")]
        public float m_inputCapacity6 = 50;

        [CustomizableProperty("Input Resource Capacity 7")]
        public float m_inputCapacity7 = 50;

        [CustomizableProperty("Input Resource Capacity 8")]
        public float m_inputCapacity8 = 50;

        [CustomizableProperty("Output Delivery Meals Count")]
        public int m_outputDeliveryMealsCount = 50;

        [CustomizableProperty("Output Meals Count")]
        public int m_outputMealsCount = 100;

        [CustomizableProperty("Meal Names")] // ["Burger", "Pasta", "Steak", "Salad"]
        public string[] m_mealNames = new string[4];

        [CustomizableProperty("Meal Recipes")] // 4 meals × 8 ingredients = 32 slots
        public float[] m_mealRecipes = new float[32];

        [NonSerialized]
        public bool m_canCookMeal1;

        [NonSerialized]
        public bool m_canCookMeal2;

        [NonSerialized]
        public bool m_canCookMeal3;

        [NonSerialized]
        public bool m_canCookMeal4;

        [CustomizableProperty("Input Resource Threshold")]
        public float m_resourceThreshold = 20;

        [CustomizableProperty("Quality (values: 1-3 including 1 and 3)")]
        public int quality = 2;

        [CustomizableProperty("Allow Delivery")]
        public bool allow_delivery = true;

        public VehicleInfo delivery_vehicle;

        [CustomizableProperty("Input Resource 1")]
        public CustomTransferReason.Reason m_inputResource1 = CustomTransferReason.Reason.BeverageProducts;

        [CustomizableProperty("Input Resource 2")]
        public CustomTransferReason.Reason m_inputResource2 = CustomTransferReason.Reason.FoodProducts;

        [CustomizableProperty("Input Resource 3")]
        public CustomTransferReason.Reason m_inputResource3 = CustomTransferReason.Reason.None;

        [CustomizableProperty("Input Resource 4")]
        public CustomTransferReason.Reason m_inputResource4 = CustomTransferReason.Reason.None;

        [CustomizableProperty("Input Resource 5")]
        public CustomTransferReason.Reason m_inputResource5 = CustomTransferReason.Reason.None;

        [CustomizableProperty("Input Resource 6")]
        public CustomTransferReason.Reason m_inputResource6 = CustomTransferReason.Reason.None;

        [CustomizableProperty("Input Resource 7")]
        public CustomTransferReason.Reason m_inputResource7 = CustomTransferReason.Reason.None;

        [CustomizableProperty("Input Resource 8")]
        public CustomTransferReason.Reason m_inputResource8 = CustomTransferReason.Reason.None;

        [CustomizableProperty("Delivery Output Resource")]
        public CustomTransferReason.Reason m_outputResource1 = CustomTransferReason.Reason.MealsDeliveryLow; // food delivery

        [CustomizableProperty("Food Output Resource")]
        public CustomTransferReason.Reason m_outputResource2 = CustomTransferReason.Reason.MealsLow; // eat in place

        public float GetRecipeIngredient(int mealIndex, int ingredientIndex) => m_mealRecipes[mealIndex * 8 + ingredientIndex];

        public void SetRecipeIngredient(int mealIndex, int ingredientIndex, float value) => m_mealRecipes[mealIndex * 8 + ingredientIndex] = value;

        public override Color GetColor(ushort buildingID, ref Building data, InfoManager.InfoMode infoMode, InfoManager.SubInfoMode subInfoMode)
        {
            if (infoMode == RestaurantInfo.Mode)
            {
                if ((data.m_flags & Building.Flags.Active) != 0)
                {
                    return Singleton<InfoManager>.instance.m_properties.m_modeProperties[(int)infoMode].m_activeColor;
                }
                return Singleton<InfoManager>.instance.m_properties.m_modeProperties[(int)infoMode].m_inactiveColor;
            }
            switch (infoMode)
            {
                case InfoManager.InfoMode.Connections:
                    switch (subInfoMode)
                    {
                        case InfoManager.SubInfoMode.Default:
                            if (m_inputResource1 != CustomTransferReason.Reason.None && ((uint)(data.m_tempImport | data.m_finalImport) & (true ? 1u : 0u)) != 0)
                            {
                                return Singleton<TransferManager>.instance.m_properties.m_resourceColors[(int)m_inputResource1];
                            }
                            if (m_inputResource2 != CustomTransferReason.Reason.None && ((uint)(data.m_tempImport | data.m_finalImport) & 2u) != 0)
                            {
                                return Singleton<TransferManager>.instance.m_properties.m_resourceColors[(int)m_inputResource2];
                            }
                            if (m_inputResource3 != CustomTransferReason.Reason.None && ((uint)(data.m_tempImport | data.m_finalImport) & 4u) != 0)
                            {
                                return Singleton<TransferManager>.instance.m_properties.m_resourceColors[(int)m_inputResource3];
                            }
                            if (m_inputResource4 != CustomTransferReason.Reason.None && ((uint)(data.m_tempImport | data.m_finalImport) & 8u) != 0)
                            {
                                return Singleton<TransferManager>.instance.m_properties.m_resourceColors[(int)m_inputResource4];
                            }
                            if (m_inputResource5 != CustomTransferReason.Reason.None && ((uint)(data.m_tempImport | data.m_finalImport) & 16u) != 0)
                            {
                                return Singleton<TransferManager>.instance.m_properties.m_resourceColors[(int)m_inputResource5];
                            }
                            if (m_inputResource6 != CustomTransferReason.Reason.None && ((uint)(data.m_tempImport | data.m_finalImport) & 32u) != 0)
                            {
                                return Singleton<TransferManager>.instance.m_properties.m_resourceColors[(int)m_inputResource6];
                            }
                            if (m_inputResource7 != CustomTransferReason.Reason.None && ((uint)(data.m_tempImport | data.m_finalImport) & 64u) != 0)
                            {
                                return Singleton<TransferManager>.instance.m_properties.m_resourceColors[(int)m_inputResource7];
                            }
                            if (m_inputResource8 != CustomTransferReason.Reason.None && ((uint)(data.m_tempImport | data.m_finalImport) & 64u) != 0)
                            {
                                return Singleton<TransferManager>.instance.m_properties.m_resourceColors[(int)m_inputResource8];
                            }
                            break;
                        case InfoManager.SubInfoMode.WaterPower:
                        {
                            if (m_outputResource1 != CustomTransferReason.Reason.None && (data.m_tempExport != 0 || data.m_finalExport != 0))
                            {
                                return Singleton<TransferManager>.instance.m_properties.m_resourceColors[(int)m_outputResource1];
                            }
                            if (m_outputResource2 != CustomTransferReason.Reason.None && (data.m_tempExport != 0 || data.m_finalExport != 0))
                            {
                                return Singleton<TransferManager>.instance.m_properties.m_resourceColors[(int)m_outputResource2];
                            }
                            if (DistrictPark.IsPedestrianReason((TransferManager.TransferReason)m_outputResource1, out var index1))
                            {
                                byte park = Singleton<DistrictManager>.instance.GetPark(data.m_position);
                                if (park != 0 && Singleton<DistrictManager>.instance.m_parks.m_buffer[park].IsPedestrianZone && (Singleton<DistrictManager>.instance.m_parks.m_buffer[park].m_tempExport[index1] != 0 || Singleton<DistrictManager>.instance.m_parks.m_buffer[park].m_finalExport[index1] != 0))
                                {
                                    return Singleton<TransferManager>.instance.m_properties.m_resourceColors[(int)m_outputResource1];
                                }
                            }
                            if (DistrictPark.IsPedestrianReason((TransferManager.TransferReason)m_outputResource2, out var index2))
                            {
                                byte park = Singleton<DistrictManager>.instance.GetPark(data.m_position);
                                if (park != 0 && Singleton<DistrictManager>.instance.m_parks.m_buffer[park].IsPedestrianZone && (Singleton<DistrictManager>.instance.m_parks.m_buffer[park].m_tempExport[index2] != 0 || Singleton<DistrictManager>.instance.m_parks.m_buffer[park].m_finalExport[index2] != 0))
                                {
                                    return Singleton<TransferManager>.instance.m_properties.m_resourceColors[(int)m_outputResource2];
                                }
                            }
                            break;
                        }
                    }
                    return Singleton<InfoManager>.instance.m_properties.m_neutralColor;
                case InfoManager.InfoMode.BuildingLevel:
                    if (ShowConsumption(buildingID, ref data))
                    {
                        Color a = Singleton<ZoneManager>.instance.m_properties.m_zoneColors[4];
                        Color b = Singleton<ZoneManager>.instance.m_properties.m_zoneColors[5];
                        Color color = Color.Lerp(a, b, 0.5f) * 0.5f;
                        if (m_info.m_class.isCommercialLowGeneric || m_info.m_class.isCommercialHighGenegic || m_info.m_class.isCommercialWallToWall)
                        {
                            return Color.Lerp(Singleton<InfoManager>.instance.m_properties.m_neutralColor, color, 0.333f + (float)(int)data.m_level * 0.333f);
                        }
                        return color;
                    }
                    return Singleton<InfoManager>.instance.m_properties.m_neutralColor;
                case InfoManager.InfoMode.Tourism:
                    if (ShowConsumption(buildingID, ref data))
                    {
                        switch (subInfoMode)
                        {
                            case InfoManager.SubInfoMode.Default:
                                if (data.m_tempExport != 0 || data.m_finalExport != 0)
                                {
                                    return CommonBuildingAI.GetTourismColor(Mathf.Max(data.m_tempExport, data.m_finalExport));
                                }
                                return Singleton<InfoManager>.instance.m_properties.m_neutralColor;
                            case InfoManager.SubInfoMode.WaterPower:
                            {
                                DistrictManager instance = Singleton<DistrictManager>.instance;
                                byte district = instance.GetDistrict(data.m_position);
                                DistrictPolicies.CityPlanning cityPlanningPolicies = instance.m_districts.m_buffer[district].m_cityPlanningPolicies;
                                DistrictPolicies.Taxation taxationPolicies = instance.m_districts.m_buffer[district].m_taxationPolicies;
                                int taxRate = GetTaxRate(ref data, taxationPolicies);
                                GetAccumulation(new Randomizer(buildingID), data.m_adults * 100, taxRate, cityPlanningPolicies, taxationPolicies, out var _, out var attractiveness);
                                if (attractiveness != 0)
                                {
                                    return CommonBuildingAI.GetAttractivenessColor(attractiveness);
                                }
                                return Singleton<InfoManager>.instance.m_properties.m_neutralColor;
                            }
                            default:
                                return Singleton<InfoManager>.instance.m_properties.m_neutralColor;
                        }
                    }
                    return Singleton<InfoManager>.instance.m_properties.m_neutralColor;
                case InfoManager.InfoMode.Financial:
                    if (subInfoMode == InfoManager.SubInfoMode.WaterPower)
                    {
                        Singleton<ImmaterialResourceManager>.instance.CheckLocalResource(ImmaterialResourceManager.Resource.CashCollecting, data.m_position, out var local);
                        return Color.Lerp(Singleton<InfoManager>.instance.m_properties.m_modeProperties[(int)infoMode].m_negativeColorB, Singleton<InfoManager>.instance.m_properties.m_modeProperties[(int)infoMode].m_targetColor, Mathf.Clamp01((float)local * 0.01f));
                    }
                    return Singleton<InfoManager>.instance.m_properties.m_neutralColor;
                case InfoManager.InfoMode.NoisePollution:
                {
                    int noiseAccumulation = m_noiseAccumulation;
                    return CommonBuildingAI.GetNoisePollutionColor(noiseAccumulation);
                }
                default:
                    return base.GetColor(buildingID, ref data, infoMode, subInfoMode);
            }
        }

        private int GetTaxRate(ref Building buildingData, DistrictPolicies.Taxation taxationPolicies)
        {
            return Singleton<EconomyManager>.instance.GetTaxRate(m_info.m_class.m_service, m_info.m_class.m_subService, (ItemClass.Level)buildingData.m_level, taxationPolicies);
        }

        public override int GetResourceRate(ushort buildingID, ref Building data, ImmaterialResourceManager.Resource resource)
        {
            if (resource == ImmaterialResourceManager.Resource.NoisePollution)
            {
                return m_noiseAccumulation;
            }
            return base.GetResourceRate(buildingID, ref data, resource);
        }

        public override void GetPlacementInfoMode(out InfoManager.InfoMode mode, out InfoManager.SubInfoMode subMode, float elevation)
        {
            mode = RestaurantInfo.Mode;
            subMode = InfoManager.SubInfoMode.Default;
        }

        public override void CreateBuilding(ushort buildingID, ref Building data)
        {
            base.CreateBuilding(buildingID, ref data);
            int workCount = m_workPlaceCount0 + m_workPlaceCount1 + m_workPlaceCount2 + m_workPlaceCount3;
            int visitorCount = m_visitPlaceCount0 + m_visitPlaceCount1 + m_visitPlaceCount2;
            Singleton<CitizenManager>.instance.CreateUnits(out data.m_citizenUnits, ref Singleton<SimulationManager>.instance.m_randomizer, buildingID, 0, 0, workCount, visitorCount, 0, 0);
        }

        public override void BuildingLoaded(ushort buildingID, ref Building data, uint version)
        {
            base.BuildingLoaded(buildingID, ref data, version);
            int workCount = m_workPlaceCount0 + m_workPlaceCount1 + m_workPlaceCount2 + m_workPlaceCount3;
            int visitorCount = m_visitPlaceCount0 + m_visitPlaceCount1 + m_visitPlaceCount2;
            EnsureCitizenUnits(buildingID, ref data, 0, workCount, visitorCount, 0);
        }

        public override void ReleaseBuilding(ushort buildingID, ref Building data)
        {
            base.ReleaseBuilding(buildingID, ref data);
        }

        public override void EndRelocating(ushort buildingID, ref Building data)
        {
            base.EndRelocating(buildingID, ref data);
            int workCount = m_workPlaceCount0 + m_workPlaceCount1 + m_workPlaceCount2 + m_workPlaceCount3;
            int visitorCount = m_visitPlaceCount0 + m_visitPlaceCount1 + m_visitPlaceCount2;
            EnsureCitizenUnits(buildingID, ref data, 0, workCount, visitorCount, 0);
        }

        protected override void ManualActivation(ushort buildingID, ref Building buildingData)
        {
            Vector3 position = buildingData.m_position;
            position.y += m_info.m_size.y;
            Singleton<NotificationManager>.instance.AddEvent(NotificationEvent.Type.GainTaxes, position, 1.5f);
            Singleton<NotificationManager>.instance.AddWaveEvent(buildingData.m_position, NotificationEvent.Type.GainHappiness, ImmaterialResourceManager.Resource.DeathCare, m_restaurantAccumulation, m_restaurantRadius);
        }

        protected override void ManualDeactivation(ushort buildingID, ref Building buildingData)
        {
            if ((buildingData.m_flags & Building.Flags.Collapsed) != 0)
            {
                Singleton<NotificationManager>.instance.AddWaveEvent(buildingData.m_position, NotificationEvent.Type.Happy, ImmaterialResourceManager.Resource.Abandonment, -buildingData.Width * buildingData.Length, 64f);
            }
            else if (m_restaurantAccumulation != 0)
            {
                Vector3 position = buildingData.m_position;
                position.y += m_info.m_size.y;
                Singleton<NotificationManager>.instance.AddEvent(NotificationEvent.Type.LoseHappiness, position, 1.5f);
                Singleton<NotificationManager>.instance.AddWaveEvent(buildingData.m_position, NotificationEvent.Type.Sad, ImmaterialResourceManager.Resource.DeathCare, -m_restaurantAccumulation, m_restaurantRadius);
            }

        }

        public override void SimulationStep(ushort buildingID, ref Building buildingData, ref Building.Frame frameData)
        {
            base.SimulationStep(buildingID, ref buildingData, ref frameData);
            CalculateRestaurantIncome(buildingID, ref buildingData);
            var CurrentGameTime = SimulationManager.instance.m_currentGameTime;
            var RestaurantSitDown = RestaurantManager.GetRestaurantSitDownsList(buildingID);
            // customers that left or no longer exist are not waiting for a meal
            RestaurantSitDown.RemoveAll(item => !IsCitizenInRestaurant(buildingID, item.citizenId));
            foreach (var item in RestaurantSitDown.ToList())
            {
                // not enough storage check if 30 minutes have passed
                if (CurrentGameTime >= item.enterTime.AddMinutes(30))
                {
                    var reason = GetShoppingReason();
                    TransferManager.TransferOffer offer = default;
                    offer.Priority = Singleton<SimulationManager>.instance.m_randomizer.Int32(8u);
                    offer.Citizen = item.citizenId;
                    offer.Position = Singleton<BuildingManager>.instance.m_buildings.m_buffer[buildingID].m_position;
                    offer.Amount = 1;
                    offer.Active = true;
                    Singleton<TransferManager>.instance.AddIncomingOffer(reason, offer);
                    RestaurantSitDown.Remove(item);
                }
                else
                {
                    // while 30 minutes has not passed try to cook meals for customer
                    var meal_cooked = CookMeal(buildingID, false, item.mealType);
                    if (meal_cooked)
                    {
                        EatMeal(buildingID, ref buildingData, item.citizenId, item.mealType);
                        RestaurantSitDown.Remove(item);
                    }
                }
                RestaurantManager.SetRestaurantSitDownsList(buildingID, RestaurantSitDown);
            }
            
            int count = 0;
            int cargo = 0;
            int capacity = 0;
            int outside = 0;
            base.CalculateOwnVehicles(buildingID, ref buildingData, (TransferManager.TransferReason)m_outputResource1, ref count, ref cargo, ref capacity, ref outside);
            if (count < m_DeliveryVehicleCount)
            {
                RestaurantManager.SetWaitingForDeliveryVehicleTimer(buildingID, CurrentGameTime.AddMinutes(30));
            }
            else
            {
                // no delivery vehicles avaliable 
                var DeliveriesList = RestaurantManager.GetRestaurantDeliveriesList(buildingID);
                if (CurrentGameTime >= RestaurantManager.GetWaitingForDeliveryVehicleTimer(buildingID))
                {
                    // 30 minutes have passed clear all deliveries with no vehicle assigned to them
                    RestaurantManager.RemoveDeliveries(buildingID, item => item.deliveryVehicleId == 0);
                }
                else
                {
                    //  while 30 minutes has not passed try to cook meals for all the deliveries
                    for (var i = 0; i < DeliveriesList.Count; i++)
                    {
                        var delivery = DeliveriesList[i];
                        if (delivery.mealCooked == false)
                        {
                            var delivery_meal_cooked = CookMeal(buildingID, true, delivery.mealType);
                            if (delivery_meal_cooked)
                            {
                                delivery.mealCooked = true;
                                DeliveriesList[i] = delivery;
                            }
                        }
                    }
                }
                RestaurantManager.SetRestaurantDeliveriesList(buildingID, DeliveriesList);
            }
        }

        public override void StartTransfer(ushort buildingID, ref Building data, TransferManager.TransferReason material, TransferManager.TransferOffer offer)
        {
            if (material == (TransferManager.TransferReason)CustomTransferReason.Reason.MealsDeliveryLow ||
                material == (TransferManager.TransferReason)CustomTransferReason.Reason.MealsDeliveryMedium ||
                material == (TransferManager.TransferReason)CustomTransferReason.Reason.MealsDeliveryHigh)
            {
                uint citizen = offer.Citizen;
                ushort buildingByLocation = Singleton<CitizenManager>.instance.m_citizens.m_buffer[(int)(UIntPtr)citizen].GetBuildingByLocation();
                // new citizen order
                var DeliveriesList = RestaurantManager.GetRestaurantDeliveriesList(buildingID);

                int mealType = ChooseMealType();

                var NewDelivery = new RestaurantManager.RestaurantDeliveryData
                {
                    deliveryVehicleId = 0,
                    buildingId = buildingByLocation,
                    citizenId = citizen,
                    restaurantId = buildingID,
                    mealCooked = false,
                    mealType = mealType
                };

                bool delivery_meal_cooked = CookMeal(buildingID, true, mealType);
                if (delivery_meal_cooked)
                {
                    NewDelivery.mealCooked = true;
                }
                RestaurantManager.AddDelivery(buildingID, NewDelivery);
                var count = 0;
                var cargo = 0;
                var capacity = 0;
                var outside = 0;
                base.CalculateOwnVehicles(buildingID, ref data, material, ref count, ref cargo, ref capacity, ref outside);
                // check if we got to the number of orders the vehicle can carry and that not all vehicles are out
                // get a list of indexes where vehicle id is 0 and a meal was cooked and building and citizen exist
                var DeliveriesWithNoVehicleIndexList = Enumerable.Range(0, DeliveriesList.Count).Where(i => DeliveriesList[i].deliveryVehicleId == 0 && DeliveriesList[i].mealCooked == true && DeliveriesList[i].buildingId != 0 && DeliveriesList[i].citizenId != 0).ToList();
                // only send a vehicle when there is a cooked meal for it to take
                if (delivery_vehicle != null && DeliveriesWithNoVehicleIndexList.Count > 0 && !CheckIfDeliveryOrderInProgress(buildingID) && count < m_DeliveryVehicleCount)
                {
                    Array16<Vehicle> vehicles = Singleton<VehicleManager>.instance.m_vehicles;
                    if (Singleton<VehicleManager>.instance.CreateVehicle(out var vehicle, ref Singleton<SimulationManager>.instance.m_randomizer, delivery_vehicle, data.m_position, material, transferToSource: false, transferToTarget: true))
                    {
                        var first_delivery = false;
                        RestaurantManager.RestaurantDeliveryData deliveryData = new()
                        {
                            deliveryVehicleId = 0,
                            buildingId = 0,
                            citizenId = 0,
                            restaurantId = 0,
                            mealCooked = false
                        };
                        // assign the new delivery vehicle id to all the orders
                        foreach (var deliveryIndex in DeliveriesWithNoVehicleIndexList)
                        {
                            var item = DeliveriesList[deliveryIndex];
                            item.deliveryVehicleId = vehicle;
                            DeliveriesList[deliveryIndex] = item;
                            if (!first_delivery)
                            {
                                // assign first order to drive to
                                deliveryData = item;
                                first_delivery = true;
                            }
                        }
                        if (first_delivery)
                        {
                            // go to first delivery
                            delivery_vehicle.m_vehicleAI.SetSource(vehicle, ref vehicles.m_buffer[vehicle], buildingID);
                            delivery_vehicle.m_vehicleAI.SetTarget(vehicle, ref vehicles.m_buffer[vehicle], deliveryData.buildingId);
                        }
                    }
                }
            }
        }

        public override void ModifyMaterialBuffer(ushort buildingID, ref Building data, TransferManager.TransferReason material, ref int amountDelta)
        {
            if(material == TransferManager.TransferReason.None)
            {
                base.ModifyMaterialBuffer(buildingID, ref data, material, ref amountDelta);
                return;
            }

            CustomTransferReason.Reason reason = (CustomTransferReason.Reason)material;

            var custom_buffers = CustomBuffersManager.GetCustomBuffer(buildingID);
            switch (reason)
            {
                case CustomTransferReason.Reason.Cash:
                {
                    int cashBuffer = data.m_cashBuffer;
                    amountDelta = Mathf.Clamp(amountDelta, -cashBuffer, 0);
                    data.m_cashBuffer = cashBuffer + amountDelta;
                    return;
                }
                default:
                    if (reason == m_inputResource1)
                    {
                        float m_customBuffer1 = custom_buffers.Get((int)reason);
                        amountDelta = (int)Mathf.Clamp(amountDelta, -m_customBuffer1, m_inputCapacity1 - m_customBuffer1);
                        m_customBuffer1 += amountDelta;
                        custom_buffers.Set((int)reason, m_customBuffer1);
                    }
                    else if (reason == m_inputResource2)
                    {
                        float m_customBuffer2 = custom_buffers.Get((int)reason);
                        amountDelta = (int)Mathf.Clamp(amountDelta, -m_customBuffer2, m_inputCapacity2 - m_customBuffer2);
                        m_customBuffer2 += amountDelta;
                        custom_buffers.Set((int)reason, m_customBuffer2);
                    }
                    else if (reason == m_inputResource3)
                    {
                        float m_customBuffer3 = custom_buffers.Get((int)reason);
                        amountDelta = (int)Mathf.Clamp(amountDelta, -m_customBuffer3, m_inputCapacity3 - m_customBuffer3);
                        m_customBuffer3 += amountDelta;
                        custom_buffers.Set((int)reason, m_customBuffer3);
                    }
                    else if (reason == m_inputResource4)
                    {
                        float m_customBuffer4 = custom_buffers.Get((int)reason);
                        amountDelta = (int)Mathf.Clamp(amountDelta, -m_customBuffer4, m_inputCapacity4 - m_customBuffer4);
                        m_customBuffer4 += amountDelta;
                        custom_buffers.Set((int)reason, m_customBuffer4);
                    }
                    else if(reason == m_inputResource5)
                    {
                        float m_customBuffer5 = custom_buffers.Get((int)reason);
                        amountDelta = (int)Mathf.Clamp(amountDelta, -m_customBuffer5, m_inputCapacity5 - m_customBuffer5);
                        m_customBuffer5 += amountDelta;
                        custom_buffers.Set((int)reason, m_customBuffer5);
                    }
                    else if (reason == m_inputResource6)
                    {
                        float m_customBuffer6 = custom_buffers.Get((int)reason);
                        amountDelta = (int)Mathf.Clamp(amountDelta, -m_customBuffer6, m_inputCapacity6 - m_customBuffer6);
                        m_customBuffer6 += amountDelta;
                        custom_buffers.Set((int)reason, m_customBuffer6);
                    }
                    else if (reason == m_inputResource7)
                    {
                        float m_customBuffer7 = custom_buffers.Get((int)reason);
                        amountDelta = (int)Mathf.Clamp(amountDelta, -m_customBuffer7, m_inputCapacity7 - m_customBuffer7);
                        m_customBuffer7 += amountDelta;
                        custom_buffers.Set((int)reason, m_customBuffer7);
                    }
                    else if (reason == m_inputResource8)
                    {
                        float m_customBuffer8 = custom_buffers.Get((int)reason);
                        amountDelta = (int)Mathf.Clamp(amountDelta, -m_customBuffer8, m_inputCapacity8 - m_customBuffer8);
                        m_customBuffer8 += amountDelta;
                        custom_buffers.Set((int)reason, m_customBuffer8);
                    }
                    else
                    {
                        base.ModifyMaterialBuffer(buildingID, ref data, material, ref amountDelta);
                    }
                    CustomBuffersManager.SetCustomBuffer(buildingID, custom_buffers);
                    break;
            }
        }

        public override void BuildingDeactivated(ushort buildingID, ref Building data)
        {
            TransferManager.TransferOffer offer = default;
            offer.Building = buildingID;
            if (m_inputResource1 != CustomTransferReason.Reason.None)
            {
                Singleton<TransferManager>.instance.RemoveIncomingOffer((TransferManager.TransferReason)m_inputResource1, offer);
            }
            if (m_inputResource2 != CustomTransferReason.Reason.None)
            {
                Singleton<TransferManager>.instance.RemoveIncomingOffer((TransferManager.TransferReason)m_inputResource2, offer);
            }
            if (m_inputResource3 != CustomTransferReason.Reason.None)
            {
                Singleton<TransferManager>.instance.RemoveIncomingOffer((TransferManager.TransferReason)m_inputResource3, offer);
            }
            if (m_inputResource4 != CustomTransferReason.Reason.None)
            {
                Singleton<TransferManager>.instance.RemoveIncomingOffer((TransferManager.TransferReason)m_inputResource4, offer);
            }
            if (m_inputResource5 != CustomTransferReason.Reason.None)
            {
                Singleton<TransferManager>.instance.RemoveIncomingOffer((TransferManager.TransferReason)m_inputResource5, offer);
            }
            if (m_inputResource6 != CustomTransferReason.Reason.None)
            {
                Singleton<TransferManager>.instance.RemoveIncomingOffer((TransferManager.TransferReason)m_inputResource6, offer);
            }
            if (m_inputResource7 != CustomTransferReason.Reason.None)
            {
                Singleton<TransferManager>.instance.RemoveIncomingOffer((TransferManager.TransferReason)m_inputResource7, offer);
            }
            if (m_inputResource8 != CustomTransferReason.Reason.None)
            {
                Singleton<TransferManager>.instance.RemoveIncomingOffer((TransferManager.TransferReason)m_inputResource8, offer);
            }
            if (m_outputResource1 != CustomTransferReason.Reason.None)
            {
                Singleton<TransferManager>.instance.RemoveOutgoingOffer((TransferManager.TransferReason)m_outputResource1, offer);
            }
            if (m_outputResource2 != CustomTransferReason.Reason.None)
            {
                Singleton<TransferManager>.instance.RemoveOutgoingOffer((TransferManager.TransferReason)m_outputResource2, offer);
            }
            RestaurantManager.RemoveDeliveries(buildingID, item => true);
            var SitDownsLine = RestaurantManager.GetRestaurantSitDownsList(buildingID);
            SitDownsLine.Clear();
            RestaurantManager.SetRestaurantSitDownsList(buildingID, SitDownsLine);
            base.BuildingDeactivated(buildingID, ref data);
        }

        public override float GetCurrentRange(ushort buildingID, ref Building data)
        {
            int num = data.m_productionRate;
            if ((data.m_flags & (Building.Flags.Evacuating | Building.Flags.Active)) != Building.Flags.Active)
            {
                num = 0;
            }
            else if ((data.m_flags & Building.Flags.RateReduced) != 0)
            {
                num = Mathf.Min(num, 50);
            }
            int budget = Singleton<EconomyManager>.instance.GetBudget(m_info.m_class);
            num = PlayerBuildingAI.GetProductionRate(num, budget);
            return (float)num * m_restaurantRadius * 0.01f;
        }

        public override void VisitorEnter(ushort buildingID, ref Building data, uint citizen)
        {
            int mealType = ChooseMealType();
            bool meal_cooked = CookMeal(buildingID, false, mealType);
            if (meal_cooked)
            {
                // meal was cooked - citizen eats the meal
                EatMeal(buildingID, ref data, citizen, mealType);
            }
            else
            {
                // meal was not cooked add him to the waiting sit down customers list
                var RestaurantCustomer = RestaurantManager.GetRestaurantSitDownsList(buildingID);
                var NewCustomer = new RestaurantManager.RestaurantSitDownData
                {
                    citizenId = citizen,
                    mealType = mealType,
                    enterTime = SimulationManager.instance.m_currentGameTime
                };
                RestaurantCustomer.Add(NewCustomer);
                RestaurantManager.SetRestaurantSitDownsList(buildingID, RestaurantCustomer);
            }
            base.VisitorEnter(buildingID, ref data, citizen);
        }

        protected override void ProduceGoods(ushort buildingID, ref Building buildingData, ref Building.Frame frameData, int productionRate, int finalProductionRate, ref Citizen.BehaviourData behaviour, int aliveWorkerCount, int totalWorkerCount, int workPlaceCount, int aliveVisitorCount, int totalVisitorCount, int visitPlaceCount)
        {
            DistrictManager instance = Singleton<DistrictManager>.instance;
            byte district = instance.GetDistrict(buildingData.m_position);
            DistrictPolicies.Services servicePolicies = instance.m_districts.m_buffer[(int)district].m_servicePolicies;
            District[] buffer = instance.m_districts.m_buffer;
            byte b = district;
            buffer[(int)b].m_servicePoliciesEffect = buffer[(int)b].m_servicePoliciesEffect | (servicePolicies & (DistrictPolicies.Services.PowerSaving | DistrictPolicies.Services.WaterSaving | DistrictPolicies.Services.SmokeDetectors | DistrictPolicies.Services.Recycling | DistrictPolicies.Services.RecreationalUse | DistrictPolicies.Services.ExtraInsulation | DistrictPolicies.Services.NoElectricity | DistrictPolicies.Services.OnlyElectricity | DistrictPolicies.Services.FreeWifi));
            Notification.ProblemStruct problemStruct = Notification.RemoveProblems(buildingData.m_problems, Notification.Problem1.NoResources | Notification.Problem1.NoPlaceforGoods | Notification.Problem1.NoInputProducts | Notification.Problem1.NoFishingGoods);
            int num = productionRate * m_restaurantAccumulation / 100;
            if (num != 0)
            {
                Singleton<ImmaterialResourceManager>.instance.AddResource(ImmaterialResourceManager.Resource.Shopping, num, buildingData.m_position, m_restaurantRadius);
            }
            var custom_buffers = CustomBuffersManager.GetCustomBuffer(buildingID);
            base.HandleDead(buildingID, ref buildingData, ref behaviour, totalWorkerCount + totalVisitorCount);
            int TempOutput = 0;
            if (m_inputResource1 != CustomTransferReason.Reason.None)
            {
                int CustomInputBuffer1 = (int)custom_buffers.Get((int)m_inputResource1);
                if (CustomInputBuffer1 < m_resourceThreshold)
                {
                    problemStruct = Notification.AddProblems(problemStruct, Notification.Problem1.NoInputProducts);
                }
                TempOutput = AddIncomingOffer(buildingID, ref buildingData, m_inputResource1, TempOutput, 1, CustomInputBuffer1, m_inputCapacity1);
            }
            if (m_inputResource2 != CustomTransferReason.Reason.None)
            {
                int CustomInputBuffer2 = (int)custom_buffers.Get((int)m_inputResource2);
                if (CustomInputBuffer2 < m_resourceThreshold)
                {
                    problemStruct = Notification.AddProblems(problemStruct, Notification.Problem1.NoInputProducts);
                }
                TempOutput = AddIncomingOffer(buildingID, ref buildingData, m_inputResource2, TempOutput, 2, CustomInputBuffer2, m_inputCapacity2);
            }
            if (m_inputResource3 != CustomTransferReason.Reason.None)
            {
                int CustomInputBuffer3 = (int)custom_buffers.Get((int)m_inputResource3);
                if (CustomInputBuffer3 < m_resourceThreshold)
                {
                    problemStruct = Notification.AddProblems(problemStruct, Notification.Problem1.NoInputProducts);
                }
                TempOutput = AddIncomingOffer(buildingID, ref buildingData, m_inputResource3, TempOutput, 4, CustomInputBuffer3, m_inputCapacity3);
            }
            if (m_inputResource4 != CustomTransferReason.Reason.None)
            {
                int CustomInputBuffer4 = (int)custom_buffers.Get((int)m_inputResource4);
                if (CustomInputBuffer4 < m_resourceThreshold)
                {
                    problemStruct = Notification.AddProblems(problemStruct, Notification.Problem1.NoInputProducts);
                }
                TempOutput = AddIncomingOffer(buildingID, ref buildingData, m_inputResource4, TempOutput, 8, CustomInputBuffer4, m_inputCapacity4);
            }
            if (m_inputResource5 != CustomTransferReason.Reason.None)
            {
                int CustomInputBuffer5 = (int)custom_buffers.Get((int)m_inputResource5);
                if (CustomInputBuffer5 < m_resourceThreshold)
                {
                    problemStruct = Notification.AddProblems(problemStruct, Notification.Problem1.NoInputProducts);
                }
                TempOutput = AddIncomingOffer(buildingID, ref buildingData, m_inputResource5, TempOutput, 16, CustomInputBuffer5, m_inputCapacity5);
            }
            if (m_inputResource6 != CustomTransferReason.Reason.None)
            {
                int CustomInputBuffer6 = (int)custom_buffers.Get((int)m_inputResource6);
                if (CustomInputBuffer6 < m_resourceThreshold)
                {
                    problemStruct = Notification.AddProblems(problemStruct, Notification.Problem1.NoInputProducts);
                }
                TempOutput = AddIncomingOffer(buildingID, ref buildingData, m_inputResource6, TempOutput, 32, CustomInputBuffer6, m_inputCapacity6);
            }
            if (m_inputResource7 != CustomTransferReason.Reason.None)
            {
                int CustomInputBuffer7 = (int)custom_buffers.Get((int)m_inputResource7);
                if (CustomInputBuffer7 < m_resourceThreshold)
                {
                    problemStruct = Notification.AddProblems(problemStruct, Notification.Problem1.NoInputProducts);
                }
                TempOutput = AddIncomingOffer(buildingID, ref buildingData, m_inputResource7, TempOutput, 64, CustomInputBuffer7, m_inputCapacity7);
            }
            if (m_inputResource8 != CustomTransferReason.Reason.None)
            {
                int CustomInputBuffer8 = (int)custom_buffers.Get((int)m_inputResource8);
                if (CustomInputBuffer8 < m_resourceThreshold)
                {
                    problemStruct = Notification.AddProblems(problemStruct, Notification.Problem1.NoInputProducts);
                }
                TempOutput = AddIncomingOffer(buildingID, ref buildingData, m_inputResource8, TempOutput, 128, CustomInputBuffer8, m_inputCapacity8);
            }
            buildingData.m_tempImport |= (byte)TempOutput;
            if (m_outputResource1 != CustomTransferReason.Reason.None && m_DeliveryVehicleCount != 0 && allow_delivery)
            {
                int count9 = 0;
                int cargo9 = 0;
                int capacity9 = 0;
                int outside9 = 0;
                base.CalculateOwnVehicles(buildingID, ref buildingData, (TransferManager.TransferReason)m_outputResource1, ref count9, ref cargo9, ref capacity9, ref outside9);
                buildingData.m_tempExport = (byte)Mathf.Clamp(outside9, buildingData.m_tempExport, 255);
                if (count9 < m_DeliveryVehicleCount)
                {
                    var material = TransferManager.TransferReason.None;
                    TransferManager.TransferOffer offer9 = default;
                    // the more delivery vehicles are free, the higher the priority. A home only starts to wait after its order is matched, so that can't be used here.
                    offer9.Priority = Mathf.Clamp((m_DeliveryVehicleCount - count9) * 8 / m_DeliveryVehicleCount, 1, 7);
                    offer9.Building = buildingID;
                    offer9.Position = buildingData.m_position;
                    offer9.Amount = 1;
                    offer9.Active = true;

                    if (quality == 1)
                    {
                        material = (TransferManager.TransferReason)CustomTransferReason.Reason.MealsDeliveryLow;
                    }
                    else if (quality == 2)
                    {
                        material = (TransferManager.TransferReason)CustomTransferReason.Reason.MealsDeliveryMedium;
                    }
                    else if (quality == 3)
                    {
                        material = (TransferManager.TransferReason)CustomTransferReason.Reason.MealsDeliveryHigh;
                    }
                    if (material != TransferManager.TransferReason.None)
                    {
                        Singleton<TransferManager>.instance.AddIncomingOffer(material, offer9);
                    }
                    if(delivery_vehicle == null)
                    {
                        CreateDeliveryOrder();
                    }
                    else if (!CheckIfDeliveryOrderInProgress(buildingID) && material != TransferManager.TransferReason.None)
                    {
                        CreateDeliveryOrder();
                    }
                }
            }
            if (m_outputResource2 != CustomTransferReason.Reason.None)
            {
                int totalGoods = m_outputMealsCount * 100;
                // people that are not visiting the building but have the oppertunity to visit if they want
                var citizenWhoCanVisit = Mathf.Max(0, visitPlaceCount - totalVisitorCount);
                var d = visitPlaceCount * 500;
                int f = Mathf.Max(d, totalGoods * 4);
                var g = f;
                if (finalProductionRate != 0)
                {
                    g = Mathf.Min(g, f - buildingData.m_customBuffer2);
                    finalProductionRate = Mathf.Max(0, Mathf.Min(finalProductionRate, (g * 200 + f - 1) / f));
                    int num11 = (visitPlaceCount * finalProductionRate + 9) / 10;
                    if (Singleton<SimulationManager>.instance.m_isNightTime)
                    {
                        num11 = num11 + 1 >> 1;
                    }
                    num11 = Mathf.Max(0, Mathf.Min(num11, g));
                    buildingData.m_customBuffer2 += (ushort)num11;
                    finalProductionRate = (num11 + 9) / 10;
                    int num28 = buildingData.m_customBuffer2 - aliveVisitorCount * 100;
                    if (num28 >= 100 && citizenWhoCanVisit > 0)
                    {
                        var material = TransferManager.TransferReason.None;
                        TransferManager.TransferOffer offer10 = default;
                        // the more meals are ready, the higher the priority, as in the game's shops
                        offer10.Priority = Mathf.Clamp(num28 * 8 / f, 1, 7);
                        offer10.Building = buildingID;
                        offer10.Position = buildingData.m_position;
                        offer10.Amount = Mathf.Min(num28 / 100, citizenWhoCanVisit);
                        offer10.Active = false;

                        if (quality == 1)
                        {
                            material = (TransferManager.TransferReason)CustomTransferReason.Reason.MealsLow;
                        }
                        else if (quality == 2)
                        {
                            material = (TransferManager.TransferReason)CustomTransferReason.Reason.MealsMedium;
                        }
                        else if (quality == 3)
                        {
                            material = (TransferManager.TransferReason)CustomTransferReason.Reason.MealsHigh;
                        }
                        if (material != TransferManager.TransferReason.None)
                        {
                            Singleton<TransferManager>.instance.AddOutgoingOffer(material, offer10);
                        }
                    }
                }
            }
            if (Singleton<LoadingManager>.instance.SupportsExpansion(Expansion.FinanceExpansion) && Singleton<UnlockManager>.instance.Unlocked(ItemClass.SubService.PoliceDepartmentBank) && buildingData.m_fireIntensity == 0)
            {
                int cashCapacity = 4000 * 4;
                if (cashCapacity != 0)
                {
                    int num54 = buildingData.m_cashBuffer;
                    if (num54 >= cashCapacity / 8 && Singleton<SimulationManager>.instance.m_randomizer.Int32(5U) == 0)
                    {
                        int num55 = 0;
                        int num56 = 0;
                        int num57 = 0;
                        int num58 = 0;
                        base.CalculateGuestVehicles(buildingID, ref buildingData, TransferManager.TransferReason.Cash, ref num55, ref num56, ref num57, ref num58);
                        num54 -= num57 - num56;
                        if (num54 >= cashCapacity / 8)
                        {
                            TransferManager.TransferOffer transferOffer3 = default;
                            transferOffer3.Priority = num54 * 8 / cashCapacity;
                            transferOffer3.Building = buildingID;
                            transferOffer3.Position = buildingData.m_position;
                            transferOffer3.Amount = 1;
                            Singleton<TransferManager>.instance.AddOutgoingOffer(TransferManager.TransferReason.Cash, transferOffer3);
                        }
                    }
                }
            }
            buildingData.m_problems = problemStruct;
            int healthAccumulation = 0;
            int wellbeingAccumulation = 0;
            if (behaviour.m_healthAccumulation != 0)
            {
                if (aliveWorkerCount + aliveVisitorCount != 0)
                {
                    healthAccumulation = (behaviour.m_healthAccumulation + (aliveWorkerCount + aliveVisitorCount >> 1)) / (aliveWorkerCount + aliveVisitorCount);
                }
            }
            if (behaviour.m_wellbeingAccumulation != 0)
            {
                if (aliveWorkerCount + aliveVisitorCount != 0)
                {
                    wellbeingAccumulation = (behaviour.m_wellbeingAccumulation + (aliveWorkerCount + aliveVisitorCount >> 1)) / (aliveWorkerCount + aliveVisitorCount);
                }
            }
            int happines = Citizen.GetHappiness(healthAccumulation, wellbeingAccumulation) * 15 / 100;
            if ((buildingData.m_problems & Notification.Problem1.MajorProblem).IsNone)
            {
                happines += 20;
            }
            if (buildingData.m_problems.IsNone)
            {
                happines += 25;
            }
            happines = Mathf.Clamp(happines, 0, 100);
            buildingData.m_happiness = (byte)happines;
            buildingData.m_citizenCount = (byte)(aliveWorkerCount + aliveVisitorCount);
            base.ProduceGoods(buildingID, ref buildingData, ref frameData, productionRate, finalProductionRate, ref behaviour, aliveWorkerCount, totalWorkerCount, workPlaceCount, aliveVisitorCount, totalVisitorCount, visitPlaceCount);
        }

        protected override bool CanEvacuate()
        {
            return m_workPlaceCount0 != 0 || m_workPlaceCount1 != 0 || m_workPlaceCount2 != 0 || m_workPlaceCount3 != 0;
        }

        public override void PlacementSucceeded()
        {
            Singleton<GuideManager>.instance.m_deathCareNeeded?.Deactivate();
        }

        public override string GetLocalizedTooltip()
        {
            string text = "";
            string text_water = LocaleFormatter.FormatGeneric("AIINFO_WATER_CONSUMPTION", GetWaterConsumption() * 16) + Environment.NewLine + LocaleFormatter.FormatGeneric("AIINFO_ELECTRICITY_CONSUMPTION", GetElectricityConsumption() * 16);
            if (m_outputResource1 != CustomTransferReason.Reason.None && m_DeliveryVehicleCount != 0)
            {
                text = Environment.NewLine + LocaleFormatter.FormatGeneric("AIINFO_INDUSTRY_VEHICLE_COUNT", m_DeliveryVehicleCount);
            }
            string baseTooltip = TooltipHelper.Append(base.GetLocalizedTooltip(), TooltipHelper.Format(LocaleFormatter.Info1, text_water, LocaleFormatter.Info2, text));
            if (m_outputResource2 != CustomTransferReason.Reason.None)
            {
                int num = m_workPlaceCount0 + m_workPlaceCount1 + m_workPlaceCount2 + m_workPlaceCount3;
                int num2 = m_visitPlaceCount0 + m_visitPlaceCount1 + m_visitPlaceCount2;
                baseTooltip = TooltipHelper.Append(baseTooltip, TooltipHelper.Format(LocaleFormatter.WorkplaceCount, LocaleFormatter.FormatGeneric("AIINFO_WORKPLACES_ACCUMULATION", num), LocaleFormatter.Info2, LocaleFormatter.FormatGeneric("AIINFO_VISITOR_CAPACITY", num2)));
            }
            bool flag1 = m_inputResource1 != CustomTransferReason.Reason.None;
            string text1 = (m_inputResource1 == CustomTransferReason.Reason.None) ? string.Empty : AtlasUtils.GetSpriteName(m_inputResource1);
            bool flag2 = m_inputResource2 != CustomTransferReason.Reason.None;
            string text2 = (m_inputResource2 == CustomTransferReason.Reason.None) ? string.Empty : AtlasUtils.GetSpriteName(m_inputResource2);
            bool flag3 = m_inputResource3 != CustomTransferReason.Reason.None;
            string text3 = (m_inputResource3 == CustomTransferReason.Reason.None) ? string.Empty : AtlasUtils.GetSpriteName(m_inputResource3);
            bool flag4 = m_inputResource4 != CustomTransferReason.Reason.None;
            string text4 = (m_inputResource4 == CustomTransferReason.Reason.None) ? string.Empty : AtlasUtils.GetSpriteName(m_inputResource4);
            bool flag5 = m_inputResource5 != CustomTransferReason.Reason.None;
            string text5 = (m_inputResource5 == CustomTransferReason.Reason.None) ? string.Empty : AtlasUtils.GetSpriteName(m_inputResource5);
            bool flag6 = m_inputResource6 != CustomTransferReason.Reason.None;
            string text6 = (m_inputResource6 == CustomTransferReason.Reason.None) ? string.Empty : AtlasUtils.GetSpriteName(m_inputResource6);
            bool flag7 = m_inputResource7 != CustomTransferReason.Reason.None;
            string text7 = (m_inputResource7 == CustomTransferReason.Reason.None) ? string.Empty : AtlasUtils.GetSpriteName(m_inputResource7);
            bool flag8 = m_inputResource8 != CustomTransferReason.Reason.None;
            string text8 = (m_inputResource8 == CustomTransferReason.Reason.None) ? string.Empty : AtlasUtils.GetSpriteName(m_inputResource8);
            string addTooltip = TooltipHelper.Format("arrowVisible", "true", "input1Visible", flag1.ToString(), "input2Visible", flag2.ToString(), "input3Visible", flag3.ToString(), "input4Visible", flag4.ToString(), "input5Visible", flag5.ToString(), "input6Visible", flag6.ToString(), "input7Visible", flag7.ToString(), "input8Visible", flag8.ToString(), "outputVisible", "true");
            string addTooltip2 = TooltipHelper.Format("input1", text1, "input2", text2, "input3", text3, "input4", text4, "input5", text5, "input6", text6, "input7", text7, "input8", text8, "output", "Meals");
            string addTooltip3 = TooltipHelper.Format("input1", text1, "input2", text2, "input3", text3, "input4", text4, "input5", text5, "input6", text6, "input7", text7, "input8", text8, "output", "DeliveryMeals");
            baseTooltip = TooltipHelper.Append(baseTooltip, addTooltip);
            baseTooltip = TooltipHelper.Append(baseTooltip, addTooltip2);
            return TooltipHelper.Append(baseTooltip, addTooltip3);
        }

        public override string GetLocalizedStats(ushort buildingID, ref Building data)
        {
            var custom_buffers = CustomBuffersManager.ReadCustomBuffer(buildingID);
            string text = "";
            if (m_outputResource1 != CustomTransferReason.Reason.None && m_DeliveryVehicleCount != 0)
            {
                int budget = Singleton<EconomyManager>.instance.GetBudget(m_info.m_class);
                int productionRate = GetProductionRate(100, budget);
                int delivery_vehicle_count = (productionRate * m_DeliveryVehicleCount + 99) / 100;
                int used_count = 0;
                int cargo = 0;
                int capacity = 0;
                int outside = 0;
                var material = m_outputResource1;
                if (quality == 1)
                {
                    material = CustomTransferReason.Reason.MealsDeliveryLow;
                }
                if (quality == 2)
                {
                    material = CustomTransferReason.Reason.MealsDeliveryMedium;
                }
                if (quality == 3)
                {
                    material = CustomTransferReason.Reason.MealsDeliveryHigh;
                }
                float delivery_meals_cooked = 0f;

                for (int i = 0; i < 4; i++)
                {
                    delivery_meals_cooked += custom_buffers.m_mealsDelivery[i];
                }

                base.CalculateOwnVehicles(buildingID, ref data, (TransferManager.TransferReason)material, ref used_count, ref cargo, ref capacity, ref outside);
                text = text + Environment.NewLine + "Delivery Vehicles In Use " + used_count + "/" + delivery_vehicle_count;
                text = text + Environment.NewLine + "Ordered Meals Cooked " + (int)delivery_meals_cooked;
            }
            if (m_outputResource2 != CustomTransferReason.Reason.None)
            {
                float customers_meals_cooked = 0f;

                for (int i = 0; i < 4; i++)
                {
                    customers_meals_cooked += custom_buffers.m_mealsSitDown[i];
                }

                text = text + Environment.NewLine + "Customers Meals Cooked " + (int)customers_meals_cooked;
            }
            return text;
        }

        private void GetAccumulation(Randomizer r, int productionRate, int taxRate, DistrictPolicies.CityPlanning cityPlanningPolicies, DistrictPolicies.Taxation taxationPolicies, out int entertainment, out int attractiveness)
        {
            if ((cityPlanningPolicies & DistrictPolicies.CityPlanning.NoLoudNoises) != 0)
            {
                entertainment = 25;
                attractiveness = 2;
            }
            else
            {
                entertainment = 50;
                attractiveness = 4;
            }
            if ((taxationPolicies & DistrictPolicies.Taxation.DontTaxLeisure) != 0)
            {
                entertainment += 50;
                attractiveness += 4;
            }
            else
            {
                entertainment += 50 / (taxRate + 1);
                attractiveness += 4 / ((taxRate >> 1) + 1);
            }
            if (entertainment != 0)
            {
                entertainment = (productionRate * entertainment + r.Int32(100u)) / 100;
            }
            if (attractiveness != 0)
            {
                attractiveness = (productionRate * attractiveness + r.Int32(100u)) / 100;
            }
            attractiveness = UniqueFacultyAI.IncreaseByBonus(UniqueFacultyAI.FacultyBonus.Tourism, attractiveness);
            entertainment = UniqueFacultyAI.IncreaseByBonus(UniqueFacultyAI.FacultyBonus.Tourism, entertainment);
        }

        protected override void HandleWorkAndVisitPlaces(ushort buildingID, ref Building buildingData, ref Citizen.BehaviourData behaviour, ref int aliveWorkerCount, ref int totalWorkerCount, ref int workPlaceCount, ref int aliveVisitorCount, ref int totalVisitorCount, ref int visitPlaceCount)
        {
            workPlaceCount += m_workPlaceCount0 + m_workPlaceCount1 + m_workPlaceCount2 + m_workPlaceCount3;
            base.GetWorkBehaviour(buildingID, ref buildingData, ref behaviour, ref aliveWorkerCount, ref totalWorkerCount);
            base.HandleWorkPlaces(buildingID, ref buildingData, m_workPlaceCount0, m_workPlaceCount1, m_workPlaceCount2, m_workPlaceCount3, ref behaviour, aliveWorkerCount, totalWorkerCount);
            visitPlaceCount += m_visitPlaceCount0 + m_visitPlaceCount1 + m_visitPlaceCount2;
            base.GetVisitBehaviour(buildingID, ref buildingData, ref behaviour, ref aliveVisitorCount, ref totalVisitorCount);
        }

        public override bool RequireRoadAccess()
        {
            return true;
        }

        private bool IsRawMaterial(TransferManager.TransferReason material)
        {
            return material switch
            {
                TransferManager.TransferReason.Oil or TransferManager.TransferReason.Ore or TransferManager.TransferReason.Logs or TransferManager.TransferReason.Grain => true,
                _ => false,
            };
        }

        private bool CheckIfDeliveryOrderInProgress(ushort buildingID)
        {
            var DeliveriesList = RestaurantManager.GetRestaurantDeliveriesList(buildingID);
            var orders_with_no_vehicle = DeliveriesList.FindAll(item => item.deliveryVehicleId == 0 && item.mealCooked == true);
            RestaurantDeliveryVehicleAI restaurantDeliveryVehicleAI = delivery_vehicle.m_vehicleAI as RestaurantDeliveryVehicleAI;
            if (orders_with_no_vehicle.Count < restaurantDeliveryVehicleAI.m_deliveryCapacity)
            {
                return true;
            }
            return false;
        }

        private void CreateDeliveryOrder()
        {
            var vehicleInfo = Singleton<VehicleManager>.instance.GetRandomVehicleInfo(ref Singleton<SimulationManager>.instance.m_randomizer, RestaurantInfo.Service, ItemClass.SubService.None, ItemClass.Level.Level3);
            if (vehicleInfo != null && vehicleInfo.m_vehicleAI is RestaurantDeliveryVehicleAI)
            {
                delivery_vehicle = vehicleInfo;
            }
        }

        private int ChooseMealType()
        {
            int mealType = new System.Random().Next(0, 4);
            return mealType;
        }

        private bool CookMeal(ushort buildingID, bool isDelivery, int mealType)
        {
            var buf = CustomBuffersManager.GetCustomBuffer(buildingID);
            var inputs = new[] { m_inputResource1, m_inputResource2, m_inputResource3,
                         m_inputResource4, m_inputResource5, m_inputResource6,
                         m_inputResource7, m_inputResource8 };

            // Check all 8 ingredients for this meal
            for (int i = 0; i < 8; i++)
            {
                float required = GetRecipeIngredient(mealType, i);
                if (required <= 0f) continue;
                if (inputs[i] == CustomTransferReason.Reason.None) return false;
                if (buf.Get((int)inputs[i]) < required) return false;
            }

            // Consume ingredients
            for (int i = 0; i < 8; i++)
            {
                float required = GetRecipeIngredient(mealType, i);
                if (required <= 0f) continue;
                buf.Add((int)inputs[i], -required);
            }

            if (isDelivery) buf.m_mealsDelivery[mealType] += 1f;
            else buf.m_mealsSitDown[mealType] += 1f;

            CustomBuffersManager.SetCustomBuffer(buildingID, buf);

            return true;
        }

        private void EatMeal(ushort buildingID, ref Building data, uint citizen, int mealType)
        {
            CitizenManager instance = Singleton<CitizenManager>.instance;
            BuildingManager instance2 = Singleton<BuildingManager>.instance;
            ref Citizen citizen_data = ref instance.m_citizens.m_buffer[citizen];
            uint containingUnit = citizen_data.GetContainingUnit(citizen, instance2.m_buildings.m_buffer[citizen_data.m_homeBuilding].m_citizenUnits, CitizenUnit.Flags.Home);
            var buf = CustomBuffersManager.GetCustomBuffer(buildingID);
            // tourists have no home in the city, but they eat the meal too
            buf.m_mealsSitDown[mealType] = Mathf.Max(0f, buf.m_mealsSitDown[mealType] - 1f);
            CustomBuffersManager.SetCustomBuffer(buildingID, buf);
            if (containingUnit != 0)
            {
                instance.m_units.m_buffer[containingUnit].m_goods += 100;
                citizen_data.m_flags &= ~Citizen.Flags.NeedGoods;
            }
        }

        private TransferManager.TransferReason GetShoppingReason()
        {
            return Singleton<SimulationManager>.instance.m_randomizer.Int32(8u) switch
            {
                0 => TransferManager.TransferReason.Shopping,
                1 => TransferManager.TransferReason.ShoppingB,
                2 => TransferManager.TransferReason.ShoppingC,
                3 => TransferManager.TransferReason.ShoppingD,
                4 => TransferManager.TransferReason.ShoppingE,
                5 => TransferManager.TransferReason.ShoppingF,
                6 => TransferManager.TransferReason.ShoppingG,
                7 => TransferManager.TransferReason.ShoppingH,
                _ => TransferManager.TransferReason.Shopping,
            };
        }

        private bool IsCitizenInRestaurant(ushort buildingID, uint citizenId)
        {
            ref Citizen citizen_data = ref Singleton<CitizenManager>.instance.m_citizens.m_buffer[citizenId];
            return (citizen_data.m_flags & Citizen.Flags.Created) != Citizen.Flags.None && !citizen_data.Dead
                && citizen_data.CurrentLocation == Citizen.Location.Visit && citizen_data.m_visitBuilding == buildingID;
        }

        private void CalculateRestaurantIncome(ushort buildingID, ref Building data)
        {
            DistrictManager instance = Singleton<DistrictManager>.instance;
            byte district = instance.GetDistrict(data.m_position);
            DistrictPolicies.Services servicePolicies = instance.m_districts.m_buffer[district].m_servicePolicies;
            DistrictPolicies.CityPlanning cityPlanningPolicies = instance.m_districts.m_buffer[district].m_cityPlanningPolicies;
            DistrictPolicies.Taxation taxationPolicies = instance.m_districts.m_buffer[district].m_taxationPolicies;
            GetConsumptionRates(new Randomizer(buildingID), 100, out var electricityConsumption, out var waterConsumption, out var sewageAccumulation, out var garbageAccumulation, out var incomeAccumulation, out var mailAccumulation);
            int taxRate = GetTaxRate(ref data, taxationPolicies);
            if (electricityConsumption != 0 && instance.IsPolicyLoaded(DistrictPolicies.Policies.ExtraInsulation))
            {
                if ((servicePolicies & DistrictPolicies.Services.ExtraInsulation) != 0)
                {
                    incomeAccumulation = incomeAccumulation * 95 / 100;
                }
            }
            if (m_info.m_class.isCommercialLeisure && (cityPlanningPolicies & DistrictPolicies.CityPlanning.NoLoudNoises) != 0 && Singleton<SimulationManager>.instance.m_isNightTime)
            {
                _ = electricityConsumption + 1 >> 1;
                _ = waterConsumption + 1 >> 1;
                _ = sewageAccumulation + 1 >> 1;
                _ = garbageAccumulation + 1 >> 1;
                _ = mailAccumulation + 1 >> 1;
                incomeAccumulation = 0;
            }
            Citizen.BehaviourData behaviour = default;
            int aliveWorkerCount = 0;
            int totalWorkerCount = 0;
            int workPlaceCount = 0;
            int aliveVisitorCount = 0;
            int totalVisitorCount = 0;
            int visitPlaceCount = 0;
            HandleWorkAndVisitPlaces(buildingID, ref data, ref behaviour, ref aliveWorkerCount, ref totalWorkerCount, ref workPlaceCount, ref aliveVisitorCount, ref totalVisitorCount, ref visitPlaceCount);
            var aliveCount = aliveWorkerCount + aliveVisitorCount;
            int num13 = incomeAccumulation;
            if (num13 != 0)
            {
                if (m_info.m_class.isCommercialLowGeneric)
                {
                    if ((cityPlanningPolicies & DistrictPolicies.CityPlanning.SmallBusiness) != 0)
                    {
                        Singleton<EconomyManager>.instance.FetchResource(EconomyManager.Resource.PolicyCost, 12, m_info.m_class);
                        num13 *= 2;
                    }
                }
                else if ((m_info.m_class.isCommercialHighGenegic || m_info.m_class.isCommercialWallToWall) && (cityPlanningPolicies & DistrictPolicies.CityPlanning.BigBusiness) != 0)
                {
                    Singleton<EconomyManager>.instance.FetchResource(EconomyManager.Resource.PolicyCost, 25, m_info.m_class);
                    num13 *= 3;
                }
                if ((servicePolicies & DistrictPolicies.Services.RecreationalUse) != 0)
                {
                    num13 = (num13 * 105 + 99) / 100;
                }
                int factor = Singleton<BuildingManager>.instance.m_finalMonumentEffect[7].m_factor;
                if (factor != 0)
                {
                    Vector3 position = Singleton<BuildingManager>.instance.m_finalMonumentEffect[7].m_position;
                    if (VectorUtils.LengthSqrXZ(position - data.m_position) < 250000f)
                    {
                        num13 += (num13 * factor + 50) / 100;
                    }
                }
                num13 = Singleton<EconomyManager>.instance.AddPrivateIncome(num13, RestaurantInfo.Service, m_info.m_class.m_subService, (ItemClass.Level)data.m_level, taxRate);
                int num14 = (behaviour.m_touristCount * num13 + (aliveCount >> 1)) / Mathf.Max(1, aliveCount);
                int num15 = Mathf.Max(0, num13 - num14);
                if (num15 != 0)
                {
                    Singleton<EconomyManager>.instance.AddResource(EconomyManager.Resource.CitizenIncome, num15, m_info.m_class);
                }
                if (num14 != 0)
                {
                    Singleton<EconomyManager>.instance.AddResource(EconomyManager.Resource.TourismIncome, num14, m_info.m_class);
                }
            }
        }

        private int AddIncomingOffer(ushort buildingID, ref Building buildingData, CustomTransferReason.Reason inputResource, int tempOut, int tempOutOutside, int CustomInputBuffer, float inputCapacity)
        {
            int count = 0;
            int cargo = 0;
            int capacity = 0;
            int outside = 0;
            base.CalculateGuestVehicles(buildingID, ref buildingData, (TransferManager.TransferReason)inputResource, ref count, ref cargo, ref capacity, ref outside);
            if (outside != 0)
            {
                tempOut |= tempOutOutside;
            }
            float InputSize1 = CustomInputBuffer + cargo;
            if (InputSize1 <= m_resourceThreshold)
            {
                TransferManager.TransferOffer offer = default;
                // the emptier the stock, the higher the priority, as in the game's factories
                offer.Priority = inputCapacity > 0 ? Mathf.Clamp((int)((inputCapacity - InputSize1) * 8 / inputCapacity), 1, 7) : 1;
                offer.Building = buildingID;
                offer.Position = buildingData.m_position;
                offer.Amount = 1;
                offer.Active = false;
                Singleton<TransferManager>.instance.AddIncomingOffer((TransferManager.TransferReason)inputResource, offer);
            }
            return tempOut;
        }

        public void GetConsumptionRates(Randomizer r, int productionRate, out int electricityConsumption, out int waterConsumption, out int sewageAccumulation, out int garbageAccumulation, out int incomeAccumulation, out int mailAccumulation)
        {
            electricityConsumption = 0;
            waterConsumption = 0;
            sewageAccumulation = 0;
            garbageAccumulation = 0;
            incomeAccumulation = 0;
            mailAccumulation = 0;
            switch (quality)
            {
                case 1:
                    electricityConsumption = 50;
                    waterConsumption = 60;
                    sewageAccumulation = 60;
                    garbageAccumulation = 100;
                    incomeAccumulation = 520;
                    mailAccumulation = 100;
                    break;
                case 2:
                    electricityConsumption = 60;
                    waterConsumption = 80;
                    sewageAccumulation = 80;
                    garbageAccumulation = 50;
                    incomeAccumulation = 800;
                    mailAccumulation = 50;
                    break;
                case 3:
                    electricityConsumption = 70;
                    waterConsumption = 100;
                    sewageAccumulation = 100;
                    garbageAccumulation = 25;
                    incomeAccumulation = 1120;
                    mailAccumulation = 25;
                    break;
            }
            if (electricityConsumption != 0)
            {
                electricityConsumption = Mathf.Max(100, productionRate * electricityConsumption + r.Int32(100u)) / 100;
            }
            if (waterConsumption != 0)
            {
                int num = r.Int32(100u);
                waterConsumption = Mathf.Max(100, productionRate * waterConsumption + num) / 100;
                if (sewageAccumulation != 0)
                {
                    sewageAccumulation = Mathf.Max(100, productionRate * sewageAccumulation + num) / 100;
                }
            }
            else if (sewageAccumulation != 0)
            {
                sewageAccumulation = Mathf.Max(100, productionRate * sewageAccumulation + r.Int32(100u)) / 100;
            }
            if (garbageAccumulation != 0)
            {
                garbageAccumulation = Mathf.Max(100, productionRate * garbageAccumulation + r.Int32(100u)) / 100;
            }
            if (incomeAccumulation != 0)
            {
                incomeAccumulation = UniqueFacultyAI.IncreaseByBonus(UniqueFacultyAI.FacultyBonus.Tourism, incomeAccumulation);
                incomeAccumulation = productionRate * incomeAccumulation;
            }
            if (mailAccumulation != 0)
            {
                mailAccumulation = Mathf.Max(100, productionRate * mailAccumulation + r.Int32(100u)) / 100;
            }
        }

    }

}
