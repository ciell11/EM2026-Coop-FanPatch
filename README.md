# EM2026 Co-op Fan Patch

> **Disclaimer:** This is an **unofficial community fan patch** built on top of **Esports Manager 2026 Co-op (`EM2026.Multiplayer`)** for full stability, performance, and compatibility with **iamgri mod 4.1.1** and **IamgriBetter 2.0.0-Beta (autosave-hotfix)**. All credit for the original game, co-op layer, `iamgri mod`, `IamgriBetter`, and `EM2026PerfBoost` belongs to their respective authors.

## Latest Stable Release: [`v0.6.1-better2`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.6.1-better2) *(Recommended — Live-Verified)*

### What's New in `v0.6.1-better2` (Maximum Polish Pass)
- **Rock-Solid Autosaves + Automatic 1st-of-Every-Month Save (`CareerFiles` + `MpSave`):**
  - Fixed a critical `NullReferenceException` in `SlotController.EnqueueSave` that silently prevented saves from writing when hosting directly from the Multiplayer menu (`SlotController.ListUnpackedSlot(slot)` is now invoked on load, `EnsureSlotMetaLoaded()` guarantees `_slotMetas` before every save, and a direct `SaveWriter.Write` fallback protects against any edge case).
  - Added **guaranteed automatic save + background backup on the 1st day of every in-game month** (`curDate.Day == 1`) in addition to the regular 5-day interval and `F6`.
- **Eliminated Native `0xC0000005` (`coreclr.dll`) Crash (`CoopPerfBoost` + `MpConfig`):**
  - Permanently disabled the periodic background `IL2CPP.il2cpp_gc_collect(0)` + `System.GC.Collect(1)` idle trim (`EnableMemoryGuard = false` by default and disabled in code), which caused native access-violation crashes every few minutes while browsing menus.
- **Live 3D Co-op Scrims & Rivalry Completely Reworked and Live-Verified (`CoopScrim3D`, `CoopRivalry`, `PlayerAreaPage`, `MpGame`):**
  - Fixed the native `NullReferenceException` inside `SimulationMod.StartSimulation` (caused by `GlobalValues.TrainingMatch = null` instead of `""`, `SimulationMod.ForcedSeed` IL2CPP struct crash, `BuiltInStrategiesOnly = true`, and `ref string` on 9-arg `SimUi.Init`). Live-verified end-to-end in `EsportsManager.exe`: Career Load -> `MpSave.SaveNow()` -> `GameState.Simulating` -> `VetoPage` (all 7 maps, BO3 Ban/Pick/Side) -> `FillBans` -> 3D map -> clean return to `GameState.Managing` -> post-scrim save -> Exit Code `0` with 0 errors.
  - **Deferred scene launch (`QueueBegin` -> next `Update()` frame):** No longer triggers `LoadScene(GameState.Simulating)` inside `CommandBus.Applying` / `Context.Enter`, and automatically cancels Ready (`Continue`) before entering 3D.
  - **Packet buffering & load handshake (`loaded`):** Buffers veto/ready/round packets arriving while a slower PC is still loading `GameState.Simulating` and replays them automatically once `MapBanScreenUi` initializes.
  - **Global floating invite banner + Cancel button:** Incoming 3D Scrim / Quick Scrim invites now appear as a clickable top-center banner (`[Принять 3D]` / `[Отклонить]`) from any screen; senders can cancel pending invites at any time; 3D Scrims moved to the top of «Зона игроков → Соперничество».
- **Eliminated Remaining Desyncs & Sync Diagnostics:**
  - **Pure Rifler / Entry Role Desync (`Iamgri` + `CommandBus`):** Replaced the remote-only `ClearRoleEntry` call with a symmetric Harmony Postfix on `RolePrefs.UserEntry` that clears `_entries`, updates `_recs`, saves `roles-<slot>.tsv`, and marks the squad table dirty identically on both Host and Client.
  - **Debounced Budget Slider Desync (`LedgerWatch` + `CommandBus`):** Added `LedgerWatch.BeforeApply()` / `AfterApply()` so incoming remote commands never observe or swallow uncommitted local slider drags into `_baseline`, and switched `CommandBus.IssueCall` to `LedgerWatch.FlushNow()`.
  - **Clear `Database.KeepDatabase` Mismatch Diagnostics (`ModCheck` + `FIX_FRIEND_SYNC.bat`):** Splits DLL, data folder, and `.emdb` database hashes in the handshake error so players immediately see whether `Database.KeepDatabase` differs, and bundles `FIX_FRIEND_SYNC.bat`.

### Included from `v0.5.2-better2` & Earlier Releases
- **All-in-One Merge with `IamgriBetter 2.0.0-Beta (autosave-hotfix)`** + **55 `BetterCoopGuard` Co-op Desync Guards** (single-player untouched).
- **~3x Faster Day Skips (~10.5s -> ~3.5s)** via `CoopPerfBoost`, 165 FPS menu unlock, 4 ms incremental GC, and async background auto-backup (`CareerBackup`).
- **Full Russian «Зона игроков» (5 Tabs):** Clubs & 1v1 Comparison, 5v5 Role-by-Role Comparison, One-Click Friend Roster & Contracts Inspector, Hall of Fame & Co-op Achievements Board, Top-10 Players, Full Derby Archive, Direct 1v1 Player Trades, Manager Bets, Live 3D & Quick Scrims, Non-Aggression Pacts & Protected Targets, Bidding Wars (`CompetingOffers`), Manager Counter-Offers (`ManagerDeals`), and Live Friend Activity Overlay.

## Installation (Both Host & Friend)
1. Install **Esports Manager 2026**, **EM26 ModKit 2.3.0**, and **iamgri mod 4.1.1**.
2. Download `EM2026_Coop_FanPatch_RU_0.6.1_Better200.zip` from the [Releases](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/latest) page.
3. Extract the archive into your `Esports Manager 2026` game folder with **Replace Files**.
4. Ensure only **one** `EM2026.Multiplayer.dll` exists in `BepInEx\plugins\` and one `IamgriBetter.dll` in `BepInEx\plugins\IamgriBetter\`.
5. If a friend sees a `Database.KeepDatabase` mismatch when connecting, run `FIX_FRIEND_SYNC.bat` inside the game folder (or pick the same `.emdb` in `iamgri`'s Database menu).
6. Launch the game via Steam and open **Multiplayer** from the main menu.

> **Important:** Both host and friend must extract the exact same release ZIP so DLL and data hashes match.
