using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VehicleCeArmorManualPatcher.Misc;
using VehicleCeArmorManualPatcher.Patch;
using VehicleCeArmorManualPatcher.RenderRect;
using CombatExtended;
using Vehicles;
using Verse;

namespace VehicleCeArmorManualPatcher.Manager
{
    /// <summary>
    /// 炮塔 → 弹丸 管理器。
    /// patch 的粒度是「弹丸 def」（同一发弹被多个炮塔共用时只生成一个 patch），
    /// 炮塔列表只是进入弹丸的入口。解析规则完全来自 VF/CE 的代码，不写 mod 特判：
    /// 1. 有 CETurretDataDefModExtension.ammoSet → 该弹药集里每个 AmmoLink.projectile
    /// 2. 否则（或用资源装填）→ VehicleTurretDef.projectile
    /// </summary>
    internal class TurretManager : MP_DefManagerBase<ThingDef>
    {
        internal static TurretManager instance;
        internal static VehicleTurretDef curTurretDef;

        private readonly Rect_TurretList turretList = new Rect_TurretList();
        private readonly Rect_TurretInfo turretInfo = new Rect_TurretInfo();

        public TurretManager()
        {
            instance = this;
        }

        public static IEnumerable<VehicleTurretDef> AllTurrets =>
            DefDatabase<VehicleTurretDef>.AllDefsListForReading
                .Where(x => x != null && !string.IsNullOrEmpty(x.defName))
                .OrderBy(x => x.label ?? x.defName);

        protected override void NewPatch(ref PatchBase<ThingDef> patch, ThingDef def)
        {
            patch = new ProjectilePatch(def);
        }

        // ---------------------------------------------------------------- 解析

        public static CETurretDataDefModExtension CETurretData(VehicleTurretDef turret)
        {
            return turret?.GetModExtension<CETurretDataDefModExtension>();
        }

        public static AmmoSetDef ResolveAmmoSet(VehicleTurretDef turret)
        {
            CETurretDataDefModExtension ext = CETurretData(turret);
            if (ext == null)
            {
                return null;
            }

            if (ext._ammoSet is AmmoSetDef cached)
            {
                return cached;
            }

            if (!string.IsNullOrEmpty(ext.ammoSet))
            {
                return DefDatabase<AmmoSetDef>.GetNamedSilentFail(ext.ammoSet);
            }

            return null;
        }

        /// <summary>该炮塔实际可能打出的弹丸 def（去重）。</summary>
        public static List<ThingDef> ProjectilesOf(VehicleTurretDef turret)
        {
            var result = new List<ThingDef>();
            if (turret == null)
            {
                return result;
            }

            AmmoSetDef ammoSet = ResolveAmmoSet(turret);
            if (ammoSet?.ammoTypes != null)
            {
                foreach (AmmoLink link in ammoSet.ammoTypes)
                {
                    if (link?.projectile != null && !result.Contains(link.projectile))
                    {
                        result.Add(link.projectile);
                    }
                }
            }

            if (turret.projectile != null && !result.Contains(turret.projectile))
            {
                result.Add(turret.projectile);
            }

            return result;
        }

        /// <summary>使用该弹丸的所有炮塔（用于提示「改这发弹会影响谁」）。</summary>
        public static List<VehicleTurretDef> TurretsUsing(ThingDef projectile)
        {
            var result = new List<VehicleTurretDef>();
            if (projectile == null)
            {
                return result;
            }

            foreach (VehicleTurretDef turret in AllTurrets)
            {
                if (turret.projectile == projectile)
                {
                    result.Add(turret);
                    continue;
                }

                AmmoSetDef ammoSet = ResolveAmmoSet(turret);
                if (ammoSet?.ammoTypes != null && ammoSet.ammoTypes.Any(x => x?.projectile == projectile))
                {
                    result.Add(turret);
                }
            }

            return result;
        }

        /// <summary>装备该炮塔的载具（VehicleDef.comps 里的 CompProperties_VehicleTurrets）。</summary>
        public static List<VehicleDef> VehiclesUsing(VehicleTurretDef turret)
        {
            var result = new List<VehicleDef>();
            if (turret == null)
            {
                return result;
            }

            foreach (VehicleDef vehicle in DefDatabase<VehicleDef>.AllDefsListForReading)
            {
                if (vehicle?.comps == null)
                {
                    continue;
                }

                bool found = vehicle.comps
                    .OfType<CompProperties_VehicleTurrets>()
                    .Any(x => x?.turrets != null && x.turrets.Any(t => t?.def == turret));

                if (found)
                {
                    result.Add(vehicle);
                }
            }

            return result;
        }

        // ---------------------------------------------------------------- UI

        public override void DoWindowContents(Rect rect)
        {
            Rect leftRect = rect.LeftPart(0.3f);
            Rect rightRect = rect.RightPart(0.7f);
            leftRect.width -= 20f;

            try
            {
                turretList.DoWindowContents(leftRect);
            }
            catch (System.Exception e)
            {
                MP_Log.Error("Turret list error", e);
            }

            try
            {
                turretInfo.DoWindowContents(rightRect);
            }
            catch (System.Exception e)
            {
                MP_Log.Error("Turret info error", e);
            }
        }
    }
}
