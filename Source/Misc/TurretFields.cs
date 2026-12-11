using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Vehicles;
using Verse;

namespace VehicleCeArmorManualPatcher.Misc
{
    /// <summary>
    /// 一个可编辑的炮塔标量字段（VehicleTurretDef 上的 float）。
    /// </summary>
    internal sealed class TurretField
    {
        public readonly string Name;
        public readonly FieldInfo Field;

        public TurretField(string name, FieldInfo field)
        {
            Name = name;
            Field = field;
        }

        public float Get(VehicleTurretDef def)
        {
            if (def == null || Field == null)
            {
                return 0f;
            }
            return Convert.ToSingle(Field.GetValue(def));
        }

        public void Set(VehicleTurretDef def, float value)
        {
            if (def == null || Field == null)
            {
                return;
            }
            Field.SetValue(def, Convert.ChangeType(value, Field.FieldType));
        }

        public TaggedString Label
        {
            get
            {
                string key = "MP_TurretField_" + Name;
                return key.CanTranslate() ? key.Translate() : Name;
            }
        }
    }

    internal static class TurretFields
    {
        // 只放纯数值、且 CE 不会在启动时覆写的字段。
        // 刻意排除 chargePerAmmoCount（CE 的 _GetUsedAmmo 会按 ammoConsumedPerShot 重算覆写）。
        private static readonly string[] FieldNames =
        {
            "maxRange",
            "minRange",
            "reloadTimer",
            "warmUpTimer",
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
                    if (fieldInfo == null || (fieldInfo.FieldType != typeof(float) && fieldInfo.FieldType != typeof(int)))
                    {
                        continue;
                    }
                    list.Add(new TurretField(name, fieldInfo));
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
}
