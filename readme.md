# SuperBoplBattle

BepInEx toolkit mod for Bopl Battle. Current features: ability bans for random rolls, the random ability in every slot of newly joined characters, ability slots for 1 and 2 abilities, and a settings menu.

# Installation
1. Extract `BepInEx_win_x64_5.4.23.5.zip` into the game folder so that `winhttp.dll` is next to `BoplBattle.exe`.
2. Copy `SuperBoplBattle.dll` into `BepInEx\plugins`. With r2modman, copy it into the profile's `BepInEx\plugins` instead.
3. Start the game.

# Usage
| Action | Result |
| --- | --- |
| Right click an ability in the ability grid | Ban or unban it (red border and faded icon = banned) |
| Right click the first icon of the grid | Ban all abilities, or unban all if all are banned |
| Ban all and Unban all buttons below the ability grid | Ban or unban every ability |
| Join with a new character | Every ability slot is set to the random ability |
| Max abilities 2 | Abilities use circles 1 and 2. Ability bubbles replace circle 2. `A1` triggers circle 1, `A2` and `A3` trigger circle 2 |
| Max abilities 1 | The ability uses circle 2. Ability bubbles replace it. `A1`, `A2` and `A3` all trigger it |
| Clones without abilities | Same as max abilities 1 |
| Button in the top right corner, or `Settings` in the main menu | Opens the SuperBoplBattle settings (replaces the vanilla settings screen unless Overwrite vanilla settings is off). `Esc`, `B` or the X button closes them and saves |
| Settings, General | The vanilla settings: volumes (click or drag the bars), screen shake and vsync (switches), rumble, screen mode and hide (choice buttons), resolution (arrows) |
| Settings, Match | Abilities amount (choice buttons 1, 2 or 3). Slots added in character select are set to the random ability |
| Settings, Match, Sudden death | Time before sudden death in local games: off, 0s, then every 5s up to twice the default time. The default time is marked on the slider. Not used in online games |
| Settings, Super | Switches for the mod features: Ability bans (off hides the ban interface and ignores bans, the banned list is kept), Auto random (new players join with the random ability in every slot), Overwrite vanilla settings (off makes the main menu `Settings` open the vanilla screen, the top right button still opens ours) |
| Settings, Super, Randomizer | Opens the randomizer page, `Esc`, `B` or the back button return. Empty for now |

Banned abilities are skipped by the random ability and by ability bubbles. They can still be picked by hand. If every ability is banned, the game cannot be started from local character select.

Bans, the Super switches and the sudden death time are saved in `BepInEx\config\com.superstas0.superboplbattle.cfg` and kept between launches. The vanilla settings are saved by the game when the menu closes.

# Building
Requirements:
- .NET SDK 6 or newer
- BepInEx 5.4.23.5 installed in the game folder

Run `build.bat [-c] [-i] [-r] [-n] [-h]`. Flags combine in any order, e.g. `build.bat -cir`.

| Flag | Action |
| --- | --- |
| `-c` | Clean: delete previous build output first |
| `-i` | Install: copy the build to `BepInEx\plugins` of the game folder (run as administrator if needed) |
| `-r` | Release: copy the build to `release\SuperBoplBattle.dll` |
| `-n` | Nobuild: skip the build and reuse the existing output (needs `-i` and/or `-r`, not with `-c`) |
| `-h` | Show help, no build |

The game folder defaults to `C:\Program Files (x86)\Steam\steamapps\common\Bopl Battle`. Set the `GAMEDIR` environment variable to use another one.

Build output: `bin\Release\netstandard2.1\SuperBoplBattle.dll`

# Credit
- [MIT](LICENSE.md)
- Disable Abilities Mod by Tobias Hofinger (MIT)
