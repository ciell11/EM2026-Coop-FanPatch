﻿<div align="center">

# EM2026 Co-op Fan Patch

**Unofficial Community Stability, Performance & Co-op Expansion Patch for Esports Manager 2026**  
*Built for seamless 2–4 player Co-op with **iamgri mod 4.1.1** and **IamgriBetter 2.0.0-Beta***

[![Latest Release](https://img.shields.io/github/v/release/ciell11/EM2026-Coop-FanPatch?label=Latest%20Stable&color=22c55e&style=for-the-badge)](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/ciell11/EM2026-Coop-FanPatch/total?label=Downloads&color=38bdf8&style=for-the-badge)](https://github.com/ciell11/EM2026-Coop-FanPatch/releases)
[![Game](https://img.shields.io/badge/Game-Esports%20Manager%202026-1e293b?style=for-the-badge)](#compatibility)
[![Mods](https://img.shields.io/badge/Works%20With-iamgri%204.1.1%20%2B%20Better%202.0.0-f59e0b?style=for-the-badge)](#compatibility)

[Download Latest Release](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/latest) •
[Features](#key-features) •
[Installation](#quick-installation) •
[Hotkeys](#in-game-hotkeys) •
[Changelog](CHANGELOG.md) •
[Troubleshooting](docs/INSTALL.md) •
[Legal Notice](DISCLAIMER.md)

</div>

---

## What Is This Mod?

**EM2026 Co-op Fan Patch** is an **All-in-One community patch** built on top of `EM2026.Multiplayer` that makes **Esports Manager 2026 Co-op** fast, crash-free, and fully compatible with **iamgri mod 4.1.1** + **IamgriBetter 2.0.0-Beta**.

Out of the box, combining co-op with `iamgri` and `IamgriBetter` causes frequent day-1 desyncs, 4-player technical forfeits, silent autosave failures, slow 10-second day skips, broken friend manager profiles, stuck Entry/Rifler role toggles, and native `0xC0000005` crashes. This patch fixes all of those issues, adds **55 co-op desync guards**, speeds up day progression by **~3x**, and adds a full suite of **multiplayer rivalry & management features** (Russian in-game UI) — while leaving single-player 100% untouched.

<div align="center">
<img src="docs/assets/features-overview.jpg" alt="EM2026 Co-op Fan Patch Features Overview" width="100%" />
</div>

---

## Compatibility

| Component | Required / Included | Notes |
|---|---|---|
| **Esports Manager 2026** | Required (Steam) | Base game |
| **EM26 ModKit 2.3.0** | Required | BepInEx 6 IL2CPP loader |
| **iamgri mod 4.1.1** | Required | Core overhaul mod |
| **EM2026.Multiplayer.dll (`v0.7.0`)** | **Included in ZIP** | Patched super-stable co-op engine |
| **IamgriBetter 2.0.0-Beta (autosave-hotfix)** | **Included in ZIP** | Bundled with databases, 2026–2027 calendars, trophies & logos |
| **`FIX_FRIEND_SYNC.bat`** | **Included in ZIP** | 1-click fix for `Database.KeepDatabase` mismatch |

> **Important:** Both **Host** and **Friend(s)** must extract the **exact same release ZIP** so DLL and database hashes match.

---

## Key Features

### Real Co-op Manager Profiles & All 6 CEO Skills Sync
- **Full Friend Manager Application:** Selecting a saved manager profile from `Managers.mpack` (in the Multiplayer menu, Waiting Room, or live inside a career) now applies to the club's actual **`DataStaff` (`StaffRole.CEO`)** on every PC — updating **Nick, Name, Surname, Nationality, Birthday, Portrait, and all 6 real gameplay skills** (`Communication`, `FinancialLiteracy`, `Leadership`, `Vision`, `Delegation`, `PublicImage`) plus star rating.
- **In-Game Manager Comparison & Live Switcher:** Compare both human managers' CEO skills side-by-side in **«Зона игроков → Клубы»** and switch or apply saved profiles mid-career with deterministic lockstep sync.

### Quick Scrims v2 & Rivalry (`Зона игроков → Соперничество`)
- **Balanced Quick Scrims (BO3 / BO1):** Reworked deterministic round-by-round **MR12 + MR3 Overtime** simulation using real squad ratings (`RoleStars`), **Map Training & PermaBan veto**, IGL calling, Coach rating, and player form — with pre-match odds preview, half-score breakdowns, per-player K/D ratings, Series MVP, `+2`/`+1` form boost, Scrim H2H counter, and a 7-day cooldown.
- **3D Scrims (In Development):** Temporarily disabled in the UI and marked *In Development* while multiplayer 3D veto & match networking is being rebuilt.
- **Manager Bets:** Wager `$50K`–`$500K` from transfer budgets on your next Head-to-Head derby or a shared tournament with automatic deterministic payout.
- **Non-Aggression Pacts & Protected Targets:** Sign 30-day or 90-day transfer pacts and tag up to 2 protected targets so both managers get live warnings if bids cross paths.

### Redesigned 5-Tab Co-op Player Area (`Зона игроков`)
1. **Клубы (Clubs):** Co-op summary strip with **1-click quick friend pings**, active bidding wars, VRS leaderboard, **Managers (CEO) & 6-Skill Comparison + Live Switcher**, shared tournaments, **1v1 Club Comparison**, **5v5 Role-by-Role Comparison**, **1v1 Map Pool Comparison (all 7 CS2 maps + PermaBans)**, One-Click Friend Roster & Contracts Inspector, and transfer feed.
2. **Зал славы (Hall of Fame):** Career records, **Co-op Achievements Board** (first-to-unlock milestones), **Top-10 Co-op Players**, Yearly Champions, and **Full All-Time Derby Archive**.
3. **Игроки (Players):** Sortable cross-club player database with `iamgri` HLTV ratings, K/D, ADR, KAST, HS%, stars, and contracts.
4. **Обмен (Trades):** Direct 1-for-1 manager player trades with optional cash adjustment.
5. **Соперничество (Rivalry):** Quick Scrims v2 (BO3 / BO1), 3D Scrims (In Development), Manager Bets, Non-Aggression Pacts, and Protected Targets.

### Stability, Roles, Saves & Performance
- **Fixed Entry & Pure Rifler Role Switching:** Switching between `Entry`, `Чистый рифлер` (Pure Rifler), `Support`, `Lurker`, `2nd Sniper`, and `AWPer` now executes immediately and deterministically on both Host and Client without snapping back or getting stuck.
- **Custom Two-People Multiplayer Main Menu Icon:** Crisp anti-aliased two-person silhouette icon + hover glow for the Multiplayer entry in `iamgri`'s main menu.
- **Rock-Solid Atomic Autosaves + 1st-of-Month Save:** Atomic `.tmp -> Move` writes for all co-op files (`MP_session.json`, `MP_rivalry.json`, `MP_<Team>.msgpack`), `SlotController.EnqueueSave` fix, `SaveWriter.Write` fallback, and guaranteed **automatic save + background backup on the 1st of every in-game month**.
- **Zero `0xC0000005` Crashes (`StickerFix` + Thread & Scene Hardening):** Fixes the vanilla IL2CPP `StickerMoney` memory corruption on post-Major 1st-of-month saves, moves `IamgriBetter` Harmony attachment strictly onto the Unity main thread, clears UI wrappers safely on scene transitions, and writes unhandled crash diagnostics to `BepInEx\mp-crash.log`.
- **55 `BetterCoopGuard` Protections & ~3x Faster Day Skips (~10.5s -> ~3.5s):** Full `IamgriBetter 2.0.0-Beta` co-op safety, 165 FPS menu unlock, 4 ms incremental GC, and full bidding wars & counter-offers.

---

## Quick Installation

1. Install **Esports Manager 2026**, **EM26 ModKit 2.3.0**, and **iamgri mod 4.1.1**.
2. Download **[`EM2026_Coop_FanPatch_RU_0.7.0_Better200.zip`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/latest)**.
3. Extract the archive directly into your `Esports Manager 2026` game folder with **Replace Files**.
4. Verify there is only **one** `EM2026.Multiplayer.dll` inside `BepInEx\plugins\` and one `IamgriBetter.dll` inside `BepInEx\plugins\IamgriBetter\`.
5. Launch the game via Steam and click **Multiplayer** in the main menu.

> Need help connecting or seeing a database mismatch? Check the **[Full Install & Troubleshooting Guide](docs/INSTALL.md)** or run `FIX_FRIEND_SYNC.bat` from your game folder.

---

## In-Game Hotkeys

| Key | Action |
|---|---|
| `F6` | Save shared career at the end of today (Host) |
| `F7` | Cancel Ready status (Unready) |
| `F8` | Switch active manager (Hotseat mode) |
| `F9` | Toggle Co-op status overlay (shows friend activity & save status) |

---

## Recent Releases

| Version | Status | Highlights |
|---|---|---|
| **[`v0.7.0-better2`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.7.0-better2)** | **Latest Stable** | **Super-Stable Polish & Expansion:** Full friend CEO manager profile + all 6 skills sync, fixed Entry/Pure Rifler role switching, reworked balanced MR12+OT Quick Scrims v2 (BO3/BO1), 3D Scrims marked In Development, two-people main menu icon, Managers/Skills & Map Pool 1v1 cards, quick friend pings, atomic saves & crash hardening |
| [`v0.6.2-better2`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.6.2-better2) | Stable | Critical Post-Major 1st-of-Month Crash & Save Fix (`StickerFix`): fixes vanilla IL2CPP `StickerMoney` memory corruption causing `coreclr.dll 0xC0000005` crashes and `MessagePack` save failures on July 1st |
| [`v0.6.1-better2`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.6.1-better2) | Stable | Rock-solid autosaves + 1st-of-month auto-save, budget slider desync fix, `KeepDatabase` mismatch diagnostics + `FIX_FRIEND_SYNC.bat` |
| [`v0.5.2-better2`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.5.2-better2) | Stable | Playtested 1h+ / 6 months with 0 desyncs, ~3x faster day skips (~3.5s), `IamgriBetter 2.0.0-Beta` All-in-One merge |
| [`v0.4.9.7`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.4.9.7) | Legacy (`Better 1.3.0`) | Bidding wars fix, 5-tab Player Area, Bets, Quick Scrims, Pacts, Hall of Fame |

See **[CHANGELOG.md](CHANGELOG.md)** for the complete version history.

---

## Legal Notice, Disclaimer & Liability

- **Unofficial & Non-Commercial:** This is an independent, non-commercial community fan patch and is **not affiliated with, endorsed by, or supported by Neurona Games** or the original mod authors.
- **No Game Files / No Piracy:** This repository does **not** include any original *Esports Manager 2026* game files, assets, or DRM bypasses. **Every player must own a legitimate Steam copy of *Esports Manager 2026***.
- **Use at Your Own Risk:** Provided **"AS IS"** without warranty of any kind under the [MIT License](LICENSE). The maintainers assume no liability for crashes, save issues, or third-party mod conflicts.
- **Rights Holder / Takedown Requests:** All rights to *Esports Manager 2026*, `EM2026.Multiplayer`, `iamgri mod`, `IamgriBetter`, and `EM2026PerfBoost` belong to their respective owners. If you are a rights holder and want any content removed or modified, please open an issue and it will be addressed promptly. See **[DISCLAIMER.md](DISCLAIMER.md)** for the full legal notice and takedown policy.

