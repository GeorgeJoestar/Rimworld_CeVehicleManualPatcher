using System.Collections.Generic;
using System.Linq;
using RimWorld;
using VehicleCeArmorManualPatcher.Misc;
using Vehicles;
using Verse;

namespace VehicleCeArmorManualPatcher.Saveable
{
    /// <summary>
    /// 载具单个部件的持久化单元：结构值（health）与部件级 armor。
    ///
    /// 支持范围（D1a）：
    /// - 只操作 def 里已存在的 components[].key，不新增/删除部件本体；
    /// - 每个部件的 armor 条目可增、删、改；health 可改；
    /// - 部件 armor 一旦存在即覆盖整车 statBases（VF 语义）。
    ///
    /// 存储扁平化为 "componentKey|statDefName" -> value，便于 Scribe 存取。
    /// </summary>
    internal class VehicleComponentSaveable : SaveableBase<VehicleDef>
    {
        private const char KeySeparator = '|';

        /// <summary>用户实际编辑过的部件 key（含全部 armor 条目被删空的情况）。</summary>
        private List<string> managedComponents = new List<string>();

        /// <summary>"componentKey|statDefName" -> value，仅保存用户确认的 armor 条目。</summary>
        private Dictionary<string, float> values = new Dictionary<string, float>();

        /// <summary>componentKey -> 用户设置的 health（结构值）。</summary>
        private Dictionary<string, int> healthValues = new Dictionary<string, int>();

        /// <summary>运行时快照：def 加载完成、我们 Apply 之前的部件数据。</summary>
        private readonly Dictionary<string, float> originalValues = new Dictionary<string, float>();
        private readonly HashSet<string> originalHasArmorBlock = new HashSet<string>();
        private readonly Dictionary<string, int> originalHealth = new Dictionary<string, int>();

        public VehicleComponentSaveable() { }

        public VehicleComponentSaveable(VehicleDef def)
        {
            this.def = def;
            if (NullCheck())
            {
                return;
            }
            InitOriginalData();
        }

        public IEnumerable<string> ManagedComponents => managedComponents;

        public IEnumerable<VehicleComponentProperties> Components =>
            def?.components ?? Enumerable.Empty<VehicleComponentProperties>();

        public static string MakeKey(string componentKey, string statDefName) =>
            $"{componentKey}{KeySeparator}{statDefName}";

        public bool IsManaged(string componentKey) => managedComponents.Contains(componentKey);

        public bool OriginalHasArmorBlock(string componentKey) => originalHasArmorBlock.Contains(componentKey);

        public float? GetValue(string componentKey, StatDef stat)
        {
            if (componentKey == null || stat == null)
            {
                return null;
            }
            return values.TryGetValue(MakeKey(componentKey, stat.defName), out float value) ? value : (float?)null;
        }

        public float? GetOriginalValue(string componentKey, StatDef stat)
        {
            if (componentKey == null || stat == null)
            {
                return null;
            }
            return originalValues.TryGetValue(MakeKey(componentKey, stat.defName), out float value) ? value : (float?)null;
        }

        public int? GetOriginalHealth(string componentKey)
        {
            if (componentKey == null)
            {
                return null;
            }
            return originalHealth.TryGetValue(componentKey, out int health) ? health : (int?)null;
        }

        public IEnumerable<string> StatNamesOf(string componentKey)
        {
            string prefix = componentKey + KeySeparator;
            foreach (string key in values.Keys)
            {
                if (key.StartsWith(prefix))
                {
                    yield return key.Substring(prefix.Length);
                }
            }
        }

        public IEnumerable<string> OriginalStatNamesOf(string componentKey)
        {
            string prefix = componentKey + KeySeparator;
            foreach (string key in originalValues.Keys)
            {
                if (key.StartsWith(prefix))
                {
                    yield return key.Substring(prefix.Length);
                }
            }
        }

        /// <summary>value 为 null 表示删除该 armor 条目。</summary>
        public void SetValue(string componentKey, StatDef stat, float? value)
        {
            if (def == null || componentKey == null || stat == null)
            {
                return;
            }

            EnsureSeeded(componentKey);

            string key = MakeKey(componentKey, stat.defName);
            if (value.HasValue)
            {
                values[key] = value.Value;
            }
            else
            {
                values.Remove(key);
            }

            ApplyComponent(componentKey);
        }

        /// <summary>value 为 null 表示恢复原始结构值。</summary>
        public void SetHealthValue(string componentKey, int? value)
        {
            if (def == null || componentKey == null)
            {
                return;
            }

            EnsureSeeded(componentKey);

            if (value.HasValue)
            {
                healthValues[componentKey] = value.Value;
            }
            else
            {
                healthValues.Remove(componentKey);
            }

            ApplyComponent(componentKey);
        }

        /// <summary>
        /// 首次编辑某部件时，把该部件当前（原始）的全部 armor 条目纳入 values，
        /// 否则 ApplyComponent 会用空集重建，导致同部件的其他 stat 被清空。
        /// </summary>
        private void EnsureSeeded(string componentKey)
        {
            if (managedComponents.Contains(componentKey))
            {
                return;
            }

            VehicleComponentProperties props = FindProps(componentKey);
            if (props?.armor != null)
            {
                foreach (StatModifier modifier in props.armor)
                {
                    if (modifier?.stat == null)
                    {
                        continue;
                    }

                    string key = MakeKey(componentKey, modifier.stat.defName);
                    if (!values.ContainsKey(key))
                    {
                        values[key] = modifier.value;
                    }
                }
            }

            MarkManaged(componentKey);
        }

