# EM2026 Co-op — Fan Patch (Early Alpha)

> [!WARNING]
> **Early Alpha / Unofficial Fan Patch (\0.4.9.1-alpha\).**
> Community-made patch built on top of **EM2026 Multiplayer 0.4.9 (iamgri edition)**. Expect rough edges — always back up your saves before installing. All credit for the base game and original mods goes to their respective authors (**NeuronaGames**, **iamgri**, and the authors of **EM2026 Multiplayer**, **IamgriBetter**, and **EM2026PerfBoost**).

---

## What's Included

Download **\EM2026_Coop_FanPatch_RU_0.4.9.1_Better_Perf.zip\** from **[Releases](https://github.com/ciell11/EM2026-Coop-FanPatch/releases)** — everything is bundled into one clean archive (you do **not** need to install \EM2026PerfBoost\ or \IamgriBetter\ separately):

1. **Fixed Non-Host Transfer Budget Bug (\HumanTransferBudget.cs\)**
   - Previously, when a scheduled transfer completed in \ContractEngine.TickDueTransfers\, only the host's (slot 0) transfer budget was deducted while joined friends (slot 1+) kept their transfer budget untouched.
   - Now all human managers are charged accurately and deterministically in lockstep (with double-charge protection).
2. **Freeze, Stutter & Crash Fixes**
   - **Budget Slider Debounce (0.22s):** Eliminates the flood of 45+ consecutive \ledger\ network commands and disk writes per second while dragging budget sliders in Finances.
   - **Faster Steam P2P Transfers:** Replaced byte-by-byte IL2CPP interop loops with bulk \Buffer.BlockCopy\ / \MemoryStream.Write\ (up to 100x faster save sync) and raised the silence timeout from \45s\ to \120s\ to prevent false disconnects during heavy loads/saves.
   - **Thread-Safe AI Matches:** Snapshots the match list in \MatchesEngine.ProcessAIMatches\ to prevent \Collection was modified\ crashes (especially with third-place decider matches).
   - **Idle Memory Guard:** Runs gentle IL2CPP + .NET GC cleanup in menus when heap growth exceeds \512 MB\.
3. **Lockstep-Safe Performance Optimizations** (ported from \EM2026PerfBoost\, excluding simulation-altering modules):
   - UI FPS unlocker (\165 FPS\ cap in menus, 3D match scenes untouched).
   - Smooth incremental GC (\4 ms\ slice in UI scenes).
   - Strips native stack traces from regular Unity \Debug.Log\/\Warning\ calls and filters verbose console Info spam.
   - Disables \GraphicRaycaster\ on hidden vanilla canvases under \iamgri mod\.
   - \SaveEveryDays = 3\ default in the bundled config for faster day transitions (\F6\ saves at the end of the current day).
4. **\IamgriBetter 1.3.0-hotfix\ Compatibility**
   - Bundled in the release archive, whitelisted in \ModCheck\, and verified by SHA256 hash across host and clients to prevent desyncs.
5. **\iamgri mod\ UI Styling**
   - Replaced vanilla blue popups and glossy buttons with flat rounded cards, crisp 1px borders, \Inter\/\Montserrat\ fonts, and live \iamgri\ theme/accent colors (\F1\).
6. **Russian Co-op UI Localization**
   - Translated the Multiplayer menu, Waiting Room, team picker/creator, Continue/Waiting button, Save & Close dialog, Player Area, VRS Core, Host Panel (\F10\), and status notices.

---

## Requirements (Must Match for Host & All Friends)

- **Esports Manager 2026** (Steam, up to date)
- **EM26 ModKit 2.3.0**
- **iamgri mod 4.1.1** (same gameplay settings)
- This fan patch archive (**installed on all PCs**)

---

## Installation (No Game Reinstall Needed)

1. Close the game.
2. Open the game folder: Steam → Right-click *Esports Manager 2026* → **Manage → Browse local files**.
3. Download \EM2026_Coop_FanPatch_RU_0.4.9.1_Better_Perf.zip\ from **[Releases](https://github.com/ciell11/EM2026-Coop-FanPatch/releases)** and extract it into the game folder, choosing **Replace** when prompted.
4. Make sure there is no standalone \EM2026PerfBoost\ plugin and only **one** \EM2026.Multiplayer.dll\ inside \BepInEx\plugins\.
5. Launch the game from Steam and open **Multiplayer** from the main menu.

---

## Hotkeys

| Key | Action |
|---|---|
| \F6\ | (Host) Save the shared career at the end of the current day |
| \F7\ | Take back your Ready / Continue vote |
| \F9\ | Toggle the multiplayer status overlay |
| \F10\ | (Host) Open the Host Panel |