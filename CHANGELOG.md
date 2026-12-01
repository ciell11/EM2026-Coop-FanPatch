# Changelog

All notable changes to **EM2026 Co-op Fan Patch** are documented in this file.

---

## [`v0.7.0-better2`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.7.0-better2) — 2026-12-01 *(Latest Stable — Live-Verified)*

### Fixed
- **Friend Manager Selection & All 6 CEO Skills (`HumanManager.cs` + `CommandBus.cs` + `MultiplayerMenu.cs` + `WaitingRoom.cs`):**
  - Previously, choosing a manager only overwrote a single local UI text label while leaving the friend's club with the default AI CEO and default AI skills.
  - Now loads complete manager profiles from `Managers.mpack` (Nick, First Name, Surname, Nationality, Birthday, Gender, Portrait, and all 6 CEO attributes: `Communication`, `FinancialLiteracy`, `Leadership`, `Vision`, `Delegation`, `PublicImage`) and deterministically applies them to each human club's real `DataStaff` (`StaffRole.CEO`) via ordered `set-manager` sync command across both PCs.
  - Automatically applies a joining friend's chosen (or first saved) manager profile on session start and persists it cleanly inside the save.
- **Entry & Pure Rifler Role Switching Bug (`Iamgri.cs` + `HumanRules.cs`):**
  - Fixed root cause where `RolePrefs.UserEntry/2` and `RolePrefs.MarkUser/1` were flagged `hostOrdered: true` while `DataPlayer.SetSecondaryRole` ran immediately, causing client dropdowns to snap back to `Entry` or the previous role before the host echo arrived.
  - Guaranteed clean state transitions across `Entry`, `Pure Rifler (None)`, `Support`, `Lurker`, `2nd Sniper`, and `AWPer`, and relabeled the `None` option in `SquadTable` as `Чистый рифлер` so Pure Rifler is clearly visible.
- **Quick Scrims Imbalance (`CoopRivalry.cs`):**
  - Fixed the overly steep linear formula (`(powA - powB) * 0.14` on the 0..20 rating scale) that gave a 0.5-star underdog an ~88–90% loss rate in BO3.
  - Replaced with a calibrated deterministic **MR12 + MR3 Overtime** round-by-round simulator using SplitMix64 PRNG, real `DataTeam.MapTraining` & `PermaBanMaps` veto, IGL calling, Coach rating, player form, CT/T half scores, and per-player K/D + HLTV-style Series MVP.
  - Added both **Quick BO3** and **Quick BO1**, lowered cooldown from 30 days to 7 days, and added pre-match odds & best-map preview.
- **3D Scrims Status (`PlayerAreaPage.cs` + `CoopRivalry.cs` + `NetSession.cs`):**
  - Marked 3D Scrims clearly as **In Development** (`3D-прак (В разработке)`) with disabled launch buttons so players cannot get stuck on the unfinished 3D veto flow. Also fixed the `scrim3d` packet length switch bug (`case 8` -> `case 7`) in `NetSession.cs`.
- **Stability & Crash Hardening (`CoopPerfBoost.cs` + `WindowHost.cs` + `SaveAndClose.cs` + `MpSave.cs` + `MpPlugin.cs`):**
  - Deferred `IamgriBetter` Harmony attachment from background `AssemblyLoad` threads strictly to the Unity main thread (`Tick()`).
  - Added full `OnSceneLeaving()` cleanup in `WindowHost`, `PlayerAreaPage`, `SaveAndClose`, and `HumanManager` to prevent touching destroyed IL2CPP Unity objects after scene loads.
  - Made all co-op save file writes (`MP_session.json`, `MP_rivalry.json`, `MP_<Team>.msgpack`, `MP_<Team>.json`) atomic via `.tmp -> File.Move`.
  - Added lightweight unhandled-exception & process-exit diagnostics logging to `BepInEx\mp-crash.log`.

