using System;
using System.Collections;
using ColossalFramework;
using ColossalFramework.Globalization;
using ColossalFramework.UI;
using ICities;
using UnityEngine;
using IndustriesMeetsSunsetHarbor.AI;
using IndustriesMeetsSunsetHarbor.Managers;
using IndustriesMeetsSunsetHarbor.Utils;
using System.Collections.Generic;
using TransferManagerCore;

namespace IndustriesMeetsSunsetHarbor.UI
{
    public class RestaurantWorldInfoPanel : BuildingWorldInfoPanel
    {
        private UIPanel m_mainPanel;

        private UILabel m_status;

        private UIButton m_RebuildButton;

        private UICheckBox m_OnOff;

        private UIPanel m_horizontalLine;

        private UIPanel m_inputContainer;

        private UITemplateList<UIPanel> m_inputs;

        private int m_inputResourceCount;

        private UILabel m_workplaces;

        private UILabel m_generatedInfo;

        private bool m_IsRelocating;

        private UIButton m_MoveButton;

        private UILabel m_Upkeep;

        private UILabel m_income;

        private UILabel m_expenses;

        private UILabel m_materialCost;

        private UILabel m_productionValue;

        private UIComponent m_MovingPanel;

        private UILabel m_productionBarLabel;

        private UIButton m_deliveryVehiclesButton;

        private DeliveryVehiclePanel m_deliveryVehiclePanel;

        private List<string> items;

        private readonly List<Dish> m_dishes = [];

        // one dish, with the meals to eat here on the left half and the meals for delivery on the right half
        private class Dish
        {
            public UIPanel m_box;
            public UISprite m_arrow;
            public UILabel m_label;
            public UIProgressBar m_sitDownBuffer;
            public UIProgressBar m_deliveryBuffer;
        }

        // an input slot is 122 wide with a 10 gap after it
        private const float INPUT_SLOT_WIDTH = 132f;

        private const float INPUT_SIDE_MARGINS = 52f;

        private const float DISH_WIDTH = 122f;

        private const float DISH_GAP = 14f;

        private const float DISH_HEIGHT = 64f;

        // two lines of text under the icon
        private const float NAME_HEIGHT = 33f;

        // four dishes with the same margins as the inputs
        private const float MIN_PANEL_WIDTH = 4 * DISH_WIDTH + 3 * DISH_GAP + INPUT_SIDE_MARGINS;

        public UIComponent MovingPanel
        {
            get
            {
                if (m_MovingPanel == null)
                {
                    m_MovingPanel = UIView.Find("MovingPanel");
                    m_MovingPanel.Find<UIButton>("Close").eventClick += OnMovingPanelCloseClicked;
                    m_MovingPanel.Hide();
                }
                return m_MovingPanel;
            }
        }

        public bool IsCityServiceEnabled
        {
            get
            {
                if (Singleton<BuildingManager>.exists && m_InstanceID.Building != 0)
                {
                    return Singleton<BuildingManager>.instance.m_buildings.m_buffer[m_InstanceID.Building].m_productionRate != 0;
                }
                return false;
            }
            set
            {
                if (Singleton<SimulationManager>.exists && m_InstanceID.Building != 0)
                {
                    Singleton<SimulationManager>.instance.AddAction(ToggleBuilding(m_InstanceID.Building, value));
                }
            }
        }

        protected override void Start()
        {
            m_status = Find<UILabel>("Status");
            base.Start();
            m_generatedInfo = Find<UILabel>("LabelInfo");
            m_horizontalLine = Find<UIPanel>("HorizontalLinePanel");
            m_inputContainer = Find<UIPanel>("LayoutPanel");
            // the panel is a copy of the unique factory panel, which can still hold its sample input slot
            var sampleInput = m_inputContainer.Find<UIPanel>("UniqueFactoryInputResource");
            if (sampleInput != null)
            {
                m_inputContainer.RemoveUIComponent(sampleInput);
                Destroy(sampleInput.gameObject);
            }
            m_inputs = new UITemplateList<UIPanel>(m_inputContainer, "UniqueFactoryInputResource");

            SetupDishes();

            Find<UIButton>("Close").eventClick += delegate (UIComponent c, UIMouseEventParameter r)
            {
                Hide();
            };

            m_workplaces = Find<UILabel>("LabelWorkplaces");
            m_MoveButton = Find<UIButton>("RelocateAction");
            m_RebuildButton = Find<UIButton>("RebuildButton");
            m_OnOff = Find<UICheckBox>("On/Off");
            m_OnOff.eventCheckChanged += OnOnOffChanged;
            m_Upkeep = Find<UILabel>("Upkeep");
            m_income = Find<UILabel>("IncomeLabel");
            m_expenses = Find<UILabel>("ExpensesLabel");
            m_mainPanel = Find<UIPanel>("(Library) RestaurantWorldInfoPanel");
            
            m_materialCost = (UILabel)UILabelUtils.FindByLocaleID(m_mainPanel, "UFPANEL_MATERIALCOST", typeof(UILabel));
            m_productionValue = (UILabel)UILabelUtils.FindByLocaleID(m_mainPanel, "UFPANEL_PRODUCTIONVALUE", typeof(UILabel));
            m_productionBarLabel = (UILabel)UILabelUtils.FindByLocaleID(m_mainPanel, "UNIQUEFACTORYPANEL_RATE", typeof(UILabel));
            items = [];
            SetupDeliveryVehicles();
        }

