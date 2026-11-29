# Randomizer-BoplBattle

BepInEx mod for Bopl Battle: ban abilities from random rolls and give newly joined characters random abilities.

# Installation
1. Extract `BepInEx_win_x64_5.4.23.5.zip` into the game folder so that `winhttp.dll` is next to `BoplBattle.exe`.
2. Copy `RandomizerBoplBattle.dll` into `BepInEx\plugins`. With r2modman, copy it into the profile's `BepInEx\plugins` instead.
3. Start the game.

# Usage
| Action | Result |
| --- | --- |
| Right click an ability in the ability grid | Ban or unban it (red border = banned) |
| Right click the first icon of the grid | Ban all abilities, or unban all if all are banned |
| Join with a new character | Every ability slot gets a different random allowed ability |

Banned abilities are skipped by the random ability, by ability bubbles and when joining. They can still be picked by hand. If every ability is banned, bans are ignored.

Bans are saved in `BepInEx\config\com.superstas0.randomizerboplbattle.cfg` and kept between launches.

# Building
Requirements:
- .NET SDK 6 or newer
- BepInEx 5.4.23.5 installed in the game folder

Run `build.bat [-c] [-i] [-r] [-n] [-h]`. Flags combine in any order, e.g. `build.bat -cir`.

| Flag | Action |
| --- | --- |
| `-c` | Clean: delete previous build output first |
| `-i` | Install: copy the build to `BepInEx\plugins` of the game folder (run as administrator if needed) |
| `-r` | Release: copy the build to `release\RandomizerBoplBattle.dll` |
| `-n` | Nobuild: skip the build and reuse the existing output (needs `-i` and/or `-r`, not with `-c`) |
| `-h` | Show help, no build |

The game folder defaults to `C:\Program Files (x86)\Steam\steamapps\common\Bopl Battle`. Set the `GAMEDIR` environment variable to use another one.

Build output: `bin\Release\netstandard2.1\RandomizerBoplBattle.dll`

# Credit
- [MIT](LICENSE.md)
- Disable Abilities Mod by Tobias Hofinger (MIT)
