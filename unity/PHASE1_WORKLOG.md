# Phase 1 worklog (internal notes for continuation)

Project: /workspace/hexwrath-web/unity (Unity 6000.7.1f1, URP 17.7.0, Input System 6.7.0, ugui 2.7.0, test-framework 1.9.0 added to manifest)
Unity editor: /home/ubuntu/Unity/Hub/Editor/6000.7.1f1/Editor/Unity
Repo: ardakirbas/hexwrath-cue (branch main), remote origin https://github.com/ardakirbas/hexwrath-cue.git (credential helper configured in git config)
Android module: INCOMPLETE at 17:00 — PlaybackEngines/AndroidPlayer has only NDK/OpenJDK/SDK, no player binaries/Variations/Tools. Re-check before APK attempt.

## Architecture (Hexwrath.Runtime asmdef at Assets/Scripts)
- Magic/SpellDataTables.cs: SpellData (12 essences, 10 forms, 6 seals, 6 exception pairs, Phase1Forms = HeavyOrb, ThinSpear, Shockwave, HeavyFist, CleaveScythe, FormatSpellShort/Full, boon formulas)
- Magic/EssenceWheel.cs (pre-existing), Magic/SpellCraftTypes.cs (pre-existing enums: EssenceType, SpellFormType {HeavyOrb,ThinSpear,Shockwave,Vortex,Chain,Totem,HeavyFist,CleaveScythe,HammerSlam,ChainFlail}, SpellSealType, ExceptionReactionType, CraftedSpell), Core/RunSaveData.cs (pre-existing)
- Gameplay/GreyboxPalette.cs (ScriptableObject materials + CreateRuntimeFallback)
- Gameplay/ArenaSurface.cs, ArenaBuilder.cs (HalfSize 15, WallHeight 9.5, pillars ±6.8, 4 stones, fog/ambient/volume), ThrowableStone.cs, GameFeel.cs (GameFeel hitstop, CameraShake, FlashLightVfx, RingVfx, DebrisPiece), AimAssist.cs, PlayerController.cs (Create(palette,pos,yaw), SetMoveInput, AddLook(dx,dy,sens), AddImpulse, Teleport, Recoil, EyePosition, AimDirection, Forward, MoveInput, Yaw/Pitch, IsBlocking), PlayerCombat.cs (HandSide, CastHand, TriggerDefenseDown/Up, InteractThrowable, ReceiveEnemyAttack, TakeDamage, CycleForm, SetSpellForm, GetSpell, GetCooldown01, HeldStone, Hp/MaxHp, CastCount, HitCounter, ParryCount, BashCount, ReleaseHeldStone)
- Spells/SpellEffects.cs (CastProjectile, Explode, Shockwave, MeleeStrike, ArcVfx), Spells/SpellProjectile.cs
- Enemies/EnemyRagdoll.cs (EnemyArchetype Runner/Brute, Create(palette,archetype,pos), TakeHit(dmg,dir,force,point,wallSlamMult), ExtendStun, PullToward, ApplyKnockback, HandlePartCollision, TorsoPosition, AimPoint, Dead, StunTimer, LastHitDamage, LastSlamDamage, HitCount, SlamCount, MaxKnockbackSpeed, DesiredVelocity, FacingYaw, SetTelegraph, AI, HealthBar), Enemies/WorldHealthBar.cs
- UI/TouchControls.cs, UI/HudController.cs — TO WRITE
- Gameplay/Phase1Bootstrap.cs — TO WRITE. Expected API used elsewhere: static Instance, Palette, Arena, Player, Combat, Hud, Enemies (List<EnemyRagdoll>), static MainCamera, static Shake(float), static FloatText(Vector3,string,Color), FloatText(...), OnWallSlam(enemy,dmg,point,strength), OnEnemyDied(enemy), NotifyEnemyRemoved(enemy), OnPlayerDied(), SpawnEnemy(archetype,pos), SetAutoWaves(bool), ClearEnemies(), SpawnWave().
- HudController expected: ShowBanner(string,float), PulseHitmarker(float), FloatText(Vector3,string,Color)
- Editor/Phase1SceneBuilder.cs — TO WRITE: creates materials + GreyboxPalette asset at Assets/Materials/GreyboxPalette.asset, scene Assets/Scenes/Phase1Arena.unity with Phase1Bootstrap object (palette assigned), adds to EditorBuildSettings index 0, PlayerSettings landscape; methods BuildAll(), BuildAndroidDev().
- Tests/EditMode + Tests/PlayMode asmdefs written; test files TO WRITE.

## Key reference numbers (web prototype)
- Runner: scale 0.96, density 1.7, hp 68, speed 5.0, attack range ~2.4, windup 0.48, dmg 9
- Brute: scale 1.3, density 3.2, hp 155, speed 3.2, windup 0.68, dmg 16, knockback massMult 0.78
- Wall slam: impact > ~5.8 → dmg = round(slamStrength*3.0); thrown stone: dmg 48, knockback 16.5, stun 1.9
- Parry: window 0.32s, stun 2.4, dmg 24, knockback 17.5; Bash: 0.22s, cd 1.15, forward if moveY>0.35
- Blocked damage ×0.25; default spells: left Frost/ThinSpear/GravityPull, right Fire/HeavyOrb/HeavyMass

## Final status @17:21
- Lighting verified in Linux player screenshots (Docs/phase1/*.png, AutoShot waits 1.6s before first capture): HUD, enemies, orb/spear flight, hit ring, damage numbers, brute knocked down.
- Tests re-run after last edits: EditMode 10/10 passed, PlayMode 19/19 passed.
- Linux dev player: Builds/Linux/Hexwrath.x86_64 (git-ignored, ~212 MB). No Android APK: PlaybackEngines/AndroidPlayer still lacks player binaries (module incomplete).
- README.md added (controls, what is in the slice, tests, gaps). Committed and pushed to ardakirbas/hexwrath-cue main.