        protected override void OnSetTarget()
        {
            base.OnSetTarget();
            m_deliveryVehiclePanel.Hide();
            RestaurantAI restaurantAI = Singleton<BuildingManager>.instance.m_buildings.m_buffer[m_InstanceID.Building].Info.m_buildingAI as RestaurantAI;
            items.Clear();
            m_inputResourceCount = GetInputResourceCount(ref items, restaurantAI);
            m_inputs.SetItemCount(m_inputResourceCount);
            for (int i = 0; i < m_dishes.Count; i++)
            {
                m_dishes[i].m_sitDownBuffer.progressColor = Managers.ResourceColors.Get((TransferManager.TransferReason)restaurantAI.m_outputResource2);
                m_dishes[i].m_deliveryBuffer.progressColor = Managers.ResourceColors.Get((TransferManager.TransferReason)restaurantAI.m_outputResource1);
                UILabelUtils.SetFittedText(m_dishes[i].m_label, restaurantAI.m_mealNames[i], 0.8125f, DISH_WIDTH, NAME_HEIGHT);
            }
            for (int i = 0; i < m_inputResourceCount; i++)
            {
                UILabel uILabel = m_inputs.items[i].Find<UILabel>("ResourceLabel");
                UISprite uISprite = m_inputs.items[i].Find<UISprite>("ResourceIcon");
                UILabelUtils.SetFittedText(uILabel, GetInputResourceName(ref items, i), 0.8125f, 122f, NAME_HEIGHT);
                var atlas = GetInputResourceAtlas(ref items, i);
                if(atlas != null)
                {
                    uISprite.atlas = atlas;
                }
                uISprite.spriteName = GetInputResourceSpriteName(ref items, i);
            }
        }

        private int GetInputResourceCount(ref List<string> items, RestaurantAI ai)
        {
            int count = 0;
            if(ai.m_inputResource1 != CustomTransferReason.Reason.None)
            {
                if(!items.Contains("m_inputResource1"))
                {
                    items.Add("m_inputResource1");
                }
                count++;
            }
            if(ai.m_inputResource2 != CustomTransferReason.Reason.None)
            {
                if(!items.Contains("m_inputResource2"))
                {
                    items.Add("m_inputResource2");
                }
                count++;
            }
            if(ai.m_inputResource3 != CustomTransferReason.Reason.None)
            {
                if(!items.Contains("m_inputResource3"))
                {
                    items.Add("m_inputResource3");
                }
                count++;
            }
            if(ai.m_inputResource4 != CustomTransferReason.Reason.None)
            {
                if(!items.Contains("m_inputResource4"))
                {
                    items.Add("m_inputResource4");
                }
                count++;
            }
            if(ai.m_inputResource5 != CustomTransferReason.Reason.None)
            {
                if(!items.Contains("m_inputResource5"))
                {
                    items.Add("m_inputResource5");
                }
                count++;
            }
            if(ai.m_inputResource6 != CustomTransferReason.Reason.None)
            {
                if(!items.Contains("m_inputResource6"))
                {
                    items.Add("m_inputResource6");
                }
                count++;
            }
            if(ai.m_inputResource7 != CustomTransferReason.Reason.None)
            {
                if(!items.Contains("m_inputResource7"))
                {
                    items.Add("m_inputResource7");
                }
                count++;
            }
            if(ai.m_inputResource8 != CustomTransferReason.Reason.None)
            {
                if(!items.Contains("m_inputResource8"))
                {
                    items.Add("m_inputResource8");
                }
                count++;
            }
            return count;
        }

