# Installation & Troubleshooting Guide

## Step-by-Step Installation (Host & Friend)

1. **Base Prerequisites:**
   - Install **Esports Manager 2026** (Steam).
   - Install **EM26 ModKit 2.3.0** (BepInEx 6 IL2CPP).
   - Install **iamgri mod 4.1.1**.
2. **Download the Fan Patch:**
   - Download `EM2026_Coop_FanPatch_RU_0.6.1_Better200.zip` from the [Latest Release](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/latest).
3. **Extract into the Game Folder:**
   - Extract the ZIP directly into `...\steamapps\common\Esports Manager 2026\` and choose **Replace Files**.
4. **Verify No Duplicate DLLs:**
   - `BepInEx\plugins\` must contain **only one** `EM2026.Multiplayer.dll`.
   - `BepInEx\plugins\IamgriBetter\` must contain **only one** `IamgriBetter.dll`.
   - Delete any older `EM2026.Multiplayer*.dll` copies if present.
5. **Launch via Steam:**
   - Start the game through Steam so Steam P2P networking initializes, then open **Multiplayer** in the main menu.

---

## Troubleshooting

### 1. `"отличается выбранная база iamgri (Database.KeepDatabase ...)"` when joining
Both players must have the exact same `.emdb` database selected in `BepInEx\config\com.gri.emskin.cfg` (for example, both using `iamgri mod (no iamgri Team).emdb`, or both using `iamgri mod.emdb`).
- **Quick Fix:** Double-click **`FIX_FRIEND_SYNC.bat`** in your `Esports Manager 2026` folder, or open `iamgri`'s **Database** menu and pick the same database as the host, then restart the game.

### 2. `"разная версия игры, фанатского патча или IamgriBetter"`
One player has an older `EM2026.Multiplayer.dll` or `IamgriBetter.dll`.
- **Fix:** Both Host and Friend must extract the exact same `v0.6.1-better2` ZIP with **Replace Files** and ensure no duplicate `EM2026.Multiplayer*.dll` exists in `BepInEx\plugins\`.

### 3. Where are my automatic backups stored?
- Automatic backups are created in the background whenever the shared career saves (including every **1st of the month** and every 5 days):
  - `Esports Manager 2026\BepInEx\EM2026-Coop-Backups\`
- Your active game saves live in:
  - `%USERPROFILE%\AppData\LocalLow\NeuronaGames\EsportsManager\Save\<slot>\`

### 4. How do Live 3D Scrims work?
1. Open **«Зона игроков → Соперничество»** and click **`3D-прак BO3`** or **`3D-прак BO1`**.
2. Your friend immediately sees a **floating top-center banner** (`[Принять 3D]` / `[Отклонить]`) from any screen.
3. Once accepted, both PCs automatically unready and load into the 3D Veto screen (`iamgri`'s `VetoPage`) for interactive 2-human map bans, picks, and side selection.
4. Click **Play** (both managers) to launch the live 3D map with round-by-round coaching.
5. Exiting or finishing the scrim restores your shared career cleanly with **zero impact on VRS, tournaments, or RNG**.
