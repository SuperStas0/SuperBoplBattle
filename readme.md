<p align="center"><img src="showcase.png" width="75%" alt="SuperBoplBattle Settings"/><br/>Improved settings menu with help popups</p>
<p align="center"><img src="showcase2.png" width="75%" alt="SuperBoplBattle Match"/><br/>Extended match settings with ability to randomize</p>
<p align="center"><img src="showcase3.png" width="75%" alt="SuperBoplBattle Abilities"/><br/>Precise ability banner and property editor</p>
<p align="center"><img src="showcase4.png" width="75%" alt="SuperBoplBattle Maps"/><br/>Grouped map banner</p>
<p align="center"><img src="showcase5.png" width="75%" alt="SuperBoplBattle Online"/><br/>Overhauled online mode with chat</p>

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
Open the menu with `Settings` in the main menu, the button in the top right corner, `Tab` or `LT` + `RT`. During a round, `Tab` or `LT` + `RT` pause it and open the menu. Changes apply from the next round. In online SuperBoplBattle lobbies the menu also opens during matches: it doesn't pause the round, but your character stands still while it is open. When the host opens it on the score screen, the next round waits for the host, and the other players see `Host is changing settings...` and a menu that follows the host's page, selected ability and map tab; they can close it.

Online: the lobby host changes match settings, ability properties, ability bans and map bans, and every player receives them. They apply only when every player in the lobby has the same SuperBoplBattle version. Otherwise a warning in the top right of the online lobby lists the players who have another version or none, and the mods that differ between players who have SuperBoplBattle, one player per line. Vanilla lobbies show no warning. The host can start only after every SuperBoplBattle player has received the current settings; until then the warning shows `Sending settings to players`. In SuperBoplBattle lobbies only the host can start the match and the next round. Other players can view them and change their own settings, such as the vanilla settings and display timers. Features that only work in local games are grayed out online. Players without SuperBoplBattle can't join SuperBoplBattle lobbies.

Lobbies: the online lobby screen lists public SuperBoplBattle lobbies with the same version and vanilla lobbies that are looking for players. SuperBoplBattle lobbies come first, sorted by ping, then vanilla lobbies, sorted by distance. The list refreshes every 15 seconds, when players join or leave your lobby, when you change lobby or lobby type, and with `Refresh`. Each row shows the host, the lobby type (Public, Private or Vanilla), the player count and the ping. The lobby you are in is the first row, marked green. Full lobbies are grayed out. Vanilla lobbies show a distance (Near, Region, Far or World) instead of the ping, since their ping is measured only after joining. Pings in the list and below the player boxes are colored cyan, green, yellow, orange or red (under 50, 100, 150 and 250 ms, then above), distances green, yellow, orange or red. Below each other player in your lobby, bubbles on a dark background show their abilities: live while SuperBoplBattle players choose, and once vanilla players are ready. With hidden abilities they show the random ability icon. The button in place of `Find players` switches the lobby you host between Public and Private. The lobby's 6 character code is shown above it. The lobby is Private each time the online lobby screen opens. Public lobbies are listed for other players. Private lobbies are joined with the code in the `Code` field or with a friend invite. `Invite` opens the Steam invite window. `Leave`, next to the lobby type button, leaves a lobby with other players and creates your own; going back to the main menu leaves it too. In vanilla lobbies every SuperBoplBattle gameplay change is off, and they can be joined only when no other mods are installed.

Chat: in SuperBoplBattle lobbies `Enter` opens the chat, on the lobby screen and during matches. `Enter` sends the message and `Escape` closes the chat without sending. While the chat is open every keyboard input goes to the chat, so your character stands still. The chat box in the bottom left fades 8 seconds after the last message. Each message shows the player's character in their color, their name in their color and the text. Players who are typing show `...` above their character.

Ability bans: banned abilities never appear in random rolls and ability bubbles, modded abilities included.

Map bans: banned maps are skipped when the next map is picked. When every map is banned, all maps are played. This includes the first map of an online match. The Maps page groups maps into Grass, Snow and Space tabs. Maps from [Map Loader](https://thunderstore.io/c/bopl-battle/p/MapMakerTeam/Map_Loader/) appear in the tab of their type with their ID and mod name, and show "No preview". Maps without a known type appear in a Custom tab. Map Loader maps can be banned like the built-in maps. `Ban all` and `Unban all` change only the open tab.

Match settings, each fixed or randomized every round in a set range with the dice button:
- Abilities amount
- Sudden death
- Hide abilities
- Randomize abilities after use
- Cooldown multiplier
- Cast time multiplier, also applied to the recovery after the cast
- Jump height
- Jumps amount
- Player scale
- Projectile scale
- Projectile speed
- Natural ability spawning, guaranteed offensive weapon and random mirroring switches

Ability properties, each fixed or randomized: cooldown for every ability, cast time for abilities with a wind-up, values such as dash length, mine trigger area or magnet gun hold duration, a Pushable switch for black hole, teleport and revival, a Recharge while invisible switch for invisibility, and a Cancellable switch for meteor (jump cancels it before it drops, using an air jump if one is left). Modded abilities only have bans.

Quality of life features:
- Settings menu with gamepad navigation, help popups and presets (built-in Competitive, Relaxed, Mayhem, Secrets and Chaos)
- Enhanced pause menu, every player confirms leaving. Online it shows only your character and doesn't pause the match
- Sudden death timer, below the Steam avatars
- Random ability in every slot of newly joined characters
- Player memory: color, team and loadout per input device
- 8-directional keyboard aiming
- Mouse cursor in the color of the keyboard player
- Fix for a held leave button on the score screen
- Auto continue on the score screen
- Fair draw: winners dying before the score screen appears make the round a draw
- Timer bars below players for rock, time stop wind-up, time stop, beam and magnet durations (the magnet bar restarts when it grabs an item), below grenades for their fuse (duplicated grenades too), and below duplicated rocks until they disappear; bars stay after a blink; hidden while the object is at least 95% covered by smoke
- Working ability slots with 1 and 2 abilities

| Key | Action |
| --- | --- |
| `Q` / `E`, `1` to `4`, `LB` / `RB` | Switch pages |
| Click a slider value | Type an exact number. For black hole uses, `0`, `inf` or `infinity` is unlimited |
| Right click a slider or its value | Reset it to the default |
| Click or `A` on an ability | Select it on the Abilities page |
| Right click or `X` on an ability | Ban it on the Abilities page |
| Click or `A` on a map | Ban it on the Maps page |
| Mouse wheel | Scroll the Maps page or the lobby list |
| Click a lobby | Join it on the online lobby screen |
| `L` or `Y` | Switch between the lobby list and character select on the online lobby screen |
| Arrow keys, `WASD`, D-pad or left stick | Move in the lobby list |
| `Enter`, `Space` or `A` | Press the focused button, join the focused lobby or edit the `Code` field |
| `Escape`, `Backspace` or `B` | Leave the lobby list |
| `Enter` | Open the chat or send the message in SuperBoplBattle lobbies |
| `Escape` in the chat | Close the chat without sending |
| D-pad or left stick in the `Code` field | Gamepad code entry: up and down change the character, left and right move, `X` deletes, `A` joins, `B` stops editing |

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
  - [DoubleJump](https://thunderstore.io/c/bopl-battle/p/thepro/DoubleJump/) by thepro
  - [MapSelector](https://thunderstore.io/c/bopl-battle/p/MapMakerTeam/MapSelector/) by MapMakerTeam
