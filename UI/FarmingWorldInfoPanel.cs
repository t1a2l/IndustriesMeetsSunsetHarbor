using System.Collections.Generic;
using System.Linq;
using ColossalFramework;
using ColossalFramework.Globalization;
using ColossalFramework.UI;
using IndustriesMeetsSunsetHarbor.Managers;
using IndustriesMeetsSunsetHarbor.Utils;
using TransferManagerCore;
using UnityEngine;

namespace IndustriesMeetsSunsetHarbor.UI
{
    /// <summary>
    /// The farming area panel: the game's industry area panel, with the farming production chain of this mod instead of the game's diagram.
    /// Every output has its own column. From top to bottom: what the fields give, the animals that eat it, what comes from the animals, the outputs.
    /// </summary>
    public class FarmingWorldInfoPanel : IndustryWorldInfoPanel
    {
        // the game's panel is 452 wide, the height stays the same
        private const float PanelWidth = 964f;

        private const float FirstColumn = 26f, ColumnStep = 102f, ColumnWidth = 96f;
        private const float BoxHeight = 64f;

        // rows
        private const float FieldY = 0f, FeedBusY = 84f;
        private const float AnimalY = 126f, ProductBusY = 210f;
        private const float ProductY = 254f, OutputY = 354f;
        private const float BusHeight = 16f, ArrowWidth = 9f, ArrowEnd = 17f;

        private static readonly Color32 ArrowColor = new(218, 255, 161, 255);

        private UIPanel m_originalDiagram;
        private UIPanel m_diagram;
        private UILabel m_profitLabel;

        private readonly List<ResourceBox> m_boxes = [];

        // opens this panel when the area is a farming one, any other area needs the game's panel
        public static bool ShowForArea(Vector3 position, InstanceID id)
        {
            if (id.Park == 0 || Singleton<DistrictManager>.instance.m_parks.m_buffer[id.Park].m_parkType != DistrictPark.ParkType.Farming)
            {
                Hide<FarmingWorldInfoPanel>();
                return false;
            }
            Show<FarmingWorldInfoPanel>(position, id);
            Hide<IndustryWorldInfoPanel>();
            return true;
        }

        protected override void Start()
        {
            base.Start();

            Widen();

            m_profitLabel = Find<UILabel>("ProfitLabel");
            m_originalDiagram = Find<UIPanel>("Diagram");
            m_originalDiagram.isVisible = false;
            BuildDiagram();

            Find<UIButton>("Close").eventClick += delegate (UIComponent c, UIMouseEventParameter r)
            {
                Hide();
            };
        }

        protected override void OnSetTarget()
        {
            base.OnSetTarget();
            Find<UITabstrip>("Tabstrip").selectedIndex = 0;
        }

        protected override void UpdateBindings()
        {
            base.UpdateBindings();
            if (m_diagram != null)
            {
                RefreshData();
            }
        }

        // the right half of the numbers below the diagram moves along with the right side of the panel
        private void Widen()
        {
            UIPanel numbers = Find<UIPanel>("Misc");
            float added = PanelWidth - component.width;
            Vector3[] positions = new Vector3[numbers.components.Count];
            for (int i = 0; i < positions.Length; i++)
            {
                positions[i] = numbers.components[i].relativePosition;
                if (positions[i].x > component.width / 2f)
                {
                    positions[i].x += added;
                }
            }
            component.width = PanelWidth;
            for (int i = 0; i < positions.Length; i++)
            {
                numbers.components[i].relativePosition = positions[i];
            }
        }

