using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ColossalFramework;
using ColossalFramework.Globalization;
using ColossalFramework.Threading;
using ColossalFramework.UI;
using ICities;
using IndustriesMeetsSunsetHarbor.AI;
using IndustriesMeetsSunsetHarbor.Managers;
using TransferManagerCore;
using UnityEngine;
using IndustriesMeetsSunsetHarbor.Utils;

namespace IndustriesMeetsSunsetHarbor.UI
{
    public sealed class ExtendedProcessingFacilityWorldInfoPanel : BuildingWorldInfoPanel
    {
        private UIPanel m_right;

        private UIPanel m_mainBottom;

        private UIPanel m_wrapper;

        private UIPanel m_layout;

        private UIButton m_BudgetButton;

        private UIButton m_MoveButton;

        private UIPanel m_ActionPanel;

        private UIButton m_RebuildButton;

        private UIComponent m_MovingPanel;

        private UILabel m_Type;

        private UILabel m_Status;

        private UILabel m_Upkeep;

        private UISprite m_Thumbnail;

        private UILabel m_BuildingInfo;

        private UILabel m_BuildingDesc;

        private UISprite m_BuildingService;

        private UIPanel m_Parkbuttons;

        private UIButton m_ShowIndustryInfoButton;

        private UICheckBox m_OnOff;

        private bool m_IsRelocating;

        private UIPanel m_VariationPanel;

        private UIDropDown m_VariationDropdown;

        private IndustryBuildingAI m_IndustryBuildingAI;

        private UIPanel m_workersTooltip;

        private UILabel m_workersInfoLabel;

        private UILabel m_UneducatedPlaces;

        private UILabel m_EducatedPlaces;

        private UILabel m_WellEducatedPlaces;

        private UILabel m_HighlyEducatedPlaces;

        private UILabel m_UneducatedWorkers;

        private UILabel m_EducatedWorkers;

        private UILabel m_WellEducatedWorkers;

        private UILabel m_HighlyEducatedWorkers;

        private UILabel m_OverWorkSituation;

        private UILabel m_JobsAvailLegend;

        private UIRadialChart m_WorkPlacesEducationChart;

        private UIRadialChart m_WorkersEducationChart;

        public Color32 m_UneducatedColor;

        public Color32 m_EducatedColor;

        public Color32 m_WellEducatedColor;

        public Color32 m_HighlyEducatedColor;

        public Color32 m_UnoccupiedWorkplaceColor;

        public float m_WorkersColorScalar = 0.5f;

        private UIPanel m_inputSection;

        private UIPanel m_outputSection;

        private ResourceBox m_input1;

        private ResourceBox m_input2;

        private ResourceBox m_input3;

        private ResourceBox m_lineInput;

        private ResourceBox m_lineOutput;

        private UISprite[] m_lineArrows;

        private UISprite[] m_inputArrows;

        private UILabel m_or1;

        private UILabel m_or2;

        private UIPanel m_choiceFrame;

        private ResourceBox m_mainOutput;

        private ResourceBox m_subOutput;

        private PlayerBuildingAI m_playerBuildingAI;

        private ExtendedProcessingFacilityAI m_extendedProcessingFacilityAI;

        private UISprite m_arrow1;

        private UISprite m_arrow2;

        private UISprite m_arrow3;

        private UISprite m_arrow4;

        private UIPanel m_inputOutputSection;

        private bool m_needResetTarget;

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
            m_right = Find<UIPanel>("Right");
            m_mainBottom = Find<UIPanel>("MainBottom");
            base.Start();
            m_wrapper = Find<UIPanel>("Wrapper");
            m_Type = Find<UILabel>("Type");
            m_Status = Find<UILabel>("Status");
            m_Upkeep = Find<UILabel>("Upkeep");
            m_Thumbnail = Find<UISprite>("Thumbnail");
            m_BuildingInfo = Find<UILabel>("Info");
            m_BuildingDesc = Find<UILabel>("Desc");
            m_BuildingService = Find<UISprite>("Service");
            m_BudgetButton = Find<UIButton>("Budget");
            m_MoveButton = Find<UIButton>("RelocateAction");
            m_BudgetButton.isEnabled = ToolsModifierControl.IsUnlocked(UnlockManager.Feature.Economy);

            Find<UIButton>("OpenPedestrianAreaButton").isVisible = false;
            Find<UIPanel>("WonderEffectPanel").isVisible = false;
            Find<UIPanel>("TotalWorksPanel").isVisible = false;
            Find<UIPanel>("Checkboxes").isVisible = false;
            Find<UIPanel>("IntercityTrainsPanel").isVisible = false;
            Find<UICheckBox>("AcceptIntercityTrains").isVisible = false;
            Find<UIButton>("OpenCampusPanelButton").isVisible = false;
            Find<UIButton>("OpenAirportPanelButton").isVisible = false;
            Find<UIButton>("LinesOverview").isVisible = false;
            Find<UIButton>("LevelUpButton").isVisible = false;
            Find<UIButton>("OpenPedestrianAreaButton").isVisible = false;
            Find<UIButton>("OpenMuseumCampusPanelButton").isVisible = false;
            Find<UIPanel>("TicketPriceSection").isVisible = false;
            Find<UIPanel>("AcademicWorksPanel").isVisible = false;
            Find<UILabel>("AcademicWorksPanelTitle").isVisible = false;
            Find<UIPanel>("BuildingVariationContainer").isVisible = false;
            Find<UIButton>("OpenParkPanelButton").isVisible = false;
            Find<UIPanel>("VehicleSelectorContainer").isVisible = false;
            Find<UIPanel>("AdditionalVehicleSelectorContainer").isVisible = false;
            Find<UIButton>("SpecialAction").isVisible = false;
            Find<UIButton>("DeleteFishingRouteButton").isVisible = false;
            Find<UIButton>("OpenRaceEventPanelButton").isVisible = false;
            Find<UIButton>("ReverseAction").isVisible = false;
            Find<UIButton>("SpectateAction").isVisible = false;

