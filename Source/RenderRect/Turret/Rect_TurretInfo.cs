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

namespace VehicleCeArmorManualPatcher.RenderRect
{
    /// <summary>
    /// 炮塔详情：显示该炮塔的取弹路径，然后按「弹丸 def」列出可编辑的数值。
    /// 编辑对象是弹丸本身（共享 def），因此会提示有多少炮塔共用这个弹丸。
    /// </summary>
    internal class Rect_TurretInfo : RenderRectBase
    {
        private Vector2 scrollPosition = Vector2.zero;
        private float scrollViewHeight = 0f;

        private TurretManager manager => TurretManager.instance;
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
                    DrawProjectiles(innerListing);
                });

            listing.ControlPannel(manager);

            listing.End();
        }

        private void DrawHead(Listing_Standard listing)
        {
            Rect rect = listing.GetRect(30f);

            bool modified = TurretManager.ProjectilesOf(curTurret).Any(manager.HasPatch);
            Rect signRect = rect.LeftPartPixels(3f);
            if (modified)
            {
                Widgets.DrawBoxSolid(signRect, MP_Color.SignGreen);
            }

            Text.Font = GameFont.Medium;
            Widgets.Label(rect.RightPartPixels(rect.width - 10f), curTurret.label ?? curTurret.defName);
            Text.Font = GameFont.Small;

            Rect resetRect = rect.RightPartPixels(rect.height);
            if (Widgets.ButtonImage(resetRect, TexButton.Delete))
            {
                foreach (ThingDef projectile in TurretManager.ProjectilesOf(curTurret))
                {
                    manager.Reset(projectile);
                }
                return;
            }
            TooltipHandler.TipRegion(resetRect, "MP_Reset".Translate());

            listing.Gap(listing.verticalSpacing);

            Text.Font = GameFont.Tiny;
            listing.Label(curTurret.defName);
            Text.Font = GameFont.Small;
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
            Text.Font = GameFont.Tiny;
            listing.Label("MP_ProjectileNote".Translate());
            Text.Font = GameFont.Small;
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
                    tooltip: TipFor(localField.Name),
                    indent: 20f,
                    min: 0f,
                    max: 1000000f);
            }

            listing.ButtonTextLine("", "MP_Reset".Translate(), () =>
            {
                manager.Reset(projectile);
            }, indent: 20f);
        }

        private static string TipFor(string fieldName)
        {
            string key = "MP_ProjTip_" + fieldName;
            return key.CanTranslate() ? key.Translate() : null;
        }

        private ProjectileFieldsSaveable GetFields(ThingDef projectile)        {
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
