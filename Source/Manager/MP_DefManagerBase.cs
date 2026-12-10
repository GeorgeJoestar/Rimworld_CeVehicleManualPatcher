using System;
using System.Collections.Generic;
using System.Linq;
using VehicleCeArmorManualPatcher.Misc;
using VehicleCeArmorManualPatcher.Patch;
using UnityEngine;
using Verse;

namespace VehicleCeArmorManualPatcher.Manager
{
    internal abstract class MP_DefManagerBase<T> : IManager where T : Def
    {
        protected List<PatchBase<T>> patches = new List<PatchBase<T>>();

        public static string exportPath => XmlUtility.PatchDirPath;

        public abstract void DoWindowContents(Rect rect);

        protected abstract void NewPatch(ref PatchBase<T> patch, T def);

        public virtual bool HasPatch(T def)
        {
            return patches.Any(x => x?.targetDef == def);
        }

        public virtual PatchBase<T> GetPatch(T def)
        {
            PatchBase<T> patch = patches.FirstOrDefault(x => x?.targetDef == def);
            if (patch == null)
            {
                try
                {
                    NewPatch(ref patch, def);
                    if (patch != null)
                    {
                        patches.Add(patch);
                    }
                }
                catch (Exception e)
                {
                    MP_Log.Error($"Trying create {typeof(T).Name} patch for item {def?.defName ?? "Null"}", e);
                }
            }
            return patch;
        }

        /// <summary>只查询，不在不存在时创建（UI 绘制阶段用，避免“看一眼就被标记为已修改”）。</summary>
        public virtual bool TryGetPatch(T def, out PatchBase<T> patch)
        {
            patch = patches.FirstOrDefault(x => x?.targetDef == def);
            return patch != null;
        }

        public virtual void ExposeData()
        {
            Scribe_Collections.Look(ref patches, "patches", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.LoadingVars && patches == null)
            {
                patches = new List<PatchBase<T>>();
            }
        }

        public virtual void Reset(T def)
        {
            PatchBase<T> patch = patches.FirstOrDefault(x => x?.targetDef == def);
            if (patch != null)
            {
                try
                {
                    patch.Reset();
                }
                catch (Exception e)
                {
                    MP_Log.Error($"Resetting {typeof(T).Name} patch {patch?.targetDef?.defName} failed", e);
                }
                patches.Remove(patch);
            }
        }

        public virtual void ResetAll()
        {
            foreach (PatchBase<T> patch in patches)
            {
                if (patch == null || patch.targetDef == null)
                {
                    MP_Log.Warning($"{typeof(T).Name} patch is null or targetDef is null, skipping reset.");
                    continue;
                }

                try
                {
                    patch.Reset();
                }
                catch (Exception e)
                {
                    MP_Log.Error($"Resetting {typeof(T).Name} patch {patch?.targetDef?.defName} failed", e);
                }
            }
            patches.Clear();
        }

        public virtual void PostLoadInit()
        {
            foreach (PatchBase<T> patch in patches)
            {
                try
                {
                    patch?.PostLoadInit();
                }
                catch (Exception e)
                {
                    MP_Log.Error($"PostLoadInit {typeof(T).Name} patch {patch?.targetDef?.defName} failed", e);
                }
            }
        }

        public virtual void ExportAll()
        {
            patches.RemoveWhere(x => x == null || x.targetDef == null);

            foreach (PatchBase<T> patch in patches)
            {
                try
                {
                    patch?.ExportPatch(exportPath);
                }
                catch (Exception e)
                {
                    MP_Log.Error($"Exporting {typeof(T).Name} patch {patch?.targetDef?.defName} failed", e);
                }
            }
        }
    }
}
