# Zone Menu

An in-game cheat menu for the PC version of S.T.A.L.K.E.R. 2, with an installer.
It runs through [UE4SS](https://github.com/UE4SS-RE/RE-UE4SS).

> **Not yet tested in the real game.** The menu has been tested against a simulated
> UE4SS, and the installer on fake game folders. Back up your saves first.

## Features

- God mode, noclip and money
- Medical items, food, ammo, grenades, weapons, armor, artifacts and detectors
- Time of day, weather and emissions
- Teleports
- Your own console commands

## Install

1. Download `ZoneMenuInstaller.exe` from this repository.
2. Close the game, run the installer, check the folder and click **Install**.
   If you don't have UE4SS, it downloads version 4.0.0 from the official GitHub release.
3. Load a save and press **Insert**.

The `.exe` is unsigned, so Windows may warn about it. You can build it yourself instead.

Keys, manual install steps and troubleshooting are in [ZoneMenu/README.md](ZoneMenu/README.md).

## Build

Needs only Windows; it uses the C# compiler that comes with .NET Framework 4.

```powershell
powershell -ExecutionPolicy Bypass -File installer\build.ps1
```

This is an unofficial fan project, not affiliated with GSC Game World or UE4SS.