        /// <summary>把部件恢复为 def 原始状态（含「原本没有 armor 块」）。</summary>
        public void ResetComponent(string componentKey)
        {
            if (def == null || componentKey == null)
            {
                return;
            }

            VehicleComponentProperties props = FindProps(componentKey);
            if (props == null)
            {
                return;
            }

            MarkManaged(componentKey);

            string prefix = componentKey + KeySeparator;
            foreach (string key in values.Keys.Where(k => k.StartsWith(prefix)).ToList())
            {
                values.Remove(key);
            }

            foreach (string statName in OriginalStatNamesOf(componentKey))
            {
                values[componentKey + KeySeparator + statName] = originalValues[componentKey + KeySeparator + statName];
            }

            healthValues.Remove(componentKey);

            ApplyComponent(componentKey);
        }

        private void MarkManaged(string componentKey)
        {
            if (!managedComponents.Contains(componentKey))
            {
                managedComponents.Add(componentKey);
            }
        }

        private VehicleComponentProperties FindProps(string componentKey)
        {
            if (def?.components == null)
            {
                return null;
            }
            return def.components.FirstOrDefault(p => p != null && p.key == componentKey);
        }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref managedComponents, "managedComponents", LookMode.Value);
            Scribe_Collections.Look(ref values, "armorValues", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref healthValues, "healthValues", LookMode.Value, LookMode.Value);

            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                managedComponents ??= new List<string>();
                values ??= new Dictionary<string, float>();
                healthValues ??= new Dictionary<string, int>();
            }
        }

        public override void Reset()
        {
            if (NullCheck())
            {
                return;
            }

            foreach (string componentKey in managedComponents.ToList())
            {
                VehicleComponentProperties props = FindProps(componentKey);
                if (props == null)
                {
                    continue;
                }

                props.armor = BuildArmorList(componentKey, originalValues, originalHasArmorBlock.Contains(componentKey));

                if (originalHealth.TryGetValue(componentKey, out int health))
                {
                    props.health = health;
                }
            }

            managedComponents.Clear();
            values.Clear();
            healthValues.Clear();
            InitOriginalData();
        }

        protected override void Apply()
        {
            if (NullCheck())
            {
                return;
            }

            foreach (string componentKey in managedComponents)
            {
                VehicleComponentProperties props = FindProps(componentKey);
                if (props == null)
                {
                    MP_Log.Warning($"Vehicle component '{componentKey}' not found on {def.defName}, skipped");
                    continue;
                }

                bool hasEntries = StatNamesOf(componentKey).Any();
                props.armor = BuildArmorList(componentKey, values, hasEntries);

                if (healthValues.TryGetValue(componentKey, out int health))
                {
                    props.health = health;
                }
            }
        }

        private void ApplyComponent(string componentKey)
        {
            VehicleComponentProperties props = FindProps(componentKey);
            if (props == null)
            {
                return;
            }

            bool hasEntries = StatNamesOf(componentKey).Any();
            props.armor = BuildArmorList(componentKey, values, hasEntries);

            if (healthValues.TryGetValue(componentKey, out int health))
            {
                props.health = health;
            }
            else if (originalHealth.TryGetValue(componentKey, out int original))
            {
                props.health = original;
            }
        }

        private List<StatModifier> BuildArmorList(string componentKey, Dictionary<string, float> source, bool createEmpty)
        {
            string prefix = componentKey + KeySeparator;
            var list = new List<StatModifier>();

            foreach (KeyValuePair<string, float> item in source)
            {
                if (!item.Key.StartsWith(prefix))
                {
                    continue;
                }

                string statName = item.Key.Substring(prefix.Length);
                StatDef stat = DefDatabase<StatDef>.GetNamed(statName, false);
                if (stat == null)
                {
                    MP_Log.Warning($"StatDef {statName} not found, skipped on {def.defName}/{componentKey}");
                    continue;
                }
                list.Add(new StatModifier { stat = stat, value = item.Value });
            }

            if (list.Count == 0 && !createEmpty)
            {
                return null;
            }
            return list;
        }

        protected override void InitOriginalData()
        {
            originalValues.Clear();
            originalHasArmorBlock.Clear();
            originalHealth.Clear();

            if (def?.components == null)
            {
                return;
            }

            foreach (VehicleComponentProperties props in def.components)
            {
                if (props?.key == null)
                {
                    continue;
                }

                originalHealth[props.key] = props.health;

                if (props.armor == null)
                {
                    continue;
                }

                originalHasArmorBlock.Add(props.key);
                foreach (StatModifier modifier in props.armor)
                {
                    if (modifier?.stat == null)
                    {
                        continue;
                    }
                    originalValues[MakeKey(props.key, modifier.stat.defName)] = modifier.value;
                }
            }
        }
    }
}
