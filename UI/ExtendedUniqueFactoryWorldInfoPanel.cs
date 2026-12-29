using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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
    public class ExtendedUniqueFactoryWorldInfoPanel : BuildingWorldInfoPanel
    {
        private UILabel m_status;

        private UIButton m_RebuildButton;

        private UICheckBox m_OnOff;

        private UIPanel m_horizontalLine;

        private UIPanel m_inputContainer;

        private UIPanel m_outputContainer;

        private UITemplateList<UIPanel> m_inputs;

        private UITemplateList<UIPanel> m_outputs;

        private int m_inputResourceCount;

        private int m_outputResourceCount;

        private UISlider m_productionSlider;

        private UILabel m_productionRateLabel;

        private UILabel m_workplaces;

        private UILabel m_generatedInfo;

        private bool m_IsRelocating;

        private UIButton m_MoveButton;

        private UILabel m_Upkeep;

        private UILabel m_income;

        private UILabel m_expenses;

        private UIPanel m_VariationPanel;

        private UIDropDown m_VariationDropdown;

        private ExtendedUniqueFactoryAI m_extendedUniqueFactoryAI;

        private UIComponent m_MovingPanel;

        private List<string> m_inputItems;

        private List<string> m_outputItems;

        // made for the selected building only
        private readonly List<UIComponent> m_tempParts = [];

        private readonly List<SplitBuffer> m_splitBuffers = [];

        private readonly List<QualityBar> m_qualityBars = [];

        private const float INPUT_SLOT_WIDTH = 122f;

        private const float INPUT_SLOT_GAP = 10f;

        // a slot with alternatives grows so that their names stay readable
        private const float ALTERNATIVE_WIDTH = 72f;

        // two lines of text under the icon
        private const float NAME_HEIGHT = 33f;

        private const float INPUT_SIDE_MARGINS = 52f;

        // the bar of one alternative resource inside a shared input slot
        private struct SplitBuffer
        {
            public int m_inputIndex;
            public CustomTransferReason.Reason m_reason;
            public string m_label;
            public UIProgressBar m_bar;
        }

        // the bar for one quality of the product
        private struct QualityBar
        {
            public CustomTransferReason.Reason m_reason;
            public int m_quality;
            public UIProgressBar m_bar;
        }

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
            m_inputs = new UITemplateList<UIPanel>(m_inputContainer, "UniqueFactoryInputResource");
            m_productionSlider = Find<UISlider>("ProductionSlider");
            m_productionSlider.eventValueChanged += OnProductionRateChanged;
            m_productionRateLabel = Find<UILabel>("LabelProductionRate");
            m_workplaces = Find<UILabel>("LabelWorkplaces");
            m_MoveButton = Find<UIButton>("RelocateAction");
            m_RebuildButton = Find<UIButton>("RebuildButton");
            m_OnOff = Find<UICheckBox>("On/Off");
            m_OnOff.eventCheckChanged += OnOnOffChanged;
            m_Upkeep = Find<UILabel>("Upkeep");
            m_income = Find<UILabel>("IncomeLabel");
            m_expenses = Find<UILabel>("ExpensesLabel");
            SetupOutputTemplates();
            SetupVariationPanel();
            m_outputs = new UITemplateList<UIPanel>(m_outputContainer, "UniqueFactoryOutputResource");
            m_VariationDropdown = m_VariationPanel.Find<UIDropDown>("DropdownVariation");
            m_VariationDropdown.eventSelectedIndexChanged += OnVariationDropdownChanged;
            m_inputItems = [];
            m_outputItems = [];
            Find<UIButton>("Close").eventClick += delegate (UIComponent c, UIMouseEventParameter r)
            {
                Hide();
            };
        }

        private void OnVariationDropdownChanged(UIComponent component, int value)
        {
            if (!m_extendedUniqueFactoryAI.GetVariations(out var variations))
            {
                return;
            }
            Singleton<SimulationManager>.instance.AddAction(delegate
            {
                if (Singleton<BuildingManager>.exists)
                {
                    Singleton<BuildingManager>.instance.UpdateBuildingInfo(m_InstanceID.Building, variations[m_VariationDropdown.selectedIndex].m_info);
                    ThreadHelper.dispatcher.Dispatch(delegate
                    {
                        m_NameField.text = GetName();
                    });
                    IndustryBuildingAI industryBuildingAI = (IndustryBuildingAI)Singleton<BuildingManager>.instance.m_buildings.m_buffer[m_InstanceID.Building].Info.m_buildingAI;
                    industryBuildingAI.SetLastVariationIndex(value);
                }
            });
        }

        private void OnProductionRateChanged(UIComponent component, float value)
        {
            m_productionRateLabel.text = value + "%";
            if (Singleton<SimulationManager>.exists && m_InstanceID.Building != 0)
            {
                Singleton<SimulationManager>.instance.AddAction(SetProductionRate(m_InstanceID.Building, Mathf.RoundToInt(value)));
            }
        }

        private IEnumerator SetProductionRate(ushort id, int value)
        {
            if (Singleton<BuildingManager>.exists)
            {
                BuildingInfo info = Singleton<BuildingManager>.instance.m_buildings.m_buffer[id].Info;
                info.m_buildingAI.SetProductionRate(id, ref Singleton<BuildingManager>.instance.m_buildings.m_buffer[id], (byte)value);
            }
            yield return 0;
        }

        protected override void OnSetTarget()
        {
            base.OnSetTarget();
            foreach (var part in m_tempParts)
            {
                if (part != null)
                {
                    // Destroy waits until the end of the frame: until then Find would still give the labels of the
                    // previous building in place of the real ones, and the slot would keep its old name and icon
                    part.parent?.RemoveUIComponent(part);
                    part.gameObject.SetActive(false);
                    part.transform.SetParent(null, false);
                    Destroy(part.gameObject);
                }
            }
            m_tempParts.Clear();
            m_splitBuffers.Clear();
            m_qualityBars.Clear();
            m_inputItems = [];
            m_outputItems = [];
            ushort building = m_InstanceID.Building;
            Building data = Singleton<BuildingManager>.instance.m_buildings.m_buffer[building];
            m_extendedUniqueFactoryAI = data.Info.m_buildingAI as ExtendedUniqueFactoryAI;
            m_inputResourceCount = GetInputResourceCount(ref m_inputItems, m_extendedUniqueFactoryAI);

            float inputsWidth = 0f;
            for (int i = 0; i < m_inputResourceCount; i++)
            {
                inputsWidth += GetInputSlotWidth(GetInputResource(ref m_inputItems, i)) + INPUT_SLOT_GAP;
            }
            component.width = Mathf.Max(580f, inputsWidth + INPUT_SIDE_MARGINS);
            // the status text is anchored to the right side of this row, which does not grow by itself
            m_status.parent.width = component.width - 19f;

            m_inputs.SetItemCount(m_inputResourceCount);
            m_outputResourceCount = GetOutputResourceCount(ref m_outputItems, m_extendedUniqueFactoryAI);
            m_outputs.SetItemCount(m_outputResourceCount);
            m_horizontalLine.width = m_inputContainer.width;
            for (int i = 0; i < m_inputResourceCount; i++)
            {
                var transferReasons = GetInputResource(ref m_inputItems, i);
                if (transferReasons != null && transferReasons.Count(r => r != CustomTransferReason.Reason.None) != 0)
                {
                    int index = i + 1;
                    m_inputs.items[i].name = "UniqueFactoryInputResource" + index;
                    float slotWidth = GetInputSlotWidth(transferReasons);
                    m_inputs.items[i].width = slotWidth;
                    if (transferReasons.Count(r => r != CustomTransferReason.Reason.None) == 1)
                    {
                        // the slot may have been split for the previously selected building
                        m_inputs.items[i].Find<UIPanel>("Storage").Show();
                        UILabel uILabel = m_inputs.items[i].Find<UILabel>("ResourceLabel");
                        UISprite uISprite = m_inputs.items[i].Find<UISprite>("ResourceIcon");
                        UILabelUtils.SetFittedText(uILabel, GetInputResourceName(transferReasons[0]), 0.8125f, INPUT_SLOT_WIDTH, NAME_HEIGHT);
                        uISprite.atlas = AtlasUtils.GetResourceAtlas(transferReasons[0]);
                        uISprite.spriteName = AtlasUtils.GetSpriteName(transferReasons[0]);
                    }
                    else
                    {
                        m_inputs.items[i].Find<UIPanel>("Storage").Hide();
                        MakeSplitedStorage(m_inputs.items[i], i, transferReasons);
                    }
                    UIPanel Storage = m_inputs.items[i].Find<UIPanel>("Storage");
                    UISprite Arrow = m_inputs.items[i].Find<UISprite>("Arrow");
                    Storage.relativePosition = new Vector3(0, 80);
                    Arrow.relativePosition = new Vector3(slotWidth / 2f - 3f, 138);
                }
            }
            for (int i = 0; i < m_outputResourceCount; i++)
            {
                UILabel uILabel = m_outputs.items[i].Find<UILabel>("ProductLabel");
                UISprite uISprite = m_outputs.items[i].Find<UISprite>("LuxuryProductIcon");
                UILabelUtils.SetFittedText(uILabel, GetOutputResourceName(ref m_outputItems, i), 0.8125f, INPUT_SLOT_WIDTH, NAME_HEIGHT);
                uISprite.atlas = GetOutputResourceAtlas(ref m_outputItems, i);
                uISprite.spriteName = GetOutputResourceSpriteName(ref m_outputItems, i);
                // the slot may have shown the quality bars of the previously selected building
                bool hasQuality = HasQuality(GetOutputResource(ref m_outputItems, i));
                // the size comes first, because a change of the size also moves the icon
                uISprite.size = hasQuality ? new Vector2(22, 22) : new Vector2(30, 30);
                uILabel.relativePosition = new Vector3(-30, 145);
                uISprite.relativePosition = new Vector3(15, 113);
                uISprite.isVisible = !hasQuality;
                UIProgressBar uIProgressBar = m_outputs.items[i].Find<UIProgressBar>("ProductBuffer");
                UISprite ArrowEnd = m_outputs.items[i].Find<UISprite>("ArrowEnd");
                UISprite BigArrow = m_outputs.items[i].Find<UISprite>("Big Arrow");
                UIPanel ProductStorage = m_outputs.items[i].Find<UIPanel>("ProductStorage");
                uIProgressBar.relativePosition = new Vector3(0, 80);
                ArrowEnd.relativePosition = new Vector3(-9, 31);
                BigArrow.relativePosition = new Vector3(55, 9);
                ProductStorage.relativePosition = new Vector3(35, -46);
                uIProgressBar.isVisible = !hasQuality;
                if (hasQuality)
                {
                    MakeQualityBars(ProductStorage, uIProgressBar, uILabel, uISprite, GetOutputResource(ref m_outputItems, i));
                }
            }
            m_VariationPanel.isVisible = false;
            var IsCarFactory = false;
            if(m_extendedUniqueFactoryAI.m_outputResource2 == CustomTransferReason.Reason.Cars)
            {
                IsCarFactory = true;
            }
            if (m_extendedUniqueFactoryAI != null && !IsCarFactory && m_extendedUniqueFactoryAI.GetVariations(out var variations) && variations.m_size > 1)
            {
                m_VariationPanel.isVisible = true;
                List<string> list = [];
                int selectedIndex = -1;
                for (int i = 0; i < variations.m_size; i++)
                {
                    string id = "FIELDVARIATION" + "_" + Singleton<SimulationManager>.instance.m_metaData.m_environment.ToUpper();
                    string empty = (Locale.Exists(id, variations.m_buffer[i].m_info.name) ? Locale.Get(id, variations.m_buffer[i].m_info.name) : ((!Locale.Exists("FIELDVARIATION", variations.m_buffer[i].m_info.name)) ? variations.m_buffer[i].m_info.GetUncheckedLocalizedTitle() : Locale.Get("FIELDVARIATION", variations.m_buffer[i].m_info.name)));
                    list.Add(empty);
                    if (m_extendedUniqueFactoryAI.m_info.name == variations.m_buffer[i].m_info.name)
                    {
                        selectedIndex = i;
                    }
                }
                m_VariationDropdown.items = [.. list];
                m_VariationDropdown.selectedIndex = selectedIndex;
            }
            byte productionRate = Singleton<BuildingManager>.instance.m_buildings.m_buffer[m_InstanceID.Building].m_productionRate;
            if (productionRate > 0)
            {
                m_productionSlider.value = (int)productionRate;
            }
        }

        private int GetInputResourceCount(ref List<string> items, ExtendedProcessingFacilityAI ai)
        {
            int count = 0;
            if (ai.m_inputResource1.Count(r => r != CustomTransferReason.Reason.None) != 0)
            {
                if(!items.Contains("m_inputResource1"))
                {
                    items.Add("m_inputResource1");
                }
                count++;
            }
            if (ai.m_inputResource2.Count(r => r != CustomTransferReason.Reason.None) != 0)
            {
                if(!items.Contains("m_inputResource2"))
                {
                    items.Add("m_inputResource2");
                }
                count++;
            }
            if (ai.m_inputResource3.Count(r => r != CustomTransferReason.Reason.None) != 0)
            {
                if (!items.Contains("m_inputResource3"))
                {
                    items.Add("m_inputResource3");
                }
                count++;
            }
            if (ai.m_inputResource4.Count(r => r != CustomTransferReason.Reason.None) != 0)
            {
                if (!items.Contains("m_inputResource4"))
                {
                    items.Add("m_inputResource4");
                }
                count++;
            }
            if (ai.m_inputResource5.Count(r => r != CustomTransferReason.Reason.None) != 0)
            {
                if (!items.Contains("m_inputResource5"))
                {
                    items.Add("m_inputResource5");
                }
                count++;
            }
            if (ai.m_inputResource6.Count(r => r != CustomTransferReason.Reason.None) != 0)
            {
                if (!items.Contains("m_inputResource6"))
                {
                    items.Add("m_inputResource6");
                }
                count++;
            }
            if (ai.m_inputResource7.Count(r => r != CustomTransferReason.Reason.None) != 0)
            {
                if (!items.Contains("m_inputResource7"))
                {
                    items.Add("m_inputResource7");
                }
                count++;
            }
            if (ai.m_inputResource8.Count(r => r != CustomTransferReason.Reason.None) != 0)
            {
                if (!items.Contains("m_inputResource8"))
                {
                    items.Add("m_inputResource8");
                }
                count++;
            }
            return count;
        }

        private int GetOutputResourceCount(ref List<string> items, ExtendedProcessingFacilityAI ai)
        {
            int count = 0;
            if (ai.m_outputResource1 != CustomTransferReason.Reason.None)
            {
                if(!items.Contains("m_outputResource1"))
                {
                    items.Add("m_outputResource1");
                }
                count++;
            }
            if (ai.m_outputResource2 != CustomTransferReason.Reason.None)
            {
                if(!items.Contains("m_outputResource2"))
                {
                    items.Add("m_outputResource2");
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
            ExtendedUniqueFactoryAI extendedUniqueFactoryAI = building.Info.m_buildingAI as ExtendedUniqueFactoryAI;
            m_Upkeep.text = LocaleFormatter.FormatUpkeep(extendedUniqueFactoryAI.GetResourceRate(buildingId, ref building, EconomyManager.Resource.Maintenance), isDistanceBased: false);
            m_status.text = extendedUniqueFactoryAI.GetLocalizedStatus(buildingId, ref building);

            for (int i = 0; i < m_inputResourceCount; i++)
            {
                UIProgressBar uIProgressBar = m_inputs.items[i].Find<UIProgressBar>("ResourceBuffer");
                uIProgressBar.value = GetBufferProgress(ref m_inputItems, i, out var amount, out var capacity);
                var FormatResource = IndustryWorldInfoPanel.FormatResource((uint)amount);
                string text;
                var transferReasons = GetInputResource(ref m_inputItems, i);
                if (transferReasons != null && transferReasons.Count(r => r != CustomTransferReason.Reason.None) != 0)
                {
                    var formatResourceWithUnit = IndustryWorldInfoPanel.FormatResourceWithUnit((uint)capacity, (TransferManager.TransferReason)transferReasons[0]);
                    
                    if (transferReasons.Count(r => r != CustomTransferReason.Reason.None) == 1)
                    {
                        uIProgressBar.progressColor = Managers.ResourceColors.Get((TransferManager.TransferReason)transferReasons[0]);
                        text = StringUtils.SafeFormat(Locale.Get("INDUSTRYPANEL_BUFFERTOOLTIP"), FormatResource, formatResourceWithUnit);
                        uIProgressBar.tooltip = text + Environment.NewLine + Environment.NewLine + StringUtils.SafeFormat(Locale.Get("RESOURCEDESCRIPTION", transferReasons[0].ToString()));
                    }
                    else
                    {
                        uIProgressBar.progressColor = new Color32(128, 128, 128, 255);
                    }
                }                
            }
            UpdateSplitBuffers();
            UpdateQualityBars();
            for (int i = 0; i < m_outputResourceCount; i++)
            {
                UIProgressBar uIProgressBar = m_outputs.items[i].Find<UIProgressBar>("ProductBuffer");
                UIPanel productStorage = m_outputs.items[i].Find<UIPanel>("ProductStorage");
                uIProgressBar.value = GetBufferProgress(ref m_outputItems, i, out var amount, out var capacity);
                var FormatResource = IndustryWorldInfoPanel.FormatResource((uint)amount);
                string text;
                var outputResource = GetOutputResource(ref m_outputItems, i);
                var formatResourceWithUnit = IndustryWorldInfoPanel.FormatResourceWithUnit((uint)capacity, (TransferManager.TransferReason)outputResource);
                uIProgressBar.progressColor = Managers.ResourceColors.Get((TransferManager.TransferReason)outputResource);
                text = StringUtils.SafeFormat(Locale.Get("INDUSTRYPANEL_BUFFERTOOLTIP"), FormatResource, formatResourceWithUnit);
                uIProgressBar.tooltip = text + Environment.NewLine + Environment.NewLine + StringUtils.SafeFormat(Locale.Get("RESOURCEDESCRIPTION", outputResource.ToString()));
                productStorage.tooltip = text;
            }
            if ((building.m_flags & Building.Flags.Collapsed) != 0)
            {
                m_VariationDropdown.isEnabled = false;
                m_VariationDropdown.tooltip = Locale.Get("VARIATIONBUILDING_COLLAPSED_TOOLTIP");
            }
            else if (building.m_fireIntensity > 0)
            {
                m_VariationDropdown.isEnabled = false;
                m_VariationDropdown.tooltip = Locale.Get("VARIATIONBUILDING_ONFIRE_TOOLTIP");
            }
            else
            {
                m_VariationDropdown.isEnabled = true;
                m_VariationDropdown.tooltip = string.Empty;
            }
            m_workplaces.text = StringUtils.SafeFormat(Locale.Get("UNIQUEFACTORYPANEL_WORKPLACES"), (extendedUniqueFactoryAI.m_workPlaceCount0 + extendedUniqueFactoryAI.m_workPlaceCount1 + extendedUniqueFactoryAI.m_workPlaceCount2 + extendedUniqueFactoryAI.m_workPlaceCount3).ToString());
            if ((building.m_flags & Building.Flags.Collapsed) != 0)
            {
                m_RebuildButton.tooltip = ((!IsDisasterServiceRequired()) ? LocaleFormatter.FormatCost(extendedUniqueFactoryAI.GetRelocationCost(), isDistanceBased: false) : Locale.Get("CITYSERVICE_TOOLTIP_DISASTERSERVICEREQUIRED"));
                m_RebuildButton.isVisible = Singleton<LoadingManager>.instance.SupportsExpansion(Expansion.NaturalDisasters);
                m_RebuildButton.isEnabled = CanRebuild();
                m_MoveButton.isVisible = false;
            }
            else
            {
                m_RebuildButton.isVisible = false;
                m_MoveButton.isVisible = true;
            }
            m_generatedInfo.text = extendedUniqueFactoryAI.GetLocalizedStats(buildingId, ref building);
            long inputs_expenses = 0;
            // IndustryBuildingAI.GetResourcePrice(extendedUniqueFactoryAI.m_inputResource1[0])
            inputs_expenses += building.m_health * extendedUniqueFactoryAI.m_inputRate1 * 16 / 100 * 1 / 10000;
            inputs_expenses += building.m_health * extendedUniqueFactoryAI.m_inputRate2 * 16 / 100 * 1 / 10000;
            inputs_expenses += building.m_health * extendedUniqueFactoryAI.m_inputRate3 * 16 / 100 * 1 / 10000;
            inputs_expenses += building.m_health * extendedUniqueFactoryAI.m_inputRate4 * 16 / 100 * 1 / 10000;
            inputs_expenses += building.m_health * extendedUniqueFactoryAI.m_inputRate5 * 16 / 100 * 1 / 10000;
            inputs_expenses += building.m_health * extendedUniqueFactoryAI.m_inputRate6 * 16 / 100 * 1 / 10000;
            inputs_expenses += building.m_health * extendedUniqueFactoryAI.m_inputRate7 * 16 / 100 * 1 / 10000;
            inputs_expenses += building.m_health * extendedUniqueFactoryAI.m_inputRate8 * 16 / 100 * 1 / 10000;
            m_expenses.text = inputs_expenses.ToString(Settings.moneyFormatNoCents, LocaleManager.cultureInfo);

            long outputs_income = 0;
            extendedUniqueFactoryAI.GetWeeklyOutput(ref building, out int mainOutput, out int subOutput);
            outputs_income += (long)mainOutput * TransferManagerUtils.GetResourcePrice(extendedUniqueFactoryAI.m_outputResource1) / 10000;
            outputs_income += (long)subOutput * TransferManagerUtils.GetResourcePrice(extendedUniqueFactoryAI.m_outputResource2) / 10000;
            m_income.text = outputs_income.ToString(Settings.moneyFormatNoCents, LocaleManager.cultureInfo);

            if (Singleton<BuildingManager>.instance.m_buildings.m_buffer[m_InstanceID.Building].m_productionRate > 0)
            {
                m_productionSlider.isEnabled = true;
                m_productionSlider.tooltip = string.Empty;
            }
            else
            {
                m_productionSlider.isEnabled = false;
                m_productionSlider.tooltip = Locale.Get("UNIQUEFACTORYPANEL_SLIDERDISABLEDTOOLTIP");
            }
        }

        private float GetBufferProgress(ref List<string> items, int resourceIndex, out int amount, out int capacity)
        {
            ref Building buildingData = ref Singleton<BuildingManager>.instance.m_buildings.m_buffer[m_InstanceID.Building];
            ExtendedUniqueFactoryAI extendedUniqueFactoryAI = Singleton<BuildingManager>.instance.m_buildings.m_buffer[m_InstanceID.Building].Info.m_buildingAI as ExtendedUniqueFactoryAI;
            amount = 0;
            capacity = 0;
            switch (items[resourceIndex])
            {
                case "m_inputResource1":
                    amount = GetInputBufferAmount(extendedUniqueFactoryAI.m_inputResource1);
                    capacity = extendedUniqueFactoryAI.GetInputBufferSize1(m_InstanceID.Building, ref Singleton<BuildingManager>.instance.m_buildings.m_buffer[m_InstanceID.Building]);
                    break;
                case "m_inputResource2":
                    amount = GetInputBufferAmount(extendedUniqueFactoryAI.m_inputResource2);
                    capacity = extendedUniqueFactoryAI.GetInputBufferSize2(m_InstanceID.Building, ref Singleton<BuildingManager>.instance.m_buildings.m_buffer[m_InstanceID.Building]);
                    break;
                case "m_inputResource3":
                    amount = GetInputBufferAmount(extendedUniqueFactoryAI.m_inputResource3);
                    capacity = extendedUniqueFactoryAI.GetInputBufferSize3(m_InstanceID.Building, ref Singleton<BuildingManager>.instance.m_buildings.m_buffer[m_InstanceID.Building]);
                    break;
                case "m_inputResource4":
                    amount = GetInputBufferAmount(extendedUniqueFactoryAI.m_inputResource4);
                    capacity = extendedUniqueFactoryAI.GetInputBufferSize4(m_InstanceID.Building, ref Singleton<BuildingManager>.instance.m_buildings.m_buffer[m_InstanceID.Building]);
                    break;
                case "m_inputResource5":
                    amount = GetInputBufferAmount(extendedUniqueFactoryAI.m_inputResource5);
                    capacity = extendedUniqueFactoryAI.GetInputBufferSize5(m_InstanceID.Building, ref Singleton<BuildingManager>.instance.m_buildings.m_buffer[m_InstanceID.Building]);
                    break;
                case "m_inputResource6":
                    amount = GetInputBufferAmount(extendedUniqueFactoryAI.m_inputResource6);
                    capacity = extendedUniqueFactoryAI.GetInputBufferSize6(m_InstanceID.Building, ref Singleton<BuildingManager>.instance.m_buildings.m_buffer[m_InstanceID.Building]);
                    break;
                case "m_inputResource7":
                    amount = GetInputBufferAmount(extendedUniqueFactoryAI.m_inputResource7);
                    capacity = extendedUniqueFactoryAI.GetInputBufferSize7(m_InstanceID.Building, ref Singleton<BuildingManager>.instance.m_buildings.m_buffer[m_InstanceID.Building]);
                    break;
                case "m_inputResource8":
                    amount = GetInputBufferAmount(extendedUniqueFactoryAI.m_inputResource8);
                    capacity = extendedUniqueFactoryAI.GetInputBufferSize8(m_InstanceID.Building, ref Singleton<BuildingManager>.instance.m_buildings.m_buffer[m_InstanceID.Building]);
                    break;
                case "m_outputResource1":
                    amount = (int)CustomBuffersManager.ReadCustomBuffer(m_InstanceID.Building).Get((int)extendedUniqueFactoryAI.m_outputResource1);
                    capacity = extendedUniqueFactoryAI.GetOutputBufferSize1(m_InstanceID.Building, ref Singleton<BuildingManager>.instance.m_buildings.m_buffer[m_InstanceID.Building]);
                    break;
                case "m_outputResource2":
                    amount = (int)CustomBuffersManager.ReadCustomBuffer(m_InstanceID.Building).Get((int)extendedUniqueFactoryAI.m_outputResource2);
                    capacity = extendedUniqueFactoryAI.GetOutputBufferSize2(m_InstanceID.Building, ref Singleton<BuildingManager>.instance.m_buildings.m_buffer[m_InstanceID.Building]);
                    break;
            }
            return IndustryWorldInfoPanel.SafelyNormalize(amount, capacity);
        }

        private int GetInputBufferAmount(CustomTransferReason.Reason[] transferReasons)
        {
            int amount = 0;
            var custom_buffers = CustomBuffersManager.ReadCustomBuffer(m_InstanceID.Building);
            if (transferReasons.Count(r => r != CustomTransferReason.Reason.None) != 0)
            {
                foreach (var inputResource in transferReasons)
                {
                    if (inputResource != CustomTransferReason.Reason.None)
                    {
                        amount += (int)custom_buffers.Get((int)inputResource);
                    }
                }
            }
            return amount;
        }

        private static float GetInputSlotWidth(CustomTransferReason.Reason[] reasons)
        {
            int count = reasons == null ? 0 : reasons.Count(r => r != CustomTransferReason.Reason.None);
            return count > 1 ? Mathf.Max(INPUT_SLOT_WIDTH, count * ALTERNATIVE_WIDTH) : INPUT_SLOT_WIDTH;
        }

        private string GetInputResourceName(CustomTransferReason.Reason reason)
        {
            return UILabelUtils.GetResourceName(reason);
        }

        private string GetOutputResourceName(ref List<string> items, int resourceIndex)
        {
            ExtendedUniqueFactoryAI extendedUniqueFactoryAI = Singleton<BuildingManager>.instance.m_buildings.m_buffer[m_InstanceID.Building].Info.m_buildingAI as ExtendedUniqueFactoryAI;
            string name = "";
            switch (items[resourceIndex])
            {
                case "m_outputResource1":
                    name = UILabelUtils.GetResourceName(extendedUniqueFactoryAI.m_outputResource1);
                    break;
                case "m_outputResource2":
                    name = UILabelUtils.GetResourceName(extendedUniqueFactoryAI.m_outputResource2);
                    break;
            }
            return name;
        }

        private UITextureAtlas GetInputResourceAtlas(CustomTransferReason.Reason reason)
        {
            if (reason != CustomTransferReason.Reason.None)
            {
                if (reason >= CustomTransferReason.Reason.MealsDeliveryLow)
                {
                    return TextureUtils.GetAtlas("IndustriesMeetsSunsetHarborAtlas");
                }
            }
            return UITextures.InGameAtlas;
        }

        private UITextureAtlas GetOutputResourceAtlas(ref List<string> items, int resourceIndex)
        {
            var reason = GetOutputResource(ref items, resourceIndex);
            if (reason != CustomTransferReason.Reason.None)
            {
                if (reason >= CustomTransferReason.Reason.MealsDeliveryLow)
                {
                    return TextureUtils.GetAtlas("IndustriesMeetsSunsetHarborAtlas");
                }
            }
            return UITextures.InGameAtlas;
        }

        private string GetOutputResourceSpriteName(ref List<string> items, int resourceIndex)
        {
            switch (items[resourceIndex])
            {
                case "m_outputResource1":
                case "m_outputResource2":
                    return AtlasUtils.GetSpriteName(GetOutputResource(ref items, resourceIndex));;
            }
            return null;
        }

        private CustomTransferReason.Reason[] GetInputResource(ref List<string> items, int resourceIndex)
        {
            ExtendedUniqueFactoryAI extendedUniqueFactoryAI = Singleton<BuildingManager>.instance.m_buildings.m_buffer[m_InstanceID.Building].Info.m_buildingAI as ExtendedUniqueFactoryAI;
            return items[resourceIndex] switch
            {
                "m_inputResource1" => extendedUniqueFactoryAI.m_inputResource1,
                "m_inputResource2" => extendedUniqueFactoryAI.m_inputResource2,
                "m_inputResource3" => extendedUniqueFactoryAI.m_inputResource3,
                "m_inputResource4" => extendedUniqueFactoryAI.m_inputResource4,
                "m_inputResource5" => extendedUniqueFactoryAI.m_inputResource5,
                "m_inputResource6" => extendedUniqueFactoryAI.m_inputResource6,
                "m_inputResource7" => extendedUniqueFactoryAI.m_inputResource7,
                "m_inputResource8" => extendedUniqueFactoryAI.m_inputResource8,

                _ => []
            };
        }

        private CustomTransferReason.Reason GetOutputResource(ref List<string> items, int resourceIndex)
        {
            ExtendedUniqueFactoryAI extendedUniqueFactoryAI = Singleton<BuildingManager>.instance.m_buildings.m_buffer[m_InstanceID.Building].Info.m_buildingAI as ExtendedUniqueFactoryAI;
            switch (items[resourceIndex])
            {
                case "m_outputResource1":
                    return extendedUniqueFactoryAI.m_outputResource1;
                case "m_outputResource2":
                    return extendedUniqueFactoryAI.m_outputResource2;
            }
            return CustomTransferReason.Reason.None;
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
            Show<ExtendedProcessingFacilityWorldInfoPanel>(worldPosition, instanceID);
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

        private void MakeSplitedStorage(UIPanel parent, int inputIndex, CustomTransferReason.Reason[] transferReasons)
        {
            var reasons = transferReasons.Where(r => r != CustomTransferReason.Reason.None).ToArray();
            float boxWidth = parent.width / reasons.Length;
            // one of them is enough, so they share a border
            var frame = AlternativesFrame.Add(parent);
            AlternativesFrame.Place(frame, 0f, 68f, parent.width, 76f);
            m_tempParts.Add(frame);
            // the arrow starts at the border, not between the boxes
            parent.Find<UISprite>("Arrow").zOrder = 0;
            for (int i = 0; i < reasons.Length; i++)
            {
                if (i > 0)
                {
                    AddSmallText(parent, "AlternativesOr", AlternativesFrame.Or, new Color32(206, 224, 230, 255), i * boxWidth - 12f, 24f);
                }
                string label = GetInputResourceName(reasons[i]);
                var tempStorage = MakeStorageBox(parent, label, reasons[i], i * boxWidth, boxWidth, out UIProgressBar buffer);
                tempStorage.Show();
                m_tempParts.Add(tempStorage);
                if (HasQuality(m_extendedUniqueFactoryAI.m_outputResource1))
                {
                    // which of the alternatives is used decides the quality of the product
                    int quality = ExtendedProcessingFacilityAI.GetInputQuality(Array.IndexOf(transferReasons, reasons[i]));
                    AddSmallText(parent, "QualityStars", QualityDisplay.Stars[quality], QualityDisplay.Colors[quality], i * boxWidth, boxWidth);
                    label += " (" + QualityDisplay.Names[quality] + " quality)";
                }
                m_splitBuffers.Add(new SplitBuffer { m_inputIndex = inputIndex, m_reason = reasons[i], m_label = label, m_bar = buffer });
            }
        }

        // the simulation only keeps the quality of the first product, and only for the finished goods
        private bool HasQuality(CustomTransferReason.Reason product)
        {
            return product != CustomTransferReason.Reason.None && product == m_extendedUniqueFactoryAI.m_outputResource1
                && ExtendedProcessingFacilityAI.IsUniqueMaterialType((TransferManager.TransferReason)product);
        }

        // a text in the row above the storage boxes of a slot
        private void AddSmallText(UIPanel parent, string name, string text, Color32 color, float x, float width)
        {
            var label = Instantiate(parent.Find<UILabel>("ResourceLabel").gameObject, parent.transform, false).GetComponent<UILabel>();
            label.name = name;
            label.anchor = UIAnchorStyle.None;
            label.autoSize = false;
            label.textAlignment = UIHorizontalAlignment.Center;
            label.textColor = color;
            label.textScale = 0.7f;
            label.text = text;
            label.size = new Vector2(width, 14f);
            label.relativePosition = new Vector3(x, 66f);
            label.Show();
            // the copy has the order of the original, which may be behind the border
            label.BringToFront();
            m_tempParts.Add(label);
        }

        // three bars in place of the one storage bar, as in the warehouse panel, with the icon in each of them and the name once below them
        private void MakeQualityBars(UIPanel storage, UIProgressBar buffer, UILabel label, UISprite icon, CustomTransferReason.Reason reason)
        {
            const float middle = 32f, top = 109f, height = 64f, gap = 3f;
            float barWidth = m_outputResourceCount > 1 ? 38f : 58f;
            for (int i = 0; i < 3; i++)
            {
                int quality = 2 - i; // from high to low
                float center = middle + (i - 1) * (barWidth + gap);

                var bar = Instantiate(buffer.gameObject, storage.transform, false).GetComponent<UIProgressBar>();
                bar.name = "QualityBuffer" + QualityDisplay.Names[quality];
                bar.anchor = UIAnchorStyle.None;
                bar.progressColor = QualityDisplay.Colors[quality];
                // the bar is rotated by 90 degrees, so its width is the height on screen
                bar.size = new Vector2(height, barWidth);
                bar.relativePosition = new Vector3(center - height / 2f, top + (height - barWidth) / 2f);
                bar.Show();
                m_tempParts.Add(bar);
                m_qualityBars.Add(new QualityBar { m_reason = reason, m_quality = quality, m_bar = bar });

                var text = Instantiate(label.gameObject, storage.transform, false).GetComponent<UILabel>();
                text.name = "QualityLabel" + QualityDisplay.Names[quality];
                text.anchor = UIAnchorStyle.None;
                text.autoSize = false;
                text.wordWrap = false;
                text.isInteractive = false; // the tooltip of the bar is behind it
                text.textAlignment = UIHorizontalAlignment.Center;
                text.textScale = 0.8125f;
                text.text = QualityDisplay.Names[quality] + "\n" + QualityDisplay.Stars[quality];
                text.size = new Vector2(barWidth, 30f);
                text.relativePosition = new Vector3(center - barWidth / 2f, top + height - 34f);
                text.Show();
                m_tempParts.Add(text);

                var picture = Instantiate(icon.gameObject, storage.transform, false).GetComponent<UISprite>();
                picture.name = "QualityIcon" + QualityDisplay.Names[quality];
                picture.anchor = UIAnchorStyle.None;
                picture.isInteractive = false;
                picture.relativePosition = new Vector3(center - picture.width / 2f, top + 5f);
                picture.Show();
                picture.BringToFront();
                m_tempParts.Add(picture);
            }

            UILabelUtils.SetFittedText(label, UILabelUtils.GetResourceName(reason), 0.8125f, INPUT_SLOT_WIDTH, 16f);
            label.relativePosition = new Vector3(middle - label.width / 2f, top + height + 5f);
        }

        private void UpdateQualityBars()
        {
            if (m_qualityBars.Count == 0)
            {
                return;
            }
            var custom_buffers = CustomBuffersManager.ReadCustomBuffer(m_InstanceID.Building);
            int capacity = m_extendedUniqueFactoryAI.GetOutputBufferSize1(m_InstanceID.Building, ref Singleton<BuildingManager>.instance.m_buildings.m_buffer[m_InstanceID.Building]);
            foreach (var bar in m_qualityBars)
            {
                int amount = custom_buffers.ReadQualityBuckets((TransferManager.TransferReason)bar.m_reason)[bar.m_quality];
                bar.m_bar.value = IndustryWorldInfoPanel.SafelyNormalize(amount, capacity);
                bar.m_bar.tooltip = QualityDisplay.Names[bar.m_quality] + " quality" + Environment.NewLine + StringUtils.SafeFormat(Locale.Get("INDUSTRYPANEL_BUFFERTOOLTIP"),
                    IndustryWorldInfoPanel.FormatResource((uint)amount), IndustryWorldInfoPanel.FormatResourceWithUnit((uint)capacity, (TransferManager.TransferReason)bar.m_reason))
                    + Environment.NewLine + Environment.NewLine + StringUtils.SafeFormat(Locale.Get("RESOURCEDESCRIPTION", bar.m_reason.ToString()));
            }
        }

        private void UpdateSplitBuffers()
        {
            var custom_buffers = CustomBuffersManager.ReadCustomBuffer(m_InstanceID.Building);
            foreach (var split in m_splitBuffers)
            {
                // the alternatives share the capacity of their slot
                GetBufferProgress(ref m_inputItems, split.m_inputIndex, out _, out var capacity);
                int amount = (int)custom_buffers.Get((int)split.m_reason);
                split.m_bar.value = IndustryWorldInfoPanel.SafelyNormalize(amount, capacity);
                split.m_bar.progressColor = Managers.ResourceColors.Get((TransferManager.TransferReason)split.m_reason);
                split.m_bar.tooltip = split.m_label + Environment.NewLine + StringUtils.SafeFormat(Locale.Get("INDUSTRYPANEL_BUFFERTOOLTIP"),
                    IndustryWorldInfoPanel.FormatResource((uint)amount), IndustryWorldInfoPanel.FormatResourceWithUnit((uint)capacity, (TransferManager.TransferReason)split.m_reason));
            }
        }

        private UIPanel MakeStorageBox(UIPanel parent, string label, CustomTransferReason.Reason transferReason, float x, float width, out UIProgressBar buffer)
        {
            const float height = 64f;
            var box = Instantiate(parent.Find<UIPanel>("Storage").gameObject, parent.transform, false).GetComponent<UIPanel>();
            var layout = box.Find<UIPanel>("LayoutPanel");
            var iconPanel = layout.Find<UIPanel>("Panel");
            var icon = box.Find<UISprite>("ResourceIcon");
            var lbl = box.Find<UILabel>("ResourceLabel");
            buffer = box.Find<UIProgressBar>("ResourceBuffer");

            // everything below is placed by hand, so stop the anchors and the auto layout from moving it
            layout.autoLayout = false;
            foreach (var part in new UIComponent[] { box, layout, iconPanel, icon, lbl, buffer })
            {
                part.anchor = UIAnchorStyle.None;
            }

            string id = label.Replace("\n", "");
            box.name = "Storage" + id;
            box.backgroundSprite = "";
            box.size = new Vector2(width, height);
            box.relativePosition = new Vector3(x, 80f);

            layout.size = new Vector2(width, height);
            layout.relativePosition = Vector3.zero;
            iconPanel.size = new Vector2(width, 30f);
            iconPanel.relativePosition = new Vector3(0f, 2f);

            icon.size = new Vector2(30f, 30f);
            icon.relativePosition = new Vector3((width - 30f) / 2f, 0f);
            icon.atlas = GetInputResourceAtlas(transferReason);
            icon.spriteName = AtlasUtils.GetSpriteName(transferReason, false);

            // the bar is rotated by 90 degrees, so its width is the height on screen
            buffer.name = id + "Buffer";
            buffer.size = new Vector2(height, width);
            buffer.relativePosition = new Vector3((width - height) / 2f, (height - width) / 2f);

            lbl.name = "Storage" + id + "Label";
            lbl.autoSize = false;
            lbl.wordWrap = true;
            lbl.textAlignment = UIHorizontalAlignment.Center;
            lbl.size = new Vector2(width, 28f);
            lbl.relativePosition = new Vector3(0f, 35f);
            UILabelUtils.SetFittedText(lbl, label, 0.7f, width - 2f, 28f);

            return box;
        }

        private void SetupOutputTemplates()
        {
            var Diagram = Find<UIPanel>("Diagram");

            GameObject outputContainer = Instantiate(m_inputContainer.gameObject, Diagram.transform);
            m_outputContainer = outputContainer.GetComponent<UIPanel>();

            m_outputContainer.relativePosition = new Vector3(m_inputContainer.relativePosition.x, 200);

            var InputResource = m_outputContainer.Find<UIPanel>("UniqueFactoryInputResource");

            GameObject outputResource = Instantiate(InputResource.gameObject, InputResource.transform);
            outputResource.name = "UniqueFactoryOutputResource";

            outputResource.transform.SetParent(outputContainer.transform);

            m_outputContainer.AttachUIComponent(outputResource);

            var outputResource_Panel = outputResource.GetComponent<UIPanel>();

            outputResource_Panel.relativePosition = new Vector3(InputResource.relativePosition.x, 200);

            DestroyImmediate(InputResource.gameObject);

            var outputResourceArrow = outputResource_Panel.Find<UISprite>("Arrow");
            DestroyImmediate(outputResourceArrow.gameObject);

            var outputResourceStorage = outputResource_Panel.Find<UIPanel>("Storage");
            DestroyImmediate(outputResourceStorage.gameObject);

            var m_productStorage = Find<UIPanel>("ProductStorage");
            var m_BigArrow = Find<UISprite>("Big Arrow");

            m_productStorage.transform.SetParent(outputResource_Panel.transform);
            m_BigArrow.transform.SetParent(outputResource_Panel.transform);

            outputResource_Panel.AttachUIComponent(m_productStorage.gameObject);
            outputResource_Panel.AttachUIComponent(m_BigArrow.gameObject);

            UITemplateManager instance = Singleton<UITemplateManager>.instance;

            var m_Templates = (Dictionary<string, UIComponent>)typeof(UITemplateManager).GetField("m_Templates", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(instance);

            m_Templates.Add("UniqueFactoryOutputResource", outputResource_Panel);

            typeof(UITemplateManager).GetField("m_Templates", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(instance, m_Templates);

            var UniqueFactoryInputResource = m_inputContainer.Find<UIPanel>("UniqueFactoryInputResource");

            UniqueFactoryInputResource.transform.parent = null;

            outputResource.transform.parent = null;
        }

        private void SetupVariationPanel()
        {
            var Diagram = Find<UIPanel>("Diagram");

            var _cityServiceWorldInfoPanel = UIView.library.Get<CityServiceWorldInfoPanel>(typeof(CityServiceWorldInfoPanel).Name);

            var City_VariationPanel = _cityServiceWorldInfoPanel.Find<UIPanel>("VariationPanel");

            GameObject VariationPanel = Instantiate(City_VariationPanel.gameObject, Diagram.transform);

            m_VariationPanel = VariationPanel.GetComponent<UIPanel>();

            m_VariationPanel.transform.SetParent(Diagram.transform);

            m_VariationPanel.relativePosition = new Vector3(100, 316);

            Diagram.AttachUIComponent(m_VariationPanel.gameObject);
        }
    }
}
