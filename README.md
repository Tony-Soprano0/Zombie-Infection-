# Zombie Infection (Unity 6, 2D side-scrolling platformer, non-commercial fan project)

You play **the Subject**, a lab experiment that breaks out of a research tower in Night City.
You run and jump through seven floors from left to right, stomp and bite the staff, survive security, beat
**Adam Smasher**, then take down **the Director**.

## Watch the Trailer

[![Watch the trailer](https://img.youtube.com/vi/9ZC2-KKcpQ0/maxresdefault.jpg)](https://youtu.be/9ZC2-KKcpQ0)

## Play it now
Run `Build/ZombieInfection.exe` (Windows). The window opens at 1280x720.

| Key | Action |
|---|---|
| A / D (arrows) | move |
| Space (W / Up) | jump: hold it for a full jump, tap it for a short hop |
| J | Scratch: fast, low damage |
| K | Bite: slow, high damage, triple damage on a stunned Smasher |
| Esc | pause |
| Gamepad | left stick, A jump, X scratch, Y bite, Start pause |

Test switches:
- `ZombieInfection.exe -floor 5` starts directly on floor 5.
- `-autoplay` runs a small bot that heads right, jumps and scratches. Use it to check that a level can be crossed.
- `-shot file.png` saves a screenshot after 6 seconds.

## Open in the Unity Editor
1. In Unity Hub, choose **Add** and select this `ZombieInfection` folder. Use Unity 6000.6.12f1 or another Unity 6 version.
2. Run **Zombie Infection > Build Everything**. This creates or recreates:
   - layers and the collision matrix
   - sprite and audio import settings
   - generated textures and music
   - tiles, the hero Animator Controller and all prefabs
   - the seven `FloorData` assets
   - the three scenes and Build Settings
3. Open `Assets/Scenes/MainMenu.unity` and press Play.

### Manual step: the AudioMixer (optional, about 2 minutes)
A Unity AudioMixer asset can't be created reliably from a script. The game still has full sound without one, because
`AudioManager` then sets the volume on the two AudioSources directly. To use a mixer as the spec asks:
1. In the Project window, open `Assets/Audio`, right-click and choose **Create > Audio Mixer**. Name it exactly **MainMixer**.
2. Open it (Window > Audio > Audio Mixer). Select **Master**, click **+** next to Groups, and add a group called **Music**.
   Select Master again and add a second group called **SFX**.
3. Select the **Music** group. In the Inspector, right-click **Volume** and choose **Expose 'Volume' (of Music) to script**.
   Do the same for **SFX**.
4. In the Audio Mixer window, open **Exposed Parameters** (top right). Rename the two parameters to **MusicVolume** and **SFXVolume**.
5. Run **Zombie Infection > Build Everything** again. The builder finds `MainMixer.mixer` and routes the AudioSources into
   the Music and SFX groups. The sliders then use `dB = 20 * log10(value)`, where value is never below 0.0001.

## How a floor works
- **Goal:** take down at least the required number of staff (counter at the top right), then walk into the **lift** at
  the right end. On floor 7, Adam Smasher and the Director must also be down.
- **Stomp:** land on a staff member to take them down and bounce. Hold Space for a higher bounce.
  Touching armed staff from the side hurts. Bosses only take a little damage from stomps and can't be finished by them.
- **Supply crates `?`:** hit them from below with your head. They give serum vials (score) or a med-kit (health).
- **Checkpoints:** flags, one about halfway on every floor. Floor 7 has one before Smasher and one before the Director.
  A checkpoint stores:
  - position, score, takedowns, time left and the keycard
  - every staff member, crate, vial, door and turret already used or removed

  It is saved to disk.
- **Losing:** health reaches 0, you fall into a pit, or the timer reaches 0.
  - **Retry from checkpoint** gives full health, and the boss is back at full health.
  - **Timer out** restarts the floor from the beginning and clears the checkpoint.
- **Saving:** a save happens when you activate a checkpoint or complete a floor, and when you move a volume slider.
  A missing or damaged save starts a new game instead of crashing.
  The main menu has Continue (only shown if a save exists), New Game (asks before erasing) and Level Select (unlocked floors only).

### The seven floors
| # | Area | New idea |
|---|---|---|
| 1 | Holding Cells | Tutorial with Scientists only |
| 2 | Test Labs | Lab Runners (fast), pistol Guards (low shots you jump over), moving platform |
| 3 | Drug Storage | Sedative gas slows you |
| 4 | Security Wing | Keycard door (a guard drops the card), laser grids that switch on and off |
| 5 | Armoury | Heavies (shotgun: short range, high damage), destroyable auto turrets |
| 6 | Weapons Division | Laser Troopers (aiming line, then a beam) |
| 7 | Director's Office | Adam Smasher, then the Director |

**Adam Smasher** is about 3x the Subject's height. When you reach him, the gates close, the screen darkens, a heavy sound
plays, his door opens and his name appears. He cycles through three attacks, each with a warning first:
1. **Charge.** He crouches and scrapes the floor, then rushes across the arena. While charging his collider is only
   **1.25 units tall**, and the Subject's jump is **2 units**, so you can jump over him. If he hits the wall he is
   **stunned** for 3 s, and Bite does triple damage.
2. **Gunfire burst.** A red line shows the shots at knee height. Jump them.
3. **Ground slam.** He leaps, the floor glows, he lands and sends a shockwave both ways. Jump it.

Below half health he is enraged: faster, with shorter warnings, and he flashes red.

**The Director** alternates between three moves:
- **Laser:** an aiming line that locks, then fires.
- **Pistol:** three low shots.
- **"Security!":** two guards run in from the edges of the arena, with at most 3 alive.

## Levels as text
Every floor is text in a `FloorData` ScriptableObject (`Assets/Generated/Data/FloorN.asset`, field **Level Text**).
You can edit it in the Inspector. `Level.cs` reads it into `tiles[x, y]`:
- Text row `r` becomes `y = height - 1 - r`, so the top line of the text is the top of the level.
- World-to-cell conversion uses `Mathf.FloorToInt`.
- `InBounds` is checked before reading the array.

`LevelBuilder` draws `#` with a Unity **Tilemap** plus a TilemapCollider2D merged by a CompositeCollider2D. It picks
each ground tile from its neighbours (auto-tiling). One-way platforms use a PlatformEffector2D.

```
#  ground / wall       -  one-way platform     =  moving platform     .  empty (no floor below = pit)
?  crate (vials)       M  crate (med-kit)      o  serum vial          @  start
L  lift (goal)         K  checkpoint flag      |  boss arena gate
S  Scientist   R  Lab Runner   G  Guard   Y  Guard with keycard   H  Heavy   T  Laser Trooper
A  Adam Smasher        D  Director
g  sedative gas        x  laser grid           U  auto turret         C  security door
```
The builder makes each floor from hand-written chunks (`Assets/Editor/BuilderLevels.cs`), following these jump rules:
- steps of at most 1 tile
- gaps of at most 4 tiles
- crates 2 tiles above the floor, with free space under them
- moving-platform tops 1 tile above the ledge

Every floor is at least 5 screens wide. Floor 1 is about 186 tiles; a screen is 20.

## Jump design
`JumpDesign` (static) turns the designer's numbers into physics, using height h = 2 and time to apex t = 0.5:

| Quantity | Formula | Value |
|---|---|---|
| Gravity | −2h / t² | −16 |
| Jump speed | 2h / t | 8 |
| Gravity scale | gravity / Physics2D.gravity.y | ≈ 1.63 |

Run speed is 6, so one jump covers about 6 tiles on flat ground. Other movement details:
- 0.1 s coyote time and a 0.12 s jump buffer.
- Releasing jump early cuts the rise, which gives a short hop.
- Input is read in `Update`, queued, and used in `FixedUpdate`.
- Movement uses `Rigidbody2D.linearVelocity`, with rotation Z frozen.

All the numbers are in `Assets/Generated/Data/PlayerTuning.asset` (ScriptableObject) and can be edited while playtesting.

## Animation
The hero uses an Animator Controller (`Assets/Generated/Animation/Hero.controller`):
- **States:** Idle, Run, Jump, Fall, Scratch, Bite, Hurt.
- **Parameters:** `Speed`, `VelocityY` and `Grounded`. They are set every frame from the body's **real** velocity.
- **Movement transitions:** Has Exit Time off, duration 0.
- **Any State transitions:** Can Transition To Self off.
- The sprite flips to face the direction of movement.

The staff use a small `SpriteAnimator` component, because each type only needs a few poses.

## Playtesting data
`PlaytestLog` writes `playtest_log.json` to `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Zombie Infection\`. It records:
- every death: floor, x/y position, cause and tester
- deaths per 10-unit zone of each floor. A death at the very end of a level is clamped into the last zone, so it can't go out of range.
- the number of distinct testers. Each computer gets a random id; no personal data is stored.
- completions and best time per floor

The zone size is editable in the Inspector. The floor rules (timer, required takedowns) live in the FloorData assets.

## Deviations from the spec (and why)
- **Sprites use PPU 180 and Bilinear filtering instead of PPU 16 and Point.** The free art is high-resolution vector-style
  (192x256 characters, 64 px tiles), not 16 px pixel art. Point filtering and PPU 16 would make it blurry or huge. The
  character pivot is still **Bottom Center** (feet), and tiles are exactly 1 unit (64 px at PPU 64).
- **Staff use `SpriteAnimator` instead of one Animator Controller per enemy type.** The hero uses a full Animator as required.
- **AudioMixer:** it must be created by hand (see the steps above). There is a fallback, so the game always has sound.

## Classes and course concepts
| Class | Course concept |
|---|---|
| GameManager | Singleton, game state machine, win/lose checks |
| ZombieController | Physics movement, jump design, input buffering, overlap checks (stomp) |
| ZombieAttack | Cooldowns, overlap boxes, interfaces (IDamageable) |
| ZombieHealth | Encapsulation (all damage goes through it), events |
| Survivor / ArmedSurvivor / AdamSmasher / Director | Inheritance and polymorphism |
| SurvivorState + 5 states | State pattern (Enter / Update / Exit) |
| SurvivorDetection | Raycasts and line of sight |
| ScoreEvents | Observer pattern (C# events) |
| HUDController | UI: event-driven, polled timer, filled image |
| ScreenManager, SceneLoader, RunData | Menus, scene flow, static data between scenes |
| SaveSystem, SaveData, CheckpointData | Saving with JsonUtility and PlayerPrefs |
| Level, LevelBuilder, FloorData | Levels as text, ScriptableObjects, Tilemaps |
| JumpDesign, PlayerTuning | Turning designer values into physics, ScriptableObject tuning |
| AudioManager, SoundLibrary | AudioSources (music loop and PlayOneShot), AudioMixer in dB |
| CameraFollow, Parallax | Orthographic camera follow and clamping, parallax |
| PlaytestLog | Playtesting metrics |

## Changes compared with the CRC cards
**Kept (same names and responsibilities):**
GameManager, ZombieController, ZombieAttack, ZombieHealth, Survivor, ArmedSurvivor, SurvivorDetection,
SurvivorState, IdleWanderState, PatrolState, FleeState, AttackState, InfectedState, ScoreEvents, HUDController,
ScreenManager, Checkpoint, SaveSystem.

**Changed:**
- **ZombieController** is now side-view. It adds gravity, a jump with coyote time and buffering, stomp bounces,
  head hits on crates, pits, slowing from gas, and moving platforms.
- **Survivor** gains:
  - `ShouldTurn()`: walls and platform edges, used by PatrolState and FleeState
  - `OnStomped()`
  - `canBeStomped` and `hurtsOnContact`
  - `carriesKeycard`
  - `SetDormant()` and `SetVisible()` for boss intros
- **ArmedSurvivor** gains three weapon types (pistol, shotgun, laser), each with a warning (telegraph).
- **GameManager** gains:
  - the states Story, Paused and BossIntro
  - the checkpoint snapshot and its removed-object ids
  - the keycard and the lift rule
  - the time bonus
- **ScreenManager** handles every panel in all three scenes, including Continue, New Game confirm, Level Select,
  Settings, Retry from checkpoint and Restart floor.

**New classes:**
- **Data and saving:** GameState, RunData, SceneLoader, FloorData, PlayerTuning, JumpDesign, IDamageable, SaveData, CheckpointData.
- **Level:** Level, LevelBuilder, LevelArt, Solid.
- **Level objects:** MovingPlatform, SupplyCrate, Vial, Medkit, Keycard, Lift, BossArena, BossGate.
- **Hazards and attacks:** Projectile, Shockwave, SedativeGas, LaserGrid, AutoTurret, SecurityDoor.
- **Bosses:** AdamSmasher, Director.
- **Animation, audio and effects:** SpriteAnimator, AudioManager, SoundLibrary, Fx, FxParticle, CameraFollow, Parallax, ScreenFader.
- **Testing:** PlaytestLog, CommandLineTools.
- **Editor only:** ZombieInfectionBuilder, MusicGenerator.

## Credits
- **Characters:** Kenney *Toon Characters 1*. CC0.
- **Tiles, crates, flags, gems, doors and keys:** Kenney *New Platformer Pack*. CC0.
- **Lab props:** Kenney *Platformer Pack Industrial*. CC0.
- **Sound effects:** Kenney *Sci-Fi Sounds*, *Impact Sounds*, *Interface Sounds* and *New Platformer Pack*. CC0.
- **Jingles:** Kenney *Music Jingles*. CC0.
- **Music:** synthesised for this game by `Assets/Editor/MusicGenerator.cs` (no third-party music).
- **Font:** Rajdhani by Indian Type Foundry, SIL Open Font License (`Assets/ThirdParty/Fonts/OFL.txt`).
- **Licences:** copies are in `Assets/ThirdParty/Licenses/`.

Non-commercial Cyberpunk fan project. It is not affiliated with CD PROJEKT RED or R. Talsorian Games and uses no official
art, music or logos.