        protected override void UpdateBindings()
        {
            base.UpdateBindings();
            ushort buildingId = m_InstanceID.Building;
            BuildingManager instance = Singleton<BuildingManager>.instance;
            Building building = instance.m_buildings.m_buffer[buildingId];
            RestaurantAI restaurantAI = building.Info.m_buildingAI as RestaurantAI;
            m_Upkeep.text = LocaleFormatter.FormatUpkeep(restaurantAI.GetResourceRate(buildingId, ref building, EconomyManager.Resource.Maintenance), isDistanceBased: false);
            m_status.text = restaurantAI.GetLocalizedStatus(buildingId, ref building);
            var custom_buffers = CustomBuffersManager.ReadCustomBuffer(buildingId);
            for (int i = 0; i < m_dishes.Count; i++)
            {
                float sitDown = custom_buffers.m_mealsSitDown[i];
                float delivery = custom_buffers.m_mealsDelivery[i];
                m_dishes[i].m_sitDownBuffer.value = IndustryWorldInfoPanel.SafelyNormalize(sitDown, restaurantAI.m_outputMealsCount);
                m_dishes[i].m_sitDownBuffer.tooltip = sitDown + " " + restaurantAI.m_mealNames[i] + " Meals are ready to eat here";
                m_dishes[i].m_deliveryBuffer.value = IndustryWorldInfoPanel.SafelyNormalize(delivery, restaurantAI.m_outputDeliveryMealsCount);
                m_dishes[i].m_deliveryBuffer.tooltip = delivery + " " + restaurantAI.m_mealNames[i] + " Meals are ready for delivery";
            }

            m_horizontalLine.width = m_inputContainer.width;
            if(m_mainPanel != null)
            {
                m_mainPanel.width = Mathf.Max(MIN_PANEL_WIDTH, m_inputResourceCount * INPUT_SLOT_WIDTH + INPUT_SIDE_MARGINS);
                // the status text is anchored to the right side of this row, which does not grow by itself
                m_status.parent.width = m_mainPanel.width - 19f;
            }
            PlaceDishes();
            if (m_deliveryVehiclePanel.isVisible)
            {
                PlaceDeliveryVehiclePanel();
            }
            for (int i = 0; i < m_inputResourceCount; i++)
            {
                UIProgressBar uIProgressBar = m_inputs.items[i].Find<UIProgressBar>("ResourceBuffer");
                uIProgressBar.value = GetInputBufferProgress(ref items, i, out var amount, out var capacity);
                var FormatResource = amount.ToString();
                var formatResourceWithUnit = FormatResourceWithUnit((uint)capacity);
                string text = StringUtils.SafeFormat(Locale.Get("INDUSTRYPANEL_BUFFERTOOLTIP"), FormatResource, formatResourceWithUnit);
                var inputResource = GetInputResource(ref items, i);
                uIProgressBar.progressColor = Managers.ResourceColors.Get((TransferManager.TransferReason)inputResource);
                uIProgressBar.tooltip = UILabelUtils.AddResourceDescription(text, inputResource);
            }
            m_workplaces.text = StringUtils.SafeFormat(Locale.Get("UNIQUEFACTORYPANEL_WORKPLACES"), (restaurantAI.m_workPlaceCount0 + restaurantAI.m_workPlaceCount1 + restaurantAI.m_workPlaceCount2 + restaurantAI.m_workPlaceCount3).ToString());
            if ((building.m_flags & Building.Flags.Collapsed) != 0)
            {
                m_RebuildButton.tooltip = ((!IsDisasterServiceRequired()) ? LocaleFormatter.FormatCost(restaurantAI.GetRelocationCost(), isDistanceBased: false) : Locale.Get("CITYSERVICE_TOOLTIP_DISASTERSERVICEREQUIRED"));
                m_RebuildButton.isVisible = Singleton<LoadingManager>.instance.SupportsExpansion(Expansion.NaturalDisasters);
                m_RebuildButton.isEnabled = CanRebuild();
                m_MoveButton.isVisible = false;
            }
            else
            {
                m_RebuildButton.isVisible = false;
                m_MoveButton.isVisible = true;
            }
            m_generatedInfo.text = restaurantAI.GetLocalizedStats(buildingId, ref building);
            long inputs_expenses = 0;
            inputs_expenses += ResourceUtils.GetResourcePrice(restaurantAI.m_inputResource1) / 10000;
            inputs_expenses += ResourceUtils.GetResourcePrice(restaurantAI.m_inputResource2) / 10000;
            inputs_expenses += ResourceUtils.GetResourcePrice(restaurantAI.m_inputResource3) / 10000;
            inputs_expenses += ResourceUtils.GetResourcePrice(restaurantAI.m_inputResource4) / 10000;
            inputs_expenses += ResourceUtils.GetResourcePrice(restaurantAI.m_inputResource5) / 10000;
            inputs_expenses += ResourceUtils.GetResourcePrice(restaurantAI.m_inputResource6) / 10000;
            inputs_expenses += ResourceUtils.GetResourcePrice(restaurantAI.m_inputResource7) / 10000;
            inputs_expenses += ResourceUtils.GetResourcePrice(restaurantAI.m_inputResource8) / 10000;
            m_expenses.text = inputs_expenses.ToString(Settings.moneyFormatNoCents, LocaleManager.cultureInfo);
            m_expenses.tooltip = "Restaurant Expenses per week";
            m_materialCost.text = "EXPENSES";
            m_materialCost.tooltip = "Restaurant Expenses per week";
            var TotalIncome = restaurantAI.m_outputDeliveryMealsCount + restaurantAI.m_outputMealsCount;
            m_income.text = TotalIncome.ToString(Settings.moneyFormatNoCents, LocaleManager.cultureInfo);
            m_income.tooltip = "Restaurant Earnings per week";
            m_productionValue.text = "EARNINGS";
            m_productionValue.tooltip = "Restaurant Earnings per week";
            m_productionBarLabel.text = "Dishes:";
        }

