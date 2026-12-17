<h3 align="center">Improved settings menu with help popups</h3>
<p align="center"><img src="showcase.png" alt="Settings"/></p>

<h3 align="center">Extended match settings with ability to randomize</h3>
<p align="center"><img src="showcase2.png" alt="Match"/></p>

<h3 align="center">Precise ability banner and property editor</h3>
<p align="center"><img src="showcase3.png" alt="Abilities"/></p>

<h3 align="center">Grouped map banner</h3>
<p align="center"><img src="showcase4.png" alt="Maps"/></p>

<h3 align="center">Overhauled online mode with chat</h3>
<p align="center"><img src="showcase5.png" alt="Online"/></p>

# SuperBoplBattle

QoL features, optimization, advanced settings and randomizer

# Installation
## Mod manager
1. In r2modman or Thunderstore Mod Manager, select Bopl Battle and install SuperBoplBattle. BepInEx is installed with it.
2. Start the game from the mod manager.

## Manual
1. Extract `BepInEx_win_x64_5.4.23.5.zip` into the game folder so that `winhttp.dll` is next to `BoplBattle.exe`.
2. Download the mod from the [releases page](https://thunderstore.io/c/bopl-battle/p/SuperStas0/SuperBoplBattle/).
3. Extract `SuperBoplBattle.dll` from the archive into `BepInEx\plugins` of the game folder.
4. Start the game.

# Usage
Open the settings menu with `Settings` in the main menu, the button in the top right corner, `Tab` or `LT` + `RT`. During a local round it pauses the game. Changes apply from the next round.

Online:
- In SuperBoplBattle lobbies the host's settings and bans apply to every player. Everyone needs the same SuperBoplBattle version; otherwise a warning in the lobby lists who doesn't have it.
- Only the host starts the match and the next round.
- Your lobby is Private when the online screen opens. Share the code shown above the lobby type button, or switch the lobby to Public to list it for others.
- To play vanilla, join a vanilla lobby from the list. All SuperBoplBattle gameplay changes are off there, and no other mods may be installed. The settings menu only opens the General page there, and the Mod features apply to your own player.
- In SuperBoplBattle lobbies a desync sends every player back to the lobby.
- `Enter` opens the chat in SuperBoplBattle lobbies, `Enter` sends the message and `Escape` closes it.
- When someone joins your lobby, the game window comes to the foreground.

Features:
- Match settings, each fixed or randomized every round: abilities amount, sudden death, hidden abilities, cooldown and cast time, jumps, player and projectile scale, projectile speed, fair draw and more
- Ability editor: cooldown, cast time and values of every ability, fixed or randomized
- Ability bans and map bans
- Presets: built-in Competitive, Relaxed, Mayhem, Secrets and Chaos, and your own
- Help popups and gamepad navigation in the menu
- Timer bars for ability durations and a sudden death timer
- Enhanced pause menu where every player confirms leaving
- Player memory, 8-directional keyboard aiming, mouse coloring, display of randomized values and auto continue
- Aim assist for Growth ray, Shrink ray, Blink gun and Grappling hook
- Trajectory display for Bow, Grenade and Smoke while charging, for Throw while holding a boulder and for flying missiles, with black and white hole pull and grenade bounces
- Ping and FPS display
- Game optimization that removes stutters and lowers CPU load without changing gameplay or visuals
- Online lobby list with ping, chat and the abilities of other players

| Key | Action |
| --- | --- |
| `Q` / `E`, `1` to `4`, `LB` / `RB` | Switch pages |
| Click a slider value | Type an exact number |
| Right click a slider or its value | Reset it to the default |
| Left click or `A` on an ability | Select it |
| Right click or `X` on an ability | Ban it |
| Left click or `A` on a map | Ban it |
| `L` or `Y` | Switch between the lobby list and character select on the online lobby screen |
| Left click a player avatar in the top left corner | Open their Steam profile (the host kicks with left click) |
| Right click a player avatar or a lobby in the list | Open the Steam profile of the player or the host |
| Click a player in the online pause menu | Open their Steam profile |
| Click a chat message while the chat is open | Open the Steam profile of its sender |

# Building
Requirements:
- .NET SDK 6 or newer
- BepInEx 5.4.23.5 installed in the game folder

Run `build.bat [-c] [-i] [-r] [-n] [-h]`. Flags combine in any order, e.g. `build.bat -cir`.

| Flag | Action |
| --- | --- |
| `-c` | Clean: delete previous build output first |
| `-i` | Install: copy the build to `BepInEx\plugins` of the game folder (run as administrator if needed) |
| `-r` | Release: package the build as a Thunderstore archive into `release\SuperBoplBattle.zip` (dll, `manifest.json`, `icon.png`, `README.md`, `CHANGELOG.md` from `changelog.md`) |
| `-n` | Nobuild: skip the build and reuse the existing output (needs `-i` and/or `-r`, not with `-c`) |
| `-h` | Show help, no build |

The game folder defaults to `C:\Program Files (x86)\Steam\steamapps\common\Bopl Battle`. Set the `GAMEDIR` environment variable to use another one.

Build output: `bin\Release\netstandard2.1\SuperBoplBattle.dll`

# License
- [GPLv3](LICENSE.md)
- Inspired by these mods:
  - [SuddenDeathTimer](https://thunderstore.io/c/bopl-battle/p/Antimality/SuddenDeathTimer/) by Antimality
  - [SetDeathTimer](https://thunderstore.io/c/bopl-battle/p/Pirre/SetDeathTimer/) by Pirre
  - [Disable Abilities Mod](https://thunderstore.io/c/bopl-battle/p/Hofinga/Disable_Abilities_Mod/) by Hofinga
  - [SlightCooldowns](https://thunderstore.io/c/bopl-battle/p/AbstractMelon/SlightCooldowns/) by AbstractMelon
  - [InfiniteBlackHoles](https://thunderstore.io/c/bopl-battle/p/Antimality/InfiniteBlackHoles/) by Antimality
  - [Whiteholes](https://thunderstore.io/c/bopl-battle/p/Pufikas/Whiteholes/) by Pufikas
  - [NoAbilitySpawn](https://thunderstore.io/c/bopl-battle/p/000Diggity000/NoAbilitySpawn/) by 000Diggity000
  - [DoubleJump](https://thunderstore.io/c/bopl-battle/p/thepro/DoubleJump/) by thepro
  - [MapSelector](https://thunderstore.io/c/bopl-battle/p/MapMakerTeam/MapSelector/) by MapMakerTeam
  - [NoSizeCaps](https://thunderstore.io/c/bopl-battle/p/WackyModer/NoSizeCaps/) by WackyModer
  - [NoCloneLimit](https://thunderstore.io/c/bopl-battle/p/DavidLovesJellyCarWorlds/NoCloneLimit/) by DavidLovesJellyCarWorlds
