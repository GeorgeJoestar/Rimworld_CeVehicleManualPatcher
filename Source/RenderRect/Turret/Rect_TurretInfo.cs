using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using RimWorld;
using VehicleCeArmorManualPatcher.Extension;
using VehicleCeArmorManualPatcher.Manager;
using VehicleCeArmorManualPatcher.Misc;
using VehicleCeArmorManualPatcher.Patch;
using VehicleCeArmorManualPatcher.Saveable;
using CombatExtended;
using Vehicles;
using Verse;
using FireMode = Vehicles.FireMode;

namespace VehicleCeArmorManualPatcher.RenderRect
{
    /// <summary>
    /// 炮塔详情：
    /// 1. 炮塔自身参数（射程 / 装填 / 预热 / 弹匣 / 转速 / 自动索敌）
    /// 2. 过热（heatPerShot / dissipationRate / dissipationCapMultiplier）
    /// 3. 开火模式的逐子字段（label / texPath 只读）
    /// 4. 该炮塔使用的投射物
    /// </summary>
    internal class Rect_TurretInfo : RenderRectBase
    {
        private Vector2 scrollPosition = Vector2.zero;
        private float scrollViewHeight = 0f;

        private TurretManager manager => TurretManager.instance;
        private TurretDefManager defManager => TurretDefManager.instance;
        private VehicleTurretDef curTurret => TurretManager.curTurretDef;

        public override void DoWindowContents(Rect rect)
        {
            if (curTurret == null)
            {
                var empty = new Listing_Standard();
                empty.Begin(rect);
                empty.Label("MP_SelectTurret".Translate());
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
                    DrawPath(innerListing);
                    DrawTurretFields(innerListing);
                    DrawCooldown(innerListing);
                    DrawFireModes(innerListing);
                    DrawProjectiles(innerListing);
                });

            DrawControlPanel(listing);

            listing.End();
        }

        private bool IsModified()
        {
            return (defManager != null && defManager.HasPatch(curTurret))
                   || TurretManager.ProjectilesOf(curTurret).Any(manager.HasPatch);
        }

        private void DrawHead(Listing_Standard listing)
        {
            Rect rect = listing.GetRect(30f);

            Rect signRect = rect.LeftPartPixels(3f);
            if (IsModified())
            {
                Widgets.DrawBoxSolid(signRect, MP_Color.SignGreen);
            }

            Text.Font = GameFont.Medium;
            Widgets.Label(rect.RightPartPixels(rect.width - 10f), curTurret.label ?? curTurret.defName);
            Text.Font = GameFont.Small;

            Rect resetRect = rect.RightPartPixels(rect.height);
            if (Widgets.ButtonImage(resetRect, TexButton.Delete))
            {
                ResetAllForTurret();
                return;
            }
            TooltipHandler.TipRegion(resetRect, "MP_Reset".Translate());

            listing.Gap(listing.verticalSpacing);

            Text.Font = GameFont.Tiny;
            listing.Label(curTurret.defName);
            Text.Font = GameFont.Small;
        }

        private void ResetAllForTurret()
        {
            defManager?.Reset(curTurret);
            foreach (ThingDef projectile in TurretManager.ProjectilesOf(curTurret))
            {
                manager.Reset(projectile);
            }
        }

        private void DrawPath(Listing_Standard listing)
        {
            listing.GapLine(6f);

            CETurretDataDefModExtension ext = TurretManager.CETurretData(curTurret);
            AmmoSetDef ammoSet = TurretManager.ResolveAmmoSet(curTurret);

            if (ammoSet != null)
            {
                listing.LabelLine("MP_TurretAmmoSet".Translate(ammoSet.defName));
                if (ammoSet.ammoTypes != null)
                {
                    Text.Font = GameFont.Tiny;
                    foreach (AmmoLink link in ammoSet.ammoTypes)
                    {
                        if (link?.ammo == null || link.projectile == null)
                        {
                            continue;
                        }
                        listing.LabelLine($"  {link.ammo.label ?? link.ammo.defName}  →  {link.projectile.defName}", indent: 10f);
                    }
                    Text.Font = GameFont.Small;
                }
            }
            else if (ext?.ammoSet != null)
            {
                listing.LabelLine("MP_TurretAmmoSetMissing".Translate(ext.ammoSet));
            }
            else
            {
                listing.LabelLine("MP_TurretVanillaPath".Translate());
            }

            List<VehicleDef> vehicles = TurretManager.VehiclesUsing(curTurret);
            if (vehicles.Count > 0)
            {
                string names = string.Join(", ", vehicles.Take(6).Select(x => x.label ?? x.defName));
                if (vehicles.Count > 6)
                {
                    names += $" (+{vehicles.Count - 6})";
                }
                listing.LabelLine("MP_TurretVehicles".Translate(vehicles.Count, names));
            }
        }

