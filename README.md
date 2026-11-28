# EM2026 Co-op Fan Patch (Early Alpha)

> **Disclaimer:** This is an **unofficial, early-alpha fan patch** built on top of **Esports Manager 2026 Co-op (`EM2026.Multiplayer` v0.4.9)** for compatibility with **iamgri mod 4.1.1** and **IamgriBetter 1.3.0-hotfix**. All credit for the original game, co-op layer, `iamgri mod`, `IamgriBetter`, and `EM2026PerfBoost` belongs to their respective authors.

## Latest Pre-Release: `v0.4.9.4-alpha`

### What's New in `v0.4.9.4-alpha`
- **Eliminated All 3 Remaining Desync Causes (Verified Across 173-Day Playtest):**
  - Disabled experimental `BudgetAuto` in co-op so manual slider splits never conflict with per-PC auto-allocation.
  - Excluded cosmetic `IsRead` flags on emails and talks from `DayChecksum` (opening a chat/email right before day-advance can no longer cause false reloads).
  - Excluded UI price cache `pricemem-*.tsv` from `DayChecksum` (inspecting a player card can no longer cause false reloads).
- **Fixed Main Menu HUD Flickering & Brief "Not Responding" Freezes:**
  - Synced `I_Multiplayer` `SiblingIndex` with `MainMenuPage._items` and prevented `IamgriBetter`'s `MenuPresentation.Refresh()` from fighting `MainMenuPage.Column()` every second.
  - Removed blocking `Resources.UnloadUnusedAssets()` calls from idle memory cleanup (replaced with lightweight non-blocking GC).
- **Bidding Wars & Competing Transfer Offers on the Same Player (`CompetingOffers`):**
  - Fixed the lock that prevented two human managers from submitting competing transfer offers for the same AI-team player.
  - Both managers now receive an in-game **Bidding War** notification when competing for the same target; the better offer wins cleanly.
- **Manager-to-Manager Transfers & Counter-Offers (`ManagerDeals`):**
  - Prevented premature `TryCancelStaleSellerTransfer` cancellation on accepted human-to-human deals and added a guaranteed `TickDueTransfers` due-date completion pass.
  - Unlocked **counter-offers between managers**: sellers can send counter terms (fee, date, transfer/loan), delivered directly into the buyer's inbox + notification.
- **Fixed Friend Manager Selector (`HumanManager`):**
  - Multi-source saved manager loader (`MainMenuInitializer`, `MessagePackStorage`, `ManagerCollection`) with immediate config persistence.
  - Continuous crest sync across `TopMenuLogoAndName`, `logoOrg/Text (TMP)`, and `EMSkinCore.Sidebar._crestManager`.
- **Co-op Hall of Fame (`PlayerAreaPage`):**
  - Added a **Co-op Hall of Fame** rivalry card in Player Area tracking Titles Leader, Prize Money Leader, Head-to-Head Derby King, Most Expensive Transfer, Strongest Starting Five, and Co-op Star Player — plus full Russian localization of the page.

### Earlier Releases (`v0.4.9.1-alpha` – `v0.4.9.3-alpha`)
- `BetterCoopGuard` (28 co-op desync guards for `IamgriBetter 1.3.0-hotfix`, single-player untouched) + integrated `Better130Optimizer`.
- Fixed non-host transfer budget deduction (`HumanTransferBudget`).
- Direct connect by **17-digit SteamID** (works even while Invisible in Steam) and **TCP `IP:port`** (Radmin VPN / LAN), plus host **Copy Code** button.
- `iamgri`-styled Russian co-op UI, 0.22s budget slider debounce, bulk Steam P2P packet copy, 120s silence timeout, 165 FPS menu unlock, 4 ms incremental GC, and thread-safe `MatchesEngine.ProcessAIMatches`.

## Installation (Both Host & Friend)
1. Install **Esports Manager 2026**, **EM26 ModKit 2.3.0**, and **iamgri mod 4.1.1**.
2. Download the latest release ZIP from the [Releases](https://github.com/ciell11/EM2026-Coop-FanPatch/releases) page.
3. Extract the archive into your `Esports Manager 2026` game folder with **Replace Files**.
4. Ensure only **one** `EM2026.Multiplayer.dll` exists in `BepInEx\plugins\`.
5. Launch the game via Steam and open **Multiplayer** from the main menu.

> **Warning:** Both host and friend must use the exact same release ZIP so DLL hashes match.