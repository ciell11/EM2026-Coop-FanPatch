# EM2026 Co-op Fan Patch

> **Disclaimer:** This is an **unofficial community fan patch** built on top of **Esports Manager 2026 Co-op (`EM2026.Multiplayer` v0.4.9)** for full stability, performance, and compatibility with **iamgri mod 4.1.1** and **IamgriBetter 2.0.0-Beta (`autosave-hotfix`)**. All credit for the original game, co-op layer, `iamgri mod`, `IamgriBetter`, and `EM2026PerfBoost` belongs to their respective authors.

## Latest Stable Release: [`v0.5.2-better2`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.5.2-better2) *(Recommended — Playtested 1h+ / 6 Months In-Game, 0 Desyncs)*
- **All-in-One Package:** Includes `EM2026.Multiplayer.dll` (`v0.5.2`) + `IamgriBetter 2.0.0-Beta` (databases, 2026–2027 calendars, trophies, logos).
- **Friend Club Full Protection (`Iamgri`, `AbsentClubPatches`, `BuyerPays`, `FirewallPatches`, `ManagerDeals`):** Eliminates unauthorized AI pre-contracts, random signings, loans, releases, and bench/academy swaps on online human clubs & academies.
- **Zero Match & Role Desyncs (`MatchCommands`, `BetterCoopGuard` 55 guards, `HumanRules`, `Iamgri`):** Clears all `iamgri` and `IamgriBetter` caches before human matches, fixes pure Rifler & Entry/Lurker/Support role syncing (`roles-*.tsv`), fixes `SlotData.mpack` saves, and prevents `1:0` technical forfeits.
- **2–3 Second Day-Skip Speedup (`CoopPerfBoost`, `Iamgri`, `DayProgress`):** Lockstep-safe deterministic AI market cadence (5 hooks), market-signature memo caching (instead of 32x/day reflection wipes), and a clean Russian day-skip progress overlay.
- **Polished Russian Co-op UI (`PlayerAreaPage`, `CompetingOffers`, `CoopRivalry`):** Top «Обзор коопа» strip, visible «Активная борьба за игроков» bidding wars card & live alerts, «★ Общие и ближайшие турниры» right under the leaderboard, 5v5 role comparison, 14-day schedule, Achievements Board, live friend activity overlay, bets, BO3 scrims, and non-aggression pacts.

## Legacy Stable Release (for IamgriBetter 1.3.0): [`v0.4.9.7`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.4.9.7)
- Recommended only if you are still on **IamgriBetter 1.3.0-hotfix** and do not want to upgrade to **IamgriBetter 2.0.0-Beta**.

> **Note on `[UNSTABLE]` Pre-Releases:** Intermediate builds (`v0.4.9.8`–`v0.5.1`, `v0.4.9.5-beta`, `v0.4.9.1`–`v0.4.9.3`) had known desync or save bugs and are marked **Pre-release / [UNSTABLE]**. Always use **`v0.5.2-better2 [STABLE]`**.

## Installation (Both Host & Friend)
1. Install **Esports Manager 2026**, **EM26 ModKit 2.3.0**, and **iamgri mod 4.1.1**.
2. Download **[`EM2026_Coop_FanPatch_RU_0.5.2_Better200.zip`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.5.2-better2)** from the Releases page.
3. Extract the archive into your `Esports Manager 2026` game folder with **Replace Files**.
4. Ensure only **one** `EM2026.Multiplayer.dll` exists in `BepInEx\plugins\`.
5. Launch the game via Steam and open **Multiplayer** from the main menu.

> **Important:** Both host and friend must extract the exact same release ZIP so DLL hashes and databases match 100%.