        private void DrawTurretFields(Listing_Standard listing)
        {
            listing.GapLine(6f);
            listing.Label("<b>" + "MP_TurretParams".Translate() + "</b>");
            listing.Gap(6f);

            TurretScalarSaveable saveable = GetScalars();

            foreach (TurretField field in TurretFields.All)
            {
                TurretField localField = field;
                float current = saveable?.CurrentOrOriginal(localField.Name) ?? localField.Get(curTurret);
                string tooltip = TipFor("MP_TurretFieldTip_" + localField.Name);

                if (localField.Kind == TurretValueKind.Bool)
                {
                    bool flag = current >= 0.5f;
                    listing.FieldLineOnChange(
                        localField.Label,
                        ref flag,
                        value => EnsureScalars().SetValue(localField.Name, value ? 1f : 0f),
                        tooltip: tooltip,
                        indent: 20f);
                    continue;
                }

                listing.FieldLineOnChange(
                    localField.Label,
                    ref current,
                    value => EnsureScalars().SetValue(localField.Name, value),
                    tooltip: tooltip,
                    indent: 20f,
                    min: 0f,
                    max: 100000f);
            }
        }

        /// <summary>
        /// 过热三字段。原 def 没有 cooldown 节点时会在 live Def 上创建，导出时整节点写入。
        /// </summary>
        private void DrawCooldown(Listing_Standard listing)
        {
            listing.GapLine(6f);
            listing.Label("<b>" + "MP_TurretCooldown".Translate() + "</b>");
            listing.Gap(6f);

            TurretCooldownSaveable saveable = GetCooldown();
            if (saveable != null && !saveable.OriginalHadCooldown && saveable.HasChange)
            {
                Text.Font = GameFont.Tiny;
                listing.LabelLine("MP_TurretCooldownCreated".Translate(), indent: 20f);
                Text.Font = GameFont.Small;
            }

            foreach (TurretField field in CooldownFields.All)
            {
                TurretField localField = field;
                float current = saveable?.CurrentOrOriginal(localField.Name)
                                ?? localField.Get(curTurret.cooldown ?? new TurretCooldownProperties());

                listing.FieldLineOnChange(
                    localField.Label,
                    ref current,
                    value => EnsureCooldown().SetValue(localField.Name, value),
                    tooltip: TipFor("MP_TurretCooldownTip_" + localField.Name),
                    indent: 20f,
                    min: 0f,
                    max: 10000f);
            }
        }

        private void DrawFireModes(Listing_Standard listing)
        {
            IReadOnlyList<FireMode> modes = curTurret.fireModes;
            if (modes == null || modes.Count == 0)
            {
                return;
            }

            listing.GapLine(6f);
            listing.Label("<b>" + "MP_FireModes".Translate() + "</b>");
            listing.Gap(6f);

            for (int i = 0; i < modes.Count; i++)
            {
                FireMode mode = modes[i];
                if (mode == null)
                {
                    continue;
                }

                int index = i;
                int sectionKey = (curTurret.defName + "#fireMode").GetHashCode() + index;

                string title = $"{mode.label ?? "MP_FireModeDefault".Translate()} · " +
                               "MP_FireModeSummary".Translate(
                                   mode.shotsPerBurst.ToString(),
                                   mode.ticksBetweenBursts.ToString(),
                                   mode.RoundsPerMinute);

                listing.CollapseField(
                    inner => DrawFireModeRows(inner, index),
                    title,
                    sectionKey,
                    indent: 20f);
            }
        }

