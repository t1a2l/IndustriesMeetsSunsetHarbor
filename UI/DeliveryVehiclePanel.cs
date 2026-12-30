using System;
using System.Collections.Generic;
using System.Linq;
using ColossalFramework;
using ColossalFramework.Globalization;
using ColossalFramework.UI;
using IndustriesMeetsSunsetHarbor.Managers;
using UnityEngine;

namespace IndustriesMeetsSunsetHarbor.UI
{
    // The list where the player chooses the delivery vehicles of one restaurant, next to the restaurant panel
    public class DeliveryVehiclePanel : UIPanel
    {
        private const float PanelWidth = 430f;

        private const float Margin = 10f;

        private const float RowHeight = 28f;

        private const int RowCount = 10;

        private const float ListTop = 118f;

        private const float ListWidth = PanelWidth - 2f * Margin - 16f;

        private static readonly Color32 NoteColor = new(170, 185, 195, 255);

        private static readonly Color32 WaitingColor = new(255, 200, 90, 255);

        private class Choice
        {
            public string Name;
            public string Title;
            public string Note;
            public bool IsReady;
            public bool IsWorkshop;
        }

        private class Row
        {
            public UIPanel Box;
            public UISprite Check;
            public UILabel Title;
            public UILabel Note;
            public Choice Choice;
        }

        private readonly List<Row> m_rows = [];

        private readonly HashSet<string> m_selected = [];

        private List<Choice> m_choices = [];

        private List<Choice> m_shown = [];

        private UITextField m_search;

        private UIScrollbar m_scrollbar;

        private UILabel m_summary;

        private ushort m_buildingID;

        public override void Awake()
        {
            base.Awake();
            name = "DeliveryVehiclePanel";
            atlas = UITextures.InGameAtlas;
            backgroundSprite = "MenuPanel2";
            size = new Vector2(PanelWidth, ListTop + RowCount * RowHeight + 92f);
            isVisible = false;
            canFocus = true;
            isInteractive = true;

            var title = AddLabel(this, "Delivery vehicles", 1.1f, Color.white, Margin, 12f, PanelWidth - 2f * Margin);
            title.textAlignment = UIHorizontalAlignment.Center;

            var close = AddUIComponent<UIButton>();
            close.atlas = atlas;
            close.normalBgSprite = "buttonclose";
            close.hoveredBgSprite = "buttonclosehover";
            close.pressedBgSprite = "buttonclosepressed";
            close.size = new Vector2(32f, 32f);
            close.relativePosition = new Vector3(PanelWidth - 35f, 3f);
            close.eventClick += (_, _) => Hide();

            m_summary = AddLabel(this, string.Empty, 0.75f, NoteColor, Margin, 48f, PanelWidth - 2f * Margin);

            m_search = AddUIComponent<UITextField>();
            m_search.atlas = atlas;
            m_search.normalBgSprite = "TextFieldPanel";
            m_search.hoveredBgSprite = "TextFieldPanelHovered";
            m_search.focusedBgSprite = "TextFieldPanelHovered";
            m_search.selectionSprite = "EmptySprite";
            m_search.selectionBackgroundColor = new Color32(0, 172, 234, 255);
            m_search.size = new Vector2(PanelWidth - 2f * Margin - 65f, 26f);
            m_search.relativePosition = new Vector3(Margin + 65f, 82f);
            m_search.textScale = 0.85f;
            m_search.textColor = Color.black;
            m_search.padding = new RectOffset(8, 8, 6, 4);
            m_search.horizontalAlignment = UIHorizontalAlignment.Left;
            m_search.builtinKeyNavigation = true;
            m_search.canFocus = true;
            m_search.isInteractive = true;
            m_search.readOnly = false;
            m_search.eventTextChanged += (_, _) => ApplySearch();
            AddLabel(this, "Search", 0.85f, Color.white, Margin, 88f, 60f);

            for (int i = 0; i < RowCount; i++)
            {
                m_rows.Add(AddRow(ListTop + i * RowHeight));
            }
            AddScrollbar();

            var copy = AddUIComponent<UIButton>();
            copy.atlas = atlas;
            copy.normalBgSprite = "ButtonMenu";
            copy.hoveredBgSprite = "ButtonMenuHovered";
            copy.pressedBgSprite = "ButtonMenuPressed";
            copy.size = new Vector2(PanelWidth - 2f * Margin, 30f);
            copy.relativePosition = new Vector3(Margin, height - 40f);
            copy.textScale = 0.85f;
            copy.text = "Use for all restaurants of this type";
            copy.eventClick += (_, _) =>
            {
                ushort buildingID = m_buildingID;
                Singleton<SimulationManager>.instance.AddAction(() => RestaurantVehicleManager.CopyToSameType(buildingID));
            };

            AddLabel(this, "Ticked Workshop vehicles only make deliveries and leave the normal traffic.", 0.65f, NoteColor, Margin, height - 80f, PanelWidth - 2f * Margin);
        }