        private void SetupDeliveryVehicles()
        {
            // in the bar above the dishes
            var bar = m_productionBarLabel.parent;
            m_deliveryVehiclesButton = bar.AddUIComponent<UIButton>();
            m_deliveryVehiclesButton.name = "DeliveryVehicles";
            m_deliveryVehiclesButton.atlas = UITextures.InGameAtlas;
            m_deliveryVehiclesButton.normalBgSprite = "ButtonMenu";
            m_deliveryVehiclesButton.hoveredBgSprite = "ButtonMenuHovered";
            m_deliveryVehiclesButton.pressedBgSprite = "ButtonMenuPressed";
            m_deliveryVehiclesButton.size = new Vector2(150f, 26f);
            m_deliveryVehiclesButton.relativePosition = new Vector3(bar.width - m_deliveryVehiclesButton.width - 8f, 8f);
            m_deliveryVehiclesButton.anchor = UIAnchorStyle.Top | UIAnchorStyle.Right;
            m_deliveryVehiclesButton.textScale = 0.8f;
            m_deliveryVehiclesButton.text = "Delivery vehicles";
            m_deliveryVehiclesButton.tooltip = "Choose the vehicles that bring the meals of this restaurant to people";

            // on the main panel, so it moves and closes together with it
            m_deliveryVehiclePanel = m_mainPanel.AddUIComponent<DeliveryVehiclePanel>();
            m_deliveryVehiclesButton.eventClick += (_, _) =>
            {
                if (m_deliveryVehiclePanel.isVisible)
                {
                    m_deliveryVehiclePanel.Hide();
                    return;
                }
                m_deliveryVehiclePanel.Show(m_InstanceID.Building);
                PlaceDeliveryVehiclePanel();
            };
        }

        // to the right of the restaurant, or to the left when there is no room
        private void PlaceDeliveryVehiclePanel()
        {
            var screen = m_mainPanel.GetUIView().GetScreenResolution();
            bool fits = m_mainPanel.absolutePosition.x + m_mainPanel.width + m_deliveryVehiclePanel.width + 5f <= screen.x;
            m_deliveryVehiclePanel.relativePosition = new Vector3(fits ? m_mainPanel.width + 5f : -m_deliveryVehiclePanel.width - 5f, 0f);
        }

