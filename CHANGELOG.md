# Changelog

All notable changes to **EM2026 Co-op Fan Patch** are documented in this file.

---

## [`v0.6.1-better2`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.6.1-better2) — 2026-11-30 *(Latest Stable — Live-Verified)*

### Fixed
- **Autosaves (`CareerFiles` + `MpSave`):** Fixed `NullReferenceException` in `SlotController.EnqueueSave` when hosting directly from the Multiplayer menu (`SlotController.ListUnpackedSlot(slot)` now runs on load, `EnsureSlotMetaLoaded()` validates `_slotMetas` before every save, and a direct `SaveWriter.Write` fallback protects against edge cases).
- **Native `0xC0000005` (`coreclr.dll`) Crash (`CoopPerfBoost` + `MpConfig`):** Permanently disabled the periodic 15-second idle GC trim (`IL2CPP.il2cpp_gc_collect(0)` + `System.GC.Collect(1)`).
- **Live 3D Scrims Crash (`CoopScrim3D`):** Fixed the native `NullReferenceException` inside `SimulationMod.StartSimulation` (caused by `GlobalValues.TrainingMatch = null` instead of `""`, `SimulationMod.ForcedSeed` IL2CPP struct crash, `BuiltInStrategiesOnly = true`, and `ref string` on 9-arg `SimUi.Init`). Live-verified end-to-end in `EsportsManager.exe` (Exit Code 0, 0 errors).
- **Pure Rifler / Entry Role Desync (`Iamgri` + `CommandBus`):** Replaced asymmetric remote-only `ClearRoleEntry` with a symmetric Harmony Postfix on `RolePrefs.UserEntry` that updates `_entries`, `_recs`, `roles-<slot>.tsv`, and the squad table identically on Host and Client.
- **Debounced Budget Slider Desync (`LedgerWatch` + `CommandBus`):** Added `LedgerWatch.BeforeApply()` / `AfterApply()` so incoming remote commands never see or swallow uncommitted local slider drags into `_baseline`, and switched `CommandBus.IssueCall` to `LedgerWatch.FlushNow()`.
- **Database Mismatch Error Clarity (`ModCheck`):** Handshake mismatch now separately checks DLLs, `world/teams/calendar`, and `Database.KeepDatabase` `.emdb` files and points users to `FIX_FRIEND_SYNC.bat`.

### Added & Improved
- **Automatic Monthly Save on the 1st of Every Month:** Guaranteed save + background backup on `Day == 1` in addition to the 5-day interval and `F6`.
- **Reworked 3D Scrims & Rivalry UX:** Deferred scene launch outside `CommandBus.Applying` / `Context.Enter`, packet buffering & `loaded` handshake for veto/round sync, global top-center floating invite banner (`[Принять 3D]` / `[Отклонить]`), sender **`Отменить вызов`** button, and 3D Scrims moved to the top of «Соперничество».
- Bundled **`FIX_FRIEND_SYNC.bat`** in the All-in-One ZIP.

---

## [`v0.6.0-better2`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.6.0-better2) — 2026-11-30 *(Pre-Release — Superseded)*
- Initial experimental release of Live 3D Co-op Scrims (`CoopScrim3D.cs`). Superseded by `v0.6.1-better2`.

---

## [`v0.5.2-better2`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.5.2-better2) — 2026-11-30 *(Stable)*
- Playtested 1h+ (6 in-game months) in 2-PC co-op with **0 desyncs**.
- **~3x faster day skips** (~10.5s → ~3.5s) via `CoopPerfBoost` optimizations.
- Expanded **`BetterCoopGuard`** to **55 guards** for full `IamgriBetter 2.0.0-Beta (autosave-hotfix)` compatibility, including fixing 4-player technical forfeits (`TournamentRoster`).
- Fixed Entry/Rifler UI updates and debounced budget ledger slider spam.

---

## [`v0.4.9.8-better2`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.4.9.8-better2) – `v0.5.1-better2` — 2026-11-29 / 2026-11-30 *(Pre-Releases)*
- Initial All-in-One merge with `IamgriBetter 2.0.0-Beta`.
- Added 5 new co-op features: Co-op Achievements Board, 5v5 Role-by-Role Comparison, Friend Milestone Notifications, Live Friend Activity Overlay, and 14-Day Schedule Comparison.

---

## [`v0.4.9.7`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.4.9.7) — 2026-11-29 *(Legacy Stable for IamgriBetter 1.3.0)*
- Fixed Competing Bids / Bidding Wars (`CompetingOffers`) so human managers can always outbid each other on the same player across all vanilla, `iamgri`, and `IamgriBetter` windows.

---

## [`v0.4.9.6`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.4.9.6) — 2026-11-29 *(Stable)*
- Fixed client-side lockstep ordering (`NetSession.IsHostOrderedOp` + `CommandBus.IssueOrdered`).
- Fixed core-reload crashes and live friend transfer feed announcements.
- Redesigned Russian **«Зона игроков»** into 5 clean tabs.
- Added Manager Bets, Quick Scrims BO3, Non-Aggression Pacts & Protected Targets, Top-10 Co-op Players, Full Derby Archive, One-Click Friend Roster Inspector, and persistent `MP_rivalry.json`.

---

## `v0.4.9.1` – `v0.4.9.4` — 2026-11-28
- Initial `BetterCoopGuard` for `iamgri` + `IamgriBetter`, `Better130Optimizer`, 165 FPS menu unlock, 4 ms incremental GC, async background `CareerBackup`, direct manager-to-manager trades & counter-offers, and Russian UI localization.
