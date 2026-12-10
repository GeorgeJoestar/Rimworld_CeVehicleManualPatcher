using System;
using System.Collections.Generic;
using RimWorld;
using VehicleCeArmorManualPatcher.Misc;
using Verse;

namespace VehicleCeArmorManualPatcher.Saveable
{
    /// <summary>
    /// 通用的「一组 StatModifier」持久化单元。
    /// 通过 getter/setter 委托工作，因此同一套逻辑可服务：
    /// ThingDef.statBases、VehicleDef.statBases、VehicleDef.equippedStatOffsets 等。
    /// </summary>
    internal class StatListSaveable<T> : SaveableBase<T> where T : Def
    {
        private Func<T, List<StatModifier>> getter;
        private Action<T, List<StatModifier>> setter;

        private Dictionary<string, float> modifierDic = new Dictionary<string, float>();
        private List<StatModifier> originalData = new List<StatModifier>();

        public List<StatModifier> OriginalStats => originalData;

        public StatListSaveable() { }

        public StatListSaveable(T def, Func<T, List<StatModifier>> getter, Action<T, List<StatModifier>> setter)
        {
            AttachCore(def, getter, setter);
            if (!NullCheck())
            {
                InitOriginalData();
            }
        }

        /// <summary>
        /// 读档后 Saveable 由 Scribe 反序列化创建，委托字段为空，
        /// 需要由所属 Patch 在 PostLoadInit 阶段重新挂接并应用。
        /// </summary>
        public void Attach(T def, Func<T, List<StatModifier>> getter, Action<T, List<StatModifier>> setter)
        {
            AttachCore(def, getter, setter);
            if (NullCheck())
            {
                return;
            }

            InitOriginalData();
            Apply();
        }

        private void AttachCore(T def, Func<T, List<StatModifier>> getter, Action<T, List<StatModifier>> setter)
        {
            this.def = def;
            this.getter = getter;
            this.setter = setter;
        }

        protected override bool NullCheck()
        {
            return def == null || getter == null || setter == null || getter(def) == null;
        }

        public override void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving && def != null && getter != null)
            {
                modifierDic.Clear();
                List<StatModifier> stats = getter(def);
                if (stats != null)
                {
                    foreach (StatModifier statModifier in stats)
                    {
                        if (statModifier?.stat != null)
                        {
                            modifierDic[statModifier.stat.defName] = statModifier.value;
                        }
                    }
                }
            }

            Scribe_Collections.Look(ref modifierDic, "stats", LookMode.Value, LookMode.Value);
            if (Scribe.mode == LoadSaveMode.LoadingVars && modifierDic == null)
            {
                modifierDic = new Dictionary<string, float>();
            }
        }

        public override void Reset()
        {
            if (def == null || setter == null)
            {
                return;
            }

            setter(def, CopyUtility.CopyStats(originalData));
            InitOriginalData();
        }

        protected override void Apply()
        {
            if (def == null || setter == null)
            {
                return;
            }

            var stats = new List<StatModifier>();
            foreach (KeyValuePair<string, float> item in modifierDic)
            {
                StatDef stat = DefDatabase<StatDef>.GetNamed(item.Key, false);
                if (stat == null)
                {
                    MP_Log.Warning($"StatDef {item.Key} not found, skipped on {def.defName}");
                    continue;
                }
                stats.Add(new StatModifier { stat = stat, value = item.Value });
            }

            setter(def, stats);
        }

        protected override void InitOriginalData()
        {
            if (NullCheck())
            {
                return;
            }
            originalData = CopyUtility.CopyStats(getter(def)) ?? new List<StatModifier>();
        }
    }
}
