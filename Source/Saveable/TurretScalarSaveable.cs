using System;
using System.Collections.Generic;
using System.Linq;
using VehicleCeArmorManualPatcher.Misc;
using Vehicles;
using Verse;

namespace VehicleCeArmorManualPatcher.Saveable
{
    /// <summary>
    /// 炮塔标量字段（射程 / 装填 / 预热）的编辑与快照。
    /// </summary>
    internal class TurretScalarSaveable : SaveableBase<VehicleTurretDef>
    {
        private const float Epsilon = 0.0001f;

        private Dictionary<string, float> values = new Dictionary<string, float>();
        private Dictionary<string, float> originals = new Dictionary<string, float>();

        public TurretScalarSaveable() { }

        public TurretScalarSaveable(VehicleTurretDef def) : base(def) { }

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
            return GetOriginal(fieldName) ?? 0f;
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
            foreach (TurretField field in TurretFields.All)
            {
                originals[field.Name] = field.Get(def);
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
            float value = CurrentOrOriginal(fieldName);
            TurretFields.Find(fieldName)?.Set(def, value);
        }

        public override void Reset()
        {
            if (originals != null)
            {
                foreach (KeyValuePair<string, float> pair in originals)
                {
                    TurretFields.Find(pair.Key)?.Set(def, pair.Value);
                }
            }
            values?.Clear();
        }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref values, "turretValues", LookMode.Value, LookMode.Value);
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