### Added
- **Two-People Main Menu Icon (`Iamgri.cs`):** Crisp 64x64 procedural anti-aliased two-person silhouette icon + matching hover glow on the Multiplayer entry in `iamgri`'s main menu.
- **Managers (CEO) & 6-Skill Comparison Card (`PlayerAreaPage.cs`):** Side-by-side comparison of all human managers' real CEO skills inside «Зона игроков → Клубы», plus an inline **«Сменить мой профиль менеджера»** live switcher.
- **1v1 Map Pool Comparison Card (`PlayerAreaPage.cs`):** Compares both clubs' real `MapTraining` percentages and PermaBans across all 7 active CS2 maps.
- **1-Click Co-op Friend Pings (`PlayerAreaPage.cs` + `NetSession.cs` + `MpGame.cs`):** Quick non-state chat pings right from the Co-op Summary Strip (`«Го продолжать!»`, `«Глянь обмен»`, `«Го спарринг!»`, `«Секунду, думаю»`).

---

## [`v0.6.2-better2`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.6.2-better2) — 2026-12-01 *(Stable — Live-Verified)*

### Fixed
- **Critical 1st-of-Month Post-Major Crash (`coreclr.dll 0xC0000005`) & Save Failure (`MessagePack` / `StickerShareFormatter`) (`StickerFix.cs` + `MpSave.cs`):**
  - Diagnosed a vanilla Unity IL2CPP generic-sharing bug in `StickerMoney` (`PlayersOfMajor` / `CastOf` / `Split`): `List<StickerPlayer>` (`ValueType`) entries were shifted by `0x10` bytes, writing a raw `Il2CppClass*` pointer into `StickerShare.PlayerId`, `null` into `Nick`, and a truncated pointer into `PrRating`.
  - Added deterministic **`StickerFix`** hooks on `StickerMoney.Split`, `StickerMoney.Build`, `StickerMoney.SplitOfMonth`, `SlotController.BuildSaveJob`, and `SlotController.LoadSlot`: rebuilds the team sticker (60%) + 5 PR-weighted player autograph stickers (40%) cleanly and sanitizes any corrupted `StickerShare` pointers before save or on load.

---

## [`v0.6.1-better2`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.6.1-better2) — 2026-11-30 *(Stable)*

### Fixed
- **Autosaves (`CareerFiles` + `MpSave`):** Fixed `NullReferenceException` in `SlotController.EnqueueSave` when hosting directly from the Multiplayer menu (`SlotController.ListUnpackedSlot(slot)` on load, `EnsureSlotMetaLoaded()`, and direct `SaveWriter.Write` fallback).
- **Native `0xC0000005` (`coreclr.dll`) Crash (`CoopPerfBoost` + `MpConfig`):** Permanently disabled the periodic 15-second idle GC trim (`IL2CPP.il2cpp_gc_collect(0)` + `System.GC.Collect(1)`).
- **Debounced Budget Slider Desync (`LedgerWatch` + `CommandBus`):** Added `LedgerWatch.BeforeApply()` / `AfterApply()` and `LedgerWatch.FlushNow()`.
- **Database Mismatch Error Clarity (`ModCheck`):** Handshake mismatch separately checks DLLs, `world/teams/calendar`, and `Database.KeepDatabase` `.emdb` files and points users to `FIX_FRIEND_SYNC.bat`.

### Added
- Automatic Monthly Save on the 1st of every month (`Day == 1`) + background backup.
- Bundled **`FIX_FRIEND_SYNC.bat`** in the All-in-One ZIP.

---

## [`v0.5.2-better2`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.5.2-better2) — 2026-11-30 *(Stable)*
- Playtested 1h+ (6 in-game months) in 2-PC co-op with **0 desyncs**.
- **~3x faster day skips** (~10.5s -> ~3.5s) via `CoopPerfBoost` optimizations.
- Expanded **`BetterCoopGuard`** to **55 guards** for full `IamgriBetter 2.0.0-Beta (autosave-hotfix)` compatibility, including fixing 4-player technical forfeits (`TournamentRoster`).

---

## [`v0.4.9.7`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.4.9.7) — 2026-11-29 *(Legacy Stable for IamgriBetter 1.3.0)*
- Fixed Competing Bids / Bidding Wars (`CompetingOffers`), 5-tab Player Area, Manager Bets, Quick Scrims, Non-Aggression Pacts, Protected Targets, Top-10 Co-op Players, Full Derby Archive, and Friend Roster Inspector.
