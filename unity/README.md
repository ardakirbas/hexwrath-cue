# Hexwrath — Unity port of the web prototype (base build)

Unity **6000.7.1f1** (Unity 6.7.1), URP, Input System, uGUI. Everything is procedural greybox: the single `Phase1Bootstrap` object builds the arena, player, enemies, HUD and touch UI at runtime, so the only scene asset is `Assets/Scenes/Phase1Arena.unity`.

This build is the **bulk port of the web prototype as the playable base**: all 12 essences + 6 exception reactions, 10 forms, 6 seals, 14 relics, 10 deals (incl. DAİREYİ KIR), 6 biomes, 5 enemy archetypes + 3 bosses, the room/floor loop with combat/altar/deal/forge/secret/boss rooms, loop scaling, auto save/resume, procedural sound, and the Phase 1 touch controls/HUD. Animation and visual polish are the next stage.

![HUD](Docs/phase2/hexwrath_01_hud.png)
![Altar panel](Docs/phase2/hexwrath_02_panel.png)

## How to run

- Editor: open the `unity` folder in Unity 6.7.1, open `Assets/Scenes/Phase1Arena.unity` (build index 0) and press Play.
- Linux dev player (built headless for verification): `Builds/Linux/Hexwrath.x86_64` (git-ignored, rebuild with `Phase1SceneBuilder.BuildLinuxDev`).
- Android: see "Android" at the bottom.

## Controls (landscape, touch)

| Area | Action |
| --- | --- |
| Left thumb joystick | Move (also strafes) |
| Top-left round button | Hold while stationary / backpedalling = **Block**, a well-timed hold = **Parry** (reflects projectiles too). Tap while moving forward = **Bash / shove** |
| Right side, left / right hand buttons | Tap = cast the hand's spell. Press and drag = aim, release = throw at that direction |
| Chips above the hand buttons | `FORM`, `ÖZ`, `MÜHÜR`: cycle that hand's form (10), essence (unlocked ones) and seal (6) |
| Contextual round button | Near a stone: `AL` → tap again to throw (48 dmg). Near the altar in a special room: `SUNAK` / `BEDEL` / `OCAK` / `GİZLİ` → opens the choice panel |
| Top-right `YENİ RUN` / `SES` | Start a fresh run / mute-unmute |

Desktop fallback keys: WASD move, hold right mouse to look, Space block/bash, Q/F cast, E interact, 1–2 form, 3–4 essence, 5–6 seal, R new run, M mute, left mouse cast left hand, middle mouse cast right hand.

## What is in the port

- **Spell data** (`Magic/SpellDataTables.cs`): `data.ts` ported value-for-value — 12 essences on the wheel (neighbour rule + 6 exception pairs), 10 forms, 6 seals, boon formulas, `Essence · Form · Seal` naming.
- **Forms** (`Spells/`): Heavy Orb, Thin Spear, Shockwave, Heavy Fist, Cleave Scythe, Totem, Vortex, Chain, Hammer Slam, Chain Flail. Seals: Heavy Mass, Gravity Pull, Ricochet, Echo Delay, Split, Link Chain. Exception reactions fire through `SpellCombat.ExecuteReaction`.
- **Relics & deals** (`Core/RelicDealData.cs`, `Core/RunMods.cs`): 14 relics and 9 standard deals + `DAİREYİ KIR` (breaks the wheel: every essence pairs with every essence, off-wheel pairs +25%, −30 max HP, enemies +15% speed). Triggered relics are read with `RunMods.HasRelic` (shrapnel, hourglass, leech, ember heart, thorns, ember purse, wallbreaker, vortex heart, cracked mirror, last breath, echo bell).
- **Enemies** (`Enemies/EnemyRagdoll.cs`, `EnemyAI.cs`, `EnemyProjectile.cs`): active ragdolls — Runner, Brute, Caster (keeps distance, fires orbs that can be parried back), Shielder (frontal shield, 70 shield HP, breaks with stun) and Bomber (lights a fuse and explodes, hurting other enemies). Bosses: **Kül Muhafızı** (floor 1–4 of each cycle), **Asit Kolosu** (floor 5), **Zaman Hükümdarı** (floor 6, blinks and fires barrages). Bosses enrage under 50% HP; the Colossus summons runners.
- **Rooms & floors** (`Gameplay/RunManager.cs`, `ArenaBuilder.cs`, `GateController.cs`): each floor is `[Combat, Altar, event, Boss]` (altar/event swap with 45% chance), and loops add a second combat room (5 rooms). The event room cycles Secret → Deal → Forge by floor. Clear the room → gate opens, portal lights up, embers are awarded, the run is saved. Step into the portal → next room; after the boss reward → next floor with the next biome theme (6 themes, repeating every 6 floors with a loop tag).
  - **Altar** (free, pick 1): unlock the next locked essence (Light, Stone, Lightning, Wind, Water, Blood, Acid, Bone, Time), or +15% damage when all are open; random form boon; random seal boon.
  - **Deal**: 3 random deals (+20% chance for DAİREYİ KIR) or refuse for +15 HP.
  - **Forge**: spend embers on form boon (12), seal boon (12), heal +35 (8), +10% damage (15); prices −25% with the Ember Purse relic.
  - **Secret**: 2 relics (3 in loops) + 15 embers.
  - **Boss reward**: Kadim Öfke (+30% dmg, +15% force), Muhafız Kalbi (+30 max HP, full heal, −15% damage taken), Ustalık (random form + seal boon), or unlock a locked essence.
