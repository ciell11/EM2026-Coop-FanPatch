# EM2026 Co-op Fan Patch

> **Disclaimer:** This is an **unofficial community fan patch** built on top of **Esports Manager 2026 Co-op (`EM2026.Multiplayer` v0.4.9)** for full stability, performance, and compatibility with **iamgri mod 4.1.1** and **IamgriBetter 2.0.0-Beta (`autosave-hotfix`)**. All credit for the original game, co-op layer, `iamgri mod`, `IamgriBetter`, and `EM2026PerfBoost` belongs to their respective authors.

## Latest Release: [`v0.5.0-better2`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.5.0-better2) *(Major Stability, Speed & UI Polish)*

### What's Fixed & Improved in `v0.5.0-better2`
- **Eliminated Unauthorized Transfers & Signings on Friend's Club (`Iamgri`, `AbsentClubPatches`, `BuyerPays`, `FirewallPatches`, `ManagerDeals`):**
  - Fixed `PreContracts.AiPass` in `EMSkinCore`, which previously allowed AI pre-contracts to sign random players **for** the friend's club as buyer and did not hide human clubs during AI pre-contract passes.
  - Extended 25 AI protection gates in `AbsentClubPatches` (loans, AI deals, young-talent signings, free-agent claims, proactive releases, transfer listings, overflow lists, bench/academy swaps, fire sales, form poaching) to also protect **online** human clubs & academies during daily simulation (`Lockstep.Simulating`).
  - Ported `BuyerPays` (scopes `TryCancelUserIncomingTransferOnAcademyBudget` & `TryCancelUserIncomingTransferOnFullSquad`), `FirewallPatches.OwnClubOnly`, and `ManagerDeals` (`MarketBook.Book` / `MayBook` + `PlayerPersonalDemandsEvaluator.AiCanMeetDemand`) from `IamgriBetter 2.0.0`'s co-op engine.
- **Fixed Match Simulation Desyncs (`MatchCommands`, `Iamgri`, `BetterCoopGuard`):**
  - Added `Iamgri.PrepareForMatch()` and `BetterCoopGuard.ClearBetterCaches()` right before `PrepareSquadsForMatch` / `ResolveSeries` so cached `RoleStars`, `Chemistry`, `Lineups`, `PlayerModel`, `MatchStats`, `TransferCalculationCache`, and `MarketPerformance` are 100% identical on Host and Friend before every human match (fixes Day 21 `MatchOdds` / `form` divergence).
  - Upgraded `BetterCoopGuard` to **55 co-op desync guards** (added `AcademyRoles.After`, `AcademyMail.TrainingAuthor`, `AcademyMail.RecoveryAuthor` + `TournamentRoster` / `QualifierResults` forfeit fix + `SaveCheckpoint` save fix).
- **Fixed Pure Rifler (`Rifler / None`) Role Selection Bug (`HumanRules`, `Iamgri`, `CommandBus`):**
  - Added a Harmony postfix on `DataPlayer.SetSecondaryRole` that forces `_SecondaryRole_k__BackingField = None`, fires `OnSecondaryRoleChanged`, clears stuck `RolePrefs._entries` entries (`Iamgri.ClearRoleEntry`), and refreshes `SquadTable` immediately on both local and remote clients.
- **Massive Day-Skip Speedup (~10s → ~2–3s) & Smooth Progress Overlay (`CoopPerfBoost`, `Iamgri`, `DayProgress`, `CoopRivalry`):**
  - Added **Deterministic Co-op AI Market Cadence** (5 lockstep-safe hooks in `CoopPerfBoost`): schedules heavy AI market passes by calendar day-of-week (`AITransfers` Tue/Fri, `AIOptimisationPass` Wed/Sun, `AIListedPlayerInterestPass` Mon/Thu/Sat) and rotates 24 deterministically sorted AI clubs per day while protecting all human clubs & academies.
  - Replaced `Iamgri.BeforeAiPass()`'s 32x/day blind reflection cache-wipe with a deterministic `MarketStateSignature()` check so caches only flush when market state actually changes.
  - Added a clean Russian day-skip overlay (`DayProgress`: *«Переход к следующему дню…»*), throttled `CoopRivalry.TickDay()`, and eliminated `FindAnyObjectByType` frame hitches in `MpGame.DetectLocalActivity()`.
- **Polished Russian Co-op UI Visibility (`PlayerAreaPage`, `CompetingOffers`, `CoopRivalry`, `MpGame`):**
  - Added a top **«Обзор коопа»** summary strip and **«⚔ Активная борьба за игроков»** card to **Клубы** (Tab 0) and **Обмен** (Tab 3), plus live `⚔ БОРЬБА ЗА ИГРОКА` toasts whenever human managers bid on the same player.
  - Moved **«★ Общие и ближайшие турниры»** right below the Leaderboard on Tab 0 and added live `★ Общий турнир` notifications whenever both managers enter the same event.
  - Fixed resync/exit UI cleanup (`DayProgress.Hide()` + `WindowHost.Hide()`) to prevent crashes on resync or disconnect.

### Earlier Releases
- **`v0.4.9.9-better2`:** Fixed `SlotData.mpack` save loss (`MatchCheckpoint`) and Cluj-Napoca `1:0 (0 maps)` technical forfeits (`TournamentRoster` / `QualifierResults`).
- **`v0.4.9.8-better2`:** All-in-one merge with `IamgriBetter 2.0.0-Beta` + 5 new co-op features (Achievements Board, 5v5 Role Comparison, Friend Milestones, Live Friend Activity Overlay, 14-Day Schedule Comparison).
- **`v0.4.9.7` / `v0.4.9.6` Stable:** Bidding wars (`CompetingOffers`), host-ordered lockstep trades/bets/scrims/pacts, Top-10 Co-op Players, Derby Archive, Friend Roster Inspector, and `Better130Optimizer`.

## Installation (Both Host & Friend)
1. Install **Esports Manager 2026**, **EM26 ModKit 2.3.0**, and **iamgri mod 4.1.1**.
2. Download the latest all-in-one ZIP (`EM2026_Coop_FanPatch_RU_0.5.0_Better200.zip`) from the [Releases](https://github.com/ciell11/EM2026-Coop-FanPatch/releases) page.
3. Extract the archive into your `Esports Manager 2026` game folder with **Replace Files**.
4. Ensure only **one** `EM2026.Multiplayer.dll` exists in `BepInEx\plugins\` (delete any old copies or `IamgriBetter` bundled duplicates).
5. Launch the game via Steam and open **Multiplayer** from the main menu.

> **Important:** Both host and friend must extract the exact same release ZIP so DLL hashes and databases match 100%.