            m_ShowIndustryInfoButton = Find<UIButton>("OpenIndustryPanelButton");
            m_Parkbuttons = Find<UIPanel>("ParkButtons");
            m_ActionPanel = Find<UIPanel>("ActionPanel");
            m_RebuildButton = Find<UIButton>("RebuildButton");
            m_OnOff = Find<UICheckBox>("On/Off");
            m_OnOff.eventCheckChanged += OnOnOffChanged;
            m_VariationPanel = Find<UIPanel>("VariationPanel");
            m_VariationDropdown = Find<UIDropDown>("DropdownVariation");
            m_VariationDropdown.eventSelectedIndexChanged += OnVariationDropdownChanged;
            m_workersTooltip = Find<UIPanel>("WorkersTooltip");
            m_workersTooltip.Hide();
            m_workersInfoLabel = Find<UILabel>("TotalWorkerInfo");
            m_OverWorkSituation = Find<UILabel>("OverWorkSituation");
            m_UneducatedPlaces = Find<UILabel>("UneducatedPlaces");
            m_UneducatedWorkers = Find<UILabel>("UneducatedWorkers");
            m_EducatedPlaces = Find<UILabel>("EducatedPlaces");
            m_EducatedWorkers = Find<UILabel>("EducatedWorkers");
            m_WellEducatedPlaces = Find<UILabel>("WellEducatedPlaces");
            m_WellEducatedWorkers = Find<UILabel>("WellEducatedWorkers");
            m_HighlyEducatedPlaces = Find<UILabel>("HighlyEducatedPlaces");
            m_HighlyEducatedWorkers = Find<UILabel>("HighlyEducatedWorkers");
            m_JobsAvailLegend = Find<UILabel>("JobsAvailAmount");
            m_JobsAvailLegend.color = m_UnoccupiedWorkplaceColor;
            m_WorkPlacesEducationChart = Find<UIRadialChart>("WorkPlacesEducationChart");
            m_WorkersEducationChart = Find<UIRadialChart>("WorkersEducationChart");
            Color[] array = [m_UneducatedColor, m_EducatedColor, m_WellEducatedColor, m_HighlyEducatedColor];
            Color32 color;
            for (int i = 0; i < 4; i++)
            {
                UIRadialChart.SliceSettings slice = m_WorkPlacesEducationChart.GetSlice(i);
                color = array[i];
                m_WorkPlacesEducationChart.GetSlice(i).outterColor = color;
                slice.innerColor = color;
                UIRadialChart.SliceSettings slice2 = m_WorkersEducationChart.GetSlice(i);
                color = MultiplyColor(array[i], m_WorkersColorScalar);
                m_WorkersEducationChart.GetSlice(i).outterColor = color;
                slice2.innerColor = color;
            }
            UIRadialChart.SliceSettings slice3 = m_WorkersEducationChart.GetSlice(4);
            color = m_UnoccupiedWorkplaceColor;
            m_WorkersEducationChart.GetSlice(4).outterColor = color;
            slice3.innerColor = color;
            m_UneducatedPlaces.color = m_UneducatedColor;
            m_EducatedPlaces.color = m_EducatedColor;
            m_WellEducatedPlaces.color = m_WellEducatedColor;
            m_HighlyEducatedPlaces.color = m_HighlyEducatedColor;
            m_UneducatedWorkers.color = MultiplyColor(m_UneducatedColor, m_WorkersColorScalar);
            m_EducatedWorkers.color = MultiplyColor(m_EducatedColor, m_WorkersColorScalar);
            m_WellEducatedWorkers.color = MultiplyColor(m_WellEducatedColor, m_WorkersColorScalar);
            m_HighlyEducatedWorkers.color = MultiplyColor(m_HighlyEducatedColor, m_WorkersColorScalar);
            m_inputSection = Find<UIPanel>("InputSection");
            m_outputSection = Find<UIPanel>("OutputSection");
            m_arrow1 = Find<UISprite>("Arrow1");
            m_arrow2 = Find<UISprite>("Arrow2");
            m_arrow3 = Find<UISprite>("Arrow3");
            m_inputOutputSection = Find<UIPanel>("InputOutputSection");
            m_layout = Find<UIPanel>("Layout");

            var inputPanel = Find<UIPanel>("StorageInput");
            var outputPanel = Find<UIPanel>("StorageOutput");
            m_input2 = new ResourceBox(Instantiate(inputPanel.gameObject, m_inputSection.transform, false).GetComponent<UIPanel>(), "Input2");
            m_input3 = new ResourceBox(Instantiate(inputPanel.gameObject, m_inputSection.transform, false).GetComponent<UIPanel>(), "Input3");
            m_lineInput = new ResourceBox(Instantiate(inputPanel.gameObject, m_inputSection.transform, false).GetComponent<UIPanel>(), "LineInput");
            m_lineOutput = new ResourceBox(Instantiate(outputPanel.gameObject, m_outputSection.transform, false).GetComponent<UIPanel>(), "LineOutput");
            m_inputArrows = [m_arrow1, CloneArrow(m_arrow1, "InputArrow2"), CloneArrow(m_arrow1, "InputArrow3")];
            m_lineArrows = [CloneArrow(m_arrow1, "LineArrow1"), CloneArrow(m_arrow2, "LineArrow2"), CloneArrow(m_arrow3, "LineArrow3")];
            m_or1 = AddOrLabel("Or1");
            m_or2 = AddOrLabel("Or2");
            m_choiceFrame = AlternativesFrame.Add(m_inputSection);
            m_subOutput = new ResourceBox(Instantiate(outputPanel.gameObject, m_outputSection.transform, false).GetComponent<UIPanel>(), "Output2");
            m_input1 = new ResourceBox(inputPanel, null);
            m_mainOutput = new ResourceBox(outputPanel, null);
            m_arrow4 = Instantiate(m_arrow3.gameObject, m_outputSection.transform, false).GetComponent<UISprite>();
            m_arrow4.name = "Arrow4";

