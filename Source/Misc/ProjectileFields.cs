using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CombatExtended;
using UnityEngine;
using Verse;

namespace VehicleCeArmorManualPatcher.Misc
{
    /// <summary>
    /// 一个可编辑的弹丸数值字段。字段集不按 mod 分，而是按弹丸的属性类型分：
    /// - CE 弹丸（ProjectilePropertiesCE）：armorPenetrationSharp / armorPenetrationBlunt ...
    /// - 原版弹丸（ProjectileProperties 子类，如 LIK 的 Bullet_Knight）：armorPenetrationBase ...
    /// </summary>
    internal sealed class ProjectileField
    {
        public readonly string Name;
        public readonly FieldInfo Field;

        public ProjectileField(string name, FieldInfo field)
        {
            Name = name;
            Field = field;
        }

        public float Get(ProjectileProperties props)
        {
            if (props == null || Field == null)
            {
                return 0f;
            }
            return Convert.ToSingle(Field.GetValue(props));
        }

        public void Set(ProjectileProperties props, float value)
        {
            if (props == null || Field == null)
            {
                return;
            }

            object converted = Field.FieldType == typeof(int)
                ? (object)Mathf.RoundToInt(value)
                : Convert.ChangeType(value, Field.FieldType);

            Field.SetValue(props, converted);
        }

        public TaggedString Label
        {
            get
            {
                string key = "MP_Proj_" + Name;
                return key.CanTranslate() ? key.Translate() : Name;
            }
        }
    }

    internal static class ProjectileFields
    {
        private const BindingFlags FieldFlags = BindingFlags.Public | BindingFlags.Instance;

        // 原版弹丸：CE 只通过 DamageInfo.armorPenetrationInt 读取 armorPenetrationBase
        private static readonly string[] VanillaFieldNames =
        {
            "armorPenetrationBase",
            "damageAmountBase",
            "stoppingPower",
            "speed",
            "pelletCount",
            "spreadMult",
            "explosionRadius",
            "explosionDelay",
        };

        // CE 弹丸：穿深走自己的 sharp/blunt，原版的 armorPenetrationBase 在这里没有意义
        private static readonly string[] CEFieldNames =
        {
            "armorPenetrationSharp",
            "armorPenetrationBlunt",
            "damageAmountBase",
            "damageFalloff",
            "speed",
            "stoppingPower",
            "pelletCount",
            "spreadMult",
            "explosionRadius",
            "explosionDelay",
            "HP_penetration_ratio",
        };

        private static readonly Dictionary<Type, List<ProjectileField>> cache = new Dictionary<Type, List<ProjectileField>>();

        public static bool IsCEProjectile(ThingDef def)
        {
            return def?.projectile is ProjectilePropertiesCE;
        }

        /// <summary>按弹丸实际的属性类型返回可编辑字段（不存在的字段自动跳过）。</summary>
        public static List<ProjectileField> For(ThingDef def)
        {
            ProjectileProperties props = def?.projectile;
            if (props == null)
            {
                return new List<ProjectileField>();
            }

            Type propsType = props.GetType();
            if (cache.TryGetValue(propsType, out List<ProjectileField> cached))
            {
                return cached;
            }

            string[] names = props is ProjectilePropertiesCE ? CEFieldNames : VanillaFieldNames;
            List<ProjectileField> list = new List<ProjectileField>();

            foreach (string name in names)
            {
                FieldInfo field = propsType.GetField(name, FieldFlags);
                if (field == null)
                {
                    continue;
                }

                Type t = field.FieldType;
                if (t != typeof(float) && t != typeof(int))
                {
                    continue;
                }

                list.Add(new ProjectileField(name, field));
            }

            cache[propsType] = list;
            return list;
        }

        public static ProjectileField Find(ThingDef def, string name)
        {
            return For(def).FirstOrDefault(x => x.Name == name);
        }
    }
}