        private void SetupDishes()
        {
            const float half = DISH_WIDTH / 2f;
            var diagram = Find<UIPanel>("Diagram");
            var box = Find<UIPanel>("ProductStorage");
            var arrow = Find<UISprite>("Big Arrow");
            box.anchor = UIAnchorStyle.None;
            arrow.anchor = UIAnchorStyle.None;

            // turn the one product box into a dish with two halves, then copy it for the other dishes
            var sitDownIcon = box.Find<UISprite>("LuxuryProductIcon");
            var sitDownBuffer = box.Find<UIProgressBar>("ProductBuffer");
            var deliveryIcon = Instantiate(sitDownIcon.gameObject, box.transform, false).GetComponent<UISprite>();
            var deliveryBuffer = Instantiate(sitDownBuffer.gameObject, box.transform, false).GetComponent<UIProgressBar>();
            SetupHalf(sitDownIcon, sitDownBuffer, "Meals", 0f, half);
            SetupHalf(deliveryIcon, deliveryBuffer, "OrderedMeals", half, half);

            m_dishes.Clear();
            for (int i = 0; i < 4; i++)
            {
                var dishBox = i == 0 ? box : Instantiate(box.gameObject, diagram.transform, false).GetComponent<UIPanel>();
                var dishArrow = i == 0 ? arrow : Instantiate(arrow.gameObject, diagram.transform, false).GetComponent<UISprite>();
                m_dishes.Add(new Dish
                {
                    m_box = dishBox,
                    m_arrow = dishArrow,
                    m_label = dishBox.transform.Find("ProductLabel").GetComponent<UILabel>(),
                    m_sitDownBuffer = dishBox.transform.Find("MealsBuffer").GetComponent<UIProgressBar>(),
                    m_deliveryBuffer = dishBox.transform.Find("OrderedMealsBuffer").GetComponent<UIProgressBar>()
                });
            }
            foreach (var dish in m_dishes)
            {
                // the name goes over both halves
                dish.m_label.BringToFront();
            }
        }

        private static void SetupHalf(UISprite icon, UIProgressBar buffer, string spriteName, float x, float width)
        {
            icon.name = spriteName + "Icon";
            icon.anchor = UIAnchorStyle.None;
            icon.atlas = TextureUtils.GetAtlas("MealsAtlas");
            icon.spriteName = spriteName;
            icon.relativePosition = new Vector3(x + (width - icon.width) / 2f, 3f);

            // the bar is rotated by 90 degrees, so its width is the height on screen
            buffer.name = spriteName + "Buffer";
            buffer.anchor = UIAnchorStyle.None;
            buffer.size = new Vector2(DISH_HEIGHT, width);
            buffer.relativePosition = new Vector3(x + (width - DISH_HEIGHT) / 2f, (DISH_HEIGHT - width) / 2f);
        }

        private void PlaceDishes()
        {
            float totalWidth = m_dishes.Count * DISH_WIDTH + (m_dishes.Count - 1) * DISH_GAP;
            float x = (Find<UIPanel>("Diagram").width - totalWidth) / 2f;
            foreach (var dish in m_dishes)
            {
                dish.m_box.relativePosition = new Vector3(x, 255f);
                dish.m_arrow.relativePosition = new Vector3(x + (DISH_WIDTH - dish.m_arrow.width) / 2f, 200f);
                x += DISH_WIDTH + DISH_GAP;
            }
        }

