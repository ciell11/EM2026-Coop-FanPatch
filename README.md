<div align="center">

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
[Troubleshooting](docs/INSTALL.md)

</div>

---

## What Is This Mod?

**EM2026 Co-op Fan Patch** is an **All-in-One community patch** built on top of `EM2026.Multiplayer` that makes **Esports Manager 2026 Co-op** fast, crash-free, and fully compatible with **iamgri mod 4.1.1** + **IamgriBetter 2.0.0-Beta**.

Out of the box, combining co-op with `iamgri` and `IamgriBetter` causes frequent day-1 desyncs, 4-player technical forfeits, silent autosave failures, slow 10-second day skips, and native `0xC0000005` crashes. This patch fixes all of those issues, adds **55 co-op desync guards**, speeds up day progression by **~3x**, and adds a full suite of **multiplayer rivalry & management features** (Russian in-game UI) — while leaving single-player 100% untouched.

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
| **EM2026.Multiplayer.dll (`v0.6.2`)** | **Included in ZIP** | Patched co-op engine |
| **IamgriBetter 2.0.0-Beta (autosave-hotfix)** | **Included in ZIP** | Bundled with databases, 2026–2027 calendars, trophies & logos |
| **`FIX_FRIEND_SYNC.bat`** | **Included in ZIP** | 1-click fix for `Database.KeepDatabase` mismatch |

> **Important:** Both **Host** and **Friend(s)** must extract the **exact same release ZIP** so DLL and database hashes match.

---

## Key Features

### Live 3D Co-op Scrims & Rivalry (`Зона игроков → Соперничество`)
- **Live 3D Scrims (BO3 / BO1):** Challenge your friend's club to an interactive 3D training match with **2-human CS2 Map Ban/Pick + Side Veto** (rendered via `iamgri`'s `VetoPage`) and live round-by-round coaching — with **zero VRS or tournament impact** and 100% career-state isolation.
- **Global Floating Invite Banner:** Incoming 3D Scrim / Quick Scrim invites pop up at the top of the screen with 1-click **`[Принять 3D]` / `[Отклонить]`** from any menu, plus a sender **`Отменить вызов`** button.
- **Quick BO3 Scrims:** Instant deterministic 3-map simulation with Match MVP, map scores, `+2`/`+1` form boost, and inbox report.
- **Manager Bets:** Wager `$50K`–`$500K` from transfer budgets on your next Head-to-Head derby or a shared tournament with automatic deterministic payout.
- **Non-Aggression Pacts & Protected Targets:** Sign 30-day or 90-day transfer pacts and tag up to 2 protected targets so both managers get live warnings if bids cross paths.

### Redesigned 5-Tab Co-op Player Area (`Зона игроков`)
1. **Клубы (Clubs):** Co-op summary strip, active bidding wars, VRS leaderboard, shared tournaments, **1v1 Club Comparison**, **5v5 Role-by-Role Comparison**, **One-Click Friend Roster & Contracts Inspector**, and transfer feed.
2. **Зал славы (Hall of Fame):** Career records, **Co-op Achievements Board** (first-to-unlock milestones), **Top-10 Co-op Players**, Yearly Champions, and **Full All-Time Derby Archive**.
3. **Игроки (Players):** Sortable cross-club player database with `iamgri` HLTV ratings, K/D, ADR, KAST, HS%, stars, and contracts.
4. **Обмен (Trades):** Direct 1-for-1 manager player trades with optional cash adjustment.
5. **Соперничество (Rivalry):** Live 3D Scrims, Quick Scrims, Manager Bets, Non-Aggression Pacts, and Protected Targets.

### Stability, Saves & Performance
- **Rock-Solid Autosaves + 1st-of-Month Save:** Fixes `SlotController.EnqueueSave` NRE when hosting from the Multiplayer menu, adds a `SaveWriter.Write` fallback, and guarantees an **automatic save + background backup on the 1st day of every in-game month** (plus every 5 days & `F6`).
- **Zero `0xC0000005` Crashes & Post-Major Sticker Fix (`StickerFix`):** Fixes the vanilla IL2CPP generic-sharing bug in `StickerMoney` (`PlayersOfMajor` / `CastOf` / `Split`) that corrupted `StickerShare.PlayerId`/`Nick` on the 1st of the month after a Major (e.g., July 1st), causing either `coreclr.dll` `0xC0000005` crashes or `MessagePack` save failures (`ArgumentOutOfRangeException: charCount`). All 6 Major stickers (team + 5 player autographs) now generate cleanly and deterministically.
- **55 `BetterCoopGuard` Protections:** Automatically disables `IamgriBetter 2.0.0`'s experimental bundled multiplayer engine and guards all single-player-only hooks in co-op (single-player unaffected).
- **~3x Faster Day Skips (~10.5s → ~3.5s):** `CoopPerfBoost` hot-path optimizations, 165 FPS menu unlock, 4 ms incremental GC, and async background backups (`BepInEx\EM2026-Coop-Backups`).
- **Full Bidding Wars & Counter-Offers:** Multiple human managers can freely outbid each other on the same transfer/free-agent target and negotiate direct club-to-club deals.

---

## Quick Installation

1. Install **Esports Manager 2026**, **EM26 ModKit 2.3.0**, and **iamgri mod 4.1.1**.
2. Download **[`EM2026_Coop_FanPatch_RU_0.6.2_Better200.zip`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/latest)**.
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
| **[`v0.6.2-better2`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.6.2-better2)** | **Latest Stable** | **Critical Post-Major 1st-of-Month Crash & Save Fix (`StickerFix`):** fixes vanilla IL2CPP `StickerMoney` memory corruption causing `coreclr.dll 0xC0000005` crashes and `MessagePack` save failures on July 1st (live-verified on real co-op save with all 6 Major stickers intact) |
| [`v0.6.1-better2`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.6.1-better2) | Stable | Rock-solid autosaves + 1st-of-month auto-save, live-verified 3D Scrims & floating invite banner, fixed Pure Rifler & budget slider desyncs, clear `KeepDatabase` mismatch error + `FIX_FRIEND_SYNC.bat` |
| [`v0.6.0-better2`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.6.0-better2) | Superseded | Initial Live 3D Scrims pre-release (superseded by `v0.6.1-better2`) |
| [`v0.5.2-better2`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.5.2-better2) | Stable | Playtested 1h+ / 6 months with 0 desyncs, ~3x faster day skips (~3.5s), `IamgriBetter 2.0.0-Beta` All-in-One merge |
| [`v0.4.9.7`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.4.9.7) | Legacy (`Better 1.3.0`) | Bidding wars fix, 5-tab Player Area, Bets, Quick Scrims, Pacts, Hall of Fame |

See **[CHANGELOG.md](CHANGELOG.md)** for the complete version history.

---

## Credits & Disclaimer

This is an **unofficial community fan patch** — not affiliated with Neurona Games or the original mod authors. All credit for **Esports Manager 2026**, the original `EM2026.Multiplayer` layer, **`iamgri mod`**, **`IamgriBetter`**, and **`EM2026PerfBoost`** belongs to their respective creators.
