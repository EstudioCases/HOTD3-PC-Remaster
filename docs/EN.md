# HOTD3 Remaster x64 · PC guide

**This is a patch, not the game.** You need your own installed Windows copy of *The House of the Dead III*. The patch targets the **European PC edition**. A disc image by itself, a console version or a standalone executable will not work. The installer checks file compatibility, not ownership.

## Installation

1. Close the game. Open **HOTD3-PC-Remaster-297-x64.exe** and select **EN**. Administrator rights are not required. The installer is unsigned: compare its SHA-256 with the published checksum before running it.
2. Under **Original PC installation**, select the folder containing `exe\hod3pc.exe`, `fs`, `fs2`, `media` and `mvi`. Setup looks in the usual SEGA installation location. **Check copy** verifies 624 files without installing anything.
3. Under **New destination folder**, choose a writable location. **Browse** proposes a new subfolder in the location you select. Do not select the original folder, its subfolders or any existing folder.
4. Choose **Full / HD** (allow 1.5 GB) or **Lite / PC** (600 MB). Full rebuilds scenery, UI and shotgun textures locally using classic filters without AI. Lite uses original PC textures and lower graphics settings. Both include the campaign, pause menu, options, trophies and EC Play. To switch from Lite to Full, install a fresh copy.
5. No connection is needed if the legacy x64 DirectX components are already installed. Otherwise, check the optional Microsoft download. It transfers about 9.4 MiB and places only the x64 components in the new folder. For offline use, install the Microsoft DirectX components first. Do not download loose DLLs.
6. Select **Install patch**. Setup checks the data, applies the differences and verifies the result before making the folder available. Wait for the completion message, then select **Play** or run `HOTD3Native64.exe`.

Windows 10/11 x64, .NET Framework 4.8 for setup and a GPU supporting Direct3D 9 and Shader Model 3.0. No .NET 8 x86 installation is needed. The game engine is native AMD64 and never runs the old 32-bit game executable. No emulator required.

## Playing

**Menu 297.** Navigation stays active during transitions. Scroll to move between rows, or over the left column in Options to change sections. Click the arrows to adjust a value. Hold the stick or D-pad to scroll faster through lists. Menu animation follows the display up to 144 Hz without changing gameplay speed.

- **Enter** confirms. **Esc** goes back or pauses. **F3** changes the menu language. **F4** opens EC Play. **F6** toggles the performance display. **F11** or **Alt+Enter** toggles fullscreen.
- **P1:** aim with the mouse, left click to fire and right click to reload. With XInput use the left stick, RT to fire, LT or X to reload and Start.
- **Local P2:** F2 to join, WASD to aim, Space to shoot, Q to reload, E for precision and C to center. You can also configure a second mouse or controller.
- **Mode and route:** campaign, time attack and practice. Pick one of 12 routes or choose as you go. The campaign determines which of four endings you see. Watching an ending in the gallery alone does not unlock trophies.
- **Options:** menu and subtitle languages can be set independently. Both start in the language selected during setup. Voice recordings are unchanged.
- **Lower-end PCs:** reduce scenery quality and switch off MSAA and SMAA. `JUGAR_PC_MODESTO.cmd` starts the campaign directly with low settings.

## Co-op and trophies

Press **F4** in the main menu or during pause. Sign in or create an Estudio Cases account inside the game. Browser linking is not required. Offline play does not require an account.

Each player needs their own compatible installation, the same patch edition and a different account. The host chooses the mode, creates a room and shares the ten-character invitation privately. The other player selects **Join with code**. Quick match is also available. When both players are ready, the host starts. Each uses their local P1 controls. Both players must resume after an online pause.

Opening the online menu from pause preserves your game. Starting co-op replaces the solo session after confirmation. Some networks prevent a direct connection. EC Play requires Internet access and service availability. Never share passwords, recovery keys or session files.

**Trophies** shows 26 local trophies and a separate EC Play tab with 27 trophies and its own scoring system. Use Tab or X to switch. Local and online criteria differ. Local achievements are not automatically imported to the online account.

## Troubleshooting

- If files are missing or different, check the selected folder. If necessary, reinstall your original copy in another folder from your legitimate media. Not all editions or mods are supported. Known backup files are used only when their checksums match.
- Use `ABRIR_SELECTOR.cmd` to return to the menu. If the game does not start, check DirectX and your display driver, and keep the EXE with its data folders. Use a short local path without links or active cloud syncing.
- This adaptation does not guarantee exact parity with the original game or previous experimental packs. HD graphics are filtered reconstructions from your PC edition. Previous private builds' AI upscaling packs are not included.

## Data and removal

Settings are stored in `settings.ini` and progress in `profile`. To uninstall, close the game, sign out of EC Play, make a private backup of your saves and remove only the new folder. The original executable is not patched and no service is installed. Do not share the installed folder. See [credits and licenses](NOTICES.md).