            Find<UIButton>("Close").eventClick += delegate (UIComponent c, UIMouseEventParameter r)
            {
                Hide();
            };
            m_MoveButton.eventClick += delegate (UIComponent c, UIMouseEventParameter r)
            {
                OnRelocateBuilding();
            };
            m_RebuildButton.eventClick += delegate (UIComponent c, UIMouseEventParameter r)
            {
                OnRebuildClicked();
            };
            m_ShowIndustryInfoButton.eventClick += delegate (UIComponent c, UIMouseEventParameter r)
            {
                OpenIndustryInfoPanel();
            };
        }

        private void OnVariationDropdownChanged(UIComponent component, int value)
        {
            // only the animal pastures have this choice, each appearance is a building type of its own
            if (!m_IndustryBuildingAI.GetVariations(out var variations))
            {
                return;
            }
            ushort buildingID = m_InstanceID.Building;
            AppearanceChanger.Change(buildingID, variations, m_VariationDropdown, delegate
            {
                if (m_InstanceID.Building == buildingID && Singleton<BuildingManager>.instance.m_buildings.m_buffer[buildingID].Info.m_buildingAI is ExtendedProcessingFacilityAI newAI)
                {
                    m_IndustryBuildingAI = newAI;
                    m_extendedProcessingFacilityAI = newAI;
                    m_NameField.text = GetName();
                }
            });
        }

