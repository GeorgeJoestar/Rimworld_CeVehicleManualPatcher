using UnityEngine;
using VehicleCeArmorManualPatcher.Misc;
using Verse;

namespace VehicleCeArmorManualPatcher.RenderRect
{
    public static class RenderRectUtility
    {
        public static void DrawItemRow(Listing_Standard listing, Texture2D icon, TaggedString label, string description, System.Action onClick, bool selected)
        {
            const float RowHeight = 30f;

            Rect rect = listing.GetRect(RowHeight);

            if (Widgets.ButtonInvisible(rect))
            {
                onClick?.Invoke();
                WidgetsUtility.ResetTextFieldBuffer();
            }

            Rect iconRect = rect.LeftPartPixels(RowHeight);
            Rect labelRect = new Rect(iconRect.xMax, rect.y, rect.width - iconRect.width, RowHeight);

            Widgets.DrawTextureFitted(iconRect, icon ?? BaseContent.BadTex, 0.7f);

            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(labelRect, label);
            Text.Anchor = TextAnchor.UpperLeft;

            if (selected)
            {
                Widgets.DrawHighlightSelected(rect);
            }
            else
            {
                Widgets.DrawHighlightIfMouseover(rect);
            }

            if (!description.NullOrEmpty())
            {
                TooltipHandler.TipRegion(rect, description);
            }
        }
    }
}
