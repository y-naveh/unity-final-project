================================================================================
ALIEN INTRUDER (ArenaSurvivor) - 2D TOP-DOWN SCI-FI ARENA SURVIVAL GAME
Course: 203.7000 | Lecturer: Yakir Israel | Engine: Unity 6000.3.27f1 (URP 2D)
================================================================================

1. HOW TO RUN
--------------------------------------------------------------------------------
In Unity Editor:
  1. Open this folder in Unity Hub using Unity Editor 6000.3.27f1.
  2. Open Assets/Scenes/MainScene.unity (Scene 0 in Build Settings).
  3. Press Play. The game launches directly on the ALIEN INTRUDER Start Screen
     with zero manual setup required.

Packaged Windows Build (when exported):
  Run: Builds/Windows/AlienIntruder.exe


2. GAME OVERVIEW & WIN / LOSE RULES
--------------------------------------------------------------------------------
Overview:
  ALIEN INTRUDER (ArenaSurvivor) is a 2D top-down sci-fi arena survival shooter
  set on an invaded spaceship combat deck. Command a combat robot through a
  persistent retro CRT monitor interface, dodge telegraphed alien attacks with
  your Thruster Dash, salvage parts to upgrade or repair the robot, and survive
  all 10 escalating waves.

Win Condition:
  - Clear all 10 waves (configured via WaveSystemConfig.wavesToWin; 0 = Endless).
  - Wave 5 and Wave 10 are "CLEAR ALL ENEMIES" challenge waves.
  - Defeating Wave 10 triggers the Victory screen ("VICTORY! - Spaceship Secured
    - Crew Saved!") displaying total Aliens Eliminated.

Lose Condition:
  - Robot HP drops to 0.
  - Movement, weapons, and collider disable immediately, DeathSound.ogg plays
    alongside the 4-frame robot breakdown and unscaled sparking wreckage loop,
    and after 1.0s the Defeat screen ("DEFEAT - Robot Destroyed - Crew Lost")
    fades in with End.mp3 displaying Wave Reached.


3. CONTROLS
--------------------------------------------------------------------------------
Control Type: Keyboard + Mouse (with Auto-Target Weapons)

  Input                           Action
  ------------------------------  ----------------------------------------------
  W / A / S / D  or  Arrow Keys   Move combat robot inside the spaceship deck
  SPACE  or  Left Mouse Click     Thruster Dash (cyan trail + dodge i-frames)
  Auto-Target (Automatic)         Mounted weapons aim & fire at nearest threats
  Mouse Click  or  1 - 5          Select upgrades and menu buttons
  ESC                             Pause menu (Resume / Restart / Main Menu)


4. CORE MECHANICS & SYSTEMS
--------------------------------------------------------------------------------
A. X-Formation Auto-Targeting Weapons & Tiered Upgrade Progression
   - Scripts: WeaponOrbitController, WeaponController, Projectile, UpgradeManager
   - Configs: PlayerConfig.asset, Weapon_ScatterBlaster.asset, UpgradeConfig.asset
   - The robot starts with 1 short-range, high-damage Scatter Blaster and mounts
     up to 4 weapons at fixed X-formation corner slots (Top-Right, Top-Left,
     Bottom-Right, Bottom-Left).
   - Modulo multi-target auto-aim spreads fire across up to 4 distinct nearest
     enemies in range, with a subtle dashed RangeIndicator ring around the robot.
   - 5 Upgrade Choices (hotkeys 1-5 or Mouse Click):
       [1] +Move Speed   [2] +Max HP   [3] +HP Regen   [4] +Damage   [5] +Fire Rate
   - Tiered Weapon Unlock: Every 3 Fire Rate picks mounts +1 new weapon (up to 4)
     and resets bonus Fire Rate back to 1.0x.
   - Wave & Level-Up Rewards: +1 upgrade after each regular wave, +2 upgrades on
     the Wave 5 milestone (without resetting XP bar progress), plus mid-wave
     level-ups earned by collecting Blue XP crystals.

B. Wave System, 4 Enemy Types & Special Hue Variants
   - Scripts: WaveManager, EnemyBase, DasherEnemy, ShooterEnemy, EggBomberEnemy,
     LaserSniperEnemy, ExplodingEgg, SpawnIndicator, AlienSplatPool
   - Configs: WaveSystemConfig.asset, Enemy_Dasher/Shooter/EggBomber/LaserSniper
   - Timed waves (35s base, +5s per wave up to 75s, with a 15s End Rush) plus
     Wave 5 & Wave 10 "Clear All Enemies" challenge waves; every enemy telegraphs
     with a red X SpawnIndicator (1.0s) before appearing.
   - 4 Alien Intruder Types (inheriting from EnemyBase + shared Health):
       1. Dasher (Wave 1+)       : High-HP rusher with telegraphed floor dash
                                   path and fast lunge dash.
       2. Shooter (Wave 2+)      : Medium-range strafer firing dodgeable enemy
                                   projectiles (silent firing by default).
       3. Egg Bomber (Wave 3+)   : Wanders and lays ExplodingEgg mines with AoE
                                   danger ring, expanding fill, and 5-frame
                                   explosion animation.
       4. Laser Sniper (Wave 4+) : Projects dashed warning aim line with
                                   aim-lock, then fires an instant full-length
                                   Physics2D CircleCast laser beam (LayerMask
                                   filtered).
   - Special Hue Variants (wave-scaled spawn chance every 5 / 10 waves; uniform
     1x scale with distinct sprite color tints):
       - RED   : Extra Damage (1.5x across contact, projectiles, laser, eggs)
       - BLUE  : Extra Speed (1.4x movement and dash speed)
       - GREEN : Extra Armor (1.8x Max HP)
   - On-Hit Feedback & Death Splats:
       - Non-lethal hits trigger a vivid brief red sprite flash (0.10s).
       - Defeated enemies spawn a pooled 4-frame slime splat (AlienSplatPool
         FIFO Queue, max 80 puddles, settled on frame 3, cleared between waves).

C. Unified Data-Driven Pickup System (Mutually Exclusive Drops)
   - Scripts: Pickup, PickupData | Prefab: Assets/Prefabs/Pickups/Pickup.prefab
   - Configs: Pickup_XP.asset, Pickup_Health.asset, GameBalanceConfig.asset
   - Each defeated enemy performs one mutually exclusive drop roll controlled by
     GameBalanceConfig.healthCrystalDropChance (default 0.06 = 6%):
       - RED Health Crystal (6%)  : Restores +15 HP (stays on deck at full HP)
       - BLUE XP Crystal(s) (94%) : Grants XP toward robot upgrades
   - Crystals sit completely static on the arena floor (no idle animation), pull
     smoothly when the player enters magnet radius, and tick a 12s scaled-time
     lifetime (pausing while paused or magnetized) with a 3s alpha warning blink
     before despawning.

D. Menus & Session Flow
   - Start Screen (MainMenuUI): Cover art, ALIEN INTRUDER title, Start, Quit.
   - First-Run Computer Cutscene & Tactical Briefing (ControlsRulesUI):
     Persistent CRT monitor bezel activates -> PC Desktop -> Flashing Warning
     Alert (Warning.ogg) -> Offset Voice Transmission over dimmed Warning with
     Help.wav, subtitles, and live 16-bar waveform (plays cleanly from start to
     finish without skip) -> Live Arena reveal behind 2-column Tactical Briefing
     (Continue / Back). Subsequent runs in the same launch start directly on
     Wave 1.
   - Pause Menu (PauseMenuUI via ESC): Freezes gameplay (Time.timeScale = 0),
     smoothly ducks BGM in unscaled time, and provides Resume, Restart, and Main
     Menu with full state/entity/audio/camera cleanup.
   - End Screens (GameOverUI): Clean Victory (Kills) and Defeat (Wave Reached)
     cards with Play Again / Restart and Main Menu buttons.


5. ARCHITECTURE & UNITY COURSE ELEMENTS (203.7000)
--------------------------------------------------------------------------------
  Course Topic                    Implementation in Project
  ------------------------------  ----------------------------------------------
  New Input System                Assets/Scripts/Core/InputHelper.cs
                                  Assets/Scripts/Player/PlayerController.cs
  Update (Input) vs FixedUpdate   Assets/Scripts/Player/PlayerController.cs
  (Rigidbody2D Physics)           Assets/Scripts/Weapons/Projectile.cs
                                  Assets/Scripts/Enemies/EnemyBase.cs
  Colliders, Triggers &           Assets/Scripts/Enemies/EnemyBase.cs
  CompareTag / Constants          Assets/Scripts/Weapons/Projectile.cs
                                  Assets/Scripts/Pickups/Pickup.cs
                                  Assets/Scripts/Core/Tags.cs, Layers.cs,
                                  AnimationNames.cs (0 hardcoded strings)
  Physics2D Query + LayerMask     Assets/Scripts/Enemies/LaserSniperEnemy.cs
                                  (Physics2D.CircleCast with ContactFilter2D)
  Shared Component & C# Events    Assets/Scripts/Core/Health.cs (shared by
  (Decoupled Architecture)        PlayerHealth & EnemyBase via += / -=)
                                  Assets/Scripts/Core/GameEvents.cs
  Singletons                      Assets/Scripts/Core/GameManager.cs
                                  Assets/Scripts/Audio/AudioManager.cs
                                  Assets/Scripts/Enemies/AlienSplatPool.cs
  Data-Driven ScriptableObjects   Assets/Settings/ScriptableObjects/
                                  (GameBalanceConfig, PlayerConfig, WeaponData,
                                   EnemyData x4, PickupData x2, WaveSystemConfig,
                                   UpgradeConfig) & Assets/Audio/AudioLibrary
  Prefabs & Object Pooling        Assets/Prefabs/ (Player, Weapons, Enemies,
                                   Projectiles, Pickups/Pickup.prefab, VFX, UI)
                                  Assets/Scripts/Enemies/AlienSplatPool.cs
  UI, RectTransform & Layouts     Assets/Scripts/UI/ (HUDController, MainMenuUI,
                                   ControlsRulesUI, PauseMenuUI, UpgradeMenuUI,
                                   GameOverUI, IntroWaveformVisualizer)
  2D Pixel Art, Animations &      Assets/Art/Sprites/ (Point, Uncompressed)
  UtilityFunctions                Assets/Animations/ (Player, 4 Enemies,
                                   EggExplosion, UI_TitleFloat)
                                  Assets/Scripts/Core/UtilityFunctions.cs
                                  Assets/Scripts/Core/AnimatedVFX.cs
  Audio (BGM, Ducking & SFX)      Assets/Scripts/Audio/AudioManager.cs
                                  (Menu/Game/End BGM crossfade, Pause/Upgrade/
                                   VO unscaled ducking, Help.wav, Warning.ogg,
                                   Click.ogg, ShotSound.ogg, PlayerHit.ogg,
                                   EnemyDeath.ogg, DeathSound.ogg, and pitched
                                   Collect.ogg for XP, deeper Heal, higher Upgrade)
  TrailRenderer & LineRenderers   Assets/Prefabs/Player/Player.prefab (DashTrail,
                                   RangeIndicator), Dasher/LaserSniper/Egg
                                   floor telegraphs & laser beam (0 Light2D)
  Coroutines (IEnumerator)        PlayerController (Dash), ControlsRulesUI
                                  (cutscene), GameManager (delayed Game Over),
                                  PlayerHealth (i-frames), PlayerDeathVisual
                                  (unscaled spark loop), EnemyBase (hit flash),
                                  GameOverUI (fade-in)
  Smooth Camera Follow (Lerp)     Assets/Scripts/Core/CameraController.cs
                                  (clamped inside 59.4 x 44.55 spaceship deck)
  Inspector Tuning & Validation   [Header], [Tooltip], [Range], [Min],
                                  [RequireComponent], and OnValidate() across
                                  configs and gameplay scripts (0 magic numbers)