- **Loop scaling**: enemy HP ×(1 + 0.12·(floor−1) + 0.12·loop) ×(1 + 0.25·loop), bosses ×(1 + 0.10·(floor−1)) with a bigger loop factor, embers ×(1 + 0.2·loop), enemy count grows with floor/room/loop (cap 8).
- **Save / resume** (`Core/RunSaveData.cs`, `RunSaveSystem.cs`): JSON at `persistentDataPath/hexwrath_run.json`, written after every cleared room, floor change and reward choice; on launch the run resumes (a room cleared before quitting loads with the gate already open). `YENİ RUN` clears it.
- **Sound** (`Audio/SfxSynth.cs`, `Sfx.cs`): 64 procedurally synthesised clips (no assets) — casts, impacts, parry, doors, altar, boss roar, bomber fuse/explosion, embers, relics, forge, portal and more, on a pooled AudioSource set. `SES` / M toggles mute.
- **HUD / touch UI** (`UI/HudController.cs`, `UI/TouchControls.cs`): HP bar, `KAT n · ODA r/toplam · TÜR` label, embers/relic counter, hand labels, cooldown fills, banners, floating damage, and the choice panel (title, subtitle, option cards, `ÇIK` on the forge).
- **Diagnostics**: `-hexshot <folder>` captures HUD/cast/impact shots and quits; add `-hexpanel` to jump to an altar room and capture its choice panel.

## Tests

- EditMode: **18/18** — data tables (`SpellDataTests`), plus relics/deals counts and effects, save round-trip + sanitize, room counts, boss cycle, themes, every synth clip audible and unclipped, `RunMods` reset (`PortDataTests`).
- PlayMode: **27/27** — Phase 1 combat core (orb/spear/shockwave/melee, wall slam, throwables, block/parry/bash, runner/brute AI, aim assist, respawn, HUD) plus first room composition, new archetype stats, bomber explosion, all 10 forms castable, room clear → gate → portal → next room, altar panel → essence unlock, deal room → DAİREYİ KIR, save/resume, boss rooms per floor, loop scaling.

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
    Core/                          RunSaveData, RunSaveSystem, RunMods, RelicDealData
    Magic/                         EssenceWheel, SpellCraftTypes, SpellDataTables
    Audio/                         SfxSynth, Sfx
    Gameplay/                      Phase1Bootstrap, RunManager, PlayerController, PlayerCombat, ArenaBuilder,
                                   GateController, ThrowableStone, GreyboxPalette, AimAssist, GameFeel, AutoShot
    Spells/                        SpellProjectile, SpellEffects, SpellCombat, DelayedPulse, TotemEntity
    Enemies/                       EnemyRagdoll, EnemyAI, EnemyProjectile, WorldHealthBar
    UI/                            HudController, TouchControls
  Tests/EditMode, Tests/PlayMode
```

## Android

Build a development APK with:

```
Unity -batchmode -nographics -quit -buildTarget Android -executeMethod Hexwrath.EditorTools.Phase1SceneBuilder.BuildAndroidDev -projectPath .
```

## Known gaps (next stage)

- **Animation & visual polish** — the port is the base: box/capsule ragdolls, primitive props, no skeletal animation, no bespoke VFX meshes; the 6 biomes differ by fog colour/density, light and ambient colours only.
- **Death is still a respawn** (Phase 1 behaviour): no run-over / meta-progression screen yet.
- **No in-run spell crafting UI** — hands cycle through unlocked essences with the `ÖZ` chip; the full wheel screen from the web build is not rebuilt.
- Aim assist is a simple cone pull; no sensitivity/remapping/gamepad layout.
- Touch controls verified through PlayMode tests and the desktop fallback, not yet on a physical phone.