        private void DrawFireModeRows(Listing_Standard listing, int index)
        {
            if (curTurret.fireModes == null || index < 0 || index >= curTurret.fireModes.Count)
            {
                return;
            }

            FireMode mode = curTurret.fireModes[index];
            if (mode == null)
            {
                return;
            }

            TurretFireModeSaveable saveable = GetFireModes();
            bool ceAmmo = TurretManager.ResolveAmmoSet(curTurret) != null;

            // 只读信息：label / texPath / 当前模式射速
            Text.Font = GameFont.Tiny;
            listing.LabelLine("MP_FireModeReadonlyLabel".Translate(mode.label.NullOrEmpty() ? "-" : mode.label), indent: 20f);
            listing.LabelLine("MP_FireModeReadonlyTex".Translate(mode.texPath.NullOrEmpty() ? "-" : mode.texPath), indent: 20f);
            listing.LabelLine("MP_FireModeReadonlyRpm".Translate(mode.RoundsPerMinute), indent: 20f);
            if (ceAmmo)
            {
                listing.LabelLine("MP_FireModeCEAmmoNote".Translate(), indent: 20f);
            }
            Text.Font = GameFont.Small;

            foreach (FireModeField field in FireModeFields.All)
            {
                FireModeField localField = field;
                string fieldKey = FireModeField.Key(localField);
                float current = saveable?.CurrentOrOriginal(index, fieldKey) ?? localField.Get(mode);

                TaggedString label = localField.Label;
                string tooltip = TipFor("MP_FireModeTip_" + fieldKey);
                if (ceAmmo && FireModeFields.IsCEIgnored(fieldKey))
                {
                    label = label + " " + "MP_CEIgnoredSuffix".Translate();
                }

                if (localField.Kind == TurretValueKind.Bool)
                {
                    bool flag = current >= 0.5f;
                    listing.FieldLineOnChange(
                        label,
                        ref flag,
                        value => EnsureFireModes().SetValue(index, fieldKey, value ? 1f : 0f),
                        tooltip: tooltip,
                        indent: 40f);
                    continue;
                }

                (float min, float max) = RangeForFireModeField(fieldKey);
                listing.FieldLineOnChange(
                    label,
                    ref current,
                    value => EnsureFireModes().SetValue(index, fieldKey, value),
                    tooltip: tooltip,
                    indent: 40f,
                    min: min,
                    max: max);
            }

            Text.Font = GameFont.Tiny;
            listing.ButtonTextLine("", "MP_ResetThisMode".Translate(), () =>
            {
                EnsureFireModes()?.RevertIndex(index);
            }, indent: 20f);
            Text.Font = GameFont.Small;
        }

        private static (float Min, float Max) RangeForFireModeField(string fieldKey)
        {
            return FireModeFields.StripRangeSuffix(fieldKey) switch
            {
                "accuracyTouch" => (0f, 1f),
                "accuracyShort" => (0f, 1f),
                "accuracyMedium" => (0f, 1f),
                "accuracyLong" => (0f, 1f),
                "forcedMissRadius" => (-1f, 100f),
                "ticksBetweenShots" => (1f, 9999f),
                "ticksBetweenBursts" => (0f, 9999f),
                "burstsTillWarmup" => (0f, 999f),
                _ => (0f, 9999f),
            };
        }

        private void DrawProjectiles(Listing_Standard listing)
        {
            List<ThingDef> projectiles = TurretManager.ProjectilesOf(curTurret);
            if (projectiles.Count == 0)
            {
                listing.Gap(6f);
                listing.LabelLine("MP_TurretNoProjectile".Translate());
                return;
            }

            listing.GapLine(6f);
            listing.Label("<b>" + "MP_TurretProjectiles".Translate() + "</b>");
            listing.Gap(6f);

            int index = 0;
            foreach (ThingDef projectile in projectiles)
            {
                ThingDef localProjectile = projectile;
                bool isCE = ProjectileFields.IsCEProjectile(localProjectile);
                int sectionKey = (curTurret.defName + "#" + localProjectile.defName).GetHashCode() + index++;

                string title = $"{localProjectile.label ?? localProjectile.defName} [{localProjectile.defName}] · " +
                               (isCE ? "CE" : "vanilla");

                listing.CollapseField(
                    inner => DrawProjectileRows(inner, localProjectile),
                    title,
                    sectionKey,
                    indent: 20f);
            }
        }

