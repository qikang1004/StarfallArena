# Starfall Arena Mobile · 0.5.2

Unity 2022.3.62f3c1 · Android · Landscape · Offline, one player against one AI opponent. The [browser demo](../README.md) has its own rules.

中文设计文档 · [英雄、技能与商店设计手册](docs/GAME_DESIGN.md) · [整局基线、调平记录与原型模板](docs/BALANCE.md)

## Install and play

The test APK is `output/mobile/StarfallArena.apk` (package `com.starfallarena.mobile`, version 0.5.2, version code 8, ARM64, minimum API 23, target API 35). The Android Debug signature is for local testing. Open the file on an Android device or use ADB from the repository root. If several devices are connected, specify the test device with `adb -s SERIAL install -r output/mobile/StarfallArena.apk`.

```powershell
adb devices -l
adb install -r output/mobile/StarfallArena.apk
```

1. Open **选择英雄** below the shop. Pick a portrait to read the passive and abilities. Tap **对手** to cycle through six opponents. The default is 星宝 against 焰角, who uses the Starbud kit. Confirming a selection resets the match, including purchases. Back keeps the original match.
2. Spend the starting 500 gold in **商店**. Shopping pauses the simulation. Move, attack, cast, begin charging or recall to start the clock. Hold the left stick to move while your other thumb aims. Tap an enemy to pursue it or hold the crossed swords to attack.
3. Push any of the three lanes, break a tower to unlock the enemy crystal and destroy the crystal to win. Death sends the hero back to base after seven seconds. **重新开始** and **再来一局** keep both picks. **换人重开** and **更换英雄** reopen selection.

## Skills 2.0

| Hero | What to try |
| --- | --- |
| 星宝 · Starbud | Place W on the path of Q to detonate the anchor. Save anchors for a stronger R finale. At three stacks Q bounces once more. Tap E again to return through the gate. |
| 炽尾 · Ember | Close with E and attack the burning target. Turn during the three Q strikes. Time W against a hero hit to counter. At 100 fury the next skill is stronger. R leaves a burning trail. |
| 澜音 · Tide | Q seeks a nearby enemy hero. Place W to heal allies and slow enemies. E and R pull harder through water. Three stacks empower the next cast. |
| 逐风 · Gale | Land four basic attacks to empower the next shot. Hold Q for up to 1.4 seconds, then release to pierce enemies. Tap W and pick an enemy. Roll with E and attack within four seconds for a second arrow. Tap R and drag on the battlefield to place five volleys. |
| 岩芽 · Moss | Knock enemies back with Q, drag W to place a wall and root with E. R jumps into a stone enclosure. Break a segment to escape. Time out of combat restores health. |
| 夜刃 · Dusk | Aim Q through a target on both passes. W leaves a moving decoy. E swaps with it or dashes and leaves a short-lived shadow for a free swap. R hunts a marked or injured enemy hero. Attack at three marks to exploit the weakness. |

Most skills aim automatically on tap. Drag a directional skill to override the heading, or drag a ground skill to set its centre. A movement flick starts at 24 HUD units, other drags at 18. Continuing past the aim ring keeps the cast active. Release inside the upper-right **×** to cancel. Move back out to resume aiming. Self casts, return jumps and swaps keep their fixed targets.

Gale W and R wait for a second touch after a tap. Tap the same button or **×** to back out, or drag directly from the skill button to aim in one gesture. W speeds up attacks against the marked enemy. R follows that mark while it stays inside the outer ring. The inner ring shows the next impact. E follows the movement stick. With the stick at rest, tap E to roll backwards or flick E to choose a direction.

For Gale W and Dusk R, you can also hold the skill and tap a target with the other finger. Releasing in place checks only that target. If it is out of range, dead or ineligible, the cast costs no mana and starts no cooldown.

## Implementation

