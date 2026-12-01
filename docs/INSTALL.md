# Installation & Troubleshooting Guide

## Step-by-Step Installation (Host & Friend)

1. **Base Prerequisites:**
   - Install **Esports Manager 2026** (Steam).
   - Install **EM26 ModKit 2.3.0** (BepInEx 6 IL2CPP).
   - Install **iamgri mod 4.1.1**.
2. **Download the Fan Patch:**
   - Download `EM2026_Coop_FanPatch_RU_0.7.0_Better200.zip` from the [Latest Release](https://github.com/ciell11/EM2026-Coop-FanPatch/releases/latest).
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
- **Fix:** Both Host and Friend must extract the exact same `v0.7.0-better2` ZIP with **Replace Files** and ensure no duplicate `EM2026.Multiplayer*.dll` exists in `BepInEx\plugins\`.

### 3. Setting up your Manager Profile & Skills as a Friend
1. Before joining (in **Multiplayer -> Менеджер** or in the Waiting Room), select your saved manager from `Managers.mpack` — the list displays each manager's name, nationality, and all 6 CEO skills.
2. When the shared career starts, your chosen profile and all 6 CEO skills are automatically applied to your club's real CEO (`DataStaff`) on both Host and Client PCs.
3. You can also view both managers' skills or switch your manager profile mid-career inside **«Зона игроков → Клубы → Менеджеры (CEO) и скиллы»**.

### 4. Where are automatic backups & crash logs stored?
- Automatic backups are created in the background whenever the shared career saves (including every **1st of the month** and every 5 days):
  - `Esports Manager 2026\BepInEx\EM2026-Coop-Backups\`
- Active game saves live in:
  - `%USERPROFILE%\AppData\LocalLow\NeuronaGames\EsportsManager\Save\<slot>\`
- If an unexpected exception occurs, diagnostic details are written to:
  - `Esports Manager 2026\BepInEx\mp-crash.log` and `BepInEx\LogOutput.log`

### 5. Quick Scrims & 3D Scrims Status
- **Quick Scrims (BO3 / BO1)** in **«Зона игроков → Соперничество»** run a full deterministic MR12 + Overtime simulation using both teams' real squad ratings, map pools, PermaBans, IGL, Coach, and form (7-day cooldown, zero VRS/tournament impact).
- **3D Scrims** are currently marked **In Development** (`В разработке`) and temporarily disabled while networked 3D veto & match sync is being rebuilt.
