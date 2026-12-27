# Hexwrath — Unity Phase 1 greybox vertical slice

Unity **6000.7.1f1** (Unity 6.7.1), URP, Input System, new uGUI. Everything in this project is procedural greybox: one bootstrap object builds the arena, player, enemies, HUD and touch UI at runtime, so the only scene asset is `Assets/Scenes/Phase1Arena.unity`.

![HUD](Docs/phase1/hexwrath_01_hud.png)
![Heavy orb impact](Docs/phase1/hexwrath_03_impact.png)

## How to run

- Editor: open the `unity` folder in Unity 6.7.1, open `Assets/Scenes/Phase1Arena.unity` (build index 0) and press Play.
- Linux dev player (built headless for verification): `Builds/Linux/Hexwrath.x86_64` (git-ignored, rebuild with `Phase1SceneBuilder.BuildLinuxDev`).
- Android: the Android Build Support module was still incomplete on this machine (no player binaries under `PlaybackEngines/AndroidPlayer`), so no APK was produced. When the module is installed run `Unity -batchmode -quit -executeMethod Hexwrath.EditorTools.Phase1SceneBuilder.BuildAndroidDev`.

## Controls (landscape, touch)

| Area | Action |
| --- | --- |
| Left thumb joystick | Move (also strafes; on desktop WASD) |
| Top-left round button | Hold while stationary / backpedalling = **Block**, a well-timed hold = **Parry**. Tap while moving forward = **Bash / shove** |
| Right side, left / right hand buttons | Tap = cast the hand's spell. Press and drag = aim, release = throw at that direction |
| Contextual grab button | Appears when a stone is in reach: tap to grab, tap again to throw (it does 48 damage and knocks enemies back) |
| Small form chips under the hand buttons | Cycle the form of that hand (HeavyOrb, ThinSpear, Shockwave, HeavyFist, CleaveScythe) |

Soft aim assist bends projectiles a few degrees toward the closest enemy in the forward cone. Desktop fallback keys exist for testing: WASD/arrows move, hold right mouse button to look, Space = block / tap-while-forward = bash, Q and F cast the left and right hand, E grab/throw, 1 and 2 cycle the form of each hand, left mouse casts the left hand, middle mouse the right.

## What is in this slice

- **Arena** (`ArenaBuilder.cs`): 30 m walled dark courtyard with 4 pillars, a raised centre dais, 4 throwable stones, URP fog, ambient fill, two warm fill lights and a bloom/vignette volume. `GreyboxPalette` (ScriptableObject at `Assets/Materials/GreyboxPalette.asset`) holds every material, with a runtime fallback if the asset is missing.
- **Spell data** (`Magic/SpellDataTables.cs`): the web prototype's `data.ts` ported value-for-value — 12 essences with wheel neighbours + 6 exception pairs, 10 forms, 6 seals, boon formulas, short/full naming (`Essence · Form · Seal`).
- **Spells** (`Spells/`, `Gameplay/PlayerCombat.cs`): Heavy orb (explosive splash), Thin spear (fast piercing line), Shockwave (radial knockback around the caster), Heavy fist / Cleave scythe (close melee arcs), plus the seal's behaviour (e.g. Gravity Pull, Heavy Mass). Projectiles leave trails, hit rings, flash lights, debris and hit-stop.
- **Ragdoll enemies** (`Enemies/EnemyRagdoll.cs`, `EnemyAI.cs`): jointed active ragdoll driven by a balance controller; a **Runner** (fast, light, 68 HP) and a **Brute** (slow, armoured, 155 HP, resists knockback). They wind up, lunge, get knocked flying, get stunned on parry, and take bonus damage with debris when slammed into walls or pillars (`impact > ~5.8 → round(strength × 3)`).
- **Player** (`PlayerController.cs`, `PlayerCombat.cs`): first-person capsule with gravity, dash of recoil, camera shake, 100 HP, block (damage ×0.25), parry window 0.32 s (stuns 2.4 s), bash, respawn.
- **Waves** (`Phase1Bootstrap.cs`): a small wave loop spawns runners and a brute, tracks kills and re-spawns after a short delay; HUD shows HP, `KAT 1 · ODA 1 · DALGA n` placeholder, hand spell labels and cooldown fills.
- **HUD / touch UI** (`UI/HudController.cs`, `UI/TouchControls.cs`): built entirely from code with uGUI and driven by the Input System (`PointerInput` / `Touchscreen`), 16:9-safe landscape layout.
- **Screenshots / smoke run**: launch the Linux player with `-hexshot <folder>` to capture the HUD, an orb cast, an impact, a spear cast and the aftermath, then quit (`AutoShot.cs`).

## Tests

- EditMode (`Assets/Tests/EditMode/SpellDataTests.cs`): 10/10 — essence/neighbour/exception tables, form and seal counts, naming, boon values, Phase 1 form list.
- PlayMode (`Assets/Tests/PlayMode/Phase1CoreTests.cs`): 19/19 — spell crafting & naming, orb/spear/shockwave/melee damage, wall slam bonus, thrown stone damage, ragdoll knockback & stun, runner/brute stats, parry & block, aim assist, HUD labels, wave spawn, player respawn.

Commands used:

```
Unity -batchmode -nographics -quit -executeMethod Hexwrath.EditorTools.Phase1SceneBuilder.BuildAll -projectPath .
Unity -batchmode -nographics -runTests -testPlatform EditMode -testResults edit.xml -projectPath .
Unity -batchmode -nographics -runTests -testPlatform PlayMode -testResults play.xml -projectPath .
```

## Layout

```
Assets/
  Editor/Phase1SceneBuilder.cs     material + palette asset + scene creation, build entry points
  Materials/                       generated materials + GreyboxPalette.asset
  Scenes/Phase1Arena.unity         the only scene (bootstrap object only)
  Scripts/
    Core/RunSaveData.cs            pre-existing save stub
    Magic/                         EssenceWheel, SpellCraftTypes (pre-existing), SpellDataTables (ported data)
    Gameplay/                      Phase1Bootstrap, PlayerController, PlayerCombat, ThrowableStone, ArenaBuilder,
                                   GreyboxPalette, AimAssist, GameFeel, AutoShot
    Spells/                        SpellProjectile, SpellEffects
    Enemies/                       EnemyRagdoll, EnemyAI, WorldHealthBar
    UI/                            HudController, TouchControls
  Tests/EditMode, Tests/PlayMode
```

## Known gaps for the next phase

- No Android APK yet (module install incomplete); touch controls were exercised in the editor/PlayMode tests and via the desktop fallback, not on a physical phone.
- No audio yet (the web prototype's `sound.ts` is not ported).
- Greybox art only: capsule/box enemies, primitive stone props, no animation or VFX assets.
- Wave loop is a placeholder: one room, no floor progression, no pickups, no run save integration.
- Only 5 of the 10 forms are wired to behaviour (HeavyOrb, ThinSpear, Shockwave, HeavyFist, CleaveScythe); Vortex, Chain, Totem, HammerSlam and ChainFlail exist in the data tables but are not implemented.
- Aim assist is a simple cone pull; no touch sensitivity settings, no remapping, no gamepad layout.