        private float GetInputBufferProgress(ref List<string> items, int resourceIndex, out float amount, out float capacity)
        {
            var custom_buffers = CustomBuffersManager.ReadCustomBuffer(m_InstanceID.Building);
            RestaurantAI restaurantAI = Singleton<BuildingManager>.instance.m_buildings.m_buffer[m_InstanceID.Building].Info.m_buildingAI as RestaurantAI;
            amount = 0;
            capacity = 0;
            switch (items[resourceIndex])
            {
                case "m_inputResource1":
                    amount = restaurantAI.m_inputResource1 != CustomTransferReason.Reason.None ? custom_buffers.Get((int)restaurantAI.m_inputResource1) : 0;
                    capacity = restaurantAI.m_inputResource1 != CustomTransferReason.Reason.None ? restaurantAI.m_inputCapacity1 : 0;
                    break;
                case "m_inputResource2":
                    amount = restaurantAI.m_inputResource2 != CustomTransferReason.Reason.None ? custom_buffers.Get((int)restaurantAI.m_inputResource2) : 0;
                    capacity = restaurantAI.m_inputResource2 != CustomTransferReason.Reason.None ? restaurantAI.m_inputCapacity2 : 0;
                    break;
                case "m_inputResource3":
                    amount = restaurantAI.m_inputResource3 != CustomTransferReason.Reason.None ? custom_buffers.Get((int)restaurantAI.m_inputResource3) : 0;
                    capacity = restaurantAI.m_inputResource3 != CustomTransferReason.Reason.None ? restaurantAI.m_inputCapacity3 : 0;
                    break;
                case "m_inputResource4":
                    amount = restaurantAI.m_inputResource4 != CustomTransferReason.Reason.None ? custom_buffers.Get((int)restaurantAI.m_inputResource4) : 0;
                    capacity = restaurantAI.m_inputResource4 != CustomTransferReason.Reason.None ? restaurantAI.m_inputCapacity4 : 0;
                    break;
                case "m_inputResource5":
                    amount = restaurantAI.m_inputResource5 != CustomTransferReason.Reason.None ? custom_buffers.Get((int)restaurantAI.m_inputResource5) : 0;
                    capacity = restaurantAI.m_inputResource5 != CustomTransferReason.Reason.None ? restaurantAI.m_inputCapacity5 : 0;
                    break;
                case "m_inputResource6":
                    amount = restaurantAI.m_inputResource6 != CustomTransferReason.Reason.None ? custom_buffers.Get((int)restaurantAI.m_inputResource6) : 0;
                    capacity = restaurantAI.m_inputResource6 != CustomTransferReason.Reason.None ? restaurantAI.m_inputCapacity6 : 0;
                    break;
                case "m_inputResource7":
                    amount = restaurantAI.m_inputResource7 != CustomTransferReason.Reason.None ? custom_buffers.Get((int)restaurantAI.m_inputResource7) : 0;
                    capacity = restaurantAI.m_inputResource7 != CustomTransferReason.Reason.None ? restaurantAI.m_inputCapacity7 : 0;
                    break;
                case "m_inputResource8":
                    amount = restaurantAI.m_inputResource8 != CustomTransferReason.Reason.None ? custom_buffers.Get((int)restaurantAI.m_inputResource8) : 0;
                    capacity = restaurantAI.m_inputResource8 != CustomTransferReason.Reason.None ? restaurantAI.m_inputCapacity8 : 0;
                    break;
            }
            return IndustryWorldInfoPanel.SafelyNormalize(amount, capacity);
        }

        private string GetInputResourceName(ref List<string> items, int resourceIndex)
        {
            return UILabelUtils.GetResourceName(GetInputResource(ref items, resourceIndex));
        }

        private UITextureAtlas GetInputResourceAtlas(ref List<string> items, int resourceIndex)
        {
            var reason = GetInputResource(ref items, resourceIndex);
            if(reason != CustomTransferReason.Reason.None)
            {
                if(reason >= CustomTransferReason.Reason.MealsDeliveryLow)
                {
                    return TextureUtils.GetAtlas("IndustriesMeetsSunsetHarborAtlas");
                }
            }
            return UITextures.InGameAtlas;
        }

        private string GetInputResourceSpriteName(ref List<string> items, int resourceIndex)
        {
            return items[resourceIndex] switch
            {
                "m_inputResource1" or "m_inputResource2" or "m_inputResource3" or "m_inputResource4" or "m_inputResource5" or "m_inputResource6" or "m_inputResource7" or "m_inputResource8" => AtlasUtils.GetSpriteName((CustomTransferReason.Reason)GetInputResource(ref items, resourceIndex)),
                _ => null,
            };
        }

        private CustomTransferReason.Reason GetInputResource(ref List<string> items, int resourceIndex)
        {
            RestaurantAI restaurantAI = Singleton<BuildingManager>.instance.m_buildings.m_buffer[m_InstanceID.Building].Info.m_buildingAI as RestaurantAI;
            return items[resourceIndex] switch
            {
                "m_inputResource1" => restaurantAI.m_inputResource1,
                "m_inputResource2" => restaurantAI.m_inputResource2,
                "m_inputResource3" => restaurantAI.m_inputResource3,
                "m_inputResource4" => restaurantAI.m_inputResource4,
                "m_inputResource5" => restaurantAI.m_inputResource5,
                "m_inputResource6" => restaurantAI.m_inputResource6,
                "m_inputResource7" => restaurantAI.m_inputResource7,
                "m_inputResource8" => restaurantAI.m_inputResource8,
                _ => CustomTransferReason.Reason.None,
            };
        }

        private void OnOnOffChanged(UIComponent comp, bool value)
        {
            IsCityServiceEnabled = value;
        }

        private bool IsDisasterServiceRequired()
        {
            ushort building = m_InstanceID.Building;
            if (building != 0)
            {
                return Singleton<BuildingManager>.instance.m_buildings.m_buffer[building].m_levelUpProgress != byte.MaxValue;
            }
            return false;
        }