        private void BuildDiagram()
        {
            // inside the Info tab, so that it goes away with the tab
            m_diagram = m_originalDiagram.parent.AddUIComponent<UIPanel>();
            m_diagram.name = "FarmingDiagram";
            m_diagram.relativePosition = new Vector3(0f, 16f);
            m_diagram.size = new Vector2(PanelWidth, OutputY + BoxHeight);

            // the arrows come first, so that they are behind the boxes
            // fruits, vegetables and grain feed all the animals
            AddBus(0f, 6f, FeedBusY);
            foreach (int column in new[] { 0, 2, 4, 5 })
            {
                AddArrowDown(column, FeedBusY + BusHeight, AnimalY);
            }
            // and they are sold themselves, like cotton
            foreach (int column in new[] { 1, 3, 6, 8 })
            {
                AddArrowDown(column, FieldY + BoxHeight, OutputY);
            }
            // cows, highland cows and sheep all give red meat and milk
            const float sheepToBus = 3.65f;
            AddLine(0f, AnimalY + BoxHeight, ProductBusY);
            AddLine(2f, AnimalY + BoxHeight, ProductBusY);
            AddLine(sheepToBus, AnimalY + BoxHeight, ProductBusY);
            AddBus(0f, sheepToBus, ProductBusY);
            AddArrowDown(0f, ProductBusY + BusHeight, ProductY);
            AddArrowDown(2f, ProductBusY + BusHeight, ProductY);
            // only sheep give wool, and pigs give pork
            AddArrowDown(4f, AnimalY + BoxHeight, ProductY);
            AddArrowDown(5f, AnimalY + BoxHeight, ProductY);
            // a part of the grain becomes flour
            AddBus(6f, 7f, ProductBusY);
            AddArrowDown(7f, ProductBusY + BusHeight, ProductY);
            foreach (int column in new[] { 0, 2, 4, 5, 7 })
            {
                AddArrowDown(column, ProductY + BoxHeight, OutputY);
            }

            AddSoldBox(CustomTransferReason.Reason.Fruits, "Fruits", 1, FieldY);
            AddSoldBox(CustomTransferReason.Reason.Vegetables, "Vegetables", 3, FieldY);
            AddSoldBox(CustomTransferReason.Reason.Crops, "Grain", 6, FieldY);
            AddSoldBox(CustomTransferReason.Reason.Cotton, "Cotton", 8, FieldY);

            AddBox(CustomTransferReason.Reason.Cows, "Cows", 0, AnimalY);
            AddBox(CustomTransferReason.Reason.HighlandCows, "Highland Cows", 2, AnimalY);
            AddBox(CustomTransferReason.Reason.Sheep, "Sheep", 4, AnimalY);
            AddBox(CustomTransferReason.Reason.Pigs, "Pigs", 5, AnimalY);

            AddSoldBox(CustomTransferReason.Reason.AnimalProducts, "Red Meat", 0, ProductY);
            AddSoldBox(CustomTransferReason.Reason.Milk, "Milk", 2, ProductY);
            AddSoldBox(CustomTransferReason.Reason.Wool, "Wool", 4, ProductY);
            AddSoldBox(CustomTransferReason.Reason.Pork, "Pork", 5, ProductY);
            AddSoldBox(CustomTransferReason.Reason.Flours, "Flour", 7, ProductY);
        }

        private static float ColumnCenter(float column) => FirstColumn + column * ColumnStep + ColumnWidth / 2f;

        private void AddSoldBox(CustomTransferReason.Reason reason, string name, int column, float y)
        {
            AddOutput(AddBox(reason, name, column, y), name, column);
        }

        private ResourceBox AddBox(CustomTransferReason.Reason reason, string name, int column, float y)
        {
            const float width = ColumnWidth;
            string id = name.Replace(" ", "");
            UIPanel panel = Instantiate(Find<UIPanel>("StorageOil").gameObject, m_diagram.transform, false).GetComponent<UIPanel>();
            UISprite icon = panel.Find<UISprite>("ResourceIconOil");
            UIProgressBar buffer = panel.Find<UIProgressBar>("OilBuffer");
            UILabel label = panel.Find<UILabel>("StorageOilLabel");
            panel.anchor = icon.anchor = buffer.anchor = label.anchor = UIAnchorStyle.None;

            panel.name = "Storage" + id;
            panel.size = new Vector2(width, BoxHeight);
            panel.relativePosition = new Vector3(ColumnCenter(column) - width / 2f, y);

            icon.name = "ResourceIcon" + id;
            icon.atlas = reason >= CustomTransferReason.Reason.MealsDeliveryLow ? TextureUtils.GetAtlas("IndustriesMeetsSunsetHarborAtlas") : UITextures.InGameAtlas;
            icon.spriteName = AtlasUtils.GetSpriteName(reason);
            icon.relativePosition = new Vector3((width - icon.width) / 2f, 3f);

            // the bar is turned by 90 degrees around its middle, so its size is (height, width)
            buffer.name = id + "Buffer";
            buffer.size = new Vector2(BoxHeight, width);
            buffer.relativePosition = new Vector3((width - BoxHeight) / 2f, (BoxHeight - width) / 2f);
            buffer.progressColor = Managers.ResourceColors.Get((TransferManager.TransferReason)reason);
            buffer.value = 0f;

            label.name = "Storage" + id + "Label";
            label.autoSize = false;
            label.size = new Vector2(width, 28f);
            label.relativePosition = new Vector3(0f, 34f);
            label.verticalAlignment = UIVerticalAlignment.Middle;
            UILabelUtils.SetFittedText(label, name, label.textScale, width - 6f, 28f);

            ResourceBox box = new() { reason = reason, panel = panel, buffer = buffer };
            m_boxes.Add(box);
            return box;
        }

