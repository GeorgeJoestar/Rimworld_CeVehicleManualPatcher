using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VehicleCeArmorManualPatcher.Extension;
using VehicleCeArmorManualPatcher.Manager;
using VehicleCeArmorManualPatcher.Misc;
using VehicleCeArmorManualPatcher.Patch;
using Vehicles;
using RimWorld;
using Verse;

namespace VehicleCeArmorManualPatcher.RenderRect
{
    internal class Rect_VehicleInfo : RenderRectBase
    {
        private Vector2 scrollPosition = Vector2.zero;
        private float scrollViewHeight = 0f;

        private static Dictionary<string, float> copiedStatBases;
        private static Dictionary<string, Dictionary<string, float>> copiedComponents;

        private VehicleManager manager => VehicleManager.instance;
        private VehicleDef curVehicle => VehicleManager.curVehicleDef;

        public override void DoWindowContents(Rect rect)
        {
            if (curVehicle == null)
            {
                var empty = new Listing_Standard();
                empty.Begin(rect);
                empty.Label("MP_SelectVehicle".Translate());
                empty.End();
                return;
            }

            var listing = new Listing_Standard();
            listing.Begin(rect);

            DrawHead(listing);

            WidgetsUtility.ScrollView(
                listing.GetRect(Mathf.Max(0f, rect.height - listing.CurHeight - 30f - Text.LineHeight)),
                ref scrollPosition,
                ref scrollViewHeight,
                innerListing =>
                {
                    DrawWholeVehicleArmor(innerListing);
                    DrawComponentSection(innerListing);
                });

            listing.ControlPannel(manager);

            listing.End();
        }

        private void DrawHead(Listing_Standard listing)
        {
            Rect rect = listing.GetRect(30f);

            // 已修改标记
            Rect signRect = rect.LeftPartPixels(3f);
            if (manager.HasPatch(curVehicle))
            {
                Widgets.DrawBoxSolid(signRect, MP_Color.SignGreen);
            }

            Rect iconRect = signRect.RightAdjoin(30f, 0f);
            Widgets.DrawTextureFitted(iconRect, curVehicle.uiIcon ?? BaseContent.BadTex, 0.7f);

            Text.Font = GameFont.Medium;
            Widgets.Label(rect.RightPartPixels(rect.width - 30f), curVehicle.label ?? curVehicle.defName);
            Text.Font = GameFont.Small;

            // 右侧按钮组（从右往左）
            Rect resetRect = rect.RightPartPixels(rect.height);
            if (Widgets.ButtonImage(resetRect, TexButton.Delete))
            {
                manager.Reset(curVehicle);
                return;
            }
            TooltipHandler.TipRegion(resetRect, "MP_Reset".Translate());

            Rect pasteRect = resetRect.LeftAdjoin(70f);
            if (copiedStatBases != null)
            {
                if (Widgets.ButtonText(pasteRect, "MP_Paste".Translate()))
                {
                    PasteClipboard();
                }
            }

            Rect copyRect = pasteRect.LeftAdjoin(70f);
            if (Widgets.ButtonText(copyRect, "MP_Copy".Translate()))
            {
                CopyToClipboard();
            }

            listing.Gap(listing.verticalSpacing);
        }

        private void DrawWholeVehicleArmor(Listing_Standard listing)
        {
            listing.GapLine(6f);
            listing.Label("<b>" + "MP_VehicleStatBases".Translate() + "</b>");
            listing.Gap(6f);

            if (curVehicle.statBases == null)
            {
                curVehicle.statBases = new List<StatModifier>();
            }

            foreach (StatDef stat in CEVehicleStats.ArmorStats)
            {
                StatDef localStat = stat;
                float? current = CEVehicleStats.FindValue(curVehicle.statBases, localStat);

                listing.StatValueLine(
                    localStat.LabelCap,
                    current,
                    value =>
                    {
                        EnsurePatch();
                        if (value.HasValue)
                        {
                            curVehicle.statBases.SetStatValue(localStat, value.Value);
                        }
                        else
                        {
                            curVehicle.statBases.RemoveStat(localStat);
                        }
                    },
                    localStat.description,
                    indent: 20f,
                    addDefault: localStat.defaultBaseValue);
            }
        }

        private void DrawComponentSection(Listing_Standard listing)
        {
            if (curVehicle.components == null || curVehicle.components.Count == 0)
            {
                return;
            }

            listing.GapLine(6f);
            listing.Label("<b>" + "MP_ComponentSection".Translate() + "</b>");
            Text.Font = GameFont.Tiny;
            listing.Label("MP_ComponentSectionNote".Translate());
            Text.Font = GameFont.Small;
            listing.Gap(6f);

            int index = 0;
            foreach (VehicleComponentProperties props in curVehicle.components)
            {
                if (props?.key == null)
                {
                    continue;
                }

                string componentKey = props.key;
                int sectionKey = (curVehicle.defName + "#" + componentKey).GetHashCode() + index++;

                listing.CollapseField(
                    inner => DrawComponentRows(inner, componentKey),
                    $"{props.label ?? componentKey} ({componentKey})",
                    sectionKey,
                    indent: 20f);
            }
        }

