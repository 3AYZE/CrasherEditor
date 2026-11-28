# Crasher Editor V1.5

A free, offline Castle Crashers save editor for Windows, by **3AZYE**.

[Download the latest release](https://github.com/3AYZE/CrasherEditor/releases/latest)

## Features
- Edit character levels, XP, gold, combat stats, consumables, equipment and progress.
- MAX & Complete All supports all 42 official and Workshop character slots.
- Unlock profile collections and name Workshop slots locally.
- Automatic backups, restoration, Start New Save, and dark/light themes.

## Usage
1. Close Castle Crashers.
2. Select **Load Save** and open `cc_save.dat` from `Steam\userdata\<account>\204360\remote`.
3. Edit values and select **Apply Changes**. A backup is created before writing.

Levels: 1–99. Combat stats: 1–25. Consumables: 0–9.

Before starting a new save or restoring a backup, close the game and temporarily disable Steam Cloud for Castle Crashers. Workshop labels do not change game assignments.

## Build
Run `BUILD_CRASHER_EDITOR_V1_5.cmd` on Windows with .NET Framework 4.x and Python 3. The build runs regression tests.