        private void AddOutput(ResourceBox box, string name, int column)
        {
            string id = name.Replace(" ", "");
            UIPanel panel = Instantiate(Find<UIPanel>("Panel OilOutput").gameObject, m_diagram.transform, false).GetComponent<UIPanel>();
            UILabel title = panel.Find<UILabel>("Label");
            box.output = panel.Find<UILabel>("OilOutputPerWeek");
            box.income = panel.Find<UILabel>("OilIncomePerWeek");
            panel.anchor = title.anchor = box.output.anchor = box.income.anchor = UIAnchorStyle.None;

            panel.name = "Panel " + id + "Output";
            panel.size = new Vector2(ColumnWidth, BoxHeight);
            panel.relativePosition = new Vector3(ColumnCenter(column) - ColumnWidth / 2f, OutputY);
            PlaceCentered(title, 4f);
            box.output.name = id + "OutputPerWeek";
            PlaceCentered(box.output, 24f);
            box.income.name = id + "IncomePerWeek";
            box.income.width = ColumnWidth - 6f;
            box.income.relativePosition = new Vector3(3f, 44f);
        }

        private static void PlaceCentered(UILabel label, float y)
        {
            float height = label.height;
            label.autoSize = false;
            label.textAlignment = UIHorizontalAlignment.Center;
            label.size = new Vector2(ColumnWidth, height);
            label.relativePosition = new Vector3(0f, y);
        }

        private void AddLine(float column, float top, float bottom)
        {
            AddSprite("WhiteRect", ColumnCenter(column) - ArrowWidth / 2f, top, ArrowWidth, bottom - top);
        }

        private void AddArrowDown(float column, float top, float bottom)
        {
            AddLine(column, top, bottom - 10f);
            AddSprite("IconDownArrowProduction", ColumnCenter(column) - ArrowEnd / 2f, bottom - ArrowEnd, ArrowEnd, ArrowEnd);
        }

        private void AddBus(float fromColumn, float toColumn, float y)
        {
            float left = ColumnCenter(fromColumn) - ArrowWidth / 2f;
            UITiledSprite bus = m_diagram.AddUIComponent<UITiledSprite>();
            bus.name = "ArrowHorizontal";
            bus.atlas = UITextures.InGameAtlas;
            bus.spriteName = "Processrect";
            bus.color = ArrowColor;
            bus.size = new Vector2(ColumnCenter(toColumn) + ArrowWidth / 2f - left, BusHeight);
            bus.relativePosition = new Vector3(left, y);
        }

        private void AddSprite(string spriteName, float x, float y, float width, float height)
        {
            UISprite sprite = m_diagram.AddUIComponent<UISprite>();
            sprite.name = "Arrow";
            sprite.atlas = UITextures.InGameAtlas;
            sprite.spriteName = spriteName;
            sprite.color = ArrowColor;
            sprite.size = new Vector2(width, height);
            sprite.relativePosition = new Vector3(x, y);
        }

        private void RefreshData()
        {
            byte park = m_InstanceID.Park;
            long addedIncome = 0;
            foreach (ResourceBox box in m_boxes)
            {
                DistrictAreaResourceData data = FarmingParkDataManager.GetResourceData(park, box.reason);
                TransferManager.TransferReason reason = (TransferManager.TransferReason)box.reason;

                box.buffer.value = SafelyNormalize(data.m_finalBufferAmount, data.m_finalBufferCapacity);
                box.panel.tooltip = StringUtils.SafeFormat(Locale.Get("INDUSTRYPANEL_BUFFERTOOLTIP"), FormatResource(data.m_finalBufferAmount), FormatResourceWithUnit(data.m_finalBufferCapacity, reason));
                if (box.output == null)
                {
                    continue;
                }
                uint sold = data.m_finalExport;
                long income = (long)sold * TransferManagerUtils.GetResourcePrice(box.reason) / 10000;
                box.output.text = FormatResourceWithUnit(sold, reason);
                box.income.text = income.ToString(Settings.moneyFormatNoCents, LocaleManager.cultureInfo);
                if (box.reason >= CustomTransferReason.Reason.MealsDeliveryLow)
                {
                    addedIncome += income;
                }
            }
            AddToProfit(addedIncome);
        }

        // the game has just written the profit without the resources of this mod
        private void AddToProfit(long income)
        {
            string digits = new(m_profitLabel.text.Where(c => char.IsDigit(c) || c == '-').ToArray());
            if (income != 0 && long.TryParse(digits, out long profit))
            {
                m_profitLabel.text = (profit + income).ToString(Settings.moneyFormatNoCents, LocaleManager.cultureInfo);
            }
        }

        private sealed class ResourceBox
        {
            public CustomTransferReason.Reason reason;
            public UIPanel panel;
            public UIProgressBar buffer;
            public UILabel output;
            public UILabel income;
        }
    }
}
