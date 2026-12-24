# Zone Menu 2 for S.T.A.L.K.E.R. 2

A menu that shows on top of the game and types console commands for you.
It doesn't need UE4SS and doesn't change the game's files or memory.

**Status:** tested with a stand-in game window, not in the real game.

## Set up

1. Back up your saves.
2. If you installed the old UE4SS version, close the game and delete `dwmapi.dll` from
   `Stalker2\Binaries\Win64` (Steam) or `Stalker2\Binaries\WinGDK` (Game Pass).
3. Install [Kynes Commands Console](https://www.nexusmods.com/stalker2heartofchornobyl/mods/2342):
   put its whole folder in `Stalker2\Content\Paks\~mods`. Create `~mods` if it's missing.
4. Start the game, load a save and press **F10**. A command bar should open.
   Close it with F10. Zone Menu can't work until this does.
5. Set the game to Borderless or Windowed mode.
6. Run `ZoneMenu.exe`, go back to the game, stand still and press **Insert**.

## Keys

| Key | Action |
| --- | --- |
| Insert | Open or close |
| Up / Down | Move |
| Left / Right | Change ON/OFF or an amount |
| Enter | Use |
| Backspace | Back |

## If something is wrong

- **F10 does nothing:** the console mod isn't loading. Some players fixed this by putting
  the `Windows` folder from inside the download directly into `~mods`.
- **Insert does nothing:** check that Zone Menu is still running. If the game runs as
  administrator, run Zone Menu as administrator too.
- **The menu is hidden behind the game:** switch to Borderless or Windowed mode.
- **"Typed" but nothing happens:** the game didn't accept that command. Click
  **Edit commands** to change it.
- **The console closes instead of opening:** it was already open. Close it with F10
  before using the menu.
