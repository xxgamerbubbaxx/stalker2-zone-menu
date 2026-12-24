# Zone Menu

A cheat menu for the PC version of S.T.A.L.K.E.R. 2. It shows on top of the game and
types console commands for you. It doesn't need UE4SS and doesn't change the game's
files or memory.

> **Not yet tested in the real game.** It has only been tested with a stand-in game
> window. Back up your saves first.

## Features

- God mode, noclip and money
- Medical items, food, ammo, grenades, weapons, armor, artifacts and detectors
- Time of day, weather and emissions
- Teleports
- Your own console commands

## Install

1. Install [Kynes Commands Console](https://www.nexusmods.com/stalker2heartofchornobyl/mods/2342),
   a separate mod by another author. In game, F10 should open a command bar.
2. Download `ZoneMenu.exe` from this repository.
3. Set the game to Borderless or Windowed mode and load a save.
4. Run `ZoneMenu.exe`, go back to the game and press **Insert**.

Full setup steps, keys and troubleshooting are in [overlay/README.md](overlay/README.md).

The `.exe` is unsigned, so Windows may warn about it. You can build it yourself instead.

## Used the first version?

The first version needed UE4SS and has been removed, because UE4SS failed to start on a
recent version of the game. To turn it off, delete `dwmapi.dll` from the game's
`Stalker2\Binaries\Win64` or `WinGDK` folder. Other UE4SS mods will stop loading too.

## Build

Needs only Windows; it uses the C# compiler that comes with .NET Framework 4.

```powershell
powershell -ExecutionPolicy Bypass -File overlay\build.ps1
```

This is an unofficial fan project, not affiliated with GSC Game World or the author of
Kynes Commands Console.