        private void DrawComponentRows(Listing_Standard listing, string componentKey)
        {
            VehicleComponentProperties props = FindComponent(componentKey);
            if (props == null)
            {
                return;
            }

            int health = props.health;
            listing.FieldLineOnChange(
                "MP_ComponentHealth".Translate(),
                ref health,
                value => EnsurePatch()?.ComponentsData?.SetHealthValue(componentKey, value),
                tooltip: "MP_ComponentHealthNote".Translate(),
                indent: 20f,
                min: 1f,
                max: 100000f);

            foreach (StatDef stat in CEVehicleStats.ArmorStats)
            {
                StatDef localStat = stat;
                float? current = CEVehicleStats.FindValue(props.armor, localStat);

                listing.StatValueLine(
                    localStat.LabelCap,
                    current,
                    value =>
                    {
                        VehiclePatch localPatch = EnsurePatch();
                        localPatch?.ComponentsData?.SetValue(componentKey, localStat, value);
                    },
                    localStat.description,
                    indent: 20f,
                    addDefault: AddDefaultFor(componentKey, localStat));
            }

            if (!OriginalHadArmorBlock(componentKey, props))
            {
                listing.LabelLine("MP_ComponentArmorAdded".Translate(), indent: 20f);
            }
        }

        private VehicleComponentProperties FindComponent(string componentKey)
        {
            return curVehicle?.components?.FirstOrDefault(p => p?.key == componentKey);
        }

        /// <summary>
        /// 「新增」条目的初始值优先级：该部件原值 → 整车同 stat 值 → stat 默认值。
        /// 这样旧版本误删的值可以一键恢复为原值。
        /// </summary>
        private float AddDefaultFor(string componentKey, StatDef stat)
        {
            if (manager.TryGetPatch(curVehicle, out PatchBase<VehicleDef> patch) &&
                patch is VehiclePatch vehiclePatch &&
                vehiclePatch.ComponentsData != null)
            {
                float? original = vehiclePatch.ComponentsData.GetOriginalValue(componentKey, stat);
                if (original.HasValue)
                {
                    return original.Value;
                }
            }

            return CEVehicleStats.FindValue(curVehicle.statBases, stat) ?? stat.defaultBaseValue;
        }

        /// <summary>
        /// 判断部件在原 def 中是否本来就有 armor 块：
        /// 已有 patch 时以快照为准，否则活 Def 就是原 def。
        /// </summary>
        private bool OriginalHadArmorBlock(string componentKey, VehicleComponentProperties props)
        {
            if (manager.TryGetPatch(curVehicle, out PatchBase<VehicleDef> patch) &&
                patch is VehiclePatch vehiclePatch &&
                vehiclePatch.ComponentsData != null)
            {
                return vehiclePatch.ComponentsData.OriginalHasArmorBlock(componentKey);
            }

            return props.armor != null;
        }

        private VehiclePatch EnsurePatch()
        {
            return manager.GetPatch(curVehicle) as VehiclePatch;
        }

        private void CopyToClipboard()
        {
            copiedStatBases = new Dictionary<string, float>();
            foreach (StatDef stat in CEVehicleStats.ArmorStats)
            {
                float? value = CEVehicleStats.FindValue(curVehicle.statBases, stat);
                if (value.HasValue)
                {
                    copiedStatBases[stat.defName] = value.Value;
                }
            }

            copiedComponents = new Dictionary<string, Dictionary<string, float>>();
            if (curVehicle.components != null)
            {
                foreach (VehicleComponentProperties props in curVehicle.components)
                {
                    if (props?.armor == null)
                    {
                        continue;
                    }

                    var values = new Dictionary<string, float>();
                    foreach (StatModifier modifier in props.armor)
                    {
                        if (modifier?.stat != null)
                        {
                            values[modifier.stat.defName] = modifier.value;
                        }
                    }
                    if (values.Count > 0)
                    {
                        copiedComponents[props.key] = values;
                    }
                }
            }

            Messages.Message("MP_CopiedToClipboard".Translate(curVehicle.label ?? curVehicle.defName), MessageTypeDefOf.SilentInput);
        }

        private void PasteClipboard()
        {
            if (curVehicle == null || copiedStatBases == null)
            {
                return;
            }

            EnsurePatch();

            if (curVehicle.statBases == null)
            {
                curVehicle.statBases = new List<StatModifier>();
            }

            foreach (KeyValuePair<string, float> item in copiedStatBases)
            {
                StatDef stat = DefDatabase<StatDef>.GetNamed(item.Key, false);
                if (stat != null)
                {
                    curVehicle.statBases.SetStatValue(stat, item.Value);
                }
            }

            VehiclePatch patch = EnsurePatch();
            if (patch?.ComponentsData == null || copiedComponents == null || curVehicle.components == null)
            {
                return;
            }

            foreach (KeyValuePair<string, Dictionary<string, float>> component in copiedComponents)
            {
                // D1a：只粘贴到目标已有部件
                if (curVehicle.components.All(p => p?.key != component.Key))
                {
                    continue;
                }

                foreach (KeyValuePair<string, float> stat in component.Value)
                {
                    StatDef statDef = DefDatabase<StatDef>.GetNamed(stat.Key, false);
                    if (statDef != null)
                    {
                        patch.ComponentsData.SetValue(component.Key, statDef, stat.Value);
                    }
                }
            }
        }
    }
}
