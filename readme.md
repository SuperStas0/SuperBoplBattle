# SuperBoplBattle

BepInEx toolkit mod for Bopl Battle. Current features: ability bans for random rolls, the random ability in every slot of newly joined characters, ability slots for 1 and 2 abilities, a settings menu, a confirmation based pause menu, extra match options and a randomizer for match rules.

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
| `Tab` | Opens the SuperBoplBattle settings where the top right button is shown, and closes them while open. The settings reopen on the page they were closed on. The button and `Tab` also work while the score screen exists, including while it animates in or out, but not during a match or the win cutscene. The score screen does not advance while the settings are open |
| `LT` + `RT` | Opens and closes the settings like `Tab`. Holding both triggers toggles once. Both must be released before it toggles again |
| Gamepad in the settings | The first press of the D-pad, left stick, `A`, `LB` or `RB` shows an orange frame on the top left item without changing anything. D-pad or left stick never change a value. Up and down move to the item directly above or below (an item that overlaps horizontally, so the horizontal position is kept). Left and right move to the next item on the same row, for example the next choice button, a card's slider after its switch, or the resolution arrows. At the end of a row they move to the neighbouring column or card side, to the item closest to the height the frame had before, the upper one if two are equally close. On the randomizer page the height is not kept inside a card: moving left onto a card lands on its rightmost item (its slider, the top one if stacked), moving right onto a card lands on its switch. On a two handle slider, right first selects the low handle, then the high handle, then leaves the slider (left does the same backwards). `LB` and `RB` also jump a column. `A` flips a switch, presses a button or a choice and does nothing on sliders. Holding `A` on a slider or the volume bars and pressing left or right changes the value, other directions are ignored while `A` is held. `B` goes back or closes. Holding a direction repeats |
| Holding a slider arrow | Repeats the step every 0.07 seconds after 0.4 seconds |
| Settings, Super, Auto continue | Off by default. Local games: the score screen starts the next level on its own as soon as a player could press `Start` or `A` there. It waits while the settings or the pause menu are open and while a player has the ability list open. The continue and ability list buttons are not shown on the score screen while it is on |
| Settings, Super, Player memory | On by default. Local games: when a match starts from character select, the color, team and loadout of every ready player are saved per input device and kept between game launches. When that device joins character select again, they are applied. The keyboard is one device. Controllers are told apart by their serial number when they report one, identical controllers without one by join order. The loadout is not applied while Auto random is on. A player without a saved choice who has the color of a player with a saved choice gets the next free color |
| Settings, Super, 8-directional keyboard aiming | On by default. Local games, keyboard player: pressing a movement key while an ability button is held aims in one of 8 directions from the player (two keys give a diagonal), like a gamepad. While a movement key is held, moving the mouse does not take the aim back, so a direction can be held through releasing the ability button. With no movement key held, moving the mouse or releasing every ability button aims at the cursor again |
| Settings after the next round started | The settings button, `Tab` and `LT` + `RT` do not open on the score screen once the next round was set up (before players spawn and before the randomization display can appear), only in menus |
| Settings opened while the score screen fades out | The fade out pauses until the settings are closed. The animation in and the resting score screen are not paused |
| Settings, General | The vanilla settings: volumes (click or drag the bars), screen shake and vsync (switches), rumble, screen mode and hide (choice buttons), resolution (arrows) |
| Settings, Match | Abilities amount (choice buttons 1, 2 or 3). Slots added in character select are set to the random ability |
| Settings, Match, Guarantee offensive weapon | Local games: if a player starts with at least one random ability slot and none of the starting abilities is offensive, the last random slot is rolled again until it is offensive. Uses the game's own offensive ability flag, which the game also uses for a single reroll when all slots are random. Banned abilities are not rolled. Does nothing when every slot is a fixed non-offensive ability |
| Settings, Match, Natural ability spawning | On by default. Off stops abilities from dropping from the sky during a match. Local games only |
| Settings, Match, Random mirroring | Off by default. Local games: at round start every random ability slot is rolled once per slot position, so all players with a random first slot get the same ability, the same for the second and third slot. With Guarantee offensive weapon on, the shared roll of a slot is rolled again until it is offensive when a player sharing it would have no offensive ability. With Randomize abilities after use on, each slot rerolls from a seed rolled at round start, so players who used the same ability in the same slot get the same new abilities |
| Settings, Match, Sudden death | Time before sudden death in local games: off, 0s, then every 5s up to twice the default time. The default time is marked on the slider. Not used in online games |
| Settings, Match, Hide abilities | Shows the random ability icon above players instead of their abilities. Cooldown display and fading work as usual |
| Settings, Match, Black hole uses | Black hole casts per round, 1 to 5 or unlimited (infinity sign). 1 is the default. Local games only |
| Settings, Match, Black hole initial scale | Size of spawned black holes from -5 to +5, 0 is the default. 0 is the smallest black hole, -1 the smallest white hole. Each step is the change of one growth ray hit (positive) or one shrink ray hit (negative). White holes push objects away, eat nothing and do not grow. Local games only |
| Settings, Match, Player scale | Initial size of the players from -2 to +2 in 0.1 steps, 0 is the default. Each whole step is the size change of one growth ray hit (positive) or one shrink ray hit (negative). Applied when players spawn, ray hits during the round add to it as usual. Local games only |
| Settings, Match, Cooldown multiplier | Scales every ability cooldown from 0x (no cooldown) to 2x in 0.1x steps, 1x is the default. Local games only |
| Settings, Match, Cast time multiplier | Scales the wind-up between pressing the ability button and the ability firing from 0x (instant) to 2x in 0.1x steps, 1x is the default. Local games only |
| Settings, Super | Switches for the mod features: Ability bans (off hides the ban interface and ignores bans, the banned list is kept), Auto random (new players join with the random ability in every slot), Overwrite settings menu (off makes the main menu `Settings` open the vanilla screen, the top right button still opens ours), Overwrite pause menu, Fix held leave button, Sudden death timer, Prevent ability swap, Auto continue, Player memory, 8-directional keyboard aiming |
| Settings, Super, Prevent ability swap | On removes the ability list option for dead players and on the score screen. Local games only |
| Pause menu (`Esc` or `Start` during a match) | Local games with Overwrite pause menu on. Works at any time before the score screen appears, including the win cutscene. Pauses the game and shows one card per player. `A` or `Space` confirms leaving, `B` or `Esc` cancels the confirmation, `Start` or `Esc` unpauses. `Esc` or `B` from an unconfirmed player also unpauses. When every player confirmed, the game returns to character select |
| Pause menu on the score screen (`Esc`, `B` or `Select`) | Local games with Overwrite pause menu on. Opens the same menu, also while the score screen animates in or out. When every player confirmed, the game returns to the main menu. `Start` and `A` do not start the next level while the menu is open |
| Sudden death timer (Settings, Super) | Shows the time left before sudden death in the top left corner of the screen during a match: number and a shrinking bar, red for the last 10 seconds. After sudden death starts it shows `SUDDEN DEATH` and fades out. With the sudden death randomizer on and Expose time off it counts up from 0 without a bar |
| Fix held leave button | Score screen: `Esc`, `B` or `Select` held before the screen accepts input does nothing until it is released |
| Settings, Reset (top right of the main page and the randomizer page) | On the main page it restores the default values of the Match column only (Abilities amount, Hide abilities, Guarantee offensive weapon, Natural ability spawning, Random mirroring, Sudden death, Black hole uses and scale, Cooldown and Cast time multipliers, Player scale). On the randomizer page it resets the randomizer only. General, Super, bans and the other page are not touched |
| Settings, Super, Ability bans (button) | Opens the Ability bans page: one tile per ability with its icon, click or `A` bans or unbans it (red border and faded icon = banned), the Ban all and Unban all buttons change every ability. The button is grayed while the Ability bans switch is off. The list is the same as in the ability grid of character select, the hovered or selected ability is named at the bottom left, in red when banned |
| Settings, Help (bottom center, every page) | On by default. Shows a popup with an explanation to the right of the hovered (mouse) or selected (gamepad) setting or button, or to the left when there is no room. It never covers the item, appears after 0.3 seconds on mouse hover and fades in and out. Grayed out items show it on mouse hover too, with a red line below the title saying why: Overwritten by randomizer (Match options whose randomizer is on), Disabled by the master switch (randomizer card options), Disabled by the Ability bans switch, The selected slot is empty or Nothing is included (presets buttons). Texts and pictures are set in `src\Help.cs`: `add("Setting name", "Text", "picture.png")`, the name is the label of the setting. Pictures (PNG or JPG) go into `assets\help\` and are embedded under their file name. Settings without an entry show an empty popup. Hovering the General, Match or Super label shows a popup for the category, and every General setting shows the General popup. GIFs are not supported |
| Settings, Presets (button next to Help, every page) | Opens the presets popup over the current page, so the values stay visible behind it. 10 slots, slots 1 and 2 come with the built-in presets Competitive and Relaxed (Match, Randomizer and Ability bans), which can be changed or deleted like any other slot, a name field (keyboard, up to 24 characters, renames a saved slot when editing ends) and switches for what Save stores and Load applies: Match options (including Abilities amount and Sudden death), Randomizer, Ability bans. Load applies the switched on parts the slot contains. Save on an occupied slot and Delete ask for a second press. `Esc`, `B` or a click outside closes the popup. Presets are saved in the config file |
| Settings, Super, Randomizer | Opens the randomizer page, `Esc`, `B` or the back button return. Every row has a switch, its options are grayed while it is off. Rolls happen every round, in local games only. Randomizer options override the matching Match options, which are grayed while a randomizer is on. The Reset button turns every randomizer off and restores the default values |
| Randomizer, Display randomizations | Switch in the top bar of the randomizer page. On shows the rolled multipliers in the bottom left corner for 5 seconds, then a 2 second fade out, at the start of every round (5 seconds, then a 2 second fade out), one row per rolled value: cooldown (one row with a value per ability slot, separated by spaces, with Unique cooldowns on), jump height, cast time, projectile scale, projectile speed, player scale (one value per player in player order with Unique scales on) and, with Unique properties off, the ability properties. Only the randomizers that are on are listed. Values are colored from cyan (best roll possible with the set range) through green, yellow (1x) and orange to red (worst roll possible). Lower is better for cooldown, cast time and Rock duration, higher is better for the rest. With Unique properties on, the rolled values appear below the player for 2 seconds on every use (fading out), in the same colors, and are not listed in the corner |
| Randomizer, Sudden death timer | Rolls a whole number of seconds between the two handles (0s to 120s, defaults 30s and 90s). Expose time on shows the usual countdown, off shows the time passed |
| Randomizer, Cooldown | Rolls a multiplier between the two handles (0x to 2x, defaults 0.5x and 1.5x), evenly on a log scale, so 0.5x and 2x are equally likely. With a handle at 0x the roll is spread evenly on a linear scale instead. Unique cooldowns off: one value per round. On: one value per ability slot, shared by all players |
| Randomizer, Abilities amount | Chance of 2 abilities and of 1 ability (defaults 20% and 10%). Their sum cannot pass 100%, the remainder is the chance of 3 abilities. One roll per round for all players. Slots added by the roll are the random ability |
| Randomizer, Black hole uses | Rolls the uses between the two handles, 1 to unlimited. One roll per round for all players |
| Randomizer, Black hole initial scale | Rolls the initial scale between the two handles (-5 to +5). Unique blackholes off: one value per round for all black holes. On: one roll per black hole |
| Randomizer, Hide abilities | Chance in percent that abilities are hidden (default 50%). Unique hide off: all slots hidden or none. On: one roll per ability slot, shared by all players |
| Randomizer, Randomize abilities after use | After an ability is used it turns into another random ability (banned abilities are skipped) and its cooldown starts. Teleport and Tesla coil change after the second use. Grappling hook and invisibility are not changed. Local games only |
| Randomizer, Gust | Rolls a multiplier between 0.5x and 2x for the push strength of Gust |
| Randomizer, Dash | Rolls two multipliers for Dash: length, and the speed kept when the dash ends |
| Randomizer, Engine | Rolls two multipliers for Engine: push strength and lifespan |
| Randomizer, Blink gun | Rolls a multiplier for how long the hit object stays gone |
| Randomizer, Rock | Rolls two multipliers for Rock: duration and size. The size scales the whole rock, the original player size is restored afterwards |
| Randomizer, Meteor | Rolls a multiplier for the pushback of the Meteor landing |
| Randomizer, Beam | Rolls two multipliers for Beam: rotation speed and duration |
| Randomizer, Unique properties | Off: the ability properties above are rolled once per round, the same for all players. On: rolled again on every use. Rolls are spread evenly between 0.5x and 2x on a log scale, so below and above 1x are equally likely |
| Randomizer, Jump height | Rolls a multiplier between the two handles (0.1x to 2x, defaults 0.5x and 1.5x), evenly on a log scale. One roll per round for all players. Scales the height of the jump |
| Randomizer, Cast time | Same range and rolling as Cooldown, 0x is instant. Scales the wind-up between pressing the ability button and the ability firing |
| Randomizer, Projectile scale | Same range and rolling as Jump height. Scales the size of things abilities shoot. Placed objects are not scaled. Objects duplicated by the duplicator keep the size of the original |
| Randomizer, Projectile speed | Same range and rolling as Jump height. Scales the launch speed of things abilities shoot: arrows, fireballs, thrown grenades and mines, boulder throws, and rockets (their minimum speed and acceleration). Grenades are launched with the size related weight compensated, so a larger or smaller grenade flies as far as a normal one at the same speed multiplier. Placed objects are not scaled |
| Randomizer, Player scale | Rolls the initial player size between the two handles (-2 to +2 in 0.1 steps, defaults -1 and +1). Unique scales off: one value per round for all players. On: one roll per player every round |

On sliders, a white notch marks a default value and the handle turns yellow while it sits on one.

Banned abilities are skipped by the random ability and by ability bubbles. They can still be picked by hand. If every ability is banned, the game cannot be started from local character select.

Bans, the Super switches, the Match options, the Randomizer options and the presets are saved in `BepInEx\config\com.superstas0.superboplbattle.cfg` and kept between launches. The vanilla settings are saved whenever a value changes and when the menu closes.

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

# License
- [MIT](LICENSE.md)
- Ideas taken from these mods:
  - [SuddenDeathTimer](https://old.thunderstore.io/c/bopl-battle/p/Antimality/SuddenDeathTimer/) by Antimality
  - [SetDeathTimer](https://old.thunderstore.io/c/bopl-battle/p/Pirre/SetDeathTimer/) by Pirre
  - [Disable Abilities Mod](https://old.thunderstore.io/c/bopl-battle/p/Hofinga/Disable_Abilities_Mod/) by Hofinga
  - [SlightCooldowns](https://old.thunderstore.io/c/bopl-battle/p/AbstractMelon/SlightCooldowns/) by AbstractMelon
  - [InfiniteBlackHoles](https://old.thunderstore.io/c/bopl-battle/p/Antimality/InfiniteBlackHoles/) by Antimality
  - [Whiteholes](https://old.thunderstore.io/c/bopl-battle/p/Pufikas/Whiteholes/) by Pufikas