        public void OnRebuildClicked()
        {
            ushort buildingID = m_InstanceID.Building;
            if (buildingID == 0)
            {
                return;
            }
            Singleton<SimulationManager>.instance.AddAction(delegate
            {
                BuildingManager instance = Singleton<BuildingManager>.instance;
                BuildingInfo info = instance.m_buildings.m_buffer[buildingID].Info;
                if (info is not null && (instance.m_buildings.m_buffer[buildingID].m_flags & Building.Flags.Collapsed) != 0)
                {
                    int relocationCost = info.m_buildingAI.GetRelocationCost();
                    Singleton<EconomyManager>.instance.FetchResource(EconomyManager.Resource.Construction, relocationCost, info.m_class);
                    Vector3 position = instance.m_buildings.m_buffer[buildingID].m_position;
                    float angle = instance.m_buildings.m_buffer[buildingID].m_angle;
                    RebuildBuilding(info, position, angle, buildingID, info.m_fixedHeight);
                    if (info.m_subBuildings != null && info.m_subBuildings.Length != 0)
                    {
                        Matrix4x4 matrix4x = default;
                        matrix4x.SetTRS(position, Quaternion.AngleAxis(angle * 57.29578f, Vector3.down), Vector3.one);
                        for (int i = 0; i < info.m_subBuildings.Length; i++)
                        {
                            BuildingInfo buildingInfo = info.m_subBuildings[i].m_buildingInfo;
                            Vector3 position2 = matrix4x.MultiplyPoint(info.m_subBuildings[i].m_position);
                            float angle2 = info.m_subBuildings[i].m_angle * ((float)Math.PI / 180f) + angle;
                            bool fixedHeight = info.m_subBuildings[i].m_fixedHeight;
                            ushort num = RebuildBuilding(buildingInfo, position2, angle2, 0, fixedHeight);
                            if (buildingID != 0 && num != 0)
                            {
                                instance.m_buildings.m_buffer[buildingID].m_subBuilding = num;
                                instance.m_buildings.m_buffer[num].m_parentBuilding = buildingID;
                                instance.m_buildings.m_buffer[num].m_flags |= Building.Flags.Untouchable;
                                buildingID = num;
                            }
                        }
                    }
                }
            });
        }

        private IEnumerator ToggleBuilding(ushort id, bool value)
        {
            if (Singleton<BuildingManager>.exists)
            {
                BuildingInfo info = Singleton<BuildingManager>.instance.m_buildings.m_buffer[id].Info;
                info.m_buildingAI.SetProductionRate(id, ref Singleton<BuildingManager>.instance.m_buildings.m_buffer[id], (byte)(value ? 100 : 0));
            }
            yield return 0;
        }

        private ushort RebuildBuilding(BuildingInfo info, Vector3 position, float angle, ushort buildingID, bool fixedHeight)
        {
            bool flag = false;
            ushort building;
            if (buildingID != 0)
            {
                Singleton<BuildingManager>.instance.RelocateBuilding(buildingID, position, angle);
                building = buildingID;
                flag = true;
            }
            else if (Singleton<BuildingManager>.instance.CreateBuilding(out building, ref Singleton<SimulationManager>.instance.m_randomizer, info, position, angle, 0, Singleton<SimulationManager>.instance.m_currentBuildIndex))
            {
                if (fixedHeight)
                {
                    Singleton<BuildingManager>.instance.m_buildings.m_buffer[building].m_flags |= Building.Flags.FixedHeight;
                }
                Singleton<SimulationManager>.instance.m_currentBuildIndex++;
                flag = true;
            }
            if (flag)
            {
                int publicServiceIndex = ItemClass.GetPublicServiceIndex(info.m_class.m_service);
                if (publicServiceIndex != -1)
                {
                    Singleton<BuildingManager>.instance.m_buildingDestroyed2.Disable();
                    Singleton<GuideManager>.instance.m_serviceNotUsed[publicServiceIndex].Disable();
                    Singleton<GuideManager>.instance.m_serviceNeeded[publicServiceIndex].Deactivate();
                    Singleton<CoverageManager>.instance.CoverageUpdated(info.m_class.m_service, info.m_class.m_subService, info.m_class.m_level);
                }
                BuildingTool.DispatchPlacementEffect(info, 0, position, angle, info.m_cellWidth, info.m_cellLength, bulldozing: false, collapsed: false);
            }
            return building;
        }

