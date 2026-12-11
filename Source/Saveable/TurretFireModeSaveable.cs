using System;
using System.Collections.Generic;
using System.Linq;
using Vehicles;
using Verse;

namespace VehicleCeArmorManualPatcher.Saveable
{
    /// <summary>
    /// 炮塔开火模式的「每次开火间隔」（<c>FireMode.ticksBetweenShots</c>，单位 tick）。
    /// 其他开火模式字段只读，导出时整表重写以保证不丢继承/别名。
    /// </summary>
    internal class TurretFireModeSaveable : SaveableBase<VehicleTurretDef>
    {
        private Dictionary<string, float> values = new Dictionary<string, float>();
        private Dictionary<string, float> originals = new Dictionary<string, float>();

        public TurretFireModeSaveable() { }

        public TurretFireModeSaveable(VehicleTurretDef def) : base(def) { }

        public IReadOnlyList<FireMode> Modes => def?.fireModes ?? (IReadOnlyList<FireMode>)Array.Empty<FireMode>();

        public bool HasChange => values != null && values.Any(kv => !Same(kv.Value, GetOriginal(int.Parse(kv.Key))));

        public float? GetOriginal(int index)
        {
            if (originals != null && originals.TryGetValue(Key(index), out float value))
            {
                return value;
            }
            return null;
        }

        public int CurrentOrOriginal(int index)
        {
            if (values != null && values.TryGetValue(Key(index), out float value))
            {
                return (int)value;
            }
            return (int)(GetOriginal(index) ?? 0f);
        }

        public void SetValue(int index, int ticksBetweenShots)
        {
            values ??= new Dictionary<string, float>();
            values[Key(index)] = ticksBetweenShots;
            ApplyOne(index);
        }

        public void RevertValue(int index)
        {
            if (values == null || !values.Remove(Key(index)))
            {
                return;
            }
            ApplyOne(index);
        }

        /// <summary>被改过的开火模式索引。</summary>
        public IEnumerable<int> ChangedIndexes()
        {
            if (values == null)
            {
                yield break;
            }

            foreach (KeyValuePair<string, float> pair in values)
            {
                if (!Same(pair.Value, GetOriginal(int.Parse(pair.Key))))
                {
                    yield return int.Parse(pair.Key);
                }
            }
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
                originals[Key(i)] = mode.ticksBetweenShots;
            }
        }

        protected override void Apply()
        {
            if (values == null)
            {
                return;
            }

            foreach (string key in values.Keys.ToList())
            {
                ApplyOne(int.Parse(key));
            }
        }

        private void ApplyOne(int index)
        {
            if (def?.fireModes == null || index < 0 || index >= def.fireModes.Count)
            {
                return;
            }

            FireMode mode = def.fireModes[index];
            if (mode != null)
            {
                mode.ticksBetweenShots = CurrentOrOriginal(index);
            }
        }

        public override void Reset()
        {
            if (def?.fireModes != null)
            {
                foreach (KeyValuePair<string, float> pair in originals ?? new Dictionary<string, float>())
                {
                    int index = int.Parse(pair.Key);
                    if (index >= 0 && index < def.fireModes.Count && def.fireModes[index] != null)
                    {
                        def.fireModes[index].ticksBetweenShots = (int)pair.Value;
                    }
                }
            }
            values?.Clear();
        }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref values, "fireModeIntervals", LookMode.Value, LookMode.Value);
            if (Scribe.mode == LoadSaveMode.LoadingVars && values == null)
            {
                values = new Dictionary<string, float>();
            }
        }

        protected override bool NullCheck()
        {
            return def == null;
        }

        private static string Key(int index) => index.ToString();

        private static bool Same(float a, float? b)
        {
            return b.HasValue && Math.Abs(a - b.Value) < 0.001f;
        }
    }
}