        private void OnOnOffChanged(UIComponent comp, bool value)
        {
            IsCityServiceEnabled = value;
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

        private void OnMovingPanelCloseClicked(UIComponent comp, UIMouseEventParameter p)
        {
            m_IsRelocating = false;
            ToolsModifierControl.GetTool<BuildingTool>().CancelRelocate();
        }

        private void TempHide()
        {
            ToolsModifierControl.cameraController.ClearTarget();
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
            WorldInfoPanel.Show<CityServiceWorldInfoPanel>(worldPosition, instanceID);
            ValueAnimator.Animate("Relocating", delegate (float val)
            {
                base.component.opacity = val;
            }, new AnimatedFloat(0f, 1f, 0.33f));
        }

        private void Update()
        {
            if (m_needResetTarget)
            {
                OnSetTarget();
            }
            if (m_IsRelocating)
            {
                BuildingTool currentTool = ToolsModifierControl.GetCurrentTool<BuildingTool>();
                if (currentTool != null && IsValidTarget() && currentTool.m_relocate != 0 && !MovingPanel.isVisible)
                {
                    MovingPanel.Show();
                    return;
                }
                if (!IsValidTarget() || (currentTool != null && currentTool.m_relocate == 0))
                {
                    ToolsModifierControl.mainToolbar.ResetLastTool();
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

        private void RelocateCompleted(InstanceID newID)
        {
            if (ToolsModifierControl.GetTool<BuildingTool>() != null)
            {
                ToolsModifierControl.GetTool<BuildingTool>().m_relocateCompleted -= RelocateCompleted;
            }
            m_IsRelocating = false;
            if (!newID.IsEmpty)
            {
                m_InstanceID = newID;
            }
            if (IsValidTarget())
            {
                BuildingTool tool = ToolsModifierControl.GetTool<BuildingTool>();
                if (tool == ToolsModifierControl.GetCurrentTool<BuildingTool>())
                {
                    ToolsModifierControl.SetTool<DefaultTool>();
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
                BuildingTool tool2 = ToolsModifierControl.GetTool<BuildingTool>();
                if (tool2 == ToolsModifierControl.GetCurrentTool<BuildingTool>())
                {
                    ToolsModifierControl.SetTool<DefaultTool>();
                }
                Hide();
            }
        }

        protected override void OnHide()
        {
            if (m_IsRelocating && ToolsModifierControl.GetTool<BuildingTool>() != null)
            {
                ToolsModifierControl.GetTool<BuildingTool>().m_relocateCompleted -= RelocateCompleted;
            }
            MovingPanel.Hide();
        }

        protected override void OnSetTarget()
        {
            m_needResetTarget = false;
            base.OnSetTarget();
            if (m_InstanceID.Type != InstanceType.Building || m_InstanceID.Building == 0)
            {
                return;
            }
            ushort building = m_InstanceID.Building;
            Building data = Singleton<BuildingManager>.instance.m_buildings.m_buffer[building];
            m_playerBuildingAI = data.Info.GetAI() as PlayerBuildingAI;
            m_IndustryBuildingAI = data.Info.GetAI() as IndustryBuildingAI;
            m_extendedProcessingFacilityAI = m_IndustryBuildingAI as ExtendedProcessingFacilityAI;
            m_ShowHideRoutesButton.isVisible = CanBuildingHaveRoutes(building);
            int num = 0;
            m_VariationPanel.isVisible = false;
            if (m_playerBuildingAI != null)
            {
                m_playerBuildingAI.CountWorkPlaces(out var workPlaceCount, out var workPlaceCount2, out var workPlaceCount3, out var workPlaceCount4);
                num = workPlaceCount + workPlaceCount2 + workPlaceCount3 + workPlaceCount4;
            }
            if (m_IndustryBuildingAI != null && m_IndustryBuildingAI.GetVariations(out var variations) && variations.m_size > 1)
            {
                m_VariationPanel.isVisible = true;
                List<string> list = [];
                int selectedIndex = -1;
                for (int i = 0; i < variations.m_size; i++)
                {
                    string id = "FIELDVARIATION" + "_" + Singleton<SimulationManager>.instance.m_metaData.m_environment.ToUpper();
                    string empty = (Locale.Exists(id, variations.m_buffer[i].m_info.name) ? Locale.Get(id, variations.m_buffer[i].m_info.name) : ((!Locale.Exists("FIELDVARIATION", variations.m_buffer[i].m_info.name)) ? variations.m_buffer[i].m_info.GetUncheckedLocalizedTitle() : Locale.Get("FIELDVARIATION", variations.m_buffer[i].m_info.name)));
                    list.Add(empty);
                    if (m_IndustryBuildingAI.m_info.name == variations.m_buffer[i].m_info.name)
                    {
                        selectedIndex = i;
                    }
                }
                m_VariationDropdown.items = [.. list];
                m_VariationDropdown.selectedIndex = selectedIndex;
            }
            m_workersInfoLabel.isVisible = num > 0;
            m_inputOutputSection.isVisible = true;
            m_inputSection.isVisible = true;
            m_outputSection.isVisible = true;
            m_inputOutputSection.isVisible = true;
            m_ShowIndustryInfoButton.isVisible = true;
        }

        private bool CanBuildingHaveRoutes(ushort id)
        {
            if (Singleton<BuildingManager>.instance.m_buildings.m_buffer[id].Info.m_circular)
            {
                return false;
            }
            if (Singleton<BuildingManager>.instance.m_buildings.m_buffer[id].Info.m_placementMode == BuildingInfo.PlacementMode.OnWater)
            {
                return false;
            }
            return true;
        }

        protected override void UpdateBindings()
        {
            base.UpdateBindings();
            if (Singleton<BuildingManager>.exists && m_InstanceID.Type == InstanceType.Building && m_InstanceID.Building != 0)
            {
                ushort building = m_InstanceID.Building;
                BuildingManager instance = Singleton<BuildingManager>.instance;
                Building building2 = instance.m_buildings.m_buffer[building];
                BuildingInfo info = building2.Info;
                BuildingAI buildingAI = info.m_buildingAI;
                m_Type.text = Singleton<BuildingManager>.instance.GetDefaultBuildingName(building, InstanceID.Empty);
                m_Status.text = buildingAI.GetLocalizedStatus(building, ref instance.m_buildings.m_buffer[m_InstanceID.Building]);
                m_Upkeep.text = LocaleFormatter.FormatUpkeep(buildingAI.GetResourceRate(building, ref instance.m_buildings.m_buffer[building], EconomyManager.Resource.Maintenance), isDistanceBased: false);
                m_Thumbnail.atlas = info.m_Atlas;
                m_Thumbnail.spriteName = info.m_Thumbnail;
                if (m_Thumbnail.atlas != null && !string.IsNullOrEmpty(m_Thumbnail.spriteName))
                {
                    UITextureAtlas.SpriteInfo spriteInfo = m_Thumbnail.atlas[m_Thumbnail.spriteName];
                    if (spriteInfo != null)
                    {
                        m_Thumbnail.size = spriteInfo.pixelSize;
                    }
                }
                m_BuildingDesc.text = info.GetLocalizedDescriptionShortWithEnviroment();
                m_BuildingInfo.text = buildingAI.GetLocalizedStats(building, ref instance.m_buildings.m_buffer[building]);
                m_BuildingInfo.isVisible = m_BuildingInfo.text != string.Empty;
                ItemClass.Service service = info.GetService();
                if (service != ItemClass.Service.None)
                {
                    string text0 = ColossalFramework.Utils.GetNameByValue(service, "Game");
                    m_BuildingService.spriteName = "UIFilterProcessingBuildings";
                    m_BuildingService.tooltip = Locale.Get("MAIN_TOOL", text0);
                }
                string tooltip = string.Empty;
                m_BuildingService.isVisible = service != ItemClass.Service.None;
                m_MoveButton.isEnabled = buildingAI != null && buildingAI.CanBeRelocated(building, ref instance.m_buildings.m_buffer[building], out tooltip);
                m_MoveButton.tooltipLocaleID = ((!m_MoveButton.isEnabled) ? tooltip : "CITYSERVICE_MOVE");
                if ((building2.m_flags & Building.Flags.Collapsed) != Building.Flags.None)
                {
                    m_RebuildButton.tooltip = ((!IsDisasterServiceRequired()) ? LocaleFormatter.FormatCost(buildingAI.GetRelocationCost(), isDistanceBased: false) : Locale.Get("CITYSERVICE_TOOLTIP_DISASTERSERVICEREQUIRED"));
                    m_RebuildButton.isVisible = Singleton<LoadingManager>.instance.SupportsExpansion(Expansion.NaturalDisasters);
                    m_RebuildButton.isEnabled = CanRebuild();
                    m_ActionPanel.isVisible = false;
                    m_VariationDropdown.isEnabled = false;
                    m_VariationDropdown.tooltip = Locale.Get("VARIATIONBUILDING_COLLAPSED_TOOLTIP");
                }
                else if (building2.m_fireIntensity > 0)
                {
                    m_ActionPanel.isVisible = false;
                    m_VariationDropdown.isEnabled = false;
                    m_VariationDropdown.tooltip = Locale.Get("VARIATIONBUILDING_ONFIRE_TOOLTIP");
                }
                else
                {
                    m_RebuildButton.isVisible = false;
                    m_ActionPanel.isVisible = true;
                    m_VariationDropdown.isEnabled = true;
                    m_VariationDropdown.tooltip = string.Empty;
                }
                if (m_workersInfoLabel.isVisible && m_playerBuildingAI != null)
                {
                    UpdateWorkers(ref instance.m_buildings.m_buffer[building]);
                }

                UpdateProduction(m_InstanceID.Building, ref instance.m_buildings.m_buffer[building]);

                base.component.size = m_wrapper.size;
                m_mainBottom.width = m_wrapper.width;
                m_BuildingInfo.width = m_right.width;
            }
            m_BudgetButton.isEnabled = ToolsModifierControl.IsUnlocked(UnlockManager.Feature.Economy);
            m_Parkbuttons.isVisible = true;
        }

        public void OnBudgetClicked()
        {
            if (ToolsModifierControl.IsUnlocked(UnlockManager.Feature.Economy))
            {
                ToolsModifierControl.mainToolbar.ShowEconomyPanel(1);
                WorldInfoPanel.Hide<CityServiceWorldInfoPanel>();
            }
        }

        public void OnRelocateBuilding()
        {
            if (ToolsModifierControl.GetTool<BuildingTool>() != null)
            {
                ToolsModifierControl.GetTool<BuildingTool>().m_relocateCompleted += RelocateCompleted;
            }
            ToolsModifierControl.keepThisWorldInfoPanel = true;
            BuildingTool buildingTool = ToolsModifierControl.SetTool<BuildingTool>();
            buildingTool.m_prefab = null;
            buildingTool.m_relocate = m_InstanceID.Building;
            m_IsRelocating = true;
            TempHide();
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
                if (info is not null && (instance.m_buildings.m_buffer[buildingID].m_flags & Building.Flags.Collapsed) != Building.Flags.None)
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

        private bool IsDisasterServiceRequired()
        {
            ushort building = m_InstanceID.Building;
            if (building != 0)
            {
                return Singleton<BuildingManager>.instance.m_buildings.m_buffer[building].m_levelUpProgress != byte.MaxValue;
            }
            return false;
        }

        public void OpenParkInfoPanel()
        {
            ushort building = m_InstanceID.Building;
            Vector3 position = Singleton<BuildingManager>.instance.m_buildings.m_buffer[building].m_position;
            WorldInfoPanel.Show<ParkWorldInfoPanel>(position, new InstanceID
            {
                Park = Singleton<DistrictManager>.instance.GetPark(position)
            });
            OnCloseButton();
        }

        public void OpenIndustryInfoPanel()
        {
            ushort building = m_InstanceID.Building;
            Vector3 position = Singleton<BuildingManager>.instance.m_buildings.m_buffer[building].m_position;
            InstanceID id = new()
            {
                Park = Singleton<DistrictManager>.instance.GetPark(position)
            };
            if (!FarmingWorldInfoPanel.ShowForArea(position, id))
            {
                WorldInfoPanel.Show<IndustryWorldInfoPanel>(position, id);
            }
            OnCloseButton();
        }

        private void UpdateWorkers(ref Building building)
        {
            if (!Singleton<CitizenManager>.exists || !(m_playerBuildingAI != null))
            {
                return;
            }
            m_playerBuildingAI.CountWorkPlaces(out var workPlaceCount, out var workPlaceCount2, out var workPlaceCount3, out var workPlaceCount4);
            CitizenManager instance = Singleton<CitizenManager>.instance;
            uint num = building.m_citizenUnits;
            int num2 = 0;
            int num3 = 0;
            int num5 = 0;
            int num6 = 0;
            int num7 = 0;
            int num8 = 0;
            int num4 = workPlaceCount + workPlaceCount2 + workPlaceCount3 + workPlaceCount4;
            while (num != 0)
            {
                uint nextUnit = instance.m_units.m_buffer[num].m_nextUnit;
                if ((instance.m_units.m_buffer[num].m_flags & CitizenUnit.Flags.Work) != CitizenUnit.Flags.None)
                {
                    for (int i = 0; i < 5; i++)
                    {
                        uint citizen = instance.m_units.m_buffer[num].GetCitizen(i);
                        if (citizen != 0 && !instance.m_citizens.m_buffer[citizen].Dead && (instance.m_citizens.m_buffer[citizen].m_flags & Citizen.Flags.MovingIn) == 0)
                        {
                            num3++;
                            switch (instance.m_citizens.m_buffer[citizen].EducationLevel)
                            {
                                case Citizen.Education.Uneducated:
                                    num5++;
                                    break;
                                case Citizen.Education.OneSchool:
                                    num6++;
                                    break;
                                case Citizen.Education.TwoSchools:
                                    num7++;
                                    break;
                                case Citizen.Education.ThreeSchools:
                                    num8++;
                                    break;
                            }
                        }
                    }
                }
                num = nextUnit;
                if (++num2 > 524288)
                {
                    CODebugBase<LogChannel>.Error(LogChannel.Core, "Invalid list detected!\n" + Environment.StackTrace);
                    break;
                }
            }
            int num9 = 0;
            int num10 = workPlaceCount - num5;
            if (num6 > workPlaceCount2)
            {
                num9 += Mathf.Max(0, Mathf.Min(num10, num6 - workPlaceCount2));
            }
            num10 += workPlaceCount2 - num6;
            if (num7 > workPlaceCount3)
            {
                num9 += Mathf.Max(0, Mathf.Min(num10, num7 - workPlaceCount3));
            }
            num10 += workPlaceCount3 - num7;
            if (num8 > workPlaceCount4)
            {
                num9 += Mathf.Max(0, Mathf.Min(num10, num8 - workPlaceCount4));
            }
            string format = Locale.Get((num9 != 1) ? "ZONEDBUILDING_OVEREDUCATEDWORKERS" : "ZONEDBUILDING_OVEREDUCATEDWORKER");
            m_OverWorkSituation.text = StringUtils.SafeFormat(format, num9);
            m_OverWorkSituation.isVisible = num9 > 0;
            m_UneducatedPlaces.text = workPlaceCount.ToString();
            m_EducatedPlaces.text = workPlaceCount2.ToString();
            m_WellEducatedPlaces.text = workPlaceCount3.ToString();
            m_HighlyEducatedPlaces.text = workPlaceCount4.ToString();
            m_UneducatedWorkers.text = num5.ToString();
            m_EducatedWorkers.text = num6.ToString();
            m_WellEducatedWorkers.text = num7.ToString();
            m_HighlyEducatedWorkers.text = num8.ToString();
            m_JobsAvailLegend.text = Mathf.Max(0, num4 - (num5 + num6 + num7 + num8)).ToString();
            int num11 = GetValue(workPlaceCount, num4);
            int value = GetValue(workPlaceCount2, num4);
            int value2 = GetValue(workPlaceCount3, num4);
            int value3 = GetValue(workPlaceCount4, num4);
            int num12 = num11 + value + value2 + value3;
            if (num12 != 0 && num12 != 100)
            {
                num11 = 100 - (value + value2 + value3);
            }
            m_WorkPlacesEducationChart.SetValues(num11, value, value2, value3);
            int value4 = GetValue(num5, num4);
            int value5 = GetValue(num6, num4);
            int value6 = GetValue(num7, num4);
            int value7 = GetValue(num8, num4);
            int num14 = value4 + value5 + value6 + value7;
            int num13 = 100 - num14;
            m_WorkersEducationChart.SetValues(value4, value5, value6, value7, num13);
            m_workersInfoLabel.text = StringUtils.SafeFormat(Locale.Get("ZONEDBUILDING_WORKERS"), num3, num4);
        }

        private static int GetValue(int value, int total)
        {
            float num = (float)value / (float)total;
            return Mathf.Clamp(Mathf.FloorToInt(num * 100f), 0, 100);
        }

        private Color32 MultiplyColor(Color col, float scalar)
        {
            Color color = col * scalar;
            color.a = col.a;
            return color;
        }

        private void UpdateProduction(ushort buildingID, ref Building data)
        {
            var ai = m_extendedProcessingFacilityAI;
            if (ai == null)
            {
                m_inputOutputSection.isVisible = false;
                return;
            }
            var buffers = CustomBuffersManager.ReadCustomBuffer(buildingID);
            var choices = ai.m_inputResource1.Where(r => r != CustomTransferReason.Reason.None).ToArray();
            var input1 = choices.Length > 0 ? choices[0] : CustomTransferReason.Reason.None;
            var input2 = ai.m_inputResource2.Where(r => r != CustomTransferReason.Reason.None).DefaultIfEmpty(CustomTransferReason.Reason.None).First();
            var input3 = ai.m_inputResource3.Where(r => r != CustomTransferReason.Reason.None).DefaultIfEmpty(CustomTransferReason.Reason.None).First();
            bool twoInputs = input2 != CustomTransferReason.Reason.None;
            bool threeInputs = twoInputs && input3 != CustomTransferReason.Reason.None;
            bool twoOutputs = ai.m_outputResource2 != CustomTransferReason.Reason.None;

            // when any one of several resources is enough, they are all shown with "or" between them
            int choiceCount = twoInputs ? 1 : Mathf.Clamp(choices.Length, 1, 3);

            PlaceProduction(threeInputs ? 3 : twoInputs ? 2 : 1, twoOutputs, choiceCount, ai.HasSecondLine);
            SetResource(m_input1, input1, (int)buffers.Get((int)input1), ai.GetInputBufferSize1(buildingID, ref data));
            SetResource(m_mainOutput, ai.m_outputResource1, (int)buffers.Get((int)ai.m_outputResource1), ai.GetOutputBufferSize1(buildingID, ref data));
            string inputs = UILabelUtils.GetResourceName(input1);
            string outputs = UILabelUtils.GetResourceName(ai.m_outputResource1);
            ResourceBox[] choiceBoxes = [m_input1, m_input2, m_input3];
            for (int i = 1; i < choiceCount; i++)
            {
                SetResource(choiceBoxes[i], choices[i], (int)buffers.Get((int)choices[i]), ai.GetInputBufferSize1(buildingID, ref data));
                inputs += " / " + UILabelUtils.GetResourceName(choices[i]);
            }
            if (twoInputs)
            {
                SetResource(m_input2, input2, (int)buffers.Get((int)input2), ai.GetInputBufferSize2(buildingID, ref data));
                inputs += ", " + UILabelUtils.GetResourceName(input2);
            }
            if (threeInputs)
            {
                SetResource(m_input3, input3, (int)buffers.Get((int)input3), ai.GetInputBufferSize3(buildingID, ref data));
                inputs += ", " + UILabelUtils.GetResourceName(input3);
            }
            if (twoOutputs)
            {
                SetResource(m_subOutput, ai.m_outputResource2, (int)buffers.Get((int)ai.m_outputResource2), ai.GetOutputBufferSize2(buildingID, ref data));
                outputs += ", " + UILabelUtils.GetResourceName(ai.m_outputResource2);
            }
            string tooltip = StringUtils.SafeFormat(Locale.Get("INUDSTRYBUILDING_PROCESSINGTOOLTIP"), inputs, outputs);
            foreach (UISprite arrow in m_inputArrows)
            {
                arrow.tooltip = tooltip;
            }
            m_arrow2.tooltip = tooltip;
            m_arrow3.tooltip = tooltip;
            m_arrow4.tooltip = tooltip;
            if (ai.HasSecondLine)
            {
                SetResource(m_lineInput, ai.m_lineInputResource, (int)buffers.Get((int)ai.m_lineInputResource), ai.GetLineBufferSize(ref data, false));
                SetResource(m_lineOutput, ai.m_lineOutputResource, (int)buffers.Get((int)ai.m_lineOutputResource), ai.GetLineBufferSize(ref data, true));
                string lineTooltip = StringUtils.SafeFormat(Locale.Get("INUDSTRYBUILDING_PROCESSINGTOOLTIP"), UILabelUtils.GetResourceName(ai.m_lineInputResource), UILabelUtils.GetResourceName(ai.m_lineOutputResource));
                foreach (UISprite arrow in m_lineArrows)
                {
                    arrow.tooltip = lineTooltip;
                }
            }
        }

        // One input and one output look like the game's own panel, each other input or a sub output adds a row.
        // Resources that can replace each other are closer together, with "or" between them and a border around them.
        // A second production line has a row of its own below all that.
        private void PlaceProduction(int neededInputs, bool twoOutputs, int choiceCount, bool secondLine)
        {
            const float boxWidth = 160f, boxHeight = 35f, rowStep = 43f;
            const float subWidth = 130f, subHeight = 28f, subArrow = 18f;
            const float choiceHeight = 30f, orHeight = 16f;
            bool choice = choiceCount > 1;
            bool twoInputs = neededInputs > 1;
            bool twoRows = twoInputs || twoOutputs;
            float rowsHeight = (Mathf.Max(neededInputs, 2) - 1) * rowStep + boxHeight;
            float outputHeight = twoOutputs ? rowStep + boxHeight : boxHeight;
            float choicesHeight = choiceCount * choiceHeight + (choiceCount - 1) * orHeight;
            float height = choice ? Mathf.Max(choicesHeight + 2f * AlternativesFrame.Margin, outputHeight) : twoRows ? rowsHeight : 37f;
            float middle = choice || twoRows ? (height - boxHeight) / 2f : -0.5f;
            float outputTop = twoOutputs ? (height - outputHeight) / 2f : middle;

            const float lineGap = 14f;
            float fullHeight = secondLine ? height + lineGap + boxHeight : height;
            m_inputOutputSection.height = fullHeight + 8f;
            m_layout.height = fullHeight + 8f;
            m_inputSection.height = fullHeight;
            m_outputSection.height = fullHeight;

            float lineTop = height + lineGap;
            m_lineInput.panel.isVisible = secondLine;
            m_lineInput.Place(16f, lineTop, boxWidth, boxHeight, 0.8125f);
            m_lineOutput.panel.isVisible = secondLine;
            m_lineOutput.Place(-1f, lineTop, boxWidth, boxHeight, 0.8125f);
            float[] lineArrowRights = [18f, 201f, 185f];
            for (int i = 0; i < m_lineArrows.Length; i++)
            {
                m_lineArrows[i].isVisible = secondLine;
                PlaceArrow(m_lineArrows[i], lineArrowRights[i], lineTop + boxHeight / 2f, 26f, 26f);
            }

            m_input2.panel.isVisible = twoInputs || choiceCount > 1;
            m_input3.panel.isVisible = neededInputs > 2 || choiceCount > 2;
            m_or1.isVisible = choiceCount > 1;
            m_or2.isVisible = choiceCount > 2;
            m_choiceFrame.isVisible = choice;
            if (choice)
            {
                float top = (height - choicesHeight) / 2f;
                m_input1.Place(16f, top, boxWidth, choiceHeight, 0.8125f);
                m_input2.Place(16f, top + choiceHeight + orHeight, boxWidth, choiceHeight, 0.8125f);
                m_input3.Place(16f, top + 2f * (choiceHeight + orHeight), boxWidth, choiceHeight, 0.8125f);
                AlternativesFrame.Place(m_choiceFrame, 16f, top, boxWidth, choicesHeight);
                m_or1.relativePosition = new Vector3(16f, top + choiceHeight);
                m_or2.relativePosition = new Vector3(16f, top + 2f * choiceHeight + orHeight);
            }
            else
            {
                m_input1.Place(16f, twoInputs ? 0f : middle, boxWidth, boxHeight, 0.8125f);
                m_input2.Place(16f, rowStep, boxWidth, boxHeight, 0.8125f);
                m_input3.Place(16f, 2f * rowStep, boxWidth, boxHeight, 0.8125f);
            }
            m_mainOutput.Place(-1f, outputTop, boxWidth, boxHeight, 0.8125f);
            m_subOutput.panel.isVisible = twoOutputs;
            m_subOutput.Place(-1f, outputTop + rowStep + (boxHeight - subHeight) / 2f, subWidth, subHeight, 0.6875f);

            float arrowHeight = choice ? height - 20f : twoRows ? height - 22f : 26f;
            // each input has its own arrow
            UIPanel[] inputPanels = [m_input1.panel, m_input2.panel, m_input3.panel];
            int inputCount = twoInputs ? neededInputs : choiceCount;
            for (int i = 0; i < m_inputArrows.Length; i++)
            {
                m_inputArrows[i].isVisible = i < inputCount;
                PlaceArrow(m_inputArrows[i], choice ? 12f : 18f, inputPanels[i].relativePosition.y + inputPanels[i].height / 2f, 26f, 26f);
            }
            // the border needs some of the room between the inputs and the outputs
            PlaceArrow(m_arrow2, 201f, height / 2f, choice ? 21f : 26f, arrowHeight);
            PlaceArrow(m_arrow3, 185f, outputTop + boxHeight / 2f, 26f, 26f);
            m_arrow4.isVisible = twoOutputs;
            PlaceArrow(m_arrow4, subWidth - 1f + subArrow, outputTop + rowStep + boxHeight / 2f, subArrow, subArrow);
        }

        private static UISprite CloneArrow(UISprite arrow, string newName)
        {
            UISprite clone = Instantiate(arrow.gameObject, arrow.transform.parent, false).GetComponent<UISprite>();
            clone.name = newName;
            return clone;
        }

        private UILabel AddOrLabel(string labelName)
        {
            UILabel label = m_inputSection.AddUIComponent<UILabel>();
            label.name = labelName;
            label.font = m_Type.font;
            label.textScale = 0.75f;
            label.autoSize = false;
            label.size = new Vector2(160f, 16f);
            label.textAlignment = UIHorizontalAlignment.Center;
            label.verticalAlignment = UIVerticalAlignment.Middle;
            label.text = AlternativesFrame.Or;
            label.isVisible = false;
            return label;
        }

        // the arrows are turned by 90 degrees around their top left corner, so x is the right side on the screen and the size is (height, width)
        private static void PlaceArrow(UISprite arrow, float right, float centerY, float width, float height)
        {
            arrow.size = new Vector2(height, width);
            arrow.relativePosition = new Vector3(right, centerY - height / 2f);
        }

        private void SetResource(ResourceBox box, CustomTransferReason.Reason reason, int amount, int capacity)
        {
            bool known = reason != CustomTransferReason.Reason.None;
            box.sprite.isVisible = known;
            box.buffer.value = known ? IndustryWorldInfoPanel.SafelyNormalize(amount, capacity) : 0f;
            box.SetName(known ? UILabelUtils.GetResourceName(reason) : string.Empty);
            if (!known)
            {
                box.panel.tooltip = string.Empty;
                return;
            }
            box.sprite.atlas = GetResourceAtlas(reason);
            box.sprite.spriteName = AtlasUtils.GetSpriteName(reason);
            box.buffer.progressColor = Managers.ResourceColors.Get((TransferManager.TransferReason)reason);
            box.panel.tooltip = StringUtils.SafeFormat(Locale.Get("INDUSTRYPANEL_BUFFERTOOLTIP"), IndustryWorldInfoPanel.FormatResource((uint)amount), IndustryWorldInfoPanel.FormatResourceWithUnit((uint)capacity, (TransferManager.TransferReason)reason));
        }

        /// <summary>One resource in the production row: the bar that shows how full the storage is, with the icon and the name on it.</summary>
        private sealed class ResourceBox
        {
            public readonly UIPanel panel;
            public readonly UISprite sprite;
            public readonly UIProgressBar buffer;
            public readonly UILabel label;
            private float m_textScale;
            private string m_name;

            public ResourceBox(UIPanel panel, string newName)
            {
                this.panel = panel;
                sprite = panel.GetComponentInChildren<UISprite>();
                buffer = panel.GetComponentInChildren<UIProgressBar>();
                label = panel.GetComponentInChildren<UILabel>();
                foreach (UIComponent part in new UIComponent[] { panel, sprite, buffer, label })
                {
                    part.anchor = UIAnchorStyle.None;
                    if (newName != null)
                    {
                        part.name = newName + part.GetType().Name;
                    }
                }
                label.autoSize = false;
                label.autoHeight = false;
                label.wordWrap = true;
                label.padding = new RectOffset(0, 0, 0, 0);
                label.verticalAlignment = UIVerticalAlignment.Middle;
            }

            public void Place(float x, float y, float width, float height, float textScale)
            {
                panel.relativePosition = new Vector3(x, y);
                if (panel.size == new Vector2(width, height) && m_textScale == textScale)
                {
                    return;
                }
                panel.size = new Vector2(width, height);
                // the bar is turned by 90 degrees around its center, so its size is (height, width)
                buffer.size = new Vector2(height, width);
                buffer.relativePosition = new Vector3((width - height) / 2f, (height - width) / 2f);
                float icon = height - 5f;
                sprite.size = new Vector2(icon, icon);
                sprite.relativePosition = new Vector3(2f, 2f);
                label.size = new Vector2(width - icon - 8f, height);
                label.relativePosition = new Vector3(icon + 4f, 0f);
                m_textScale = textScale;
                m_name = null;
            }

            public void SetName(string name)
            {
                if (name != m_name)
                {
                    UILabelUtils.SetFittedText(label, name, m_textScale, label.width, label.height);
                    m_name = name;
                }
            }
        }

        private UITextureAtlas GetResourceAtlas(CustomTransferReason.Reason reason)
        {
            if (reason != CustomTransferReason.Reason.None)
            {
                if ((CustomTransferReason.Reason)reason >= CustomTransferReason.Reason.MealsDeliveryLow)
                {
                    return TextureUtils.GetAtlas("IndustriesMeetsSunsetHarborAtlas");
                }
            }
            return UITextures.InGameAtlas;
        }
    }

}