        public bool CanRebuild()
        {
            ushort building = m_InstanceID.Building;
            if (building != 0 && Singleton<BuildingManager>.instance.m_buildings.m_buffer[building].m_levelUpProgress == byte.MaxValue)
            {
                BuildingInfo info = Singleton<BuildingManager>.instance.m_buildings.m_buffer[building].Info;
                if (info != null)
                {
                    int relocationCost = info.m_buildingAI.GetRelocationCost();
                    if (Singleton<EconomyManager>.instance.PeekResource(EconomyManager.Resource.Construction, relocationCost) == relocationCost)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public void OnRelocateBuilding()
        {
            if (GetTool<BuildingTool>() != null)
            {
                GetTool<BuildingTool>().m_relocateCompleted += RelocateCompleted;
            }
            keepThisWorldInfoPanel = true;
            BuildingTool buildingTool = SetTool<BuildingTool>();
            buildingTool.m_prefab = null;
            buildingTool.m_relocate = m_InstanceID.Building;
            m_IsRelocating = true;
            TempHide();
        }

        private void TempHide()
        {
            cameraController.ClearTarget();
            ValueAnimator.Animate("Relocating", delegate (float val)
            {
                base.component.opacity = val;
            }, new AnimatedFloat(1f, 0f, 0.33f), delegate
            {
                UIView.library.Hide(GetType().Name);
            });
            MovingPanel.Find<UILabel>("MovingLabel").text = LocaleFormatter.FormatGeneric("BUILDING_MOVING", base.buildingName);
            MovingPanel.Show();
        }

        public void TempShow(Vector3 worldPosition, InstanceID instanceID)
        {
            MovingPanel.Hide();
            Show<RestaurantWorldInfoPanel>(worldPosition, instanceID);
            ValueAnimator.Animate("Relocating", delegate (float val)
            {
                base.component.opacity = val;
            }, new AnimatedFloat(0f, 1f, 0.33f));
        }

        private void Update()
        {
            if (m_IsRelocating)
            {
                BuildingTool currentTool = GetCurrentTool<BuildingTool>();
                if (currentTool != null && IsValidTarget() && currentTool.m_relocate != 0 && !MovingPanel.isVisible)
                {
                    MovingPanel.Show();
                    return;
                }
                if (!IsValidTarget() || (currentTool != null && currentTool.m_relocate == 0))
                {
                    mainToolbar.ResetLastTool();
                    MovingPanel.Hide();
                    m_IsRelocating = false;
                }
            }
            if (base.component.isVisible)
            {
                bool flag = IsCityServiceEnabled;
                if (m_OnOff.isChecked != flag)
                {
                    m_OnOff.eventCheckChanged -= OnOnOffChanged;
                    m_OnOff.isChecked = flag;
                    m_OnOff.eventCheckChanged += OnOnOffChanged;
                }
            }
        }

        private void OnMovingPanelCloseClicked(UIComponent comp, UIMouseEventParameter p)
        {
            m_IsRelocating = false;
            GetTool<BuildingTool>().CancelRelocate();
        }

        private void RelocateCompleted(InstanceID newID)
        {
            if (GetTool<BuildingTool>() != null)
            {
                GetTool<BuildingTool>().m_relocateCompleted -= RelocateCompleted;
            }
            m_IsRelocating = false;
            if (!newID.IsEmpty)
            {
                m_InstanceID = newID;
            }
            if (IsValidTarget())
            {
                BuildingTool tool = GetTool<BuildingTool>();
                if (tool == GetCurrentTool<BuildingTool>())
                {
                    SetTool<DefaultTool>();
                    if (InstanceManager.GetPosition(m_InstanceID, out var position, out var _, out var size))
                    {
                        position.y += size.y * 0.8f;
                    }
                    TempShow(position, m_InstanceID);
                }
            }
            else
            {
                MovingPanel.Hide();
                BuildingTool tool2 = GetTool<BuildingTool>();
                if (tool2 == GetCurrentTool<BuildingTool>())
                {
                    SetTool<DefaultTool>();
                }
                Hide();
            }
        }

        protected override void OnHide()
        {
            if (m_IsRelocating && GetTool<BuildingTool>() != null)
            {
                GetTool<BuildingTool>().m_relocateCompleted -= RelocateCompleted;
            }
            MovingPanel.Hide();
        }

        private static string FormatResourceWithUnit(uint amount)
        {
	    return string.Concat(str2: "kg", str0: amount.ToString(), str1: " ");
        }

    }
}
