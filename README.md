# EM2026 Co-op Fan Patch (Early Alpha)

> **Disclaimer:** This is an **unofficial, early-alpha fan patch** built on top of **Esports Manager 2026 Co-op (`EM2026.Multiplayer` v0.4.9)** for compatibility with **iamgri mod 4.1.1** and **IamgriBetter 1.3.0-hotfix**. All credit for the original game, co-op layer, `iamgri mod`, `IamgriBetter`, and `EM2026PerfBoost` belongs to their respective authors.

## Latest Pre-Release: `v0.4.9.3-alpha`

### What's New in `v0.4.9.3-alpha`
- **Eliminated `IamgriBetter` Day-Skip Desyncs (`BetterCoopGuard`):**
  - Automatically suppresses non-deterministic / per-PC local hooks inside `IamgriBetter 1.3.0-hotfix` while a co-op session is active (`IamgriThirdPlace` prize-pool split & local `thirdplace-<hash>.txt` deciders, out-of-band `IamgriGrandSlam.AwardPipeline` autosaves/RNG, `ProfileEnhancements.TransferPolicy`, `SingaporeInvites`, `TalentReports`, `StartupRatings`, `AcademyStaff.TrainingDay`, `CareerOptions.Tick`).
  - Single-player careers remain 100% untouched.
- **Fixed UI & Day-Transition Lag (`Better130Optimizer`):**
  - Integrated `EM2026PerfBoost`'s `Better130Optimizer` directly into `CoopPerfBoost` (throttles `MenuPresentation.Refresh`, caches `TeamColor`/`TableColor`/`BadgeColours`, caches `CareerOptions.IsFrozen`, throttles background `IamgriBetter` ticks).
  - Fixed `CoopPerfBoost.Tick()` execution order so optimizations and guards attach right from the main menu.
- **Fixed Non-Host Transfer Budget Deduction (`HumanTransferBudget`):**
  - Fixed the `StillPending` bug where completed offers remained in `DataOffers.ContractTransfers` (`IsActiveNegolations = false`) and skipped budget charging.
  - Now tracks actual squad/academy arrival transitions across both `ContractEngine.TickDueTransfers` and `ContractEngine.AddToTransfer` and reliably deducts any unpaid transfer fee from the friend's ledger without ever double-charging.
- **Fixed Manager-to-Manager Transfers (Friend Bids -> Host Accepts):**
  - Allows `FirewallPatches.BeforeSilentNegotiation` and `CareerOptions.Candidate` during accepted human-to-human deal settlement (`CompletingManagerDeal`).
  - Prevents spurious `RaisePlayerTransferDemand` stalls, syncs the buyer's real club `TransferBudget` before `ProcessDueSellerSideTransfer`, blocks erroneous AI collapse, and falls back to `OfferLifecycle.CompleteAiBuyerSellerSideTransfer` if needed.
- **Friend Manager Profile / Name Selector (`HumanManager`):**
  - Added a **Manager** button in the Multiplayer menu and Waiting Room / Team Picker.
  - Friends can pick one of their existing saved managers (`ManagerCollection`) or type a custom manager nickname — displayed in the top-left club crest (`TopMenuLogoAndName` & `EMSkinCore.Sidebar`), Waiting Room, Status Box, and Player Area instead of the host's/default manager.

### Features from `v0.4.9.1-alpha` – `v0.4.9.2-alpha`
- **Direct Connect by 17-digit SteamID** (works even when the host is **Invisible** in Steam or not on friends list) and **TCP `IP:port`** (Radmin VPN / LAN), plus a **Copy Code** button for the host.
- **iamgri-styled Russian Co-op UI** (`PageKit.Dress`, live theme & accent).
- **Performance & Stability**: 0.22s budget slider debounce (flushed before day advance), bulk Steam P2P packet copy, 120s silence timeout, 165 FPS menu unlock, 4 ms incremental GC, idle memory guard, and thread-safe `MatchesEngine.ProcessAIMatches`.

## Installation (Both Host & Friend)
1. Install **Esports Manager 2026**, **EM26 ModKit 2.3.0**, and **iamgri mod 4.1.1**.
2. Download the latest release ZIP from the [Releases](https://github.com/ciell11/EM2026-Coop-FanPatch/releases) page.
3. Extract the archive into your `Esports Manager 2026` game folder with **Replace Files**.
4. Ensure only **one** `EM2026.Multiplayer.dll` exists in `BepInEx\plugins\`.
5. Launch the game via Steam and open **Multiplayer** from the main menu.

> **Warning:** Both host and friend must use the exact same release ZIP so DLL hashes match.