        private void DrawProjectileRows(Listing_Standard listing, ThingDef projectile)
        {
            if (projectile?.projectile == null)
            {
                return;
            }

            List<VehicleTurretDef> users = TurretManager.TurretsUsing(projectile);
            if (users.Count > 1)
            {
                Text.Font = GameFont.Tiny;
                listing.Label("MP_ProjectileShared".Translate(users.Count));
                Text.Font = GameFont.Small;
            }

            ProjectileFieldsSaveable saveable = GetFields(projectile);

            foreach (ProjectileField field in ProjectileFields.For(projectile))
            {
                ProjectileField localField = field;
                float current = saveable?.CurrentOrOriginal(localField.Name) ?? localField.Get(projectile.projectile);

                listing.FieldLineOnChange(
                    localField.Label,
                    ref current,
                    value =>
                    {
                        ProjectileFieldsSaveable target = EnsureFields(projectile);
                        if (target.GetOriginal(localField.Name).HasValue &&
                            Math.Abs(value - target.GetOriginal(localField.Name).Value) < 0.0001f)
                        {
                            target.RevertValue(localField.Name);
                        }
                        else
                        {
                            target.SetValue(localField.Name, value);
                        }
                    },
                    tooltip: TipFor("MP_ProjTip_" + localField.Name),
                    indent: 20f,
                    min: 0f,
                    max: 1000000f);
            }

            listing.ButtonTextLine("", "MP_Reset".Translate(), () =>
            {
                manager.Reset(projectile);
            }, indent: 20f);
        }

        private void DrawControlPanel(Listing_Standard listing)
        {
            Rect rect = listing.GetRect(30f);

            Rect resetAllRect = rect.LeftPartPixels(100f);
            if (Widgets.ButtonText(resetAllRect, "MP_ResetAll".Translate()))
            {
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                    "MP_ResetAllConfirm".Translate(),
                    () =>
                    {
                        defManager?.ResetAll();
                        manager.ResetAll();
                    },
                    destructive: true));
            }

            Rect exportRect = rect.RightPartPixels(120f);
            if (Widgets.ButtonText(exportRect, "MP_Export".Translate()))
            {
                VehicleCeArmorManualPatcherMod.settings.ExportPatch();
            }
        }

        private static string TipFor(string key)
        {
            return key.CanTranslate() ? key.Translate() : null;
        }

        private TurretScalarSaveable GetScalars()
        {
            return defManager != null && defManager.TryGetPatch(curTurret, out PatchBase<VehicleTurretDef> patch) && patch is TurretPatch turretPatch
                ? turretPatch.Scalars
                : null;
        }

        private TurretScalarSaveable EnsureScalars()
        {
            return (defManager?.GetPatch(curTurret) as TurretPatch)?.Scalars;
        }

        private TurretCooldownSaveable GetCooldown()
        {
            return defManager != null && defManager.TryGetPatch(curTurret, out PatchBase<VehicleTurretDef> patch) && patch is TurretPatch turretPatch
                ? turretPatch.Cooldown
                : null;
        }

        private TurretCooldownSaveable EnsureCooldown()
        {
            return (defManager?.GetPatch(curTurret) as TurretPatch)?.Cooldown;
        }

        private TurretFireModeSaveable GetFireModes()
        {
            return defManager != null && defManager.TryGetPatch(curTurret, out PatchBase<VehicleTurretDef> patch) && patch is TurretPatch turretPatch
                ? turretPatch.FireModes
                : null;
        }

        private TurretFireModeSaveable EnsureFireModes()
        {
            return (defManager?.GetPatch(curTurret) as TurretPatch)?.FireModes;
        }

        private ProjectileFieldsSaveable GetFields(ThingDef projectile)
        {
            if (manager.TryGetPatch(projectile, out PatchBase<ThingDef> patch) && patch is ProjectilePatch projectilePatch)
            {
                return projectilePatch.FieldsData;
            }
            return null;
        }

        private ProjectileFieldsSaveable EnsureFields(ThingDef projectile)
        {
            return (manager.GetPatch(projectile) as ProjectilePatch)?.FieldsData;
        }
    }
}
