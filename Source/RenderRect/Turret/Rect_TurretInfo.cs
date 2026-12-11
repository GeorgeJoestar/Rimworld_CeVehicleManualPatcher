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
    /// 1. 炮塔自身参数（射程 / 装填 / 预热）
    /// 2. 开火模式（每次开火间隔，其他字段只读展示）
    /// 3. 该炮塔使用的投射物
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

                listing.FieldLineOnChange(
                    localField.Label,
                    ref current,
                    value => EnsureScalars().SetValue(localField.Name, value),
                    tooltip: TipFor("MP_TurretFieldTip_" + localField.Name),
                    indent: 20f,
                    min: 0f,
                    max: 100000f);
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

            TurretFireModeSaveable saveable = GetFireModes();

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
                               "MP_FireModeSummary".Translate(mode.shotsPerBurst.ToString(), mode.ticksBetweenBursts.ToString(), mode.RoundsPerMinute);

                listing.CollapseField(
                    inner => DrawFireModeRows(inner, mode, index),
                    title,
                    sectionKey,
                    indent: 20f);
            }
        }

        private void DrawFireModeRows(Listing_Standard listing, FireMode mode, int index)
        {
            TurretFireModeSaveable saveable = GetFireModes();
            int current = saveable?.CurrentOrOriginal(index) ?? mode.ticksBetweenShots;

            listing.FieldLineOnChange(
                "MP_FireModeInterval".Translate(),
                ref current,
                value => EnsureFireModes().SetValue(index, value),
                tooltip: TipFor("MP_FireModeTip_ticksBetweenShots"),
                indent: 20f,
                min: 1f,
                max: 9999f);

            Text.Font = GameFont.Tiny;
            listing.LabelLine("MP_FireModeSummary".Translate(mode.shotsPerBurst.ToString(), mode.ticksBetweenBursts.ToString(), mode.RoundsPerMinute), indent: 20f);
            Text.Font = GameFont.Small;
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
