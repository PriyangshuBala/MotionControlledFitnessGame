# LaserFit MVP — Complete Project

A motion-controlled fitness game. Your Android phone is the sword handle; a Windows PC runs the game. Swing your arm to slice cubes flying at you. Fast swings only — taps don't count.

Everything is code: there are no scenes to wire, no prefabs, no assets. Each project has exactly ONE manual step (add one component to an empty object) and the code builds the rest at startup.

---

## Requirements

- **Unity 6 LTS** (any 6000.x version), installed via Unity Hub
- Both projects must use the **Universal 3D** template (the default) — the laser glow depends on URP bloom
- For the phone app: **Android Build Support** module (with OpenJDK + Android SDK & NDK) added to your Unity install
- An Android phone **with a gyroscope** (check with a free "Sensor Test" app — many budget phones lack one)
- Phone and PC on the **same Wi-Fi network** — or connect the PC to the phone's hotspot

---

## Part A — The PC game (10 minutes, playable with mouse immediately)

1. Unity Hub → New project → **Universal 3D** template → name it `LaserFit` → create it somewhere NOT synced by OneDrive (e.g. `C:\UnityProjects\`).
2. When it opens, drag the **`PCGame/LaserFit`** folder from this package into the **Project window**, onto the `Assets` folder. Wait for the compile spinner (bottom-right) to finish. There must be zero red errors in the Console.
3. In the **Hierarchy**, right-click → **Create Empty** → name it `Bootstrap`.
4. With it selected: **Inspector → Add Component** → type `Game Bootstrap` → add it.
5. Save the scene (Ctrl+S), then press **Play**.

You should see a glowing cyan laser sword over a dark floor. **The game is fully playable right now with the mouse** — the phone is optional at every stage:

| Input | Action |
|---|---|
| Move mouse | Aim the sword (click the Game view once first so it has focus) |
| **Fast** mouse flick through a cube | Slice it |
| `R` | Recenter the sword |
| `Space` / `Enter` | Start round / restart after Game Over |

⚠ **Windows Firewall** will pop up on first Play (the game opens a network port). Click **Allow** — at minimum for **Private networks**. If you accidentally cancel it, the phone will never connect (fix under Windows Security → Firewall → Allow an app).

## Part B — The phone controller app (one-time ~20–30 min, mostly Unity processing)

1. Unity Hub → New project → **Universal 3D** template → name it `LaserFitController`.
2. Drag the **`ControllerApp/LaserFitController`** folder into its `Assets`. Wait for compile, zero errors.
3. Hierarchy → **Create Empty** → name it `Bootstrap` → **Add Component** → `Controller Bootstrap`.
4. Save the scene (Ctrl+S).
5. **File → Build Profiles** (older Unity: Build Settings) → select **Android** → **Switch Platform**. This re-import takes 5–15 minutes, once.
6. In the **Scene List**, click **Add Open Scenes** so your saved scene is included.
7. **Edit → Project Settings → Player** (Android tab) → **Other Settings** → set **Internet Access: Require**. (Orientation is forced to portrait by code.)
8. Click **Build**, save as `laserfit-controller.apk`.
9. Copy the APK to your phone (USB cable, or any file share), tap it, and allow "install from unknown sources" when Android asks.

Tip: you can also test without building — press Play in the controller project's Editor and it streams a slow *simulated* rotation, useful for verifying the network path.

## Part C — Connect and play

1. Start the game on the PC. The **bottom-left of the screen shows the PC's IP address** (e.g. `192.168.1.42`).
2. Open the controller app on the phone, type that IP, tap **CONNECT**. The app remembers it next time.
3. The PC's bottom-left line should switch to `Controller: PHONE` with a packets-per-second count (~55–60).
4. Grip the phone like a sword handle, point it at the screen, tap **RECENTER** (also starts the round).
5. Swing. Big, fast arm movements — the cubes are spread wide and high/low on purpose.

If the network path fails, nothing breaks: the game silently falls back to mouse control within one second, and switches back the moment packets resume.

---

## Tuning knobs (all live-editable in the Inspector during Play mode)

| What | Where (select the object during Play) | Field |
|---|---|---|
| Round length | `Bootstrap` → Game Bootstrap | `RoundSeconds` |
| Left-handed mode | `Bootstrap` → Game Bootstrap | `SwordPivotPosition` (negate X) |
| Sword smoothing vs. snappiness | `SwordPivot` → Sword Controller | `RotationSharpness` |
| "Must swing" speed threshold | `SwordPivot` → Blade Slicer | `MinSliceSpeed` |
| Cube speed / spawn rate / ramp | `Systems` → Cube Spawner | `StartSpeed`, `EndSpeed`, `StartInterval`, `EndInterval`, `RampSeconds` |
| Score & multiplier tiers | edit `Core/ScoreManager.cs` | `PointsPerSlice`, `Multiplier` |
| Motion feels mirrored / axis swapped | `Systems` → Phone Sensor Source | `FlipHandedness`, `AxisFixEuler` — see Troubleshooting |
| UDP port | `Bootstrap` → Game Bootstrap **and** `UdpSensorSender.DefaultPort` in the controller | `ListenPort` |

Inspector changes made during Play mode are lost on Stop — once a value feels right, make it the new default in the script.

## Troubleshooting

| Symptom | Cause → Fix |
|---|---|
| Console error mentioning `Universal Render Pipeline` or everything is pink | Project wasn't created from the **Universal 3D** template. Create a new project with the right template and re-import. |
| Phone says streaming, PC stays on MOUSE | 1) Windows Firewall blocked the game — allow it (Private networks). 2) Router has "AP/client isolation" (very common on campus/hostel Wi-Fi) — turn on the **phone's hotspot** and connect the PC to it instead. 3) Wrong IP — retype exactly what the PC screen shows. |
| `Could not open UDP port 5555` in the Console | Another copy of the game (or another app) holds the port. Close it, or change `ListenPort` on the Bootstrap **and** `DefaultPort` in the controller, rebuild the APK. |
| Swinging left moves the sword right (mirrored) | During Play, select `Systems` → Phone Sensor Source → toggle **FlipHandedness**, tap RECENTER, test. |
| Up/down and twist feel swapped | Same place: set **AxisFixEuler** to `(0,0,0)` or `(-90,0,0)`, tap RECENTER after each change. Phone sensor mounting varies by model; one of the three settings will feel right. Then edit the default in `PhoneSensorSource.cs`. |
| Sword drifts sideways over minutes | Normal gyro yaw drift. Point at the screen, tap RECENTER (or press R). |
| Sword feels laggy | Raise `RotationSharpness` (try 26). Congested Wi-Fi adds latency — hotspot mode is usually the fastest path. |
| Slices not registering | You may genuinely be swinging under the threshold (working as intended — it's exercise). To confirm, lower `MinSliceSpeed` to 1 temporarily. |
| Phone app: "No gyroscope detected" | The phone lacks the hardware. There is no software fix — a different phone is required. |
| APK won't install | Enable "Install unknown apps" for your file manager in Android settings. |

## Architecture map — why each file exists

**PC game (`PCGame/LaserFit/`)**

| File | Role |
|---|---|
| `Core/GameBootstrap.cs` | Composition root. Builds the entire scene and wires every dependency explicitly — the only component placed by hand. |
| `Core/GameManager.cs` | The state machine: Waiting → Playing (timed round) → GameOver → restart. Everything asks it "are we playing?" |
| `Core/ScoreManager.cs` | All scoring rules: points, combo, multiplier tiers. Reacts only to events. |
| `Core/GameEvents.cs` | Static event bus. Cubes announce facts; score/UI/future analytics subscribe. The decoupling seam. |
| `Sensors/ISensorSource.cs` | THE interface. Sword asks "what's my rotation?" — never "which device?". Mouse, phone, future smartwatch all plug in here. |
| `Sensors/MouseSensorSource.cs` | Mouse-driven implementation: full game playable with zero hardware; automatic fallback. |
| `Sensors/PhoneSensorSource.cs` | Converts raw phone quaternions to Unity space + recenter calibration. All motion tuning lives here, in one place. |
| `Sensors/SensorSourceSelector.cs` | Policy: phone when live, mouse otherwise. |
| `Networking/SensorPacket.cs` | The 34-byte wire format (versioned). Identical copy in the controller. |
| `Networking/UdpSensorReceiver.cs` | Background-thread socket → thread-safe "newest packet wins" handoff to the main thread. |
| `Networking/NetworkUtils.cs` | Finds the PC's LAN IP so the HUD can display it. |
| `Gameplay/SwordController.cs` | Eases the sword toward the active source's rotation (framerate-independent smoothing). |
| `Gameplay/BladeSlicer.cs` | Swept-capsule hit detection + the minimum-swing-speed rule that makes it cardio. |
| `Gameplay/Cube.cs` | One target's lifecycle: fly, get sliced (shard burst) or get missed. Broadcasts, never decides. |
| `Gameplay/CubeSpawner.cs` | Lane-based spawning that forces wide arm movement + the difficulty ramp. |
| `UI/GameHud.cs` | All on-screen text, built from code. Pure display; zero game logic. |

**Controller app (`ControllerApp/LaserFitController/`)**

| File | Role |
|---|---|
| `ControllerBootstrap.cs` | Composition root + the whole phone UI (IP field, connect, big RECENTER button). |
| `SensorReader.cs` | Enables and reads Android's fused attitude sensor; editor simulation for desk testing. |
| `UdpSensorSender.cs` | Streams packets at 60 Hz, fire-and-forget. The recenter button just sets a flag bit — the PC decides what it means. |
| `SensorPacket.cs` | Byte-identical copy of the wire format. |

## Known limitations (deliberate MVP scope)

- **Rotation only.** The sword pivots around a fixed hand position; phones cannot track position without drift. This is physics, not a bug.
- No audio yet; no menus beyond the start/game-over screens; one cube type; no object pooling (fine at this object count).
- The phone→Unity axis mapping may need the one-toggle adjustment described above on some devices — sensor mounting genuinely varies between phone models.
