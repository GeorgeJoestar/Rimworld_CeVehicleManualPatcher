using System;
using System.Collections.Generic;
using System.Linq;
using VehicleCeArmorManualPatcher.Misc;
using Vehicles;
using Verse;
using FireMode = Vehicles.FireMode;

namespace VehicleCeArmorManualPatcher.Saveable
{
    /// <summary>
    /// 开火模式子字段的编辑与快照。
    /// 存储键格式：<c>{模式下标}/{字段键}</c>，IntRange 字段拆成 <c>.min</c> / <c>.max</c>。
    /// </summary>
    internal class TurretFireModeSaveable : SaveableBase<VehicleTurretDef>
    {
        private Dictionary<string, float> values = new Dictionary<string, float>();
        private Dictionary<string, float> originals = new Dictionary<string, float>();

        public TurretFireModeSaveable() { }

        public TurretFireModeSaveable(VehicleTurretDef def) : base(def) { }

        public IReadOnlyList<FireMode> Modes => def?.fireModes;

        public bool HasChange => values != null && values.Any(kv => !Same(kv.Value, GetOriginalKey(kv.Key)));

        public int ModeCount => def?.fireModes?.Count ?? 0;

        public float? GetOriginal(int index, string fieldKey)
        {
            if (originals != null && originals.TryGetValue(Key(index, fieldKey), out float value))
            {
                return value;
            }
            return null;
        }

        public float CurrentOrOriginal(int index, string fieldKey)
        {
            if (values != null && values.TryGetValue(Key(index, fieldKey), out float value))
            {
                return value;
            }
            return GetOriginal(index, fieldKey) ?? 0f;
        }

        public void SetValue(int index, string fieldKey, float value)
        {
            values ??= new Dictionary<string, float>();
            values[Key(index, fieldKey)] = value;
            ApplyOne(index, fieldKey);
        }

        public void RevertValue(int index, string fieldKey)
        {
            if (values == null || !values.Remove(Key(index, fieldKey)))
            {
                return;
            }
            ApplyOne(index, fieldKey);
        }

        /// <summary>导出用：只输出有实际差异的字段（含模式下标）。</summary>
        public IEnumerable<(int Index, string FieldKey, float Value)> ChangedValues()
        {
            if (values == null)
            {
                yield break;
            }

            foreach (KeyValuePair<string, float> pair in values)
            {
                if (Same(pair.Value, GetOriginalKey(pair.Key)))
                {
                    continue;
                }

                int split = pair.Key.IndexOf('/');
                if (split <= 0)
                {
                    continue;
                }

                if (int.TryParse(pair.Key.Substring(0, split), out int index))
                {
                    yield return (index, pair.Key.Substring(split + 1), pair.Value);
                }
            }
        }

        /// <summary>把某个模式的所有字段恢复为原值。</summary>
        public void RevertIndex(int index)
        {
            if (values == null || index < 0)
            {
                return;
            }

            foreach (string fieldKey in FireModeFields.All.Select(FireModeField.Key).ToList())
            {
                values.Remove(Key(index, fieldKey));
                ApplyOne(index, fieldKey);
            }
        }

        /// <summary>被改过的模式下标（去重）。</summary>
        public IEnumerable<int> ChangedIndexes()
        {
            return ChangedValues().Select(x => x.Index).Distinct();
        }

        protected override void InitOriginalData()
        {
            originals = new Dictionary<string, float>();
            if (def?.fireModes == null)
            {
                return;
            }

            for (int i = 0; i < def.fireModes.Count; i++)
            {
                FireMode mode = def.fireModes[i];
                if (mode == null)
                {
                    continue;
                }

                foreach (FireModeField field in FireModeFields.All)
                {
                    originals[Key(i, FireModeField.Key(field))] = field.Get(mode);
                }
            }
        }

        protected override void Apply()
        {
            if (values == null || def?.fireModes == null)
            {
                return;
            }

            foreach (string key in values.Keys.ToList())
            {
                int split = key.IndexOf('/');
                if (split <= 0 || !int.TryParse(key.Substring(0, split), out int index))
                {
                    continue;
                }
                ApplyOne(index, key.Substring(split + 1));
            }
        }

        private void ApplyOne(int index, string fieldKey)
        {
            if (def?.fireModes == null || index < 0 || index >= def.fireModes.Count)
            {
                return;
            }

            FireMode mode = def.fireModes[index];
            FireModeField field = FireModeFields.Find(fieldKey);
            if (mode == null || field == null)
            {
                return;
            }

            field.Set(mode, CurrentOrOriginal(index, fieldKey));
        }

        public override void Reset()
        {
            if (originals != null && def?.fireModes != null)
            {
                foreach (KeyValuePair<string, float> pair in originals)
                {
                    int split = pair.Key.IndexOf('/');
                    if (split <= 0 || !int.TryParse(pair.Key.Substring(0, split), out int index))
                    {
                        continue;
                    }
                    if (index < 0 || index >= def.fireModes.Count || def.fireModes[index] == null)
                    {
                        continue;
                    }

                    FireModeFields.Find(pair.Key.Substring(split + 1))?.Set(def.fireModes[index], pair.Value);
                }
            }
            values?.Clear();
        }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref values, "fireModeValues", LookMode.Value, LookMode.Value);
            if (Scribe.mode == LoadSaveMode.LoadingVars && values == null)
            {
                values = new Dictionary<string, float>();
            }
        }

        protected override bool NullCheck()
        {
            return def?.fireModes == null;
        }

        private static string Key(int index, string fieldKey) => index + "/" + fieldKey;

        private float? GetOriginalKey(string key)
        {
            if (originals != null && originals.TryGetValue(key, out float value))
            {
                return value;
            }
            return null;
        }

        private static bool Same(float a, float? b)
        {
            return b.HasValue && Math.Abs(a - b.Value) < 0.001f;
        }
    }
}
