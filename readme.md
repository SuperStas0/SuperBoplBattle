# SuperBoplBattle

BepInEx toolkit mod for Bopl Battle. Current features: ability bans for random rolls, the random ability in every slot of newly joined characters, ability slots for 1 and 2 abilities, a settings menu, a confirmation based pause menu, an ability cooldown multiplier and a switch for midround ability swaps.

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
| Button in the top right corner, or `Settings` in the main menu | Opens the SuperBoplBattle settings (replaces the vanilla settings screen unless Overwrite settings menu is off). `Esc`, `B` or the X button closes them and saves |
| Settings, General | The vanilla settings: volumes (click or drag the bars), screen shake and vsync (switches), rumble, screen mode and hide (choice buttons), resolution (arrows) |
| Settings, Match | Abilities amount (choice buttons 1, 2 or 3). Slots added in character select are set to the random ability |
| Settings, Match, Sudden death | Time before sudden death in local games: off, 0s, then every 5s up to twice the default time. The default time is marked on the slider. Not used in online games |
| Settings, Match, Allow ability swap midrounds | Off removes the ability list option for dead players and on the score screen. Local games only |
| Settings, Match, Unlimited black holes | The Black Hole ability can be cast again after its cooldown instead of once per round. Local games only |
| Settings, Match, Black holes as white holes | Black holes spawn as white holes: they push objects away, eat nothing and do not grow. Works with Unlimited black holes. Local games only |
| Settings, Match, Ability cooldown multiplier | Scales every ability cooldown from 0.1x to 2x in 0.1x steps, 1x is the default. Local games only |
| Settings, Super | Switches for the mod features: Ability bans (off hides the ban interface and ignores bans, the banned list is kept), Auto random (new players join with the random ability in every slot), Overwrite settings menu (off makes the main menu `Settings` open the vanilla screen, the top right button still opens ours), Overwrite pause menu, Fix held leave button, Sudden death timer |
| Pause menu (`Esc` or `Start` during a match) | Local games with Overwrite pause menu on. Pauses the game and shows one card per player. `A` or `Space` confirms leaving, `B` or `Esc` cancels the confirmation, `Start` or `Esc` unpauses. `Esc` or `B` from an unconfirmed player also unpauses. When every player confirmed, the game returns to character select |
| Pause menu on the score screen (`Esc`, `B` or `Select`) | Local games with Overwrite pause menu on. Opens the same menu. When every player confirmed, the game returns to the main menu. `Start` and `A` do not start the next level while the menu is open |
| Sudden death timer (Settings, Super) | Shows the time left before sudden death at the top of the screen during a match: number and a shrinking bar, red for the last 10 seconds. After sudden death starts it shows `SUDDEN DEATH` and fades out |
| Fix held leave button | Score screen: `Esc`, `B` or `Select` held before the screen accepts input does nothing until it is released |
| Settings, Super, Randomizer | Opens the randomizer page, `Esc`, `B` or the back button return. Empty for now |

Banned abilities are skipped by the random ability and by ability bubbles. They can still be picked by hand. If every ability is banned, the game cannot be started from local character select.

Bans, the Super switches, the Match switches, the cooldown multiplier and the sudden death time are saved in `BepInEx\config\com.superstas0.superboplbattle.cfg` and kept between launches. The vanilla settings are saved whenever a value changes and when the menu closes.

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
