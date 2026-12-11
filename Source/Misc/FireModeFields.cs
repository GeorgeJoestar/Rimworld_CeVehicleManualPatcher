using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Vehicles;
using Verse;
using FireMode = Vehicles.FireMode;

namespace VehicleCeArmorManualPatcher.Misc
{
    /// <summary>
    /// FireMode 上的一个可编辑字段。
    /// IntRange 拆成 min / max 两个可编辑值（导出时合并成 "1" 或 "1~3"）。
    /// </summary>
    internal sealed class FireModeField
    {
        public const string RangeMinSuffix = ".min";
        public const string RangeMaxSuffix = ".max";

        public readonly string Name;
        public readonly FieldInfo Field;
        public readonly TurretValueKind Kind;
        public readonly bool IsRange;
        public readonly bool IsRangeMax;

        public FireModeField(string name, FieldInfo field, TurretValueKind kind, bool isRange = false, bool isRangeMax = false)
        {
            Name = name;
            Field = field;
            Kind = kind;
            IsRange = isRange;
            IsRangeMax = isRangeMax;
        }

        public float Get(FireMode mode)
        {
            if (mode == null || Field == null)
            {
                return 0f;
            }

            object raw = Field.GetValue(mode);
            if (IsRange)
            {
                if (!(raw is IntRange range))
                {
                    return 0f;
                }
                return IsRangeMax ? range.max : range.min;
            }
            if (raw is bool flag)
            {
                return flag ? 1f : 0f;
            }
            return Convert.ToSingle(raw);
        }

        public void Set(FireMode mode, float value)
        {
            if (mode == null || Field == null)
            {
                return;
            }

            if (IsRange)
            {
                IntRange current = Field.GetValue(mode) is IntRange range ? range : new IntRange(0, 0);
                int number = Mathf.RoundToInt(value);
                IntRange updated = IsRangeMax
                    ? new IntRange(current.min, number)
                    : new IntRange(number, current.max);
                Field.SetValue(mode, updated);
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
            Field.SetValue(mode, converted);
        }

        public TaggedString Label
        {
            get
            {
                string key = "MP_FireMode_" + Name + (IsRange ? (IsRangeMax ? "_max" : "_min") : "");
                return key.CanTranslate() ? key.Translate() : Name;
            }
        }

        public static string Key(FireModeField field)
        {
            return field.IsRange ? field.Name + (field.IsRangeMax ? RangeMaxSuffix : RangeMinSuffix) : field.Name;
        }
    }

    internal static class FireModeFields
    {
        // 顺序即 UI 顺序。label / texPath 单独只读展示，不放进这份可编辑清单。
        private static readonly string[] FieldNames =
        {
            "ticksBetweenShots",
            "shotsPerBurst",
            "ticksBetweenBursts",
            "burstsTillWarmup",
            "forcedMissRadius",
            "canMiss",
            "applyShooterAccuracy",
            "accuracyTouch",
            "accuracyShort",
            "accuracyMedium",
            "accuracyLong",
        };

        // CE 弹道路径下不生效的字段（只用于 UI 标注）
        public static readonly string[] CEIgnoredFields = { "canMiss", "applyShooterAccuracy", "accuracyTouch", "accuracyShort", "accuracyMedium", "accuracyLong" };

        private static List<FireModeField> fields;

        public static List<FireModeField> All
        {
            get
            {
                if (fields != null)
                {
                    return fields;
                }

                var list = new List<FireModeField>();
                foreach (string name in FieldNames)
                {
                    FieldInfo info = typeof(FireMode).GetField(name, BindingFlags.Public | BindingFlags.Instance);
                    if (info == null)
                    {
                        continue;
                    }

                    if (info.FieldType == typeof(IntRange))
                    {
                        list.Add(new FireModeField(name, info, TurretValueKind.Int, isRange: true, isRangeMax: false));
                        list.Add(new FireModeField(name, info, TurretValueKind.Int, isRange: true, isRangeMax: true));
                        continue;
                    }

                    Type type = info.FieldType;
                    if (type != typeof(float) && type != typeof(int) && type != typeof(bool))
                    {
                        continue;
                    }

                    list.Add(new FireModeField(name, info, TurretField.KindOf(type)));
                }

                fields = list;
                return fields;
            }
        }

        public static FireModeField Find(string key)
        {
            return All.FirstOrDefault(x => FireModeField.Key(x) == key);
        }

        public static bool IsCEIgnored(string key)
        {
            return CEIgnoredFields.Any(x => key == x || key.StartsWith(x + ".", StringComparison.Ordinal));
        }

        public static string StripRangeSuffix(string fieldKey)
        {
            if (fieldKey == null)
            {
                return string.Empty;
            }
            if (fieldKey.EndsWith(FireModeField.RangeMinSuffix, StringComparison.Ordinal))
            {
                return fieldKey.Substring(0, fieldKey.Length - FireModeField.RangeMinSuffix.Length);
            }
            if (fieldKey.EndsWith(FireModeField.RangeMaxSuffix, StringComparison.Ordinal))
            {
                return fieldKey.Substring(0, fieldKey.Length - FireModeField.RangeMaxSuffix.Length);
            }
            return fieldKey;
        }

        /// <summary>导出到 XML 的节点名（IntRange 的 .min/.max 合并成同一个节点）。</summary>
        public static string XmlName(string fieldKey) => StripRangeSuffix(fieldKey);

        /// <summary>导出到 XML 的文本值（bool → true/false，IntRange → 1 或 1~3）。</summary>
        public static string XmlValue(string fieldKey, FireMode mode)
        {
            if (mode == null)
            {
                return "0";
            }

            string baseName = StripRangeSuffix(fieldKey);
            FireModeField scalar = All.FirstOrDefault(x => x.Name == baseName);
            if (scalar != null && scalar.IsRange)
            {
                return RangeToString(baseName, mode);
            }

            scalar = Find(fieldKey);
            if (scalar == null)
            {
                return "0";
            }

            float value = scalar.Get(mode);
            return scalar.Kind switch
            {
                TurretValueKind.Bool => value >= 0.5f ? "true" : "false",
                TurretValueKind.Int => Mathf.RoundToInt(value).ToString(CultureInfo.InvariantCulture),
                _ => value.ToString("0.####", CultureInfo.InvariantCulture),
            };
        }

        /// <summary>IntRange 导出用的字符串形式（"1" 或 "1~3"）。</summary>
        public static string RangeToString(string name, FireMode mode)
        {
            FieldInfo info = typeof(FireMode).GetField(name, BindingFlags.Public | BindingFlags.Instance);
            if (info == null || !(info.GetValue(mode) is IntRange range))
            {
                return "0";
            }
            return range.ToString();
        }
    }
}
