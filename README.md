# EM2026 Co-op Fan Patch

> **Disclaimer:** This is an **unofficial community fan patch** built on top of **Esports Manager 2026 Co-op (`EM2026.Multiplayer` v0.4.9)** for full stability, performance, and compatibility with **iamgri mod 4.1.1** and **IamgriBetter 2.0.0-Beta (`autosave-hotfix`)**. All credit for the original game, co-op layer, `iamgri mod`, `IamgriBetter`, and `EM2026PerfBoost` belongs to their respective authors.

## New Feature Pre-Release: [`v0.6.0-better2`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.6.0-better2) *(Live 3D Scrims + Interactive Veto — Ready for 2-PC Playtest)*
- **Live Interactive 3D Practice Matches (BO3 & BO1) Between Friends (`CoopScrim3D`):**
  - Challenge your friend to a **3D-прак BO3** or **3D-прак BO1** anytime from **«Зона игроков → Соперничество»** (incoming invites also appear right at the top of **«Клубы»**).
  - **Interactive 2-Human Map Ban/Pick Veto on `iamgri mod`'s `VetoPage`:** Both managers take turns banning maps, picking maps, and choosing starting sides (T/CT) live on `iamgri`'s full Ban-Pick screen (logos, 3-month map stats, artwork cards, BAN/PICK/DECIDER & T/CT badges).
  - **Live 3D Match Simulation Together:** Both players load into `GameState.Simulating` with identical `teams[0]/teams[1]`, `ForcedSeed`, and `BuiltInStrategiesOnly`; each manager coaches their own team (round buy & tactics synced via `NetSession` before each round).
  - **100% Career State Isolation (Zero Desync Design):** Snapshots & restores `MyRandom`, `GlobalValues.TeamId/DataTeam/CurrentMatch/TrainingMatch`, and guards `MatchesEngine.ApplyMapTrainingProgress/EndMatch` during 3D scrims so returning to `GameState.Managing` never shifts career state. Final map scores, MVP, +2/+1 form bonus (14-day bonus cooldown), and match report email commit deterministically via `CommandBus`.
- Includes every stability & speed fix from **`v0.5.2-better2 [STABLE]`**.

## Latest Stable Release: [`v0.5.2-better2 [STABLE]`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.5.2-better2) *(Playtested 1h+ / 6 Months In-Game, 0 Desyncs)*
- **All-in-One Package:** Includes `EM2026.Multiplayer.dll` + `IamgriBetter 2.0.0-Beta` (databases, 2026–2027 calendars, trophies, logos).
- **Friend Club Full Protection**, **Zero Match & Role Desyncs** (55 `BetterCoopGuard` hooks), **2–3 Second Day-Skip Speedup** (5-hook deterministic AI market cadence), and **Polished Russian Co-op UI**.

## Legacy Stable Release (for IamgriBetter 1.3.0): [`v0.4.9.7`](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/tag/v0.4.9.7)

## Installation (Both Host & Friend)
1. Install **Esports Manager 2026**, **EM26 ModKit 2.3.0**, and **iamgri mod 4.1.1**.
2. Download the desired ZIP (`EM2026_Coop_FanPatch_RU_0.6.0_Better200_Scrim3D.zip` for Live 3D Scrims, or `v0.5.2-better2` Stable) from [Releases](https://github.com/ciell11/EM2026-Coop-FanPatch/releases).
3. Extract into your `Esports Manager 2026` game folder with **Replace Files**.
4. Ensure only **one** `EM2026.Multiplayer.dll` exists in `BepInEx\plugins\`.
5. Both Host and Friend must use the exact same ZIP. Existing `v0.5.x` saves remain 100% compatible.