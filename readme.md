<p align="center"><img src="showcase.png" alt="SuperBoplBattle"/></p>
<p align="center"><img src="showcase2.png" alt="SuperBoplBattle randomizer"/></p>

# SuperBoplBattle

QoL mod with extended settings and randomizer

# Installation
## Mod manager
1. In r2modman or Thunderstore Mod Manager, select Bopl Battle and install SuperBoplBattle. BepInEx is installed with it.
2. Start the game from the mod manager.

## Manual
1. Extract `BepInEx_win_x64_5.4.23.5.zip` into the game folder so that `winhttp.dll` is next to `BoplBattle.exe`.
2. Download `SuperBoplBattle.zip` from the [releases page](https://github.com/SuperStas0/SuperBoplBattle/releases).
3. Extract `SuperBoplBattle.dll` from it into `BepInEx\plugins` of the game folder.
4. Start the game.

# Usage
Open the settings with the button in the top right corner, `Settings` in the main menu, `Tab` or `LT` + `RT`.

During a round, `Tab` or `LT` + `RT` pause it and open the settings. Changes apply from the next round.

`Q` / `E`, `1` to `3` or `LB` / `RB` switch pages.

Click a slider value to type an exact number. For black hole uses, `0`, `inf` or `infinity` is unlimited. Right click a slider or its value to reset it to the default.

Quality of life features:
- Settings menu with gamepad navigation, help popups and presets (built-in Competitive, Relaxed, Mayhem, Secrets and Chaos)
- Enhanced pause menu, every player confirms leaving
- Sudden death timer
- Ability bans for random rolls and ability bubbles, modded abilities included
- Random ability in every slot of newly joined characters
- Player memory: color, team and loadout per input device
- 8-directional keyboard aiming
- Fix for a held leave button on the score screen
- Auto continue on the score screen
- Fair draw: winners dying before the score screen appears make the round a draw
- Timer bars below players for rock, time stop wind-up, time stop and beam durations, and below grenades for their fuse
- Working ability slots with 1 and 2 abilities

| Page | Contents |
| --- | --- |
| General | Vanilla game settings and mod features |
| Match | Match settings, each fixed or randomized every round in a set range with the dice button |
| Abilities | Ability bans and per-ability properties (cooldown for every ability, cast time for abilities with a wind-up, plus values such as dash length or beam duration), fixed or randomized, and a Pushable switch for black hole, teleport and revival. Modded abilities only have bans |

On the Abilities page, click or `A` selects an ability, right click or `X` bans it.

# Building
Requirements:
- .NET SDK 6 or newer
- BepInEx 5.4.23.5 installed in the game folder

Run `build.bat [-c] [-i] [-r] [-n] [-h]`. Flags combine in any order, e.g. `build.bat -cir`.

| Flag | Action |
| --- | --- |
| `-c` | Clean: delete previous build output first |
| `-i` | Install: copy the build to `BepInEx\plugins` of the game folder (run as administrator if needed) |
| `-r` | Release: package the build as a Thunderstore archive into `release\SuperBoplBattle.zip` (dll, `manifest.json`, `icon.png`, `README.md`) |
| `-n` | Nobuild: skip the build and reuse the existing output (needs `-i` and/or `-r`, not with `-c`) |
| `-h` | Show help, no build |

The game folder defaults to `C:\Program Files (x86)\Steam\steamapps\common\Bopl Battle`. Set the `GAMEDIR` environment variable to use another one.

Build output: `bin\Release\netstandard2.1\SuperBoplBattle.dll`

# License
- [MIT](LICENSE.md)
- Inspired by these mods:
  - [SuddenDeathTimer](https://thunderstore.io/c/bopl-battle/p/Antimality/SuddenDeathTimer/) by Antimality
  - [SetDeathTimer](https://thunderstore.io/c/bopl-battle/p/Pirre/SetDeathTimer/) by Pirre
  - [Disable Abilities Mod](https://thunderstore.io/c/bopl-battle/p/Hofinga/Disable_Abilities_Mod/) by Hofinga
  - [SlightCooldowns](https://thunderstore.io/c/bopl-battle/p/AbstractMelon/SlightCooldowns/) by AbstractMelon
  - [InfiniteBlackHoles](https://thunderstore.io/c/bopl-battle/p/Antimality/InfiniteBlackHoles/) by Antimality
  - [Whiteholes](https://thunderstore.io/c/bopl-battle/p/Pufikas/Whiteholes/) by Pufikas
  - [NoAbilitySpawn](https://thunderstore.io/c/bopl-battle/p/000Diggity000/NoAbilitySpawn/) by 000Diggity000
