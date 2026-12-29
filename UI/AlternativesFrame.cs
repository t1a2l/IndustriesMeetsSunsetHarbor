using ColossalFramework.UI;
using UnityEngine;

namespace IndustriesMeetsSunsetHarbor.UI
{
    /// <summary>The thin border around the resources of one input that can replace each other.</summary>
    public static class AlternativesFrame
    {
        public const string Or = "or";

        public const float Margin = 3f;

        private const float LINE = 1.5f;

        public static UIPanel Add(UIComponent parent)
        {
            var frame = AddPanel(parent, "AlternativesFrame", new Color32(140, 156, 163, 255));
            AddPanel(frame, "AlternativesBackground", new Color32(56, 66, 70, 255));
            // behind the resources
            frame.zOrder = 0;
            return frame;
        }

        /// <summary>Puts the border around this area of the parent.</summary>
        public static void Place(UIPanel frame, float x, float y, float width, float height)
        {
            frame.size = new Vector2(width + 2f * Margin, height + 2f * Margin);
            frame.relativePosition = new Vector3(x - Margin, y - Margin);
            var background = frame.Find<UIPanel>("AlternativesBackground");
            background.size = frame.size - new Vector2(2f * LINE, 2f * LINE);
            background.relativePosition = new Vector3(LINE, LINE);
        }

        private static UIPanel AddPanel(UIComponent parent, string name, Color32 color)
        {
            var panel = parent.AddUIComponent<UIPanel>();
            panel.name = name;
            panel.anchor = UIAnchorStyle.None;
            panel.atlas = UITextures.InGameAtlas;
            panel.backgroundSprite = "GenericPanelWhite";
            panel.color = color;
            // the tooltips of the resources stay reachable
            panel.isInteractive = false;
            return panel;
        }
    }
}
