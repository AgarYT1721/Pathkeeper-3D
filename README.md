<div align="center">

<img src="docs/banner.png" alt="Pathkeeper: Path of Demise — M.A.Z.E. Studio Banner" width="100%" />

<br />

### *Shape the labyrinth. Weaponize the floor. Break the raiding party.*

<br />

[![Unity](https://img.shields.io/badge/Unity-6000.3.16f1%20LTS-000000?style=for-the-badge&logo=unity&logoColor=white)](https://unity.com/)
[![C#](https://img.shields.io/badge/C%23-Game%20Systems-239120?style=for-the-badge&logo=csharp&logoColor=white)](https://learn.microsoft.com/en-us/dotnet/csharp/)
[![URP](https://img.shields.io/badge/Render%20Pipeline-URP%2017.3-5C2D91?style=for-the-badge&logo=unity&logoColor=white)](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@latest)
[![Platform](https://img.shields.io/badge/Platform-Windows%20PC-0078D6?style=for-the-badge&logo=windows&logoColor=white)](#system-requirements)
[![Build](https://img.shields.io/badge/Build-PK__WIN__DEV__0.1.0__B261218-E63946?style=for-the-badge)](#build-identity)
[![Studio](https://img.shields.io/badge/Studio-M.A.Z.E.%20Studio-1F2937?style=for-the-badge)](#credits--academic-context)

<br />

[Overview](#-overview) •
[Key Features](#-key-features) •
[Gameplay Loop](#-core-gameplay-loop) •
[Trap Arsenal](#-environmental-hazard--trap-arsenal) •
[Adventurer Classes](#-adventurer-classes--campaign-waves) •
[Architecture](#-system-architecture) •
[GBA & Telemetry](#-game-behavior-analytics-gba--scoring) •
[Controls](#-controls--hotkeys) •
[Getting Started](#-getting-started)

</div>

---

## 🏰 Overview

**Pathkeeper: Path of Demise** is a **2.5D path-construction tower defense game** developed in **Unity 6 LTS** by **M.A.Z.E. Studio**.

Unlike conventional tower defense games where defenders place static turrets along a fixed lane, **Pathkeeper flips both the narrative and the tactical core**:

- **Reverse-Role Perspective:** You play as the **Tower Master**, protecting your Dungeon Core & Treasure Vault from organized guilds of raiding heroes (*Swordsmen, Tankers, Rogues, Priests, Supporters, and the Paladin Champion*).
- **Active Path Manipulation:** Instead of passively building around a predetermined road, you **actively engineer the dungeon's directional tile grid**—rotating directional tiles, swapping tile coordinates with **Dungeon Points (DP)**, routing heroes through mandatory shifting **Checkpoints**, and morphing floor blocks into multi-tier environmental hazards.
- **Empirical Telemetry Ready:** Built from the ground up with an integrated **Game Behavior Analytics (GBA)** engine, After-Action Report (AAR) combat log, local composite-score leaderboard, and automated CSV telemetry export for playtest evaluation and balancing research.

---

## ✨ Key Features

<table>
<tr>
<td width="50%" valign="top">

### 🧭 Guaranteed-Solvable Directional Grid
- **13×9 widescreen 3D tile grid** with smooth ease-out rotation and lift-and-glide tile swapping.
- **Self-avoiding path generator** mathematically guarantees a valid `Start → Checkpoint → Core` route on every map generation without obstacle deadlocks.
- **Strict path validation** enforces mandatory Checkpoint traversal, cycle prevention, immutable fortified stone monolith pillars, and path-length caps (`6 ≤ |P| ≤ 50`).
- **Shifting Checkpoints** relocate after every wave victory, forcing continuous path re-engineering.

</td>
<td width="50%" valign="top">

### 🎥 Dual-Stage 2D ↔ 2.5D Presentation
- **2D Tactical Edit Mode (`Pre-Wave Planning`):** Crisp overhead perspective for rapid tile rotation, DP tile swaps, and trap morphing.
- **2.5D Isometric Action Mode (`Wave Invasion`):** Seamless camera transition with billboarded 2D characters marching across 3D stone architecture.
- **Living Flanking Platforms:**
  - **Left Staging Plateau:** PvZ-style cliffside where the upcoming wave roster visibly gathers before marching across the stone causeway.
  - **Right Treasure Vault:** Low-poly cliffside hoard of gold ingots, crystal gems, treasure chests, and the glowing **Dungeon Core Crystal**.

</td>
</tr>
<tr>
<td width="50%" valign="top">

### 🎭 Hierarchical 2D Puppet Rigs
- Custom multi-part 2D skeletal puppet rigs (`SwordsmanPuppetRig.cs`) with pixel-measured anatomical joint pivots:
  - **Swordsman** *(Red-Jacket Broadsword Adventurer — 6 parts)*
  - **Tanker** *(Blue-Armored Tower Shield Knight — 7 parts)*
  - **Rogue** *(Purple Hooded Masked Assassin — 5 parts)*
  - **Priest** *(Blonde Cleric with Cross Staff — 5 parts)*
- Procedural class-tailored walk cycles, idle breathing, hit-flinch recoil flashes, freeze tinting, soft feathered oval shadows, and death collapse animations.
- Automatic Editor `AssetPostprocessor` (`RigTextureImportSettings.cs`) enforces `NPOTScale = None` to preserve exact 1:1 limb proportions.

</td>
<td width="50%" valign="top">

### 🌍 Biomes, UI & Research Telemetry
- **3 Live-Switchable Biomes (`[M]`):** *Dark Dungeon* (moonlight & flickering torches), *Open Plains* (warm daylight sandstone), and *Molten Abyss* (volcanic obsidian & ember glow).
- **Custom Stone Trap Arsenal Dock:** Right-hand sculpted stone panel with 9 custom hazard icons, hotkeys (`1–9, 0, -`), and top-left Tile Inspector card.
- **Studio Splash & Build Watermark:** Unskippable dark-mode **M.A.Z.E. Studio** intro sequence with procedural audio chime and **Rajdhani SemiBold** technical build overlay (`PK_WIN_DEV_0.1.0_B261218`).
- **After-Action Report (AAR) & CSV Export:** Full damage breakdown by type, armor mitigation metrics, combat event log, and automatic CSV export on campaign end.

</td>
</tr>
</table>

---

## 🔄 Core Gameplay Loop

```mermaid
flowchart LR
    A["🎬 Studio Intro &<br/>Start Menu"] --> B["🧭 2D Pre-Wave Planning<br/>Rotate, Swap & Morph Traps"]
    B --> C{"✅ Path Valid?<br/>Start → Checkpoint → Core<br/>No Cycles • Within Cap"}
    C -- "Invalid" --> B
    C -- "Valid [Space]" --> D["⚔️ 2.5D Wave Invasion<br/>Adventurers March from<br/>Left Staging Plateau"]
    D --> E["🔥 Combat & Status Effects<br/>Hazards, Class Abilities &<br/>Real-Time GBA Logging"]
    E --> F{"🏰 Wave Outcome"}
    F -- "Core HP = 0" --> G["💀 Campaign Defeat<br/>AAR • Local Leaderboard • CSV"]
    F -- "Wave Cleared<br/>(Waves 1–4)" --> H["💰 +50 DP Bonus<br/>Shift Checkpoint &<br/>Refresh Staging Roster"]
    H --> B
    F -- "Wave 5 Cleared" --> I["🏆 Campaign Victory<br/>AAR • Composite Score P_w • CSV"]
```

---

## 💣 Environmental Hazard & Trap Arsenal

Floor tiles can be morphed into **9 specialized environmental hazards** during Pre-Wave Planning and upgraded through **3 Tiers** (**Lv. 1 → Lv. 2: `25 DP`** | **Lv. 2 → Lv. 3: `40 DP`**). Clicking an existing trap with the matching tool or the **Upgrade Tool (`[2]`)** promotes its tier directly.

| Icon | Hotkey | Tool / Hazard | Base Cost | Tier 1 Stats | Tier 2 Stats | Tier 3 Stats | Tactical Role |
| :---: | :---: | :--- | :---: | :--- | :--- | :--- | :--- |
| <img src="Assets/Resources/TrapIcons/Rotate.png" width="34" alt="Rotate" /> | **`1`** | **Rotate / Clear** | `Free` | Rotates tile 90° clockwise | — | — | Core path-shaping mode |
| <img src="Assets/Resources/TrapIcons/Upgrade.png" width="34" alt="Upgrade" /> | **`2`** | **Upgrade Tool** | `25 / 40 DP` | Upgrades Lv.1 → Lv.2 (`25 DP`) | Upgrades Lv.2 → Lv.3 (`40 DP`) | Max Tier | Escalates choke-point lethality |
| 🗡️ | **`3`** | **Spike** | `20 DP` | `40` instant physical DMG | `65` instant physical DMG | `100` instant physical DMG | Reliable direct burst damage |
| <img src="Assets/Resources/TrapIcons/Burn.png" width="34" alt="Burn" /> | **`4`** | **Burn** | `25 DP` | `25` burst + `8 DPS` (`3.5s`) | `40` burst + `15 DPS` (`4.5s`) | `65` burst + `25 DPS` (`6.0s`) | Hybrid burst & fire DoT |
| <img src="Assets/Resources/TrapIcons/Poison.png" width="34" alt="Poison" /> | **`5`** | **Poison** | `25 DP` | `10 DPS` *(Permanent)* | `18 DPS` *(Permanent)* | `28 DPS` *(Permanent)* | Long-path attrition *(until cleansed)* |
| <img src="Assets/Resources/TrapIcons/Freeze.png" width="34" alt="Freeze" /> | **`6`** | **Freeze** | `30 DP` | `2.0s` complete root (`0x` speed) | `3.2s` complete root | `4.5s` complete root | Stalls threats inside DoT zones |
| 🟤 | **`7`** | **Slow (Mud)** | `20 DP` | `65%` slow (`0.35x`, `3.5s`) | `80%` slow (`0.20x`, `5.0s`) | `90%` slow (`0.10x`, `7.0s`) | Maximizes hazard dwell time |
| <img src="Assets/Resources/TrapIcons/Bleed.png" width="34" alt="Bleed" /> | **`8`** | **Bleed** | `25 DP` | `25×` distance DMG (`4.5s`) | `40×` distance DMG (`6.0s`) | `60×` distance DMG (`8.0s`) | **Anti-Rogue** kinetic movement DoT |
| <img src="Assets/Resources/TrapIcons/Curse.png" width="34" alt="Curse" /> | **`9`** | **Curse** | `35 DP` | `-35%` permanent armor shred | `-60%` permanent armor shred | `-100%` permanent armor shred | **Anti-Tank / Anti-Paladin** counter |
| <img src="Assets/Resources/TrapIcons/Static.png" width="34" alt="Static" /> | **`0`** | **Static** | `20 DP` | `20` shock + `45%` slow (`2.5s`) | `35` shock + `60%` slow (`3.5s`) | `55` shock + `75%` slow (`5.0s`) | Shock burst + friction slow |
| <img src="Assets/Resources/TrapIcons/Pitfall.png" width="34" alt="Pitfall" /> | **`-`** | **Pitfall** | `50 DP` | `120` massive abyss DMG | `200` massive abyss DMG | `350` massive abyss DMG | High-cost finisher for bosses & elites |

> **Economy Rules (`EconomyManager.cs`):** Starting DP is **`100 DP`**. Swapping two non-locked tiles via **Right-Click** costs **`10 DP`**. Clearing a wave awards **`+50 DP`**, supplemented by kill bounties from defeated adventurers.

---

## 🛡️ Adventurer Classes & Campaign Waves

Six distinct enemy classes invade across a **5-wave campaign**, targeting your **10 HP Dungeon Core**:

<div align="center">
<table>
<tr>
<td align="center" width="25%">
<img src="docs/characters/Swordsman.png" height="165" alt="Swordsman" /><br />
<strong>⚔️ Swordsman</strong><br />
<sub>Balanced Vanguard<br />6-Part Puppet Rig</sub>
</td>
<td align="center" width="25%">
<img src="docs/characters/Tanker.png" height="165" alt="Tanker" /><br />
<strong>🛡️ Tanker</strong><br />
<sub>Armored Shield Wall<br />7-Part Puppet Rig</sub>
</td>
<td align="center" width="25%">
<img src="docs/characters/Rogue.png" height="165" alt="Rogue" /><br />
<strong>🗡️ Rogue</strong><br />
<sub>High-Speed Assassin<br />5-Part Puppet Rig</sub>
</td>
<td align="center" width="25%">
<img src="docs/characters/Priest.png" height="165" alt="Priest" /><br />
<strong>✝️ Priest</strong><br />
<sub>Cleansing Cleric<br />5-Part Puppet Rig</sub>
</td>
</tr>
</table>
</div>

| Class | Max HP | Armor | Base Speed | Special Ability | Visual Rig | Recommended Counter |
| :--- | :---: | :---: | :---: | :--- | :--- | :--- |
| **⚔️ Swordsman** | `100` | `0%` | `1.0x` | Balanced frontline vanguard | 2D Puppet Rig *(6 parts)* | Spike, Burn, Poison |
| **🛡️ Tanker** | `200` | `50%` | `0.6x` | Heavy physical damage mitigation | 2D Puppet Rig *(7 parts)* | **Curse** + Poison / Pitfall |
| **🗡️ Rogue** | `60` | `0%` | `1.8x` | High-speed evasion rush | 2D Puppet Rig *(5 parts)* | **Bleed** + Freeze / Static |
| **✝️ Priest** | `75` | `0%` | `0.9x` | **Cleansing Aura** — heals ally within `3.5u` (`<75% HP`) for `+40 HP` & purges debuffs *(1×)* | 2D Puppet Rig *(5 parts)* | High burst Spike / Pitfall |
| **🎵 Supporter (Bard)** | `80` | `5%` | `1.0x` | **Inspirational Buff** — casts up to 2× party buffs (`+40%` Speed, `+20%` Armor, or `+30 HP` heal within `3.5u`) | 2.5D Chibi Sprite | Freeze + AoE Burn / Poison |
| **👑 Paladin (Boss)** | `350` | `40%` | `0.7x` | **Lay on Hands** — triggers at `<50% HP` to cleanse all debuffs & restore full `350 HP` *(1×)* | 2.5D Chibi Sprite | **Curse** + Freeze + Lv.3 Pitfall |

<details>
<summary><strong>📜 View Complete 5-Wave Raid Roster</strong></summary>

<br />

| Wave | Raid Name | Total Units | Party Composition |
| :---: | :--- | :---: | :--- |
| **Wave 1** | *Scout Party* | `6` | `4× Swordsman`, `2× Rogue` |
| **Wave 2** | *Armored Incursion* | `7` | `3× Swordsman`, `2× Tanker`, `2× Rogue` |
| **Wave 3** | *Organized Raid Party* | `7` | `2× Tanker`, `2× Swordsman`, `1× Supporter`, `1× Priest`, `1× Rogue` |
| **Wave 4** | *Elite Guild Expedition* | `10` | `3× Tanker`, `3× Rogue`, `2× Priest`, `2× Supporter` |
| **Wave 5** | *Final Boss Raid* | `8` | `1× Paladin Champion`, `2× Tanker`, `2× Priest`, `1× Supporter`, `2× Rogue` |

</details>

---

## 🏗️ System Architecture

Pathkeeper follows a modular, decoupled singleton-and-event architecture cleanly separated into **9 script domains** (`33 C# scripts` total):

```mermaid
flowchart TD
    subgraph Core["🎮 Core Campaign & Stage Flow"]
        SM[StartMenu & StudioIntroController]
        GSM[GameStageManager<br/>2D Edit ↔ 2.5D Action]
        WM[WaveManager<br/>5-Wave Campaign & Core HP]
    end

    subgraph World["🧭 Grid, Environment & Visuals"]
        GM[GridManager<br/>13×9 Path Solver & Validator]
        TB[TileBlock & TileProperty<br/>3-Tier Hazards & Triggers]
        MTM[MapThemeManager<br/>3 Live Biomes & Lighting]
        PLAT[EnemyStagingPlatform &<br/>DungeonVaultPlatform]
        VFX[TeaserHazardVisuals &<br/>PathVisualizer & FloatingText]
    end

    subgraph Units["⚔️ Economy, Input & Adventurers"]
        SEL[SelectionManager & InputHelper]
        ECO[EconomyManager & TrapShopManager]
        EN[Enemy & EnemyPathFinding]
        RIG[SwordsmanPuppetRig & EnemySpawner]
    end

    subgraph Analytics["📊 HUD, Scoring & GBA Telemetry"]
        HUD[InGameHUD & BuildVersionWatermark]
        GBA[CombatAnalyticsManager<br/>AAR Logs & CSV Exporter]
        LB[LeaderboardManager<br/>Local Composite P_w Ranking]
    end

    SM --> GSM
    GSM <--> WM
    SEL --> GM
    SEL --> ECO
    ECO --> TB
    GM --> TB
    GM --> VFX
    WM --> PLAT
    WM --> EN
    EN --> RIG
    TB --> EN
    EN --> GBA
    ECO --> GBA
    WM --> GBA
    GBA --> HUD
    LB --> HUD
    MTM --> GM
```

<details>
<summary><strong>📂 Complete Codebase Directory Structure (33 Scripts)</strong></summary>

```text
Pathkeeper 3D/
├── Assets/
│   ├── Editor/
│   │   └── RigTextureImportSettings.cs      # Auto-enforces NPOTScale=None & alpha transparency on rig PNGs
│   ├── Resources/
│   │   ├── AdventurerRigs/
│   │   │   ├── Swordsman/                   # 6 sliced puppet limbs (Head, Torso, Legs, Arms)
│   │   │   ├── Rogue/                       # 5 sliced puppet limbs (HeadTorso, Legs, Arms)
│   │   │   └── Priest/                      # 5 sliced puppet limbs (Head, Torso, Legs, BackStaffArm)
│   │   ├── SwordsmanRig/                    # 7 sliced Tanker Shield Knight limbs
│   │   ├── Fonts/
│   │   │   └── Rajdhani-SemiBold.ttf        # Technical build watermark typography
│   │   ├── TrapIcons/                       # 9 custom 256×256 trap & action icons
│   │   ├── UI/                              # StoneDockVertical.png & StoneDockHorizontal.png
│   │   ├── MazeStudioLogo.png               # Inverted white-on-transparent studio emblem
│   │   └── TeaserTileSurface.shader         # Custom URP procedural stone & emissive hazard shader
│   ├── Scenes/
│   │   ├── StartMenu.unity                  # Studio intro, title screen & campaign entry
│   │   └── SampleScene.unity                # Main 2D/2.5D tactical dungeon arena
│   └── Scripts/
│       ├── Camera/
│       │   ├── Billboard.cs                 # Camera-facing 2.5D sprite alignment
│       │   └── GameStageManager.cs          # Smooth 2D Edit ↔ 2.5D Action camera transition
│       ├── Economy/
│       │   ├── EconomyManager.cs            # Dungeon Points (DP) ledger & event bus
│       │   └── TrapShopManager.cs           # Tile morphing, 3-tier upgrades & cost rules
│       ├── Enemies/
│       │   ├── Enemy.cs                     # Stats, armor mitigation, DoTs, Bleed, class abilities
│       │   ├── EnemyPathFinding.cs          # Waypoint traversal & tile trigger dispatch
│       │   ├── EnemySpawner.cs              # Fallback procedural 2.5D chibi sprite generator
│       │   └── SwordsmanPuppetRig.cs        # Hierarchical 2D puppet rig (Swordsman, Tanker, Rogue)
│       ├── Grid/
│       │   ├── GridManager.cs               # Self-avoiding path generator, checkpoints & validation
│       │   ├── TileBlock.cs                 # Rotation bounce, DP swap glide & monolith wall pillars
│       │   ├── TileProperty.cs              # 9 hazard definitions, 3-tier stats & star badges
│       │   └── TileTrigger.cs               # Hazard activation hook on enemy entry
│       ├── Interaction/
│       │   ├── InputHelper.cs               # Unified Input System / legacy input wrapper
│       │   └── SelectionManager.cs          # Hover highlight, LMB rotate/morph, RMB tile swap
│       ├── UI/
│       │   ├── BuildVersionWatermark.cs     # Persistent bottom-left Rajdhani build tag overlay
│       │   ├── CombatAnalyticsManager.cs    # GBA telemetry aggregator, AAR logs & CSV exporter
│       │   ├── InGameHUD.cs                 # Stone Trap Arsenal, Tile Inspector, AAR & modals
│       │   ├── LeaderboardManager.cs        # Local PlayerPrefs leaderboard & Composite P_w scorer
│       │   ├── StartMenu.cs                 # Main menu UI & studio intro bootstrap
│       │   └── StudioIntroController.cs     # Unskippable dark-mode M.A.Z.E. Studio splash screen
│       ├── Visuals/
│       │   ├── BeaconAnimator.cs            # Animated Start/Checkpoint/End beacons
│       │   ├── DungeonVaultPlatform.cs      # Right rocky cliffside, treasure hoard & Core crystal
│       │   ├── FloatingText.cs              # World-space damage/status popup animation
│       │   ├── FloatingTextManager.cs       # Pooled damage, heal & status text spawner
│       │   ├── HealthBar.cs                 # Tactical floating HP & armor indicator
│       │   ├── LightFlicker.cs              # Procedural torchlight flicker for Dark Dungeon
│       │   ├── MapThemeManager.cs           # 3-biome trilight, sky & tile material switcher
│       │   ├── PathVisualizer.cs            # Glowing golden active path & directional chevrons
│       │   ├── SideFogManager.cs            # Atmospheric depth framing along board flanks
│       │   └── TeaserHazardVisuals.cs       # Procedural URP particle & mesh hazard animations
│       └── Waves/
│           ├── EnemyStagingPlatform.cs      # Left PvZ-style cliff plateau & live enemy staging
│           └── WaveManager.cs               # 5-wave spawner, Core HP & victory/defeat loop
├── Packages/manifest.json                   # Unity 6 LTS packages (URP 17.3, Input System 1.19)
└── ProjectSettings/                         # M.A.Z.E. Studio project & URP configuration
```

</details>

---

## 📊 Game Behavior Analytics (GBA) & Scoring

Pathkeeper includes a first-class quantitative analytics layer designed for playtesting evaluation and thesis empirical analysis.

### Mathematical Models

1. **Armor Mitigation (`Enemy.cs` & `CombatAnalyticsManager.cs`):**
   $$D_{\text{mitigated}} = D_{\text{incoming}} \times \alpha_{\text{armor}}, \qquad D_{\text{effective}} = D_{\text{incoming}} \times (1 - \alpha_{\text{armor}})$$
   where $\alpha_{\text{armor}} \in [0, 1]$ can be permanently reduced by **Curse** tiles (`-35%` / `-60%` / `-100%`).

2. **Composite Performance Score (`LeaderboardManager.cs`):**
   $$P_w = 0.50 \left(\frac{HP_{\text{core}}}{HP_{\text{max}}}\right) + 0.30 \left(\frac{TTK_{\text{target}}}{TTK_{\text{avg}}}\right) + 0.20 \left(\frac{DP_{\text{end}}}{DP_{\text{target}}}\right)$$
   - Evaluates tactical defense retention ($50\%$), lethality / Time-to-Kill efficiency ($30\%$, $TTK_{\text{target}} = 5.5\text{s}$), and economic mastery ($20\%$, $DP_{\text{target}} = 150\text{ DP}$).
   - Automatically saved to the **Local Leaderboard** (`PlayerPrefs`) with Rank Grade (`S`, `A`, `B`, `C`, `D`).

### Automated CSV Telemetry Export

At the end of every campaign (**Victory** or **Defeat**), `CombatAnalyticsManager.ExportTelemetryToCSV()` automatically generates a timestamped spreadsheet ready for Excel, Python, or SPSS:

```text
%USERPROFILE%\AppData\LocalLow\M.A.Z.E. Studio\Pathkeeper 3D\TelemetryLogs\Pathkeeper_Telemetry_YYYY-MM-DD_HH-mm-ss.csv
```

<details>
<summary><strong>📈 Tracked Telemetry Metrics & After-Action Report (AAR)</strong></summary>

- **Run Summary:** Timestamp, Wave Reached, Outcome, Session Duration (`s`), Remaining Core HP, Cumulative Core Damage
- **Damage Breakdown:** Total Damage, Physical, Burn DoT, Poison DoT, Kinetic Bleed, Static Shock, and Armor Mitigation Absorbed
- **Casualties by Class:** Individual kill counts for `Swordsman`, `Tanker`, `Rogue`, `Priest`, `Supporter`, and `Paladin`
- **Spatial Path Operations:** Tile Rotations, Tile Swaps (`10 DP`), Floor-to-Hazard Morphs, and Last Deployed Path Length (`|P|`)
- **Economic Efficiency:** Total DP Earned, Total DP Spent, and Unspent DP Reserve
- **Timestamped Combat Event Log:** Up to `120` in-run events (ability casts, swaps, boss triggers, wave milestones) displayed directly inside the in-game **After-Action Report**.

</details>

---

## 🎮 Controls & Hotkeys

| Input | Mode | Action |
| :--- | :---: | :--- |
| **`Left-Click`** | 2D Edit | Rotate tile 90° clockwise *(in Rotate mode)* **OR** morph/upgrade tile with active trap |
| **`Right-Click`** | 2D Edit | Select two tiles to **Swap** (`10 DP`) **OR** cancel currently armed trap tool |
| **`Space`** | 2D Edit | **Deploy Wave** (transitions to 2.5D Action Mode once path is valid) |
| **`1`** | 2D Edit | Arm **Rotate / Clear** mode |
| **`2`** | 2D Edit | Arm **Upgrade Tool** (`25 DP` → Lv.2, `40 DP` → Lv.3) |
| **`3` – `9`, `0`, `-`** | 2D Edit | Quick-select **Spike, Burn, Poison, Freeze, Slow, Bleed, Curse, Static, Pitfall** |
| **`F`** | Any | Cycle battle simulation speed (**`1X` → `2X` → `3X`**) |
| **`M`** | Any | Cycle map biome (**Dark Dungeon → Open Plains → Molten Abyss**) |
| **`L`** | Any | Toggle local **Leaderboard** modal |

---

## 🚀 Getting Started

### Prerequisites

- **Unity Hub** with **Unity `6000.3.16f1` (Unity 6 LTS)**
- **Universal Render Pipeline (URP) `17.3.0`** *(resolved automatically via `Packages/manifest.json`)*
- **Windows 10 / 11 (64-bit)** recommended for development and builds

### Clone & Open in Unity

```bash
git clone https://github.com/AgarYT1721/Pathkeeper-3D.git
cd Pathkeeper-3D
```

1. Open **Unity Hub** → click **Add** → **Add project from disk** and select the cloned `Pathkeeper 3D` folder.
2. Launch with **Unity `6000.3.16f1`**.
3. Open `Assets/Scenes/StartMenu.unity` *(for the full Studio Intro → Menu → Arena flow)* or `Assets/Scenes/SampleScene.unity` *(to jump directly into gameplay)*.
4. Press **Play (`Ctrl + P`)** in the Unity Editor.

> **Tip:** All enemy puppet rig PNGs under `Assets/Resources/AdventurerRigs/` and `Assets/Resources/SwordsmanRig/` are automatically configured on import by `Assets/Editor/RigTextureImportSettings.cs` (`NPOTScale = None`, `AlphaIsTransparency = true`).

---

## 💻 System Requirements

| Component | Minimum Specification | Recommended Specification |
| :--- | :--- | :--- |
| **OS** | Windows 10 (64-bit) | Windows 10 / 11 (64-bit) |
| **Processor** | Intel Core i3-8100 / AMD Ryzen 3 2200G | Intel Core i5-10400 / AMD Ryzen 5 3600 |
| **Memory** | 4 GB RAM | 8 GB RAM |
| **Graphics** | DirectX 11 GPU (Intel UHD 630 / GTX 750 Ti, 2 GB VRAM) | Dedicated DX11/DX12 GPU (GTX 1050 Ti / RX 570, 4 GB VRAM) |
| **DirectX** | Version 11 | Version 11 / 12 |
| **Storage** | 500 MB available space | 1 GB available space (SSD) |

---

## 🏷️ Build Identity

| Property | Value |
| :--- | :--- |
| **Product Name** | `Pathkeeper 3D` |
| **Company / Studio** | `M.A.Z.E. Studio` |
| **Engine** | Unity `6000.3.16f1` (URP `17.3.0`) |
| **Build Tag** | `PK_WIN_DEV_0.1.0_B261218` |
| **Watermark Typography** | Rajdhani SemiBold (`Assets/Resources/Fonts/Rajdhani-SemiBold.ttf`) |

---

## 🎓 Credits & Academic Context

<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="Assets/Resources/MazeStudioLogo.png" />
  <source media="(prefers-color-scheme: light)" srcset="docs/MazeStudioLogo_Light.png" />
  <img src="docs/MazeStudioLogo_Light.png" alt="M.A.Z.E. Studio Logo" width="130" />
</picture>

<br />

Developed by **M.A.Z.E. Studio** as a **Bachelor of Science in Computer Science (Specialization in Game Development)** thesis project at the **College of Engineering and Computer Studies (COECS)**, **Lyceum of the Philippines University – Laguna**.

---

*Built with ⚔️ and Unity 6 LTS by **M.A.Z.E. Studio***

</div>
