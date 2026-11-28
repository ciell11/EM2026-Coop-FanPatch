# EM2026 Co-op Fan Patch (Beta)

> **Disclaimer:** This is an **unofficial, beta fan patch** built on top of **Esports Manager 2026 Co-op (`EM2026.Multiplayer` v0.4.9)** for compatibility with **iamgri mod 4.1.1** and **IamgriBetter 1.3.0-hotfix**. All credit for the original game, co-op layer, `iamgri mod`, `IamgriBetter`, and `EM2026PerfBoost` belongs to their respective authors.

## Latest Pre-Release: `v0.4.9.5-beta`

### What's New in `v0.4.9.5-beta`
- **Player-to-Player Trades (1-on-1 + Cash Adjustment) (`ManagerTrades`):**
  - New **«Обмен» (Trade)** tab in Player Area for direct 1-on-1 player swaps between human managers with optional cash adjustment (`±$50K`, `±$100K`, `±$500K`).
  - Synchronized via deterministic lockstep `CommandBus` (`trade-propose`, `trade-accept`, `trade-decline`) with atomic roster swap (`MainSquad` + `RemoveUser`/`AddUser`), budget update, inbox mail, and live notifications.
- **Club vs Club 1-on-1 Comparison & Shared Tournaments (`PlayerAreaPage`):**
  - Added a **Club vs Club (1v1)** comparison card in Player Area (World Rank, Starting Five OVR, Transfer Budget, Titles, Prize Money, Transfer Balance, H2H Derby record).
  - Highlighted shared tournaments (**`★ ОБЩИЙ`**) where 2+ human managers compete together, sorted to the top of the list.
- **Yearly Hall of Fame Archive & Transfer Balance (`PlayerArea` / `PlayerAreaPage`):**
  - Added **Yearly Champions («Итоги по годам»)** tracking per-year co-op title leaders and prize money.
  - Added **Transfer Balance** (Spent / Earned / Net) in Hall of Fame and Club vs Club comparison.
- **Live Friend Transfer Feed (`HumanTransferBudget`):**
  - Displays a clean non-blocking in-game notification whenever a friend completes a signing or sale (`Club signed Player from Club for $Amount`).
- **Zero-Overhead Async Career Auto-Backup (`CareerBackup`):**
  - Automatically backs up the host's career save folder on a background thread (`Task.Run`) when starting a co-op session, keeping the last 5 backups per slot in `BepInEx\EM2026-Coop-Backups` with zero career/day-advance impact.
- **Main Menu Icon Twitch Fix (`Iamgri`):**
  - Registered `I_Multiplayer` with `Look.ExactSizes(gameObject2, _exact)` and preserved its `Glow` texture so `MainMenuPage.Column()` no longer causes the Multiplayer icon to twitch in the main menu.
- **Reduced "Not Responding" Freezes & Clear 3D Match Notice:**
  - Raised default `SaveEveryDays` from `3` to `5` (reducing synchronous main-thread save pauses during long skips) alongside non-blocking GC.
  - Updated `MatchButtonPatches` with a clear Russian explanation when starting a shared match: Unity's 3D match scene unloads the career scene and breaks lockstep, so co-op matches safely run via deterministic quick simulation.

### Earlier Releases (`v0.4.9.1-alpha` – `v0.4.9.4-alpha`)
- Eliminated all 3 remaining desync causes verified across a 173-day playtest (`BudgetAuto` off in co-op, cosmetic `IsRead` excluded from `DayChecksum`, UI `pricemem-*.tsv` excluded from checksum).
- `BetterCoopGuard` (28 co-op desync guards for `IamgriBetter 1.3.0-hotfix`, single-player untouched) + integrated `Better130Optimizer`.
- Bidding wars on the same AI player (`CompetingOffers`), manager-to-manager counter-offers & due-date transfer completion (`ManagerDeals`), non-host transfer budget fix (`HumanTransferBudget`), and multi-source manager selector (`HumanManager`).
- Direct connect by **17-digit SteamID** (works even while Invisible in Steam) and **TCP `IP:port`** (Radmin VPN / LAN), `iamgri`-styled Russian co-op UI, 165 FPS menu unlock, 4 ms incremental GC, and thread-safe `MatchesEngine.ProcessAIMatches`.

## Installation (Both Host & Friend)
1. Install **Esports Manager 2026**, **EM26 ModKit 2.3.0**, and **iamgri mod 4.1.1**.
2. Download the latest release ZIP from the [Releases](https://github.com/ciell11/EM2026-Coop-FanPatch/releases) page.
3. Extract the archive into your `Esports Manager 2026` game folder with **Replace Files**.
4. Ensure only **one** `EM2026.Multiplayer.dll` exists in `BepInEx\plugins\`.
5. Launch the game via Steam and open **Multiplayer** from the main menu.

> **Warning:** Both host and friend must use the exact same release ZIP so DLL hashes match.
