using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Vehicles;
using Verse;

namespace VehicleCeArmorManualPatcher.Misc
{
    internal enum TurretValueKind
    {
        Float,
        Int,
        Bool,
    }

    /// <summary>
    /// 一个可编辑的炮塔标量字段（VehicleTurretDef 上的 float / int / bool）。
    /// </summary>
    internal sealed class TurretField
    {
        public readonly string Name;
        public readonly FieldInfo Field;
        public readonly TurretValueKind Kind;

        public TurretField(string name, FieldInfo field, TurretValueKind kind)
        {
            Name = name;
            Field = field;
            Kind = kind;
        }

        public float Get(object target)
        {
            if (target == null || Field == null)
            {
                return 0f;
            }

            object raw = Field.GetValue(target);
            if (raw is bool flag)
            {
                return flag ? 1f : 0f;
            }
            return Convert.ToSingle(raw);
        }

        public void Set(object target, float value)
        {
            if (target == null || Field == null)
            {
                return;
            }

            object converted;
            if (Kind == TurretValueKind.Bool)
            {
                converted = value >= 0.5f;
            }
            else if (Kind == TurretValueKind.Int)
            {
                converted = Mathf.RoundToInt(value);
            }
            else
            {
                converted = value;
            }

            Field.SetValue(target, converted);
        }

        public bool GetBool(object target) => Get(target) >= 0.5f;

        public TaggedString Label
        {
            get
            {
                string key = "MP_TurretField_" + Name;
                return key.CanTranslate() ? key.Translate() : Name;
            }
        }

        public static TurretValueKind KindOf(Type type)
        {
            if (type == typeof(bool))
            {
                return TurretValueKind.Bool;
            }
            if (type == typeof(int))
            {
                return TurretValueKind.Int;
            }
            return TurretValueKind.Float;
        }
    }

    internal static class TurretFields
    {
        // 只放数值/开关类，且 CE 不会在启动时覆写的字段。
        // 排除 chargePerAmmoCount（CE 按 ammoConsumedPerShot 覆写）与 ammunition（CE 重建过滤器）。
        private static readonly string[] FieldNames =
        {
            "maxRange",
            "minRange",
            "reloadTimer",
            "warmUpTimer",
            "magazineCapacity",
            "rotationSpeed",
            "rotationDelta",
            "autoSnapTargeting",
        };

        private static List<TurretField> fields;

        public static List<TurretField> All
        {
            get
            {
                if (fields != null)
                {
                    return fields;
                }

                var list = new List<TurretField>();
                foreach (string name in FieldNames)
                {
                    FieldInfo fieldInfo = typeof(VehicleTurretDef).GetField(name, BindingFlags.Public | BindingFlags.Instance);
                    if (fieldInfo == null)
                    {
                        continue;
                    }

                    Type type = fieldInfo.FieldType;
                    if (type != typeof(float) && type != typeof(int) && type != typeof(bool))
                    {
                        continue;
                    }

                    list.Add(new TurretField(name, fieldInfo, TurretField.KindOf(type)));
                }

                fields = list;
                return fields;
            }
        }

        public static TurretField Find(string name)
        {
            return All.FirstOrDefault(x => x.Name == name);
        }
    }

    /// <summary>
    /// VehicleTurretDef.cooldown（TurretCooldownProperties）的三个字段。
    /// </summary>
    internal static class CooldownFields
    {
        private static readonly string[] FieldNames = { "heatPerShot", "dissipationRate", "dissipationCapMultiplier" };

        private static List<TurretField> fields;

        public static List<TurretField> All
        {
            get
            {
                if (fields != null)
                {
                    return fields;
                }

                var list = new List<TurretField>();
                foreach (string name in FieldNames)
                {
                    FieldInfo fieldInfo = typeof(TurretCooldownProperties).GetField(name, BindingFlags.Public | BindingFlags.Instance);
                    if (fieldInfo?.FieldType == typeof(float))
                    {
                        list.Add(new TurretField(name, fieldInfo, TurretValueKind.Float));
                    }
                }

                fields = list;
                return fields;
            }
        }

        public static TurretCooldownProperties Ensure(VehicleTurretDef def)
        {
            if (def == null)
            {
                return null;
            }
            return def.cooldown ??= new TurretCooldownProperties();
        }
    }
}
