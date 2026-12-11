using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using RimWorld;
using VehicleCeArmorManualPatcher.Extension;
using VehicleCeArmorManualPatcher.Manager;
using VehicleCeArmorManualPatcher.Misc;
using Vehicles;
using Verse;

namespace VehicleCeArmorManualPatcher.RenderRect
{
    internal class Rect_TurretList : RenderRectBase
    {
        private Vector2 scrollPosition = Vector2.zero;
        private float viewHeight = 0f;

        private string keyWords;
        private ModContentPack curMod;
        private bool modifiedOnly;

        private List<ModContentPack> activeMods;

        private List<ModContentPack> ActiveMods
        {
            get
            {
                if (activeMods == null)
                {
                    activeMods = DefDatabase<VehicleTurretDef>.AllDefsListForReading
                        .Select(x => x.modContentPack)
                        .Where(x => x != null)
                        .Distinct()
                        .ToList();
                }
                return activeMods;
            }
        }

        private TurretManager manager => TurretManager.instance;

        private IEnumerable<VehicleTurretDef> FilteredDefs
        {
            get
            {
                IEnumerable<VehicleTurretDef> list = TurretManager.AllTurrets;

                if (!keyWords.NullOrEmpty())
                {
                    list = list.Where(x => (x.label ?? x.defName).ContainsIgnoreCase(keyWords) || x.defName.ContainsIgnoreCase(keyWords));
                }

                if (curMod != null)
                {
                    list = list.Where(x => x.modContentPack == curMod);
                }

                if (modifiedOnly)
                {
                    list = list.Where(def => TurretManager.ProjectilesOf(def).Any(manager.HasPatch)
                                              || (TurretDefManager.instance?.HasPatch(def) ?? false));
                }

                return list;
            }
        }

        public override void DoWindowContents(Rect rect)
        {
            var listing = new Listing_Standard();
            listing.Begin(rect);

            listing.ButtonTextLine("MP_Source".Translate(), curMod?.Name ?? "MP_All".Translate(), delegate
            {
                var options = new List<ModContentPack> { null };
                options.AddRange(ActiveMods);

                FloatMenuUtility.MakeMenu(options,
                    mod => mod?.Name ?? "MP_All".Translate(),
                    mod => delegate { curMod = mod; });
            }, fieldWidth: 150f);

            listing.FieldLine("MP_ModifiedOnly".Translate(), ref modifiedOnly);

            listing.SearchBar(ref keyWords);

            WidgetsUtility.ScrollView(
                listing.GetRect(Mathf.Max(0f, rect.height - listing.CurHeight - 0.1f)),
                ref scrollPosition,
                ref viewHeight,
                innerListing =>
                {
                    int count = 0;
                    foreach (VehicleTurretDef def in FilteredDefs)
                    {
                        count++;
                        try
                        {
                            List<ThingDef> projectiles = TurretManager.ProjectilesOf(def);
                            string projNames = string.Join(", ", projectiles.Select(x => x.defName));

                            string description = $"{def.defName}\n\n{projNames}\n\n{"MP_Source".Translate()} {def.modContentPack?.Name}";
                            RenderRectUtility.DrawItemRow(
                                innerListing,
                                null,
                                def.label ?? def.defName,
                                description,
                                () => TurretManager.curTurretDef = def,
                                TurretManager.curTurretDef == def);
                        }
                        catch (Exception e)
                        {
                            MP_Log.Error("Error while drawing turret list row", e, def);
                        }
                    }

                    if (count == 0)
                    {
                        innerListing.Label("MP_NoTurrets".Translate());
                    }
                });

            listing.End();
        }
    }
}