6. GEN AI USAGE DISCLOSURE (STUDENT PLACEHOLDER)
--------------------------------------------------------------------------------
  [TODO - Fill in before submission as required by course 203.7000 syllabus:]
  - Tools used          : [e.g., Antigravity / Nano Banana / audio tools]
  - Art & Audio scope   : [Describe which sprites, backgrounds, or audio clips
                           were generated vs. manually edited or sourced]
  - Code & Architecture : [Describe how AI assistance was used for scripting,
                           refactoring, or debugging, and confirm you reviewed
                           and understand all code in the repository]


7. PROJECT FOLDERS
--------------------------------------------------------------------------------
  Assets/Animations     : AnimatorControllers and .anim clips
  Assets/Art            : UI (CRT bezel & intro screens), Environment (Arena),
                          Sprites (Point/Uncompressed sheets), Materials
  Assets/Audio          : AudioLibrary.asset, Help.wav, BGM (Menu/Game/End.mp3),
                          SFX (Click, Warning, ShotSound, PlayerHit, EnemyDeath,
                          Collect, DeathSound)
  Assets/Prefabs        : Player, Weapons, Enemies, Projectiles, Pickups, VFX, UI
  Assets/Scenes         : MainScene.unity
  Assets/Scripts        : Core, Player, Weapons, Enemies, Waves, Upgrades,
                          Pickups, UI, Audio
  Assets/Settings       : URP 2D pipeline assets and ScriptableObjects/
================================================================================
