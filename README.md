# CE Vehicle Armor and Projectile Manual Patcher

In-game editor for [Combat Extended](https://steamcommunity.com/sharedfiles/filedetails/?id=2890901044)
vehicles running on [Vehicle Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=3014915404):
vehicle armour plus the projectiles fired by turrets, with one-click export to a standalone CE XML
patch mod.

Fork of **CE Manual Patcher** by [olkip9-XL](https://github.com/olkip9-XL/Rimworld_CeManualPatcher)
(LotusLand on Steam), which edits `ThingDef` armour the same way. This fork retargets the tool at
`Vehicles.VehicleDef` / `VehicleTurretDef`.

- RimWorld 1.7
- Requires: Vehicle Framework, Combat Extended

## What it edits

| Level | Field | Notes |
|---|---|---|
| Vehicle | `statBases` → `ArmorRating_Sharp` / `ArmorRating_Blunt` / `ArmorRating_Heat` / `ArmorRating_Electric` | CE's four armour stats |
| Component | `components[].armor` → same four stats | Only for components the original mod already defines; a component without an `armor` block gets one added by the exported patch |
| Component | `components[].health` | Vehicle Framework field, not CE. CE uses `health / 50` as "bulk" armour in the second penetration pass, so this matters for CE too |
| Turret | projectile def of each turret | Resolved from `CETurretDataDefModExtension.ammoSet` (CE ammo sets) or `VehicleTurretDef.projectile` (resource-fed turrets). The field set follows the projectile's class: CE projectiles get `armorPenetrationSharp/Blunt`, vanilla ones get `armorPenetrationBase` |
| Turret | `maxRange`, `minRange`, `reloadTimer`, `warmUpTimer`, `magazineCapacity`, `rotationSpeed`, `rotationDelta`, `autoSnapTargeting` | `magazineCapacity = 0` means an unlimited magazine (∞) |
| Turret | `cooldown` → `heatPerShot`, `dissipationRate`, `dissipationCapMultiplier` | Created on export when the def had no `<cooldown>` block |
| Fire mode | `ticksBetweenShots`, `shotsPerBurst`, `ticksBetweenBursts`, `burstsTillWarmup`, `forcedMissRadius`, `canMiss`, `applyShooterAccuracy`, `accuracyTouch/Short/Medium/Long` | Per mode entry `fireModes/li[n]`; a turret usually has 1–3 modes. `label` / `texPath` are shown read-only |

Part-level armour **overrides** the vehicle-wide value for that part. Editing is applied
to the live in-memory `Def`s immediately (visible in the vehicle info panel right away).

Projectile values live on the projectile def, not on the turret: a projectile shared by several
turrets (or by other mods' weapons) changes for all of them — the UI shows how many turrets share it.

## Export

The **Export** button writes a complete mod skeleton to:

```
<Desktop>\CE Vehicle Armor Patches\
  About\About.xml
  LoadFolders.xml
  CE\Patches\<source mod packageId>\Vehicle\<DefName>.xml
```

Copy that folder into `RimWorld/Mods`, restart, and enable **Custom CE Vehicle Armor Patch**
(load it after Vehicle Framework and Combat Extended).

Generated patches:

- wrap everything in `PatchOperationFindMod` so a missing source mod is not an error;
- use `PatchOperationConditional` (`replace` if the node exists, `add` if not);
- only emit stats that actually differ from the def's original values;
- keep untouched stats intact (no wholesale `armor` block replacement unless the block did not exist).

The `CE` folder is only loaded when Combat Extended is active (`LoadFolders.xml`).

## Known limits

- Turret `ammoSet` assignment, `ammunition` filters and `chargePerAmmoCount` are **not** editable (CE rebuilds them at startup).
- `accuracy*`, `canMiss` and `applyShooterAccuracy` only matter on the vanilla projectile path; when the turret fires CE ammunition CE resolves accuracy from its own ammo data and these rows do nothing (the UI marks them).
- Projectile editing changes the projectile def itself, so weapons sharing that projectile are affected too.
- Vanilla projectiles only get a single flat penetration (`armorPenetrationBase`): no distance falloff and
  no blunt follow-up after deflection. For full CE ballistics the turret has to fire an actual CE projectile.
- You cannot add or remove components; only values of components the original mod defines.
- `CE` armour here is pure XML data. Mods with scripted/projectile-specific behaviour still need the
  CE damage formula to be compatible; this tool does not patch code.
- If the game configuration disables CE's `patchArmorDamage`, the exported numbers are read by the
  vanilla armour formula instead.

## Licence / attribution

GPLv3. `LICENSE` is the verbatim GNU GPL v3 text.

- Original work: **CE Manual Patcher** © olkip9-XL (LotusLand on Steam) —
  <https://github.com/olkip9-XL/Rimworld_CeManualPatcher>, GPLv3
- This fork: **CE Vehicle Armor Manual Patcher** © George Joestar, 2026

The original author retains copyright over the original code; this fork's author holds copyright
only over the changes. The combined work is distributed as a whole under GPLv3 and `Source/` in
this repository is the corresponding source — if you redistribute a build, ship or link this
source too.
