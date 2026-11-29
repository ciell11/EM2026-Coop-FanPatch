# EM2026 Co-op Fan Patch

> **Disclaimer:** This is an **unofficial community fan patch** built on top of **Esports Manager 2026 Co-op (`EM2026.Multiplayer` v0.4.9)** for full stability and compatibility with **iamgri mod 4.1.1** and **IamgriBetter (1.3.0-hotfix / 2.0.0-Beta)**. All credit for the original game, co-op layer, `iamgri mod`, `IamgriBetter`, and `EM2026PerfBoost` belongs to their respective authors.

## Latest Unverified Pre-Release: [`v0.4.9.8-better2`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.4.9.8-better2) *(Needs 2-PC Playtest)*
- **All-in-One Merge with `IamgriBetter 2.0.0-Beta (2026-11-29 autosave-hotfix)`:** Bundles `IamgriBetter.dll` 2.0.0-Beta, updated databases, 2026–2027 calendars, trophies, and logos together with our Russian Co-op Fan Patch (`EM2026.Multiplayer.dll`).
- **45 Co-op Desync Guards (`BetterCoopGuard`):** Quietly disables Better 2.0.0's experimental bundled English multiplayer engine via `AssemblyLoad` and guards `TournamentBulletins`, `SaveCheckpoint`, `TournamentLocks`, `SquadTalk`, `AcademyHiring`, `IamgriThirdPlace`, `IamgriGrandSlam`, `CareerOptions`, and `StartupRatings` in co-op (single-player untouched).
- **5 New Co-op Features:** Co-op Achievements Board (*Доска достижений*), 5v5 Role-by-Role Lineup Comparison (*Пятёрка против Пятёрки*), Friend Milestone Notifications, Live Friend Activity Overlay (*Чем занят друг*), and 14-Day Schedule Comparison (*График на 14 дней*).
- Live game startup verified with **0 errors**; **not yet playtested in 2-PC multiplayer** — download from the [Pre-Release page](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.4.9.8-better2).

## Latest Stable Release: [`v0.4.9.7`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.4.9.7) *(Recommended)*

### What's New in `v0.4.9.7` (Bidding War Hotfix)
- **Fixed Competing Bids / Outbidding on the Same Player (`CompetingOffers`):**
  - Scoped `PlayerTransferWindow` (`Init`/`Renew`/`Buy`), `TransferOfferPopup.Init`, `ContractOfferPopup` (`Init`/`CreateOffer`), `PopupCreator` (`ShowTransferOffer`/`ShowContractOffer`), and patched `AiMarketRules.HasActiveNegotiations`.
  - Added a local-UI fallback in `CompetingOffers.AfterBusy` (strictly when `!Lockstep.Simulating && !CommandBus.Applying`) so NO vanilla, `iamgri`, or `IamgriBetter` UI screen can grey out the offer button when another human manager has an active bid — while keeping AI behavior and lockstep determinism 100% intact.

### Included from `v0.4.9.6` Stable
- **Fixed Client-Side Lockstep Ordering (`NetSession` + `CommandBus` + `ManagerTrades`):**
  - Fixed a critical bug in `v0.4.9.5-beta` where custom client commands (`trade-accept`, `trade-decline`, `trade-propose`) were added to `_pendingLocal` and skipped when broadcast back by the host, causing client trades not to apply locally and triggering a next-day desync.
  - Added unified host-ordered dispatch (`NetSession.IsHostOrderedOp` + `CommandBus.IssueOrdered`) and button debounce for all custom co-op actions (trades, bets, scrims, pacts).
- **Fixed Core-Reload Crashes & 165x/sec Reflection Loop (`CoopPerfBoost`, `PageKit`, `MpGame`):**
  - Guarded `CoopPerfBoost.AttachToCore` per `EMSkinCore` assembly so color caches are preserved instead of cleared every frame and core reloads stay safe.
  - Updated `PageKit` to refresh `Cards.Dress` / `UiKit.AddText` cleanly across `iamgri` core reloads, and hid custom UI windows before returning to the main menu to eliminate `NullReferenceException`s on resync.
- **Fixed Live Friend Transfer Feed (`HumanTransferBudget`):**
  - Decoupled live transfer announcements from non-host fee deduction so both host and friend reliably see each other's paid AND free-agent signings (`TickDueTransfers`, `AddToTransfer`, `CreateNewContractPlayer`).
- **Redesigned Russian «Зона игроков» (5 Clean Tabs):**
  - Organized all co-op dashboards into 5 one-click Russian tabs (**Клубы**, **Зал славы**, **Игроки**, **Обмен**, **Соперничество**) so previously hidden/below-the-fold sections (Club vs Club 1v1, Transfer Balance, Yearly Champions, `★ ОБЩИЙ` tournaments) are always immediately visible.

### New Co-op Features in `v0.4.9.6`
- **Manager Bets (`Соперничество`):** Wager `$50K`–`$500K` from transfer budget on the next Head-to-Head derby or a shared tournament, with deterministic automatic payout before daily checksum.
- **Co-op Scrims BO3 (`Соперничество`):** Challenge a friend's club to a 3-map training match (30-day cooldown, zero VRS/tournament impact, pure seeded deterministic map simulation, Match MVP, `+2`/`+1` form boost, and match report email).
- **Non-Aggression Pact & Protected Targets (`Соперничество`):** Sign a 30-day or 90-day Non-Aggression Pact and tag up to 2 transfer targets as protected — both managers receive a live warning if bids cross paths.
- **Top-10 Co-op Players (`Зал славы`):** Combined leaderboard of the top 10 players across all human managers' clubs (Stars, Potential, HLTV Rating, Salary, Contract End).
- **Full All-Time Derby Archive (`Зал славы`):** Complete chronological archive of every Head-to-Head match between human managers (date, tournament, map score, and winner).
- **One-Click Friend Roster & Contracts Inspector (`Клубы → Сравнение клубов`):** Inspect your friend's starting five, bench, academy, stars, potential, form, wages, and expiring contracts directly inside the 1v1 Club Comparison card.
- **Persistent Rivalry State (`MP_rivalry.json`):** Active bets, scrim history, and pacts save and sync automatically alongside `MP_session.json`.

### Built on Earlier Fixes (`v0.4.9.1` – `v0.4.9.4`)
- Zero-desync `iamgri` + `IamgriBetter` compatibility (`BetterCoopGuard` 28 guards, `BudgetAuto` disabled in co-op, cosmetic `IsRead` & UI `pricemem-*.tsv` excluded from checksum).
- `Better130Optimizer` (10 hot-path optimizations), 165 FPS menu unlock, 4 ms incremental GC, `SaveEveryDays = 5`, async background auto-backup (`CareerBackup`), bidding wars (`CompetingOffers`), manager-to-manager counter-offers (`ManagerDeals`), direct SteamID & TCP connect, and `iamgri` menu icon twitch fix.

## Installation (Both Host & Friend)
1. Install **Esports Manager 2026**, **EM26 ModKit 2.3.0**, and **iamgri mod 4.1.1**.
2. Download the latest **Stable** ZIP (`EM2026_Coop_FanPatch_RU_0.4.9.6_Stable.zip`) from the [Releases](https://github.com/ciell11/EM2026-Coop-FanPatch/releases) page.
3. Extract the archive into your `Esports Manager 2026` game folder with **Replace Files**.
4. Ensure only **one** `EM2026.Multiplayer.dll` exists in `BepInEx\plugins\`.
5. Launch the game via Steam and open **Multiplayer** from the main menu.

> **Important:** Both host and friend must use the exact same release ZIP so DLL hashes match.
