using System;
using System.Collections.Generic;
using System.Linq;
using VehicleCeArmorManualPatcher.Misc;
using Verse;

namespace VehicleCeArmorManualPatcher.Saveable
{
    /// <summary>
    /// 单个弹丸 def 的数值编辑单元。
    /// 弹丸是被所有使用者共享的 def，所以这里改的是「这一发弹」，不是「某个炮塔」。
    /// 字段族由弹丸属性类型决定（见 <see cref="ProjectileFields"/>）。
    /// </summary>
    internal class ProjectileFieldsSaveable : SaveableBase<ThingDef>
    {
        private const float Epsilon = 0.0001f;

        private Dictionary<string, float> values = new Dictionary<string, float>();
        private Dictionary<string, float> originals = new Dictionary<string, float>();

        private List<ProjectileField> fields = new List<ProjectileField>();

        public ProjectileFieldsSaveable() { }

        public ProjectileFieldsSaveable(ThingDef def) : base(def) { }

        public IReadOnlyList<ProjectileField> Fields => fields ?? new List<ProjectileField>();

        public bool IsCE => ProjectileFields.IsCEProjectile(def);

        public bool HasChange => values != null && values.Any(kv => !Same(kv.Value, GetOriginal(kv.Key)));

        public float? GetValue(string fieldName)
        {
            if (values != null && values.TryGetValue(fieldName, out float value))
            {
                return value;
            }
            return null;
        }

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
            return GetValue(fieldName) ?? GetOriginal(fieldName) ?? 0f;
        }

        public bool IsModified(string fieldName)
        {
            return values != null && values.ContainsKey(fieldName);
        }

        public void SetValue(string fieldName, float value)
        {
            values ??= new Dictionary<string, float>();
            values[fieldName] = value;
            ApplyOne(fieldName, value);
        }

        /// <summary>把单个字段恢复为 def 当前加载值。</summary>
        public void RevertValue(string fieldName)
        {
            if (values == null || !values.Remove(fieldName))
            {
                return;
            }
            if (originals != null && originals.TryGetValue(fieldName, out float original))
            {
                ApplyOne(fieldName, original);
            }
        }

        /// <summary>导出用：只输出与原始值不同的字段。</summary>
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
            fields = ProjectileFields.For(def);

            foreach (ProjectileField field in fields)
            {
                originals[field.Name] = field.Get(def.projectile);
            }
        }

        protected override void Apply()
        {
            if (values == null)
            {
                return;
            }

            foreach (KeyValuePair<string, float> pair in values.ToList())
            {
                ApplyOne(pair.Key, pair.Value);
            }
        }

        private void ApplyOne(string fieldName, float value)
        {
            ProjectileFields.Find(def, fieldName)?.Set(def?.projectile, value);
        }

        public override void Reset()
        {
            if (originals != null)
            {
                foreach (KeyValuePair<string, float> pair in originals)
                {
                    ApplyOne(pair.Key, pair.Value);
                }
            }

            values?.Clear();
        }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref values, "values", LookMode.Value, LookMode.Value);
            if (Scribe.mode == LoadSaveMode.LoadingVars && values == null)
            {
                values = new Dictionary<string, float>();
            }
        }

        protected override bool NullCheck()
        {
            return def?.projectile == null;
        }

        private static bool Same(float a, float? b)
        {
            return b.HasValue && Math.Abs(a - b.Value) < Epsilon;
        }
    }
}
