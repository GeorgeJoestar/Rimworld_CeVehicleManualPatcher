using System;
using System.Collections.Generic;
using System.Linq;
using VehicleCeArmorManualPatcher.Misc;
using Vehicles;
using Verse;

namespace VehicleCeArmorManualPatcher.Saveable
{
    /// <summary>
    /// 炮塔过热（cooldown）三字段的编辑与快照。
    /// 原 def 没有 cooldown 时，编辑会先在活 Def 上创建对象，导出时整节点 Conditional 写入。
    /// </summary>
    internal class TurretCooldownSaveable : SaveableBase<VehicleTurretDef>
    {
        private const float Epsilon = 0.0001f;

        private Dictionary<string, float> values = new Dictionary<string, float>();
        private Dictionary<string, float> originals = new Dictionary<string, float>();

        private bool originalHadCooldown;

        public TurretCooldownSaveable() { }

        public TurretCooldownSaveable(VehicleTurretDef def) : base(def) { }

        public bool OriginalHadCooldown => originalHadCooldown;

        public bool HasChange => values != null && values.Any(kv => !Same(kv.Value, GetOriginal(kv.Key)));

        public float? GetOriginal(string fieldName)
        {
            if (originals != null && originals.TryGetValue(fieldName, out float value))
            {
                return value;
            }
            return null;
        }

        public float CurrentOrOriginal(string fieldName)
        {
            if (values != null && values.TryGetValue(fieldName, out float value))
            {
                return value;
            }
            if (GetOriginal(fieldName).HasValue)
            {
                return GetOriginal(fieldName).Value;
            }

            // 原 def 没有 cooldown：以 VF 类的默认值为起点，避免 UI 显示 0 造成误解
            TurretField field = CooldownFields.All.FirstOrDefault(x => x.Name == fieldName);
            return field?.Get(new TurretCooldownProperties()) ?? 0f;
        }

        public void SetValue(string fieldName, float value)
        {
            values ??= new Dictionary<string, float>();
            values[fieldName] = value;
            ApplyOne(fieldName);
        }

        public void RevertValue(string fieldName)
        {
            if (values == null || !values.Remove(fieldName))
            {
                return;
            }
            ApplyOne(fieldName);
        }

        public IEnumerable<KeyValuePair<string, float>> ChangedValues()
        {
            if (values == null)
            {
                yield break;
            }

            foreach (KeyValuePair<string, float> pair in values)
            {
                if (!Same(pair.Value, GetOriginal(pair.Key)))
                {
                    yield return pair;
                }
            }
        }

        protected override void InitOriginalData()
        {
            originals = new Dictionary<string, float>();
            originalHadCooldown = def?.cooldown != null;

            if (!originalHadCooldown)
            {
                return;
            }

            foreach (TurretField field in CooldownFields.All)
            {
                originals[field.Name] = field.Get(def.cooldown);
            }
        }

        protected override void Apply()
        {
            if (values == null)
            {
                return;
            }

            foreach (string name in values.Keys.ToList())
            {
                ApplyOne(name);
            }
        }

        private void ApplyOne(string fieldName)
        {
            TurretCooldownProperties props = CooldownFields.Ensure(def);
            if (props == null)
            {
                return;
            }

            CooldownFields.All.FirstOrDefault(x => x.Name == fieldName)?.Set(props, CurrentOrOriginal(fieldName));
        }

        public override void Reset()
        {
            if (!originalHadCooldown)
            {
                if (def != null)
                {
                    def.cooldown = null;
                }
            }
            else if (def?.cooldown != null && originals != null)
            {
                foreach (KeyValuePair<string, float> pair in originals)
                {
                    CooldownFields.All.FirstOrDefault(x => x.Name == pair.Key)?.Set(def.cooldown, pair.Value);
                }
            }

            values?.Clear();
        }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref values, "cooldownValues", LookMode.Value, LookMode.Value);
            if (Scribe.mode == LoadSaveMode.LoadingVars && values == null)
            {
                values = new Dictionary<string, float>();
            }
        }

        protected override bool NullCheck()
        {
            return def == null;
        }

        private static bool Same(float a, float? b)
        {
            return b.HasValue && Math.Abs(a - b.Value) < Epsilon;
        }
    }
}
