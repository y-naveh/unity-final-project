================================================================================
ALIEN INTRUDER - 2D TOP-DOWN SCI-FI ARENA SURVIVAL GAME
Course: 203.7000 | Lecturer: Yakir Israel | Engine: Unity 6000.3.27f1 (URP 2D)
================================================================================

1. HOW TO RUN
--------------------------------------------------------------------------------
In Unity Editor:
  1. Open this folder in Unity Hub using Unity Editor 6000.3.27f1.
  2. Open Assets/Scenes/MainScene.unity (Scene 0 in Build Settings).
  3. Press Play. The game launches directly on the ALIEN INTRUDER Main Menu
     with zero manual setup required.

Packaged Windows Build (when exported):
  Run: Builds/Windows/AlienIntruder.exe


2. GAME OVERVIEW, WIN / LOSS RULES & SYSTEMS
--------------------------------------------------------------------------------
Premise:
  4 types of alien intruders have breached the spaceship deck and will try to
  destroy the combat robot. Command the robot through a persistent retro CRT
  monitor interface, dash through incoming attacks, salvage parts to upgrade
  and repair, and survive all 10 waves.

Win Condition:
  - Clear all 10 waves (tunable via WaveSystemConfig.wavesToWin; 0 = Endless).
  - Wave 5 and Wave 10 are "CLEAR ALL ENEMIES" challenge waves. Defeating
    Wave 10 triggers the Victory screen ("VICTORY! - Spaceship Secured -
    Crew Saved!", showing total Aliens Eliminated).

Loss Condition:
  - Robot HP drops to 0. Movement, weapons, and collider disable immediately,
    DeathSound.ogg plays alongside the 4-frame robot breakdown and unscaled
    sparking wreckage loop, and the Defeat screen ("DEFEAT - Robot Destroyed
    - Crew Lost", showing Wave Reached) fades in after 1.0s with End.mp3.

Core Gameplay Loop & Arena:
  - Calibrated Spaceship Deck (41.91 x 24.09 playable floor; 59.4 x 44.55 art
    background with offset (0, +2.178) at 1.65x scale; smooth Lerp camera
    clamped strictly inside the spaceship exterior art).
  - First-Run Computer Intro (PC Desktop -> Flashing Warning Alert + Warning.ogg
    -> Offset Voice Transmission + Help.wav + live 16-bar waveform -> Live Arena
    2-Column Ship Tactical Briefing). Skips directly to Wave 1 on subsequent
    runs in the same launch.
  - Thruster Dash (SPACE or Left Click): Coroutine-driven burst movement via
    Rigidbody2D in FixedUpdate with faded cyan-blue TrailRenderer streak and
    brief invulnerability frames to dodge shots, contact hits, and sniper beams.
  - Salvage Parts Dropped on the Deck (12s lifetime, 3s warning blink; timer
    pauses when pulled by magnet and never ticks down while paused):
      - BLUE Crystals : Upgrade robot (XP / Upgrades)
      - RED Crystals  : Repair hull (+15 HP; 6% drop chance)
  - 4 Alien Intruder Types (inheriting from EnemyBase + shared Health):
      1. Dasher (Wave 1+)       : High-HP rusher with long, fast lunge dash;
                                  immune to Hit-Slow.
      2. Shooter (Wave 2+)      : Medium-range strafer firing dodgeable orbs
                                  (silent firing by default).
      3. Egg Bomber (Wave 3+)   : Lays Exploding Eggs with AoE ring & blink.
      4. Laser Sniper (Wave 4+) : Warning telegraph -> instant Physics2D
                                  CircleCast laser beam (LayerMask filtered).
  - Special Alien Variants (WaveSystemConfig.asset, Wave 5/10 scaling):
      - RED   : Extra Damage (1.5x across contact, projectiles, laser, eggs)
      - BLUE  : Extra Speed (1.4x movement & dash speed)
      - GREEN : Extra Armor (1.8x Max HP & 1.1x scale)
  - Pooled Alien Death Slime Splats (AlienSplatPool FIFO Queue, max 80 puddles,
    frames 0->3 settling on Frame 3 below pickups and characters, cleared
    cleanly between waves via clearSplatsBetweenWaves).
  - Tiered Fire Rate -> Weapon Unlock & 5 Upgrades:
      [1] +Move Speed, [2] +Max HP, [3] +HP Regen, [4] +Damage, [5] +Fire Rate.
      Every 3 Fire Rate picks mounts +1 X-formation gun (max 4) and resets
      Fire Rate to 1.0x. +1 Upgrade after each wave (+2 on Wave 5), plus
      steeper XP crystal thresholds for earned mid-wave level-ups.


3. CONTROLS TABLE (Control Type: Keyboard + Mouse, Auto-Target)
--------------------------------------------------------------------------------
  Input                           Action
  ------------------------------  ----------------------------------------------
  W / A / S / D  or  Arrow Keys   Move combat robot inside the spaceship deck
  SPACE  or  Left Mouse Click     Thruster Dash (faded cyan trail + i-frames)
  Auto-Target (Automatic)         Fixed X-formation guns aim & fire automatically
  Mouse Click  or  1 - 5          Select upgrades, menu buttons & volume sliders
  SPACE / ENTER / Left Click      Skip computer intro Stages 1-3
  ESC                             Toggle Pause / Resume (or Back from Briefing)


4. COURSE CONCEPTS MAP (203.7000)
--------------------------------------------------------------------------------
  Course Topic                    Implementation in Project
  ------------------------------  ----------------------------------------------
  New Input System                Assets/Scripts/Core/InputHelper.cs
                                  Assets/Scripts/Player/PlayerController.cs
  Input (Update) vs Physics       Assets/Scripts/Player/PlayerController.cs
  (FixedUpdate + Rigidbody2D)     Assets/Scripts/Weapons/Projectile.cs
                                  Assets/Scripts/Enemies/EnemyBase.cs
  Colliders, Triggers &           Assets/Scripts/Enemies/EnemyBase.cs
  CompareTag / Constants          Assets/Scripts/Weapons/Projectile.cs
                                  Assets/Scripts/Core/Tags.cs, Layers.cs
  Physics2D Query + LayerMask     Assets/Scripts/Enemies/LaserSniperEnemy.cs
                                  (Physics2D.CircleCast with ContactFilter2D)
  Shared Component & Modularity   Assets/Scripts/Core/Health.cs (shared by
  (C# Events & Delegates)         PlayerHealth.cs & EnemyBase.cs via += / -=)
                                  Assets/Scripts/Core/GameEvents.cs
  Singletons                      Assets/Scripts/Core/GameManager.cs
                                  Assets/Scripts/Audio/AudioManager.cs
                                  Assets/Scripts/Enemies/AlienSplatPool.cs
  ScriptableObjects               Assets/Settings/ScriptableObjects/
                                  (GameBalanceConfig, PlayerConfig, WeaponData,
                                   EnemyData x4, WaveSystemConfig, UpgradeConfig)
                                  Assets/Audio/AudioLibrary.asset
  Prefabs & Object Pooling        Assets/Prefabs/ (Player, Enemies, Weapons,
                                   Projectiles, Pickups, VFX, UI)
                                  Assets/Scripts/Enemies/AlienSplatPool.cs
  UI, RectTransform & Sliders     Assets/Scripts/UI/ (HUDController, MainMenuUI,
                                   ControlsRulesUI 2-column briefing,
                                   PauseMenuUI + Volume Sliders, UpgradeMenuUI,
                                   GameOverUI, IntroWaveformVisualizer)
  2D Pixel Art, Animations &      Assets/Art/Sprites/ (Point, Uncompressed,
  UtilityFunctions                Clamp, Multiple) | Assets/Animations/
                                  Assets/Scripts/Core/UtilityFunctions.cs
                                  Assets/Scripts/Core/AnimatedVFX.cs
  Audio System & Unscaled         Assets/Scripts/Audio/AudioManager.cs
  Volume Ducking / Crossfade      (Menu/Game/End BGM, Pause/Upgrade/VO ducking,
                                   ChangeMusicVolume, ChangeSFXVolume, Click.ogg)
  ParticleSystem, TrailRenderer   Assets/Scripts/Core/ParticleSpawner.cs
  & ParticleSpawner               Assets/Prefabs/Player/Player.prefab (DashTrail)
                                  Assets/Prefabs/VFX/VFX_*.prefab (World space,
                                   URP2DSpriteUnlit.mat, zero Light2D)
  Coroutines (IEnumerator)        PlayerController (Thruster Dash + cooldown),
                                  ControlsRulesUI (intro), GameManager (delayed
                                  Game Over), PlayerHealth (i-frames),
                                  PlayerDeathVisual (unscaled spark loop),
                                  EnemyBase (hit flash), DasherEnemy,
                                  ExplodingEgg, GameOverUI (fade-in)
  Smooth Camera Follow (Lerp)     Assets/Scripts/Core/CameraController.cs
  PlayerPrefs Persistency         Assets/Scripts/Core/SaveData.cs
                                  (BestWave, BestKills, MusicVolume, SFXVolume)
  Inspector Attributes &          [Header], [Tooltip], [Range], [Min], [Space],
  OnValidate()                    [RequireComponent], and OnValidate() across
                                  core scripts and ScriptableObject configs


5. GEN AI USAGE DISCLOSURE (STUDENT PLACEHOLDER)
--------------------------------------------------------------------------------
  [TODO - Fill in before submission as required by course 203.7000 syllabus:]
  - Tools used          : [e.g., Antigravity / Nano Banana / audio tools]
  - Art & Audio scope   : [Describe which sprites, backgrounds, or audio clips
                           were generated vs. manually edited or sourced]
  - Code & Architecture : [Describe how AI assistance was used for scripting,
                           refactoring, or debugging, and confirm you reviewed
                           and understand all code in the repository]


6. PROJECT FOLDERS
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
