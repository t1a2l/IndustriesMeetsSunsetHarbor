using ColossalFramework.UI;
using HarmonyLib;
using System;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using ColossalFramework.Globalization;
using TransferManagerCore;
using TransferManagerCore.CustomManager;
using UnityEngine;

namespace IndustriesMeetsSunsetHarbor.Utils
{
    public static class UILabelUtils
    {
        private delegate void UpdateComponentHierarchyDelegate(UIComponent instance, bool force = false);
        private static UpdateComponentHierarchyDelegate UpdateComponentHierarchy = AccessTools.MethodDelegate<UpdateComponentHierarchyDelegate>(typeof(UIComponent).GetMethod("UpdateComponentHierarchy", BindingFlags.Instance | BindingFlags.NonPublic), null, false);

        /// <summary>
        /// Puts spaces in the names that are written as one word: "RedMeat" becomes "Red Meat". Fishmeal really is one word.
        /// </summary>
        public static string GetReadableName(string text)
        {
            return Regex.Replace((text ?? "").Replace("FishMeal", "Fishmeal"), "(?<=[a-z])(?=[A-Z])", " ");
        }

        public static string GetResourceName(CustomTransferReason.Reason reason)
        {
            if (reason >= CustomTransferReason.Reason.MealsDeliveryLow && reason != CustomTransferReason.Reason.None)
            {
                return TransferManagerUtils.GetTransferReasonName((int)reason);
            }
            // the game's own names are needed here: its texts know Crops as "Grain" and ForestProducts as "Logs"
            // gives "RedMeat" for AnimalProducts and "Jewelry" for LuxuryProducts
            return Locale.Get("WAREHOUSEPANEL_RESOURCE", ((TransferManager.TransferReason)reason).ToString());
        }

        /// <summary>
        /// The game looks for its own resources by name, the added ones only have a text in Transfer Manager Extended.
        /// Empty when there is no text at all, so that no key of the game shows up.
        /// </summary>
        public static string GetResourceDescription(CustomTransferReason.Reason reason)
        {
            if (reason >= CustomTransferReason.Reason.MealsDeliveryLow)
            {
                return reason == CustomTransferReason.Reason.None ? string.Empty : GetReadableName(TransferManagerUtils.GetTransferReasonDescription((int)reason));
            }
            return Locale.Get("RESOURCEDESCRIPTION", ((TransferManager.TransferReason)reason).ToString());
        }

        // the line about imports of the materials that the game itself never imports
        public static string GetImportText(CustomTransferReason.Reason reason)
        {
            if (!ImportProducts.Offered.Contains(reason))
            {
                return Locale.Get("RESOURCE_CANNOTBEIMPORTED");
            }
            string text = Locale.Get("RESOURCE_CANBEIMPORTED_COST");
            return ImportProducts.ShopProducts.Contains(reason) ? text + " Only while the city does not make it itself." : text;
        }

        /// <summary>Adds the description below the other text of a tooltip.</summary>
        public static string AddResourceDescription(string text, CustomTransferReason.Reason reason)
        {
            string description = GetResourceDescription(reason);
            return string.IsNullOrEmpty(description) ? text : text + Environment.NewLine + Environment.NewLine + description;
        }

        /// <summary>
        /// Sets a name on a label and makes the letters smaller until it fits, so that nothing is cut off.
        /// "BeverageProducts" becomes "Beverage Products", because only separate words can go on two lines.
        /// </summary>
        public static void SetFittedText(UILabel label, string text, float maxTextScale, float width, float height)
        {
            const float minTextScale = 0.4f;
            text = GetReadableName(text);
            label.text = text;
            label.textScale = maxTextScale;
            if (label.font == null || !label.font.isValid)
            {
                return;
            }
            while (label.textScale > minTextScale && !Fits(label, text, width, height))
            {
                label.textScale = Mathf.Max(minTextScale, label.textScale - 0.025f);
            }
        }

        public static float GetTextWidth(UILabel label)
        {
            return label.font == null || !label.font.isValid ? label.width : Mathf.Min(label.width, Measure(label, label.text, label.width).x);
        }

        private static bool Fits(UILabel label, string text, float width, float height)
        {
            // a word that is too long is cut off, so each word has to fit on its own line
            return text.Split(' ', '\n').All(word => Measure(label, word, 4096f).x <= width) && Measure(label, text, width).y <= height;
        }

        private static Vector2 Measure(UILabel label, string text, float maxWidth)
        {
            using UIFontRenderer renderer = label.ObtainRenderer();
            renderer.wordWrap = true;
            renderer.maxSize = new Vector2(maxWidth, 4096f);
            return renderer.MeasureString(text);
        }

        public static UIComponent FindByLocaleID(UIComponent component, string searchName, Type type)
        {
            UpdateComponentHierarchy(component, force: true);
            for (int i = 0; i < component.childCount; i++)
            {
                UIComponent uIComponent = component.components[i];
                if (uIComponent is UILabel uILabel && uILabel.localeID == searchName && type.IsAssignableFrom(uIComponent.GetType()))
                {
                    return uIComponent;
                }
            }
            for (int j = 0; j < component.childCount; j++)
            {
                UIComponent uIComponent2 = FindByLocaleID(component.components[j], searchName, type);
                if (uIComponent2 != null)
                {
                    return uIComponent2;
                }
            }
            return null;
        }
    }
}


