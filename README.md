**⚠️ AI Disclaimer:** Generative AI was used to assist with creating the 3D models, textures, sounds, and C# code for this mod.

# 🛸 NONZE_DRONE_pack v1.0.0 — Playable Loitering Munitions & FPV Strike Drones

**BepInEx 5.4.x** | **Nuclear Option**

A complete tactical drone warfare pack for Nuclear Option featuring **9 playable loitering munitions and FPV strike drones** mounted on ground vehicles. Launch single drones or multi-drone salvos, fly them in Manual or terrain-following Auto mode with a custom altitude slider, switch between FPV nose cam and 3rd-person orbit, use thermal EO/IR (`WHOT`/`BHOT`), click drones directly on the tactical map, and contend with enemy air defense & EW jamming.

---

## 🧩 Requirements & Compatibility

- **BepInEx 5.4.x**
- **At least one ground vehicle mod** (soft dependency — works with either one independently, or both together):
  - **Atlas 8x8** (Heavy 8x8 launcher racks)
  - **KAR Ground Vehicles** (`MSV`, `LCV25`, `LCV45`, `UGV1`)

---

## 🚁 Drones & Specifications

| Drone | Role | Launch | Cruise Speed | Auto Cruise Alt | Thermal EO/IR | Heavy Rack (Atlas / MSV) | Pickup / Light (LCV25 / LCV45 / UGV1) |
|---|---|---|---:|---:|:---:|---:|---:|
| **FP-5 Flamingo** | Heavy turbojet cruise drone | Instant (RATO) | 900 km/h | 250 – 5000 m | ✅ | 1x (`$22.0m`) | — |
| **Geran-5 Turbojet** | High-speed stealth cruise drone | 85 km/h run-up | 680 km/h | 250 – 6000 m | ✅ | 2x (`$18.0m`) | 1x (`$6.5m`) |
| **Shahed-238 Jet** | Jet delta-wing loitering munition | 80 km/h run-up | 580 km/h | 15 – 5000 m | ✅ | 3x (`$14.0m`) | 1x (`$5.0m`) |
| **Shahed-136 RATO** | Piston loitering munition | Instant (RATO) | 220 km/h | 15 – 4000 m | ✅ | 3x (`$8.0m`) | 1x (`$3.0m`) |
| **FP-1 Strike UAV** | Long-range propeller strike UAV | Instant (RATO) | 210 km/h | 15 – 4000 m | ✅ | 3x (`$9.5m`) | 1x (`$3.4m`) |
| **Lancet-3 (ZALA 52)** | Tube-launched folding X-wing drone | Instant (Pneumatic) | 215 km/h | 15 – 2500 m | ✅ | 18x (`$18.0m`) | 8x (`$8.0m`) |
| **LUCAS UAV** | Electric delta combat UAV | Instant (Catapult) | 260 km/h | 15 – 3000 m | ❌ | 4x (`$5.5m`) | 2x (`$1.8m`) |
| **Gerbera UAV** | Lightweight foam/composite UAV | 55 km/h run-up | 185 km/h | 15 – 3000 m | ❌ | 3x (`$3.5m`) | 1x (`$1.2m`) |
| **FPV Quad RPG-7** | Agile strike quadcopter (PG-7V HEAT) | Instant (Vertical) | 150 km/h | 15 – 1000 m | ❌ | 12x (`$4.5m`) | 2x (`$0.8m`) |

---

## ⚙️ Features & Controls

- **Launch Modes**:
  - **Instant / RATO / Pneumatic / Vertical**: Press **Fire** once to launch immediately (or queue a salvo).
  - **Run-up Launch** (*Shahed-238, Geran-5, Gerbera*): Press **Fire** to arm (safety off), accelerate to the required speed (`55–85 km/h`), and the drone launches automatically.
- **Salvo Selector**: Hold **Left Alt** and click `1..N` on the bottom bar to fire multiple drones sequentially (`1.4 s` interval). Pre-selected map targets are automatically distributed across launched drones.
- **Flight Modes**:
  - **MANUAL**: Click anywhere on screen (ground or sky) to steer; hold **RMB** for free-look, **Mouse Wheel** to zoom.
  - **AUTO**: Terrain-following cruise with obstacle avoidance and a live **Auto Altitude Slider** (`15 m` up to `6000 m` depending on drone). Includes automatic **go-around** if a target is behind the drone and **terminal pop-up dive** (`50–100 m`).
- **Optical & Thermal HUD**:
  - Switch between **FPV Nose Cam** and **3rd-Person Orbit Cam** (zoomable).
  - **CCD / WHOT / BHOT** sensor modes on thermal-equipped drones + live **Target Monitor** PIP display + right-side clickable **Map Targets** & **Engaged by Drones** list.
  - **Unit Control** switcher on the left to jump between your launch vehicle and any airborne drone.
- **Tactical Map & Spectator**:
  - All airborne drones appear on the tactical map (purple for player-owned, faction color for AI).
  - Click any drone icon on the map to take control (if alive in vehicle) or orbit/spectate it (even after ejecting).
- **EW Jamming & Air Defense**:
  - Drones have realistic RCS/visibility and can be intercepted by enemy SAMs and SHORAD.
  - Enemy EW / RADOME jammers degrade the video feed (`NO SIGNAL`); low-cost drones lose link and crash, while INS/thermal drones continue with slight terminal drift.
- **Base Rearming**: Park and stop near a friendly airbase or rearm point to reload depleted launchers with a live countdown bar.

---

## 📥 Installation

1. Install **BepInEx 5.4.x** for Nuclear Option.
2. Install **Atlas 8x8** and/or **KAR** ground vehicle mod.
3. Download `NONZE_DRONE_pack.dll` from [Releases](https://github.com/nonze-inz8/Drone-Pack/releases/latest) and place it in:
   ```
   Nuclear Option/BepInEx/plugins/NONZE_DRONE_pack.dll
   ```
4. Full specs & illustrated manual: see `NONZE_DRONE_pack_Documentation.pdf` in the release.

---

## 🔧 Configuration

Generated automatically after first launch in `BepInEx/config/nonze.dronepack.cfg`:
- `LaunchSpeedKmh` — default run-up launch threshold (`80 km/h`)
- `ClimbSeconds` — climb phase duration (`2.5 s`)
- `WarheadYield` — global warhead yield multiplier
- `RearmSeconds` — base rearm duration (`25 s`)

---

## 💬 Feedback & Bug Reports

Open an issue on GitHub or reply in Discord with your `BepInEx/LogOutput.log`.
