# Zone Menu for S.T.A.L.K.E.R. 2

An in-game cheat menu for PC that runs through UE4SS.

**Status:** tested against a simulated UE4SS only, not in the real game.

## Install

Back up your saves first. Cheats, teleports and spawned items can break quests.

**Easy way:** run `ZoneMenuInstaller.exe`, check the game folder and click Install.
It also sets up UE4SS if you don't have it.

**By hand:**

1. From the [UE4SS 4.0.0 release](https://github.com/UE4SS-RE/RE-UE4SS/releases/tag/v4.0.0),
   get `UE4SS_v4.0.0.zip` and `zCustomGameConfigs.zip`.
2. Extract `UE4SS_v4.0.0.zip` into the folder with the game's `Shipping.exe`:
   `Stalker2\Binaries\Win64` (Steam) or `Stalker2\Binaries\WinGDK` (Game Pass).
3. From `zCustomGameConfigs.zip`, copy the contents of `Stalker2\steam` or
   `Stalker2\gamepass` into the new `ue4ss` folder, replacing files.
4. Copy the `ZoneMenu` folder into `ue4ss\Mods`. Keep `enabled.txt`; it turns the mod on.

## Keys

| Key | Action |
| --- | --- |
| Insert | Open or close |
| Up / Down | Move |
| Left / Right | Change an amount or hour |
| Enter | Select |
| Backspace | Back |

The game still receives these keys while the menu is open. Change them in
`Scripts/config.lua`, where you can also add your own commands.

## If something is wrong

Look in `ue4ss\UE4SS.log` for lines starting with `[ZoneMenu]`.

- **No log file or no `[ZoneMenu]` lines:** UE4SS isn't loading, or the folder is in the wrong place.
- **The game crashes on startup:** delete `dwmapi.dll` from the game's `Win64` or
  `WinGDK` folder to turn UE4SS off. A game update can cause this until UE4SS catches up.
- **"could not draw the panel":** the menu still works, but writes to the log instead.
- **"Sent" but nothing happens:** the menu can't see whether the game accepted a
  command. The command or item ID may differ in your version; edit `Scripts/pages.lua`.
- **ON/OFF looks wrong:** it shows what the menu last sent, and resets on loading a save.
