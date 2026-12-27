# Mod Tools 3.8.6 [fix]

Mod debugging and reverse engineering tool for Cities: Skylines.

A maintenance fork of [BloodyPenguin's ModTools](https://github.com/bloodypenguin/Skylines-ModTools), updated for Cities: Skylines 1.21.2-f5.

## Changes

### 3.8.6

- Fixed the missing **ModTools extension panel** for hotels (*Hotels & Retreats* DLC) and the Stock Exchange (*Financial Districts* DLC). Both panels now include **Show in Scene Explorer** and **Dump asset**.
- Fixed a potential error when disabling extensions after a building panel failed to initialize.

To enable the controls, open ModTools with **Ctrl + Q** and select **Game panel extensions**.

### 3.8.5

- Fixed flag editing in **Scene Explorer**. Inspecting flags now leaves their values unchanged. Editing a flag preserves unrelated bits, including flags added by other mods.
- Added custom flag names to **Scene Explorer** and **Watches**. Unknown bits remain visible in hexadecimal.
- Added support for `MT.Flags.ini` in the ModTools folder and alongside individual mods' DLLs. The included file documents the format and provides an F7 example and two CimCareMod declarations, `NursingHome` and `Orphanage`.
- Fixed debug console layout errors and reduced copying when the message history changes.
- Fixed errors during cleanup of the selection tool and modal dialogs.

To reload `MT.Flags.ini`, close both Scene Explorer and Watches, then reopen either window.

### 3.8.1

- Updated the ICities assembly reference from `1.17.0.0` to `1.21.0.0`.
- Fixed assembly resolution in `ScriptCompiler` and restored F7 script compilation.

## Installation

Use either the [Steam Workshop version of this fork](https://steamcommunity.com/sharedfiles/filedetails/?id=3845407813) or the manual installation below. Enable only one copy of ModTools.

### Manual installation on Windows

1. Download `ModTools-3.8.6-INSTALL.zip` from [Releases](https://github.com/SirSheikhsPears/Skylines-ModTools/releases). The matching `.sha256` file contains the archive checksum.
2. Close the game. If upgrading a local installation, back up your custom `MT.Flags.ini` and move the old ModTools folder outside `Addons\Mods`.
3. Extract the ZIP into `%LOCALAPPDATA%\Colossal Order\Cities_Skylines\Addons\Mods\`. The resulting path should end in `Mods\ModTools-3.8.6\ModTools.dll`.
4. Merge any custom flag declarations into the new `MT.Flags.ini`. Start the game and enable ModTools in **Content Manager → Mods**.

## Credits

- **nlight (Alexander Dzhoganov)** — original author
- **BloodyPenguin**
- **dymanoid**
- **kian.zarrin** (kianzzarrin, kianzzarrin2, kianzarrin)
- Egor Aralov (earalov)
- Japa
- Michael Saller (msaller)
- Craxy
- Fr0sZ
- RileyBaird
- Roy Curtis

All credit for the original ModTools goes to its authors and contributors. Special thanks to everyone who has contributed to the development and maintenance of this tool over the years.

[Original repository and contributors](https://github.com/bloodypenguin/Skylines-ModTools/graphs/contributors)

## Licenses

- [ModTools — MIT](LICENSE)
- [GWEN — MIT](GWEN-LICENSE)
- [OBJ-IO — Apache 2.0](OBJ-IO-LICENSE)
- [UnifiedUI — MIT](UnifiedUI-LICENSE)

# Skylines-Debugger
Mod debugging/ reverse engineering tool for Cities: Skylines

## [Original ModTools on Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=2434651215)
