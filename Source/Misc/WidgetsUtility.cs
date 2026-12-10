using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace VehicleCeArmorManualPatcher.Misc
{
    public static class WidgetsUtility
    {
        public static string curId;
        public static string curBuffer;

        /// <summary>
        /// 数值输入框：只在用户真正改动时回调，避免每帧把输入框里的半成品值写回 Def。
        /// </summary>
        public static void TextFieldOnChange<T>(Rect rect, ref T value, Action<T> onChange, float min = float.MinValue, float max = float.MaxValue) where T : struct
        {
            T temp = value;
            string buffer = value.ToString();

            string id = "TextField" + rect.y.ToString("F0") + rect.x.ToString("F0");

            if (curId == id)
            {
                if (curBuffer == null)
                {
                    curBuffer = buffer;
                }
                Widgets.TextFieldNumeric(rect, ref temp, ref curBuffer, min, max);
                buffer = curBuffer;
            }
            else
            {
                Widgets.TextFieldNumeric(rect, ref temp, ref buffer, min, max);
            }

            if (buffer.NullOrEmpty())
            {
                temp = default(T);
            }

            if (value.ToString() != buffer)
            {
                onChange?.Invoke(temp);
                value = temp;
            }
        }

        public static void ScrollView(Rect outRect, ref Vector2 scrollPosition, ref float innerHeight, Action<Listing_Standard> action, float maxHeight = float.MaxValue)
        {
            Rect innerRect = new Rect(0, 0, outRect.width - 16, innerHeight);
            var listing = new Listing_Standard();

            Widgets.BeginScrollView(outRect, ref scrollPosition, innerRect, true);

            innerRect.height = maxHeight;

            listing.Begin(innerRect);

            action(listing);

            innerHeight = listing.CurHeight;

            listing.End();

            Widgets.EndScrollView();
        }

        public static void UtilityTick()
        {
            string focusedId = GUI.GetNameOfFocusedControl();
            if (curId != focusedId)
            {
                curId = focusedId;
                curBuffer = null;
            }
        }

        public static void ResetTextFieldBuffer()
        {
            GUI.FocusControl("");
            curId = "";
            curBuffer = null;
        }
    }
}
