# Starfall Arena Mobile

Native Android prototype for Starfall Arena, built with Unity 2022.3.62f3c1 and C#. The existing browser demo remains available as a separate project.

## Playable build

- Landscape MOBA controls with a left movement joystick and right-side attack and ability controls.
- Q, E, and R use press, drag, and release aiming. W casts a self shield.
- The movement area accepts a touch anywhere in the lower-left catchment area, keeps the first finger as its owner, and supports movement while another finger aims a skill.
- Quick E casts follow the last movement direction. Dragging a skill too far or into the cancel strip cancels it without consuming mana or cooldown.
- Minion damage against heroes is reduced while minion-versus-minion and minion-versus-tower damage remain unchanged.
- Camera follows the hero and the HUD respects device safe areas.
- The Unity scene renders a three-lane arena with bases, towers, minions, jungle monsters, and heroes.
- The portable C# simulation covers combat, abilities, AI, lane waves, towers, jungle, progression, equipment, and match results.

## Build and checks

The Android build script runs the portable simulation harness, Unity EditMode and PlayMode tests, builds the APK, then checks its signature, alignment, application ID, and ARM64 ABI.

```powershell
powershell -NoProfile -File mobile/build-android.ps1 -Test
```

The current tested APK is `output/mobile/StarfallArena.apk` (package `com.starfallarena.mobile`, version `0.2.1`, ARM64, minimum Android API 23). It is debug-signed for direct testing. To install it over USB with Android Debug Bridge enabled:

```powershell
adb install -r output/mobile/StarfallArena.apk
```

You can also copy the APK to the phone and open it there. Android may ask you to allow installation from that file manager.

## Environment

The project was built with the Tuanjie Unity 2022.3.62f3c1 editor installed at `D:\Program Files\cowork\2022.3.62f3c1\Editor\Unity.exe`, with Android SDK/NDK and OpenJDK modules. The build script accepts a different editor path through `-Editor`.

## Remaining work

- Verify touch feel, performance, and multi-touch behavior on a physical Android phone or tablet. The available emulator has recently failed to start Android system services, so its current state does not provide a reliable fresh-play session.
- Continue balancing and polishing the mobile HUD, combat feedback, audio, and equipment flow.
- Produce a release-signed store build after creating and securing a release keystore.
- iOS builds require macOS/Xcode and Apple signing. Multiplayer, accounts, and matchmaking are outside the current offline prototype.