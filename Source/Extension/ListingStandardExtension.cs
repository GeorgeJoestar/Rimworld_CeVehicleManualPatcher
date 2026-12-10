using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using RimWorld;
using VehicleCeArmorManualPatcher.Extension;
using VehicleCeArmorManualPatcher.Misc;
using Verse;

namespace VehicleCeArmorManualPatcher.Extension
{
    public static class ListingStandardExtension
    {
        public static void SearchBar(this Listing_Standard listing, ref string keyWords)
        {
            Rect rect = listing.GetRect(Text.LineHeight);
            Rect fieldRect = rect.LeftPartPixels(rect.width - rect.height);
            Rect iconRect = rect.RightPartPixels(rect.height);

            keyWords = Widgets.TextField(fieldRect, keyWords);

            Widgets.DrawTextureFitted(iconRect, TexButton.Search, 0.7f);

            listing.Gap(listing.verticalSpacing);
        }

        public static void FieldLine<T>(this Listing_Standard listing, TaggedString label, ref T value, float fieldWidth = 100f, string tooltip = null, float indent = 0, float min = float.MinValue, float max = float.MaxValue) where T : struct
        {
            listing.FieldLineOnChange(label, ref value, (x) => { }, fieldWidth, tooltip, indent, min, max);
        }

        public static void FieldLineOnChange<T>(this Listing_Standard listing, TaggedString label, ref T value, Action<T> onChange, float fieldWidth = 100f, string tooltip = null, float indent = 0, float min = float.MinValue, float max = float.MaxValue) where T : struct
        {
            Rect rect = listing.GetRect(Text.LineHeight);
            rect.x += indent;
            rect.width -= indent;

            Widgets.Label(rect, label);

            if (value.GetType() == typeof(bool))
            {
                Rect fieldRect = rect.RightPartPixels(rect.height);
                bool temp = (bool)(object)value;

                Widgets.Checkbox(new Vector2(fieldRect.x, fieldRect.y), ref temp);
                if (temp != (bool)(object)value)
                {
                    onChange((T)(object)temp);
                    value = (T)(object)temp;
                }
            }
            else
            {
                Rect fieldRect = rect.RightPartPixels(fieldWidth);
                WidgetsUtility.TextFieldOnChange(fieldRect, ref value, onChange, min, max);
            }

            Widgets.DrawHighlightIfMouseover(rect);

            if (!tooltip.NullOrEmpty())
            {
                TooltipHandler.TipRegion(rect, tooltip);
            }

            listing.Gap(listing.verticalSpacing);
        }

        /// <summary>
        /// 一条「数值或未设置」的编辑行：
        /// 有值 → 数值框 + 删除按钮（onChange(null)）；无值 → 添加按钮（onChange(0)）。
        /// </summary>
        public static void StatValueLine(this Listing_Standard listing, TaggedString label, float? value, Action<float?> onChange, string tooltip = null, float indent = 0f, float fieldWidth = 100f, float min = 0f, float max = 9999f, float addDefault = 0f)
        {
            Rect rect = listing.GetRect(Text.LineHeight);
            rect.x += indent;
            rect.width -= indent;

            Widgets.Label(rect, label);

            if (value.HasValue)
            {
                Rect deleteRect = rect.RightPartPixels(rect.height);
                if (Widgets.ButtonImage(deleteRect, TexButton.Delete))
                {
                    onChange(null);
                    listing.Gap(listing.verticalSpacing);
                    return;
                }

                Rect fieldRect = deleteRect.LeftAdjoin(fieldWidth);
                float temp = value.Value;
                WidgetsUtility.TextFieldOnChange(fieldRect, ref temp, x => onChange(x), min, max);
            }
            else
            {
                Rect buttonRect = rect.RightPartPixels(fieldWidth);
                if (Widgets.ButtonText(buttonRect, "MP_Add".Translate()))
                {
                    onChange(addDefault);
                }
            }

            Widgets.DrawHighlightIfMouseover(rect);
            if (!tooltip.NullOrEmpty())
            {
                TooltipHandler.TipRegion(rect, tooltip);
            }

            listing.Gap(listing.verticalSpacing);
        }