- [HeroRoster.cs](Assets/Scripts/Core/HeroRoster.cs) holds the 24 skill configurations. [HeroAbilities.cs](Assets/Scripts/Core/HeroAbilities.cs) validates casts. Six hero executors share [hit and control rules](Assets/Scripts/Core/SkillExecutor.cs), [timed effects](Assets/Scripts/Core/SkillEffects.cs) and [summon and wall handling](Assets/Scripts/Core/Summons.cs). [HeroAI.cs](Assets/Scripts/Core/HeroAI.cs) chooses actions from combat state.
- The simulation runs at 30 Hz. The HUD and 3D view read the simulation, including the first collision, moving mark, charge, gate, walls and summon lifetimes. `SkillRaycaster` preserves a flick's origin when a touch begins and ends in one frame. `HeroMotion` animates the models. `BattleEffects` draws active effects and brief hit cues through a reusable `SpellMesh`.
- [HeroAtlas.png](Assets/Resources/HeroAtlas.png) contains the project's model renders and portraits. [SkillAtlas.png](Assets/Resources/SkillAtlas.png) holds 30 original icons. Each row follows `HeroId`, with the passive then Q, W, E and R. See the [font license](Assets/Resources/FontLicense.txt) for the Chinese glyph subset.
- Gale's [procedural meshes](Assets/Scripts/View/ArenaArt.Gale.cs), [bow rig](Assets/Scripts/View/GaleRig.cs), five icons and synthesized combat cues are original project assets. The [wind effects](Assets/Scripts/View/BattleEffects.Gale.cs) share the combat mesh. The [simulation](Assets/Scripts/Core/GaleSkills.cs) controls the roll, the separate second hit and each rain impact. Each basic attack triggers one draw on launch, even if the enemy parries or both arrows hit.
- The 0.5.2 wind pass adds four original masks in [GaleWind.png](Assets/Art/GaleWind.png), generated by the editable [bake script](Tools/bake_gale_wind.py). [SpellMesh.cs](Assets/Scripts/View/SpellMesh.cs) writes brush UVs into the existing reusable mesh, while [Strokes.shader](Assets/Art/Strokes.shader) samples the masks with premultiplied alpha. The layers have separate jobs: charge flow, projectile body, mark wings, hit flash, and volley landing. They read the simulation's actual charge, mark, projectile and impact events.

## Build and checks

Run from the repository root. The script uses the Tuanjie Unity editor at `D:\Program Files\cowork\2022.3.62f3c1\Editor\Unity.exe` and its Android SDK, NDK and OpenJDK modules. Pass `-Editor` to use another installation. Close any other Unity instance using this project.

```powershell
dotnet run --project mobile/CoreHarness/CoreHarness.csproj -c Release
$env:STARFALL_RECORD='1'
powershell.exe -NoProfile -File mobile/build-android.ps1 -Test
Remove-Item Env:STARFALL_RECORD
```

The first command runs only the portable simulation. The build script repeats it, runs EditMode and PlayMode sequentially, builds the APK and checks its signature, alignment, package name and ARM64 ABI. Recording is optional. Reports are in `output/EditMode.xml`, `output/PlayMode.xml` and `output/android-build.log`. Phone and tablet views are in `output/mobile-1560.png`, `output/mobile-1200.png` and `output/gale/hud-*.png`. Recording adds 16 frames per hero under `output/heroes/`, 96 Starbud frames under `output/combat/`, and the posed meshes and 100 Gale combat frames under `output/gale/`. The 0.5.2 pass also records the 100-frame wind sequence, the overlap scene and Android touch states under `output/gale-vfx/`. Local APKs and previews stay out of Git.

The 0.5.2 run passed the portable harness, all 3 EditMode tests and 43 PlayMode tests, including bow alignment, parries, two-finger input, quick flicks, charge interruptions, all 24 cancellations, invalid target selection, empowered double arrows, five volleys, switching heroes, restarting and match results. The harness covers 12 fixed-input matches, a 6 × 6 AI matrix and 240 death and respawn cycles. The VFX review found 100 changing Gale frames, 12/12 phone and tablet states, 2/2 overlap states, no magenta shader failures and one shared combat mesh.

The installed APK matched the local build on the API 36 emulator at 2340 × 1080. Single-touch checks covered Gale selection, cancelling W, marking enemies, rolling and firing, releasing a fully charged Q, dragging R, cooldowns and four restarts. Local previews in `output/mobile/` include `Gale-0.5.2.png`, `Gale-0.5.2.gif` (Unity recording at 60 ms per frame) and the Android captures under `output/gale-vfx/android/`. The APK SHA-256 is `B58C3C4921F3519A3CB8DE1F3A16CFB60DB7149F6E2ADA9CB4787795DCAF6391`. See [test results and device coverage](docs/BALANCE.md#整局基线) and [project standards](../AGENTS.md).

## Remaining validation

An API 36 emulator uses ARM64 translation and software graphics. Measure cold start, two-thumb feel, latency, frame times, GC and repeated-restart memory on a physical phone and tablet. A store release needs a separate release signature. Current tests cover offline Android play.
