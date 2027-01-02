# DrakesTestLab

A **QA bench for Valheim modders**. Launch the game and it skips the menus and drops you into a throw-away test world as a brand-new character, standing in a flat, cleared arena next to a house that holds every crafting station. Press **F9** for a toolbox that bends the game's rules, so you can test your mod in seconds instead of minutes. Quit, relaunch, and everything is back to a clean slate.

Part of the **DrakeMods** collection. **Full documentation: [the wiki](https://github.com/drakethos/DrakesTestLab/wiki)**: every toolbox tab, the test case format with every field, and every config key. It is a developer tool: you do not need it to play, and it is not meant for a normal save.

> **Your real worlds and characters are never touched.** The test world is called `TestLab` and the character `TestBjorn`. Both are deleted and recreated on every launch.

> ## Early release
> Back up anything you care about, and if something misbehaves please [open an issue](https://github.com/drakethos/DrakesTestLab/issues) with your `BepInEx/LogOutput.log`.

![A bald viking in the lab coat and lab glasses, holding up the clipboard with his lab notes](https://raw.githubusercontent.com/drakethos/DrakesTestLab/main/docs/images/lab-viking.jpg)

![The test arena: the roofed house with every crafting station, fire pits under the cauldron, ketill and spit](https://raw.githubusercontent.com/drakethos/DrakesTestLab/main/docs/images/arena-house.jpg)

---

## Photo mode: pictures for your README

**F9 > Photo > Start photo mode** takes you to a wooden stage high in the empty sky, away from terrain, trees, creatures and
bases. The weather is clear, the time of day stands still and the HUD is gone. It is separate from the tests: it stays on
until you leave it.

| Key | |
|---|---|
| **F8** | hide everything on screen, and bring it back (**Esc** also brings it back) |
| **F7** | save a picture without any UI to `BepInEx/config/DrakesTestLab/photos/` |
| **Left / Right** | next backdrop |
| **Up / Down** | morning, late morning, midday, evening, night |

- **Ten backdrops:** open sky, timber hall, log cabin, stave church, darkwood, stone keep, black marble, grausten, pine wood
  and red cloth, all built from the game's own pieces.
- **People and gear:** under *In the picture*, bring up any creature or NPC that was near you; it stands still in front of
  the backdrop. You can also spawn creatures or build armour stands on the stage. *Turn me to the camera* poses your own
  character, and *Free camera* lets you frame the shot.
- **Leaving puts everything back:** your position, the time, the weather, the UI and everyone you brought up. The stage is
  never saved in the world, and what you spawned on it is removed.

**From a script:** the console command `testlab.photo <command>`, or in a test
`{ "do": "hook", "name": "photo", "args": { "command": "<command>" } }` (the step fails if the command does).

| Command | |
|---|---|
| `on`, `off`, `state` | enter, leave, what is set now |
| `backdrop pine wood`, `light evening` | by name (backdrops also 1 to 10, light also 0 to 1) |
| `bring Skeleton`, `spawn Goblin`, `clear` | bring up a loaded creature or NPC, make any prefab, send all back |
| `me away`, `me mark`, `me face`, `me -2 2.5` | your character: out of the shot, on the mark, facing the camera, or at x z |
| `sun 0.5` | how strong the sun is, 0 to 1; 1 = the game's own (glaring on white things) |
| `me clipboard show` | hold the clipboard with its page to the camera; `read` = the usual way |
| `me hair none`, `me beard Beard5` | another hair or beard for the picture, or none; leaving photo mode puts yours back |
| `camera 15 4 1.2 5`, `camera off` | yaw from the newest subject's front, distance, height looked at, pitch |
| `ui hide`, `ui show`, `ui only InventoryGui` | `only` keeps one open window: a game UI object, or part of a mod window's name |
| `shot my-picture 2` | a PNG in the photos folder or at a full path; 2 = twice the window's size. Wait about half a second before the next command |
| `cutout my-icon 1024` | the newest subject (or you) alone on a transparent square, from where the camera is: for icons |

---

## New in 0.8: Combat Lab, a balance simulator

Is your sword too strong for its tier? How many players does a 1-star Troll need? Does your armour mod make the
Plains too easy? Combat Lab answers with **real fights**: monsters use the game's own AI and attacks, the player's
side is played by a human-like bot (or by you), every setup is fought many times, and the report gives win rates,
kill times and damage taken with honest error bars.

- **Fight it yourself (F9 > Combat).** Pick a monster (any creature, 0 to 2 stars, how many, bot teammates) or a
  **PvP opponent, Bjornita or Bjorn**, at five difficulties (twig, trained, fighter, veteran, rogue) and in any gear
  preset. Start: a 3 second countdown in a staked arena, then you play with your own keys. Every fight is recorded
  like the simulator's, and your own gear comes back when you are done.
- **Simulator.** Scenario files (JSON, like test suites) say who fights what, how often and under which rules: team
  climbs ("players needed"), horde counts, mixed builds side by side, config variants of your mod, balance bands with
  green / yellow / red verdicts, and baselines from a vanilla run.
- **Fast, and checked.** Up to 4 fights side by side at up to 4x speed. 3 lanes at 3x match normal play on win rate and
  kill time (damage taken reads about 11% low, which the docs say).
- **Player-count scaling on demand.** Auto (the monster scales for the players really fighting it), vanilla, off, or
  "as if N players were here".
- **A whole-game difficulty database ships with it.** Every creature of every biome at 0 to 2 stars against a mid
  player of the biome: win rate, kill time, damage taken, per weapon build, and players needed. 82 of the 96 rows are
  real fights; the rest come from a model that predicted 34 of 36 fresh test fights.

![A bot fights a Troll in the combat arena](https://raw.githubusercontent.com/drakethos/DrakesTestLab/main/docs/images/combat-sim-troll.png)

![PvP: Bjornita, played by the veteran bot, parries](https://raw.githubusercontent.com/drakethos/DrakesTestLab/main/docs/images/combat-pvp-bjornita.png)

Guides: [Combat Lab](https://github.com/drakethos/DrakesTestLab/wiki/Combat-Lab), [Combat Scenarios](https://github.com/drakethos/DrakesTestLab/wiki/Combat-Scenarios) (how to write combat tests),
[Difficulty Database](https://github.com/drakethos/DrakesTestLab/wiki/Difficulty-Database). In the repo: [docs/COMBAT.md](https://github.com/drakethos/DrakesTestLab/blob/main/docs/COMBAT.md).

---

## New in 0.7 (beta): a Player 2 who acts like one

Bjornita, the virtual second player, now does what a second player does, through the same messages a real second client
sends, so you can test multiplayer behaviour in one game:

- **Animations both ways.** `peerMirror` makes her copy *your* character every frame (pose, emotes, weapon, facing):
  swing, shoot or emote and see it exactly as another client renders it. If a mod plays an animation only on its own
  client and never syncs it, she will not show it either, which is the multiplayer bug you want to catch. `peerPose`,
  `peerEquip` and `peerEmote` drive *her*; the `peerAnim` check reads what her animator is really playing.
- **Chat.** You type into chat (`/s`, `/w`, emotes, any mod's own command) and she talks back: say, shout, whisper,
  emotes and map pings. `chatSeen` and `peerHeard` check what each side received.
- **PvP.** Toggle PvP on either side, swing at her with your real weapon, or have her hit you. The game's own PvP rule
  decides what lands; `health` checks the result.

![You draw a bow; Bjornita, mirroring you, shows the same pose as a second client would see it](https://raw.githubusercontent.com/drakethos/DrakesTestLab/main/docs/images/feature-player2-mirror-bow.png)

Examples ship in the `DrakesTestLab-Animations`, `-Pose`, `-Chat` and `-Pvp` suites. Also new: the **lab glasses** sit
on your face, and the **lab clipboard** edits what you look at (health, level, stack, text, position, any raw value) and
copies and pastes values between objects. Full reference: [Automation on the wiki](https://github.com/drakethos/DrakesTestLab/wiki/Automation).

---

## New in 0.5: how long things take

Every test run now says where the time went, how smooth the game was and how much memory it used. It is all in `config/DrakesTestLab/results/` (`latest.html`, `latest.md`, `latest.json`) and in the summary the `Run-TestLabSuites.ps1` runner prints.

- **Timestamps.** Every log line in a test starts with `[+3.2s]`, the seconds since that test began. Each test shows when it started, how long its setup and each step took; the run shows how long the game took to reach it and how long the world took to be ready. The HTML report has a **Timing** section with the slowest tests and the slowest steps.
- **Mod load times.** How long each mod in your pack took to load, slowest first, so you can see which one slows the start. To time *every* mod (the first one included), install the optional preloader patcher: it ships in the package at `BepInEx/patchers/DrakesTestLab/DrakesTestLab.Preload.dll` and changes nothing in the game. Without it the report lists only the mods that load after DrakesTestLab and says so.
- **Frame times.** Each test and step reports average fps, the **1% low** fps, the worst frame and the number of **hitches** (frames over 50 ms). The report lists the roughest tests and the steps that had the worst single frames, so a stutter points at the step that caused it.
- **Memory.** Each test and step reports the managed heap (start, end, peak), total memory, how much it allocated and how many garbage collections ran. The report lists the tests whose heap grew the most (leak suspects) and the ones that allocate the most.
- **Object census (optional).** Turn on `[Automation] CountObjects` and the lab counts every Unity object before and after each test and names the types that grew. It costs about a second per test, so it is off by default; early tests also see the world still streaming in.

Numbers from the first test of a run include the world finishing its load, so compare tests with each other, not with the first.

## New in 0.4: a dedicated server and a real Player 2

Test your mod on a real dedicated server with two real players.

- **DrakesTestLabServer** (separate package, **server only**) gives the server a fresh lab world on every start and hands out the roles. Install it on the dedicated server, never on a client.
- **Server connect mode.** In the lab config set `[Bootstrap] Target = Server`, `[Connect] Address = <server public IP>:<port>` and `[Connect] Password`. The lab skips the local world and joins the server. If it cannot connect it writes a failed result and closes the game.
- **Player 1 runs the tests, Player 2 follows.** Start one client with `[Connect] Role = Player2` (it runs no tests) and the other as `Player1`. In a test case, mark any step `"on": "player2"` to run it on the second client, for example `{ "do": "interact", "on": "player2", "target": "chest" }`. `ping` checks Player 2 is there. The `DrakesTestLab-Player2` suite shows it: Player 2 opens Player 1's chest and is refused a private one.
- **Only one player?** Leave the second client out: the server brings in Bjornita, a virtual Player 2 who joins, chats, moves and fights. Tests that need a real second game are skipped with the reason.
- **Same mods everywhere.** The server and both clients need the same game version and the same mods, or the game reports "incompatible version".
- **Crossplay server.** The server runs with crossplay (PlayFab) on, because a Game Pass / Xbox client only speaks PlayFab. Use the server's **public** IP and port.

Details and the design: [docs/MULTIPLAYER.md](https://github.com/drakethos/DrakesTestLab/blob/main/docs/MULTIPLAYER.md) and the server package's README ([server/README.md](https://github.com/drakethos/DrakesTestLab/blob/main/server/README.md)).

## New in 0.3

**Record a test by playing it.** Press Record, play the scenario, and every action becomes a test step: crafting, building, pressing E, inventory clicks, chest moves, typing, menu clicks, setting changes. A small bar at the top of the screen adds checks while you play (F7: what you look at, Shift+F7: your inventory), pauses and stops.

![Recording: the lab bar over the game, 12 steps and 3 checks so far](https://raw.githubusercontent.com/drakethos/DrakesTestLab/main/docs/images/feature-recording-in-game.png)

![The recorded steps, ready to save as a test](https://raw.githubusercontent.com/drakethos/DrakesTestLab/main/docs/images/feature-recorded-steps.png)

**Save the game as a case.** Set the dials, fill your bag, build what you need, then save it all (with the chests' contents, signs, wards and the mod settings you changed) as a case you can apply again or use as a test's setup.

![Save the current setup as a case: 3 item stacks, 3 pieces and 13 mod settings saved](https://raw.githubusercontent.com/drakethos/DrakesTestLab/main/docs/images/feature-saved-case.png)

**A second player without a second game.** Bjornita joins the test world as a real second client: she owns her character, and what you send her is answered by the same mod code a real client runs. Multiplayer access rules get tested in one game.

![Bjornita, the virtual second player, standing in the test world](https://raw.githubusercontent.com/drakethos/DrakesTestLab/main/docs/images/feature-player2-in-world.png)

**A cleaner lab window.** Tabs grouped down the side, cards instead of long pages, an Opacity slider to see the game through it, and manual checks answered on the bar (Pass F7 / Fail Shift+F7) without opening the window.

![A manual check on the lab bar: Pass or Fail without opening the window](https://raw.githubusercontent.com/drakethos/DrakesTestLab/main/docs/images/feature-manual-check-bar.png)

---

## What it can do

- **Instant start:** straight into the world, no menu, no intro cinematic.
- **Fresh every time:** a ready-made world is copied in on each launch (no world generation wait) and a clean character is created (no gear, no skills).
- **Test arena:** the area around spawn is cleared and levelled (the spawn standing stones stay), with a roofed house containing a workbench, forge, stonecutter, artisan table, black forge, galdr table, chest, bed and hearth, plus a cauldron, mead ketill and cooking spit standing over lit fire pits.
- **Super stations:** one switch makes every crafting station level N and ignores the roof and fire rules. A small helper next to the crafting window and build menu has station level `+` / `-`, a recipe **cost multiplier** (free crafting), and a **Give materials** button for the selected recipe or piece.
- **Rules you can bend:** carry weight, health / stamina / eitr, run speed, jump height, fall damage (never hurt by a height you can jump), the vanilla "mystical force" no-build zones (keep, shrink, grow or remove them), recipe and piece cost.
- **Discovery:** unlock every item, recipe and station, or only up to a chosen biome, or forget everything again.
- **Bosses:** mark bosses defeated with their world key, guardian power and trophy, or hook the trophy into the nearest boss stone.
- **Ward test bench:** spawn a ward and set its owner, on/off and permitted players, or **play as** Alice, Bob, Carol or Bjornita (or any name) to see exactly what a stranger, an owner and a permitted player can do. Ready-made scenarios: stranger's ward, I'm permitted, ward off, overlapping wards.
- **Player 2:** connect Bjornita as a virtual second client (Wards tab or the `peerJoin` step) to test what happens between two players: object ownership and RPCs, her animations and yours as she sees them, chat, emotes, pings and PvP.
- **Share the world:** because the game logs straight in, the open / public / password choices come from the config (`[Server]`) and the Session tab, so friends can join the test world through Steam.
- **Camera aim:** the `face` and `lookAt` steps tilt the view like the mouse (`up`, `down`, `left`, `right`, `pitch`, `yawOffset`), third-person camera included, so a test can look 1.5 m up a trunk or straight down at the floor. Plain `face` stays level.
- **Fires:** one button refuels every fire and fuel-driven cooking station, or keeps them topped up.
- **Standard kit, on spawn:** the **lab coat**, the **clipboard** and the **glasses** are in your inventory from the moment you spawn, no craft or console command needed. Turn any of them off in the config (`[Gear] GiveOnSpawn`, `[Experimental] GiveOnSpawn`) to leave just that one out of the starting kit, or turn off the item itself (`[Gear] LabGear`, `[Experimental] LabCoat`) to remove it entirely.
- **Lab gear:** a **clipboard** (`Drake_Clipboard`, a tool) and **black lab glasses** (`Drake_LabGlasses`, utility slot), free to craft by hand or handed out from the Player tab. The two do different jobs: the **glasses read, the clipboard writes**. Hold the clipboard and **left click** to copy what you look at (its prefab, place and every value it saves), **shift + left click** to paste the newest copy onto something else, and **right click** to open the editor: set health, max health, level, tamed and name, stack, quality, durability, variant, crafter, sign text, fuel, door, ward, picked, position and rotation, or any raw ZDO value (with a filter); paste a copy, spawn a copy with the same values (a chest with the same contents, a creature with the same level), go there, repair, hurt, destroy. Copies are kept in `config/DrakesTestLab/clipboard.json`. Wear the glasses (you can see them on your face) for a readout card by the crosshair of anything in sight: prefab, ZDO id and owner, builder, health and support, creature level and faction, item quality / durability / crafter / custom data, chest contents, fuel, door and ward state, sign text, plant growth, the components on the object, biome and height of the ground.
- **Lab coat:** a mid-thigh white coat for the chest slot (`Drake_LabCoat`), with sleeves, lapels and pockets. Free to craft by hand or handed out from the Player tab's "Lab coat" button or `testlab.labcoat`.

![Cauldron and mead ketill standing over lit fire pits, cooking spit alongside](https://raw.githubusercontent.com/drakethos/DrakesTestLab/main/docs/images/fire-stations.jpg)

![Crafting window with the Test helper: station level, cost multiplier, give materials](https://raw.githubusercontent.com/drakethos/DrakesTestLab/main/docs/images/craft-helper.png)

---

## The toolbox (F9)

| Tab | What is in it |
|---|---|
| **World** | time-of-day slider and freeze, weather, random events, world keys, map, game speed |
| **Photo** | photo mode: a stage in the sky with backdrops, fixed light, no UI (above) |
| **Player** | god / ghost / fly / no build cost, infinite stamina, kits, skills, teleport |
| **Rules** | station level, cost multiplier, carry weight, vitals, speed and jump, discovery, arena, no-build zones, fall damage, fire fuel, bosses |
| **Cases** | JSON test cases (below), and **save the current setup as a case** |
| **Wards** | the ward test bench and play-as |
| **Tests / Record** | run test suites; **record** a test by playing it (below) |
| **Spawn** | creatures, items and pieces by search; give to inventory; kill / tame / clear |
| **Inspect** | what you are looking at (prefab, components, health, ZDO), copy prefab name, destroy it |
| **Mods** | every loaded plugin with version and GUID, reload all mod configs |
| **Log** | the BepInEx log live, filtered by mod, errors first, click a line to copy it |
| **Session** | reset world and character, quit, console, startup options |

![Cases tab: save the current setup as a case, apply cases](https://raw.githubusercontent.com/drakethos/DrakesTestLab/main/docs/images/tab-cases.png)

![Rules tab: station level, cost, carry weight, vitals, noise](https://raw.githubusercontent.com/drakethos/DrakesTestLab/main/docs/images/tab-rules.png)

![World tab: time of day, weather](https://raw.githubusercontent.com/drakethos/DrakesTestLab/main/docs/images/tab-world.png)

![Spawn tab: search creatures, items and pieces](https://raw.githubusercontent.com/drakethos/DrakesTestLab/main/docs/images/tab-spawn.png)

![Wards tab: play as Alice, Bob, Carol or Bjornita, a second client, test wards](https://raw.githubusercontent.com/drakethos/DrakesTestLab/main/docs/images/tab-wards.png)

![Inspect tab: what you are looking at](https://raw.githubusercontent.com/drakethos/DrakesTestLab/main/docs/images/tab-inspect.png)

![See the game through the window: the Opacity slider](https://raw.githubusercontent.com/drakethos/DrakesTestLab/main/docs/images/opacity-60.png)

**F10** toggles a small overlay with FPS, position, biome, time and health. Hotkeys and UI scale are in the config.

---

## JSON test cases

A test case is a small JSON file that sets the game up exactly how you want it: time and weather, the arena, rules, vitals, discovery, items (with quality, optionally equipped), skills, bosses, wards, who you play as, creatures to spawn, and any console commands. Drop it in `BepInEx/config/DrakesTestLab/cases/`, apply it from **F9 > Cases**, or set `[Case] OnLoad = <name>` in `com.drakemods.testlab.cfg` to apply it on every launch.

```json
{
  "name": "smithing-test",
  "arena": "build",
  "stationLevel": 7,
  "costMultiplier": 0,
  "carryWeight": 9999,
  "discover": "tier:3",
  "items": [
    { "prefab": "Hammer" },
    { "prefab": "Iron", "count": 200 },
    { "prefab": "SwordBronze", "quality": 2, "equip": true }
  ],
  "wards": [ { "owner": "Alice", "enabled": true, "dz": 12 } ]
}
```

![Cases tab: apply a test case or auto-load one](https://raw.githubusercontent.com/drakethos/DrakesTestLab/main/docs/images/tab-cases.png)

Eight example cases ship with the mod and are copied into that folder on first run, with a field reference (`README.md`). The complete format is on the wiki: [Test cases](https://github.com/drakethos/DrakesTestLab/wiki/Test-Cases). Every field is optional, so a case only changes what it names.

---

## Automated tests

Suites of tests per mod run from **F9 > Tests**, step by step while you watch, or unattended on launch (`[Automation] RunOnLaunch`, quits with exit code 0/1). A test sets up the world, then does things: spawn, interact, click game buttons, type, press keys, play as another player, call mod code. Then it checks the result: items, owners, windows, log errors, config values, skills, ward access and more. A report (with timings, frame rate and memory per test: see *New in 0.5*) and failure screenshots are written to `config/DrakesTestLab/results/`.

**Record a test instead of writing it:** F9 > Tests > Record, play the scenario, add checks with F7 / Shift+F7 on the lab bar, stop and save. Crafting, building, pressing E, inventory clicks, chest moves, typing, menu clicks and setting changes all become steps, and the test starts from a saved setup of the game as it was. See [Recording tests](https://github.com/drakethos/DrakesTestLab/wiki/Recording-Tests).

![Record tab: recorded steps, save into a suite](https://raw.githubusercontent.com/drakethos/DrakesTestLab/main/docs/images/feature-recorded-steps.png)

Mods can expose **test hooks** with no dependency on DrakesTestLab: put your own `[TestHook("name")]` attribute on a static method and tests can call it. Full reference: [Automation on the wiki](https://github.com/drakethos/DrakesTestLab/wiki/Automation).

---

## Configuration

Every key, its default and what it does: [Configuration on the wiki](https://github.com/drakethos/DrakesTestLab/wiki/Configuration).

`BepInEx/config/com.drakemods.testlab.cfg` (changes hot-reload):

- **Save mode:** `EphemeralFresh` (default, new world and character every launch), `EphemeralReuse`, or `Persistent`
- **Fresh character:** on by default; turn off to use the bundled template character instead
- **Arena:** `Spawn` (level and clear around spawn, keep the standing stones) or `FindFlat`, radius, keep-radius, house offset, build the house on or off
- **Rules:** no-build zones (`Vanilla` / `Off` / `Scaled`), fall damage, auto-safe falls
- **Quiet zone** (`[Arena] QuietZone`, `QuietZoneRadius`): a no-fly zone around the arena and you. While tests run (default), nothing wild spawns inside it, wild creatures there are removed and the game's random events (raids) do not start, so a test does not pass or fail on a stray boar. Creatures your tests or your mod make are left alone. `Tests` / `Always` / `Off`.
- **Gear** (`[Gear]`): `LabGear` (the clipboard and glasses items, on by default), `GiveOnSpawn` (part of the standard kit, on by default), `GlassesRange` (how far the glasses read, default 60 m)
- **Lab coat** (`[Experimental]`): `LabCoat` (the item, on by default), `GiveOnSpawn` (part of the standard kit, on by default)
- **Dev:** toolbox and overlay hotkeys, UI scale
- **Automation:** `StepDelay`, `RunOnLaunch`, and `CountObjects` (count Unity objects around each test to find leaks; off by default)
- **Repeat** (`[Automation] RepeatCount`, `RepeatStopOnFailure`): run a test, a suite or everything N times in the same game (default 1 = once). Override per run with the **Repeat (times)** field on F9 > Tests, or `-testlab-repeat N` (and `-testlab-repeat-stop`) on the command line, or `--repeat N [--repeat-stop]` / `-Repeat N [-RepeatStop]` on the `run_testlab_suites` scripts. Reports say `iteration x/N` and add a pass / fail / flaky table over all iterations. Between iterations the lab drops overrides, virtual players and held keys and waits for the world, so relog tests repeat safely; the count is fixed up front, so nothing loops forever.
- **Logging** (`[Logging] MaxLines`, `UiLines`): how many log lines the lab keeps (default 1500, up to 500000 for debug runs of many mods) and how many of them the Log tab draws (default 600). **Export log** on the Log tab writes every kept line to `config/DrakesTestLab/logs/`.
- **Server connect mode** (`[Bootstrap] Target = Server`, `[Connect]`): `Address` (the server's public `IP:port`), `Password`, `Role` (`Player1` / `Player2`), `TimeoutSeconds`, `Character`, `QuitOnFailure`, `QuitDelaySeconds`

---

## Good to know

- Cheats and dev commands are switched on for you in the test world; that is the point of the tool.
- **Reset** (Session tab, or logging out) returns to the main menu inside the running game and loads straight back into a fresh world and character, with all your mods still loaded.
- The shipped world is a pre-generated world folder with seed `TestWorld`. To regenerate it, use **Session > Re-bake blank world template**: the game generates a blank world, saves it as the template and quits.
- Requires only **BepInEx Pack for Valheim**: no Jotunn, no other library, no other DrakeMods mod. It changes nothing that is synced over the network, so **friends who join your test world do not need the mod installed** (they do need the same Valheim version and any mods that change the game world).

---

## Building from source

Open `DrakesTestLab.sln`, restore NuGet, copy `environment.props.example` to `environment.props`, build. Releases are built by the GitHub workflow and published to Hexium.