        public static void ButtonTextLine(this Listing_Standard listing, TaggedString label, string buttonLabel, Action onClick, float fieldWidth = 100f, string tooltip = null, float indent = 0)
        {
            Rect rect = listing.GetRect(Text.LineHeight);
            rect.x += indent;
            rect.width -= indent;

            Widgets.Label(rect, label);

            float width = Math.Max(Text.CalcSize(buttonLabel).x + 6f, fieldWidth);

            Rect fieldRect = rect.RightPartPixels(width);
            if (Widgets.ButtonText(fieldRect, buttonLabel))
            {
                onClick();
            }
            Widgets.DrawHighlightIfMouseover(rect);
            if (!tooltip.NullOrEmpty())
            {
                TooltipHandler.TipRegion(rect, tooltip);
            }
            listing.Gap(listing.verticalSpacing);
        }

        public static void ButtonImageLine(this Listing_Standard listing, TaggedString label, Texture2D buttonImage, Action onClick, string tooltip = null, float indent = 0)
        {
            Rect rect = listing.GetRect(Text.LineHeight);
            rect.x += indent;
            rect.width -= indent;

            Widgets.Label(rect, label);
            Rect fieldRect = rect.RightPartPixels(rect.height);
            if (Widgets.ButtonImage(fieldRect, buttonImage))
            {
                onClick();
            }
            Widgets.DrawHighlightIfMouseover(rect);
            if (!tooltip.NullOrEmpty())
            {
                TooltipHandler.TipRegion(rect, tooltip);
            }
            listing.Gap(listing.verticalSpacing);
        }

        public static void LabelLine(this Listing_Standard listing, TaggedString label, string tooltip = null, float indent = 0f)
        {
            Rect rect = listing.GetRect(Text.LineHeight);
            rect.x += indent;
            rect.width -= indent;

            Widgets.Label(rect, label);
            Widgets.DrawHighlightIfMouseover(rect);
            if (!tooltip.NullOrEmpty())
            {
                TooltipHandler.TipRegion(rect, tooltip);
            }

            listing.Gap(listing.verticalSpacing);
        }

        private static readonly Dictionary<int, bool> collapsedDic = new Dictionary<int, bool>();

        public static void CollapseField(this Listing_Standard listing, Action<Listing_Standard> drawField, TaggedString title, int key, float indent = 0f)
        {
            listing.Indent(indent);
            listing.ColumnWidth -= indent;

            listing.Gap(6f);

            if (!collapsedDic.ContainsKey(key))
            {
                collapsedDic[key] = false;
            }

            Rect rect = listing.GetRect(Text.LineHeight);
            Widgets.Label(rect.RightPartPixels(rect.width - rect.height), title);

            if (collapsedDic[key])
            {
                if (Widgets.ButtonImage(rect.LeftPartPixels(rect.height), TexButton.Reveal))
                {
                    collapsedDic[key] = false;
                }
            }
            else
            {
                if (Widgets.ButtonImage(rect.LeftPartPixels(rect.height), TexButton.Collapse))
                {
                    collapsedDic[key] = true;
                }

                drawField?.Invoke(listing);
            }

            listing.Gap(listing.verticalSpacing);

            listing.Outdent(indent);
            listing.ColumnWidth += indent;
        }

        internal static void ControlPannel<T>(this Listing_Standard listing, Manager.MP_DefManagerBase<T> manager) where T : Def
        {
            Rect rect = listing.GetRect(30f);

            Rect resetAllRect = rect.LeftPartPixels(100f);
            if (Widgets.ButtonText(resetAllRect, "MP_ResetAll".Translate()))
            {
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                    "MP_ResetAllConfirm".Translate(),
                    manager.ResetAll,
                    destructive: true));
            }

            Rect exportRect = rect.RightPartPixels(120f);
            if (Widgets.ButtonText(exportRect, "MP_Export".Translate()))
            {
                VehicleCeArmorManualPatcherMod.settings.ExportPatch();
            }
        }
    }
}