        public void Show(ushort buildingID)
        {
            m_buildingID = buildingID;
            m_selected.Clear();
            m_selected.UnionWith(RestaurantVehicleManager.Get(buildingID));
            m_choices = GetChoices();
            m_search.text = string.Empty;
            ApplySearch();
            UpdateSummary();
            Show();
            BringToFront();
        }

        private List<Choice> GetChoices()
        {
            var choices = DeliveryVehicleManager.GetChoices().Select(info =>
            {
                bool isWorkshop = DeliveryVehicleManager.IsWorkshop(info);
                bool isReady = DeliveryVehicleManager.GetDeliveryVehicle(info.name) != null;
                return new Choice { Name = info.name, Title = GetTitle(info), Note = isWorkshop ? "Workshop" : "Game", IsReady = isReady, IsWorkshop = isWorkshop };
            }).ToList();
            // the game has several vans with the same title
            foreach (var same in choices.GroupBy(choice => choice.Title).Where(group => group.Count() > 1).SelectMany(group => group).ToArray())
            {
                string cleanName = CleanName(same.Name);
                if (cleanName != same.Title)
                {
                    same.Title += " (" + cleanName + ")";
                }
            }
            // for example after the player unsubscribed from it
            foreach (var missing in m_selected.Where(item => !choices.Any(choice => choice.Name == item)).ToArray())
            {
                choices.Add(new Choice { Name = missing, Title = CleanName(missing), Note = "not installed", IsReady = true, IsWorkshop = true });
            }
            return choices.OrderByDescending(choice => m_selected.Contains(choice.Name)).ThenBy(choice => choice.IsWorkshop).ThenBy(choice => choice.Title, StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static string GetTitle(VehicleInfo info)
        {
            // without this check the game makes a title out of the name of the asset, with the Workshop number
            return Locale.Exists("VEHICLE_TITLE", info.name) ? Locale.Get("VEHICLE_TITLE", info.name) : CleanName(info.name);
        }

        // "1234567890.Pizza Van_Data" is "Pizza Van"
        private static string CleanName(string name)
        {
            name = name.Substring(name.IndexOf('.') + 1);
            return name.EndsWith("_Data") ? name.Substring(0, name.Length - 5) : name;
        }

        private void ApplySearch()
        {
            string text = m_search.text.Trim();
            m_shown = m_choices.Where(choice => choice.Title.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            m_scrollbar.maxValue = Mathf.Max(RowCount, m_shown.Count);
            m_scrollbar.value = 0f;
            m_scrollbar.isVisible = m_shown.Count > RowCount;
            UpdateRows();
        }

        private void UpdateRows()
        {
            int first = Mathf.Clamp(Mathf.RoundToInt(m_scrollbar.value), 0, Mathf.Max(0, m_shown.Count - RowCount));
            for (int i = 0; i < m_rows.Count; i++)
            {
                var row = m_rows[i];
                row.Choice = first + i < m_shown.Count ? m_shown[first + i] : null;
                row.Box.isVisible = row.Choice != null;
                if (row.Choice == null)
                {
                    continue;
                }
                bool isSelected = m_selected.Contains(row.Choice.Name);
                bool isWaiting = isSelected && !row.Choice.IsReady;
                row.Check.spriteName = isSelected ? "check-checked" : "check-unchecked";
                row.Title.text = row.Choice.Title;
                row.Note.text = isWaiting ? "after save and load" : row.Choice.Note;
                row.Note.textColor = isWaiting ? WaitingColor : NoteColor;
            }
        }

        private void UpdateSummary()
        {
            m_summary.text = m_selected.Count == 0
                ? "Nothing ticked: this restaurant uses " + (DeliveryVehicleManager.HasDeliveryAssets() ? "the delivery vehicles of your asset packs."
                    : DeliveryVehicleManager.GetListed().Any() ? "the delivery vehicles of your restaurant file." : "normal scooters, cars and vans.")
                : "Each delivery uses one of the " + m_selected.Count + " ticked vehicles, by chance. New ones start after you save and load the city.";
            if (m_selected.Count == 1)
            {
                m_summary.text = "All deliveries use the ticked vehicle. A new one starts after you save and load the city.";
            }
        }

        private void Toggle(Choice choice)
        {
            if (choice == null)
            {
                return;
            }
            bool isSelected = !m_selected.Contains(choice.Name);
            if (isSelected)
            {
                m_selected.Add(choice.Name);
            }
            else
            {
                m_selected.Remove(choice.Name);
            }
            RestaurantVehicleManager.Select(m_buildingID, choice.Name, isSelected);
            UpdateRows();
            UpdateSummary();
        }

        private Row AddRow(float y)
        {
            var row = new Row { Box = AddUIComponent<UIPanel>() };
            row.Box.size = new Vector2(ListWidth, RowHeight);
            row.Box.relativePosition = new Vector3(Margin, y);
            row.Box.atlas = atlas;
            row.Box.isInteractive = true;
            row.Check = row.Box.AddUIComponent<UISprite>();
            row.Check.atlas = atlas;
            row.Check.spriteName = "check-unchecked";
            row.Check.size = new Vector2(16f, 16f);
            row.Check.relativePosition = new Vector3(6f, 6f);
            row.Check.isInteractive = false;
            row.Title = AddLabel(row.Box, string.Empty, 0.8f, Color.white, 30f, 7f, ListWidth - 175f);
            row.Note = AddLabel(row.Box, string.Empty, 0.7f, NoteColor, ListWidth - 140f, 8f, 134f);
            row.Note.textAlignment = UIHorizontalAlignment.Right;
            foreach (var label in new[] { row.Title, row.Note })
            {
                label.isInteractive = false;
                label.autoHeight = false;
                label.wordWrap = false;
                label.height = 16f;
            }
            row.Box.eventMouseEnter += (_, _) => row.Box.backgroundSprite = "ListItemHover";
            row.Box.eventMouseLeave += (_, _) => row.Box.backgroundSprite = string.Empty;
            row.Box.eventClick += (_, _) => Toggle(row.Choice);
            row.Box.eventMouseWheel += (_, p) => Scroll(p);
            return row;
        }

        private void Scroll(UIMouseEventParameter p)
        {
            m_scrollbar.value -= p.wheelDelta * 3f;
            p.Use();
        }

        private void AddScrollbar()
        {
            m_scrollbar = AddUIComponent<UIScrollbar>();
            m_scrollbar.orientation = UIOrientation.Vertical;
            m_scrollbar.size = new Vector2(10f, RowCount * RowHeight);
            m_scrollbar.relativePosition = new Vector3(PanelWidth - Margin - 10f, ListTop);
            m_scrollbar.minValue = 0f;
            m_scrollbar.maxValue = RowCount;
            m_scrollbar.scrollSize = RowCount;
            m_scrollbar.stepSize = 1f;
            m_scrollbar.incrementAmount = 3f;
            var track = m_scrollbar.AddUIComponent<UISlicedSprite>();
            track.atlas = atlas;
            track.spriteName = "ScrollbarTrack";
            track.size = m_scrollbar.size;
            track.relativePosition = Vector3.zero;
            m_scrollbar.trackObject = track;
            var thumb = track.AddUIComponent<UISlicedSprite>();
            thumb.atlas = atlas;
            thumb.spriteName = "ScrollbarThumb";
            thumb.width = 10f;
            thumb.relativePosition = Vector3.zero;
            m_scrollbar.thumbObject = thumb;
            m_scrollbar.eventValueChanged += (_, _) => UpdateRows();
        }

        private static UILabel AddLabel(UIComponent parent, string text, float scale, Color32 color, float x, float y, float width)
        {
            var label = parent.AddUIComponent<UILabel>();
            label.autoSize = false;
            label.wordWrap = true;
            label.autoHeight = true;
            label.width = width;
            label.textScale = scale;
            label.textColor = color;
            label.text = text;
            label.relativePosition = new Vector3(x, y);
            return label;
        }
    }
}
