# DrakesTestLab

## Unreleased

- **New lab coat.** Remodelled from scratch: a proper mid-thigh coat instead of a white shirt, with real sleeves and cuffs, a
  collar and notched lapels, a breast pocket with two pens, hip pockets, buttons, an open front and a back vent, folds in the
  cloth and stitched seams. The skirt hangs from the hips and follows the legs, so it stays in one piece when you run,
  crouch or sit. New icon.
- **New lab glasses.** Rounded safety spectacles shaped to the face: a curved frame, nose pads, hinges and
  temples that reach the ears, with see-through tinted lenses. New icon.
- **New clipboard.** A varnished board with a sprung steel clip, a pile of curling pages of lab notes and a pencil tucked under
  the clip. New icon. It is now held up in front of you to read, instead of hanging from the fist.
- **Photo mode: `me hair <item or none>` and `me beard <item or none>`** change your look for the picture; leaving photo mode
  puts your own back. Close-ups work too: the game no longer hides you when the scripted camera comes within 2 m, and
  `me face` really turns you to the camera.
- **Photo mode: softer light.** The sun no longer burns white cloth and paper out: on the stage it is a studio light from the
  camera's side, without the glow. `sun <0..1>` sets it; `sun 1` is the game's own.
- **Photo mode: `me clipboard show`** turns the page to the camera.
- **Photo mode: `cutout <file> [pixels]`** saves the subject alone on a transparent background, for icons.
- **Player 1 can check a real Player 2 on a dedicated server.** `peerAnim`, `emote`, `pvp`, `health` and `peerConnected` take
  `player2` and read her character as it arrived in Player 1's game, so a mod that forgets to sync a pose fails the test.
  `player1` / `player2` also work as the target of `attack`, `teleport`, `lookAt` and the like. New example:
  `DrakesTestLab-Player2/05-player2-seen-by-player1`.
- **One real player is enough on a dedicated server.** `peerJoin` and the other `peer...` steps now work there: the server mod
  connects Bjornita, so the server and every mod on it see two players. When no real Player 2 is connected, she also stands in
  for `"on": "player2"` steps she can do (chat, PvP, attack, teleport); a test that needs a second game is still skipped, naming
  the step. `[Connect] Player2` = `Auto` / `Real` / `Virtual`. Needs the DrakesTestLabServer that goes with this version.
- **The reset between tests covers a real Player 2**: her pose, PvP, items and rules no longer leak into the next test.
- **Tests that need a real Player 2 are skipped with the reason** when none is connected, instead of failing.
- **`CreaturesHostile` works by itself.** Creatures targeted you but never attacked until `testlab.hostile` was run as well, and
  the reset between tests switched them off again. The setting is now the only switch, and a suite's `configOverrides` are put
  back after every reset. With the setting on, the start temple beside the arena no longer makes creatures walk off (local test world only).
- **Clear start and stop of a test.** A label shows the running test, its number, the seconds and the current step, and says when
  it ended (passed, failed with the reason, or skipped) and when all tests are done. The log has `===== TEST START` / `===== TEST END`.
- **The reset between tests stops auto-run**, which used to carry on into the next test.
- **A settings file that changes during a run** is read when the run ends. Reading it mid-run switched a test's own settings off.
- **Text boxes grow** with what you type instead of scrolling one line, and the lab bar and labels grow with their text.
- **`attack` waits for your character to be ready** (`"retry"`, 2 s) instead of failing when the last swing is still finishing.

## 0.8.4

- **Photo mode (F9 > Photo).** For README pictures of gear, NPCs and players: one button puts you on a wooden stage high in
  the empty sky, away from terrain, trees, creatures and bases, with ten backdrops (open sky, timber hall, log cabin, stave
  church, darkwood, stone keep, black marble, grausten, pine wood, red cloth), held clear weather, a held time of day and
  no HUD. It is a mode of its own, not a test, and does not start while a test runs.
  - F8 hides everything else on screen (messages, windows, the lab's own UI, other mods' menus) and brings it back; Esc
    also brings it back. F7 saves a picture without any UI to `config/DrakesTestLab/photos/`. Left / Right change the
    backdrop and Up / Down the light, also while the UI is hidden. Keys: `[Photo] HideUiKey`, `TakePhotoKey`.
  - The tab can bring a creature or NPC up from where you were, standing still in front of the backdrop, switch the free
    camera and turn your character to the camera.
  - Leaving (or logging out, dying, starting a test) puts back your position, the time, the weather, the UI and everyone
    you brought up. The stage is local scenery made of the game's own pieces: nothing of it is saved in the world, and
    what you spawned on it is removed (dropped items come home with you).
  - Scripts can drive all of it: console command `testlab.photo ...`, or the hook `photo` in a test. It can also spawn a
    prefab on the stage, hold the camera at an angle and distance, keep one window visible, and save to a chosen file.
  - Suite `DrakesTestLab-Photo`.
- **Results page: "Only failed" no longer gets out of step after a refresh.** Firefox put the tick back on reload
  without running the filter, so the box showed ticked while every test was listed. The box now starts clear on
  reload (`autocomplete="off"`), and the list follows the box on load and when the page comes back from the
  back/forward cache. Reported by KYdl.
- `[Rules] CreaturesHostile` off (calm creatures) leaves creatures flagged `DrakeMods_AlwaysHostile` alone, so the
  arena foes of DrakesCombatTrainer still fight.

## 0.8.3

- **`pressKey` held-only presses, per input layer.** `"down": false` makes the key (or game button) read as held for the
  whole press without the key-down flag on any frame: a key already down when a check starts. Code that only acts on
  key-down, or assumes held means down, is caught by it. `"input"` picks the layer: `both` (default, as before),
  `unity` (Unity's `Input.GetKey` / `GetKeyDown` only, what many mods read) or `game` (the game's `ZInput` only; game
  buttons are always the game's). New hooks `testlab.keyProbe.start` / `testlab.keyProbe.read` count, frame by frame,
  what each layer reported. Suite `DrakesTestLab-Input` (IN-01).
- **Linux: clicks in the lab windows land where you point.** With the game in borderless fullscreen below the screen's
  resolution (e.g. 1280x696 on a 1366x768 screen), the lab windows (F9, lab bar, craft helper, clipboard) got the mouse
  in unscaled window pixels while drawing in render pixels, so clicks landed off, more toward the bottom right. The
  game's own menus were fine: they read the Input System pointer. The lab windows now take the mouse from the game's
  pointer too (`ZInput.pointerPosition`), both in the main GUI pass and inside every lab window: IMGUI handles a
  window's clicks in a second pass that starts from its own mouse position, so hover was right while a click landed on
  the button below. Where the two already agree (Windows, native resolution) nothing changes.
  `[Dev] LabWindowsUseGamePointer` (default on) turns it off to compare; hook `testlab.labMouse` (`{"window": true}`
  inside a lab window) reports the distance. Suite `DrakesTestLab-Input` (IN-02: 0 px with the fix, 555 px in the F9
  window without it).

## 0.8.2

- **Adjustable log line limit.** The lab kept only the last 1,500 log lines, which a debug run of many mods overflows in seconds (50k to 100k lines). `[Logging] MaxLines` sets it (default 1500, so nothing changes; up to 500000) and can be changed while the game runs. The lines now live in a ring buffer, so a full buffer costs nothing per new line (the old list shifted every entry on each overflow). `[Logging] UiLines` (default 600) caps how many the Log tab draws, so a big buffer does not slow the window; with a search or source filter on, the whole buffer is searched. New **Export log** button on the Log tab writes every kept line (not just what is drawn) to `config/DrakesTestLab/logs/log-<time>.txt`.
- **Repeat tests N times.** `[Automation] RepeatCount` (default 1 = as before) runs a test, a suite or all suites N times in the same game, to hunt flaky tests and leaks. Per-run override: the **Repeat (times)** field on F9 > Tests, `-testlab-repeat N` on the command line (`--repeat` / `-Repeat` on the runner scripts). Reports show `iteration x/N` on every result and an aggregate table (passed / failed / skipped per test, flaky ones marked) in `latest.html`, `latest.md` and `latest.json` (`repeat` block, `iteration` / `iterations` per test). `[Automation] RepeatStopOnFailure` (default false; `-testlab-repeat-stop`) ends the whole repeat run at the first failed test. Each iteration starts clean (config overrides, virtual players, held keys and a pending manual check are dropped) and waits for the world; if it does not come back within 180 s the run stops with a failed `Repeat` result. The count is fixed when the run starts, so a relog or session-reset test cannot make it loop forever.
- New test hooks for the lab's own suites: `testlab.logLinesKept`, `testlab.logCapacity`, `testlab.logSpam`.
- Unit tests for the ring buffer and the repeat logic: `dotnet test UnitTests`.

## 0.8.1

- **`uiHover` prefers the copy of an icon that is really on top.** With the inventory open, an item in the first slots also shows on the hotbar underneath it, and `uiHover` used to pick that covered hotbar copy first. It now tries the matches the pointer would actually land on first, so the hover reaches the element the test named.
- **Fix: UI checks no longer crash under UI mods.** `uiVisible` / `uiText` threw a NullReferenceException when a mod (SeneaL UI and others) had TextMeshPro objects with no text yet. Text is read null-safe, and when a check itself throws, the result now says the check failed (with where), not just "Object reference not set".
- **Long `wait` steps keep the run alive.** The unattended runner stops a game whose log is silent for 60 s; waits over 20 s now log a line every 15 s, so an intentional hold (a look-around test) is not taken for a frozen game.
- **Runner (Linux): says when Steam is holding the launch.** If the game does not start and Steam's log shows it waiting on a dialog (for example "Cloud sync failed" when the game is still open on another computer), the runner says so instead of only "did not start within 2 minutes".
- **`noErrors` ignores vanilla's `EnsureSorted called before all files have been added`**, logged by the unmodded game's save-file scan of old world backups at every main menu. Only that exact Unity line; any other error still fails.
- **Fix (Valheim 1.0.30+): reading an object's raw ZDO data came back empty.** `ZDOExtraData.GetData` now hands out `FastIterableKeyValues<int, T>` instead of `List<KeyValuePair<int, T>>`, and the lab cast the result as a list, so every read silently returned nothing. `peerMirror` copied none of your synced state to player 2 (no animations, held items or mod data) and the clipboard's raw-value view was empty. The lab now reads both shapes, so it works on older and current game versions.
- **Linux: the mouse works in the F9 window right away.** The game re-locks the cursor every frame, and TestLab undid the lock
  afterwards; on Linux each lock grabbed the pointer and pulled it to the screen centre, so the window could not be used until
  the inventory had been opened once. While the window is open TestLab now frees the cursor the way the game's own menus do and
  the game's lock is skipped.

## 0.8.0

**Combat Lab: a balance simulator.** Real fights (the game's own AI, attacks, blocking, parries, staggers, food and
damage code) between a bot or you and monsters or a bot player, many times over, with a report. Guide: `docs/COMBAT.md`
and the wiki pages Combat Lab, Combat Scenarios and Difficulty Database. Handover notes: `docs/COMBAT-HANDOVER.md`.

- **Combat tab (F9 > Scenario > Combat).** Fight it yourself: a monster (biome, creature, stars, count, bot teammates)
  or PvP against Bjornita or Bjorn at five difficulties (twig, trained, fighter, veteran, rogue) in any gear. You
  play (or watch a bot play you) in your current gear or a biome preset; a 3 second countdown, fights in a row, a
  time limit, player-count scaling. Fights are recorded and reported like the simulator's; your gear, skills and food
  are given back afterwards. Rematch, open the report, save your gear as a loadout, run scenario files, and the
  difficulty database's verdict for the chosen monster.
- **Scenarios and loadouts** (`config/DrakesTestLab/combat/`): runs, timeouts, auto-stop once settled, bots, foes
  with stars and counts, PvP, team climbs (players needed), horde counts, mixed lanes, attack modes, food profiles,
  config variants, balance bands with verdicts, baselines from other runs, raw-data switches (fearless, aggro, no
  stagger, no knockback, damage multipliers), stealth openers, screenshots at set fight times.
- **Speed:** up to 4 fights side by side (lanes) and a game clock up to 4x. 3 lanes at 3x are validated against
  single fights at 1x (win rate, kill time and time to die match; damage taken reads about 11% low).
- **Player-count scaling** (`"playerScaling"`): auto (the players really fighting; lanes count 1 each), vanilla, off,
  or a fixed number of players.
- **Difficulty database** (`combat/difficulty-db.json`, shipped): every creature of six biomes at 0 to 2 stars against
  a mid player of the biome, per weapon build, with players needed. 82 of 96 rows fought, 14 modelled; the model held
  34 of 36 fresh spot-checks. Rows from your own `"difficulty": true` scenarios replace the shipped ones.
- **Bots** that play like people: reaction time, parry timing with human error, rolls, stamina management, combos,
  strafing, punishing staggers, learning which attacks cannot be blocked; a stealth bot that backstabs.
- **Command line:** `-testlab-combat <names|all|prefix*>`, `-testlab-combat-runs N`, `-testlab-combat-check`,
  `-testlab-combat-dump`; `Run-TestLabSuites.ps1 -Combat`, `run_testlab_suites.py --combat`; hot-mode `combat.txt`.
  Exit codes: 0 fine, 1 a far-off balance flag, 3 nothing ran.
- **Config `[Combat]`:** ArenaRadius, TimeScale, Lean, AutoRuns, TierSkills, SkillPerQuality, MaxFightSeconds,
  MaxRunMinutes, SkipDeathReload.
- Shipped: biome loadouts (`game-<biome>-mid`), calibration builds, example scenarios (`example-*`), PvP presets
  (`pvp-*`), and the scenarios the database was built from (`cal-*`, `game-*`).
- Meta test M-46 takes the Combat tab's pictures for the docs.

## 0.7.0

Full release of 0.7.0-beta.1: the same code, now out of beta. Everything below in 0.7.0-beta.1 applies.

## 0.7.0-beta.1

Beta: everything since 0.6.1 (0.6.2 was never released). Player 2 (Bjornita) can now do what a second player does:
pose and animate, mirror you, chat, emote, ping and fight, all through the messages a real second client sends.

- **Version:** the DLL's assembly and file version now come from the package version (they were stuck at 0.1.0.0), and a local
  build rewrites the dev profile's `manifest.json`, so the mod manager no longer shows the version first installed.
- **Lab glasses are visible on your face.** The game seats a utility item's model on the head *bone* with that bone's own axes;
  0.6.1 placed the glasses as if on the helmet point with the player's axes, so they sat inside the head and never showed.
  The seat is now computed in the bone's frame from the player's rest pose: on the nose at eye height, facing forward, for
  every player that wears them. `testlab.gear describe` reports the head bone it used.
- **The clipboard edits; the glasses read.** Holding the clipboard alone shows a short tag, not a second readout. Its clicks:
  - **Left click copies** what you look at: the note now carries every value the object saves (its ZDO data).
  - **Shift + left click pastes** the newest copy onto what you look at.
  - **Right click opens the editor:** health, max health, level, tamed and name, stack, quality, durability, variant, crafter,
    sign text, fuel, door state, ward on/off, picked, position and rotation, each editable in place (Set / Set all changed /
    Undo edits); a raw data view of every ZDO value with a filter, editable by type; Copy values, Paste, Spawn another,
    Go there, Spawn tab, Repair / Heal, Hurt 50%, Destroy.
  - **Copies:** Paste here, **Spawn copy** (a new object with the copied values: a chest with the same contents, a creature
    with the same level and health), Go there, Copy text (every value spelled out), remove; copy all, save as text, clear.
  - Hooks: `testlab.gear.fields`, `testlab.gear.set` (`{"field", "value"}`), `testlab.gear.copy`, `testlab.gear.paste`.
    GR-01 now edits a wall's health, copies it, changes it and pastes it back.
- Building on Linux: the optional preloader patcher finds BepInEx and Valheim in their Linux locations, so packaging no longer fails.
- **No more endless loading screen when the world has no start temple the game can find.** The fresh test character has no
  saved spawn point, so the game waited for the temple forever. After 3 s it now spawns at the world centre
  (`[Bootstrap] SpawnFallback`, on by default). `SkipIntro` now drops the Valkyrie intro before it starts, instead of
  after a spawn that may never come.
- **Two-client poses without a second game.** Player 2's character used to stand idle: no client wrote her animator
  state or gear. `peerMirror` makes her copy player 1 every frame (pose, emotes, equipment, facing, mod data on the
  player) so you see your own pose as another client renders it; `peerPose` / `peerEquip` drive her animator and gear;
  check `peerAnim` asserts what her animator really does (parameter, state or clip). Suite `DrakesTestLab-Pose` (PO-01).
- **Chat both ways.** `chat` types into your chat like pressing Enter (`/s`, `/w`, emotes, any mod's command), `peerChat`
  makes player 2 say, shout (`/s`), whisper (`/w`) or emote through the same messages a real client sends, plus
  `peerEmote`, `peerPing` and `chatClear`. Checks `chatSeen` (your chat), `peerHeard` (hers) and `emote`. Player 2's
  character is now created under her own user id and her connection reports a platform id, as a real client's does:
  before, the game sent your chat back to you and refused to address her. Suite `DrakesTestLab-Chat` (CH-01).
- **PvP between player 1 and player 2.** `pvp` / `peerPvp` toggle each side; `attack` swings your weapon with the game's
  attack code at her, `peerAttack` makes her hit you (or anything) the way her client's attack would; `peerHealth` sets
  her health. Checks `pvp` and `health` (`hurt`, HP range, `downed`). Her PvP flag is now taken from her character
  before her client handles a hit (the owner's PvP answer comes from Player.m_pvp, which only her client would set), and
  her death is recorded instead of played out on this game. Suite `DrakesTestLab-Pvp` (PV-01).
- The state reset between tests now also stands you up (ends an emote or crouch), turns PvP off and clears the chat
  record, so a pose or PvP left by one test no longer blocks the next one's moves and attacks.
- Config hot reload runs on the main thread: the file watcher's event comes from a background thread, and reloading
  there threw (`Config reload failed: NullReferenceException`) whenever a suite's config overrides were written, which
  failed SelfTest 11's no-errors check.
- **Animation examples** (`DrakesTestLab-Animations`, shipped): A-01 emotes on player 2 (wave, point, a held sit), A-02
  weapons in her hands and a synced shield block, A-03 your club swing and bow shot as player 2 sees them through
  `peerMirror`. Vanilla items only: copy a test and swap in your own weapon, emote or animator parameters. `attack` takes
  `"finish": false` to return mid-swing so a check can catch the animation while it plays.
- Local builds copy the shipped templates (example suites, cases, the test world) into the dev profile, so a new example
  suite shows up without installing the Thunderstore zip.
- The release build compiles against the pre-1.0 stub references again: the clipboard and player 2 read raw ZDO data
  (ZDOExtraData.GetData), newer ZDO keys and ItemDrop.SaveToZDO by reflection or by the live game's key names, so the
  release DLL has no reference the live game lacks (caught by the new cross-platform pre-release check).

## 0.6.1

- Server connect mode: `[Connect] ForceDirectJoin` (default off) skips the PlayFab lookup and joins
  `Address` directly, the way the game's own Join IP screen does. PlayFab join only works for a server
  that registered itself there (crossplay on); a Steam-only / LAN / non-crossplay dedicated server never
  will, so the normal PlayFab-first join failed with `EndPointNotOnInternet` even though the server was
  reachable. Found while cross-GUID-testing DrakesOmniConfig's server sync against a non-crossplay
  dedicated server.

- `spawn` step: a piece whose origin is not its bottom (an archery target, a table) used to come out half buried. Spawned pieces now stand on the ground, like the build tool places them. `"sink": true` keeps the old behaviour (origin on the ground) and `"dy"` lifts a spawn by that many meters.
- Case `pieces` now stand on the terrain under them, so on a slope they no longer come out buried or floating. `"dy"` lifts a piece from there when `"ground": true`. A piece that names a `"dy"` without `"ground"` (every saved build does) keeps its height relative to you as before; `"ground": false` forces that.
- "Give materials for this" and the `give materialsFor` step no longer hand out the upgrader idol that 1.0 recipes list as a requirement; a normal craft or upgrade never asks for it.
- Player tab: a **Durability** section. Every carried item that wears out is listed with its percentage and Set / Break / Fix buttons, plus a percentage slider and Set all / Break all / Fix all.
- **Hot mode** (`[Automation] HotMode` or `-testlab-hot`, off by default): after a run the game stays open and takes requests from `config/DrakesTestLab/requests` (`run.txt`, `reset.txt`, `quit.txt`), for scripts that keep one game warm.
- **Standard kit, on spawn: the lab coat, the clipboard and the glasses are given automatically** (`[Gear] GiveOnSpawn` and `[Experimental] GiveOnSpawn`, both on by default). Turn either off to exclude that pair/item from the starting kit without disabling the item itself (`[Gear] LabGear` / `[Experimental] LabCoat` off removes it entirely).
- **Lab gear: a clipboard and black lab glasses** (`[Gear] LabGear`, on by default; no Jotunn, no bundle: both items are built at runtime from vanilla donors). Free to craft by hand, from the Player tab ("Lab gear"), with `testlab.gear`, or on spawn with `[Gear] GiveOnSpawn` (on by default).
  - **`Drake_Clipboard`** is a tool held in the right hand (a board with a clip and a page of scribbled notes). While you hold it, a card by the crosshair names what you look at; **left click notes it down** (prefab, display name, kind, position, ZDO id and its state: health, level, contents...), **right click opens the clipboard**: the thing you were looking at with actions (note, copy id, spawn another / give me one, open it in the Spawn tab, go there, repair / heal, hurt 50%, destroy), and the notes with theirs (spawn / give, Spawn tab, go there, copy id, remove; copy all, save as text, clear). Notes persist in `config/DrakesTestLab/clipboard.json`. The clipboard's clicks never punch or block.
  - **`Drake_LabGlasses`** go in the utility slot and read anything in sight (`[Gear] GlassesRange`, default 60 m): prefab, distance and position, ZDO id and owner, piece category and builder, structure health, support, roof and wetness, creature health / level / faction / tamed name, player name and id, item type / stack / quality / variant / durability / crafter / custom data keys, chest contents, station level, fire fuel, door state, sign text, ward state and owner, item stand contents, plant status, pickable state, tree and rock health, ship speed, the components on the object, and the biome and height of bare ground.
  - Console: `testlab.gear [equip|reload|describe]`, `testlab.clipboard`. Hooks for suites: `testlab.gear.give/equip/held/worn/target/title/readout/note/notes/lastNote/clear/menu/reload/describe/fit`. Art and placement can be iterated without a rebuild from `config/DrakesTestLab/dev/Gear` (`gear.json`, `gear_atlas.png`) with `testlab.gear reload`.
  - Suite `DrakesTestLab-Gear` (GR-01: craft, equip, read a placed wall, note it, open the clipboard, photos of both items; GR-02: the standard kit is given on spawn).
- The `clearArea` step works, and test runs hide ground clutter (grass) so screenshots and look checks see the ground.
- Screenshots take their file name from the label when no name is given.
- Lab coat, part of the standard kit (`[Experimental] LabCoat`, on by default): shirt length with a blue undershirt in an open V, skinned with the player body's own bone weights and pushed out of the skin so it bends with the body without poking through. Give it by hand with the Player tab's "Lab coat" button or `testlab.labcoat`.

## 0.6.0

- **Quiet zone (no-fly zone) for repeatable tests.** During tests, a zone around the arena and around the player (`[Arena] QuietZoneRadius`, default 80 m) keeps wild things out: the game's own spawners (wild spawns, spawn areas, creature spawners, event spawns) refuse to spawn inside it, wild creatures that are already there or wander in are removed, and the game's own random-event timer (raids) is held. Creatures a test or a mod makes itself (the spawn step, the toolbox, a mod's own code) are never removed, so a suite that spawns its own monsters works as before. `[Arena] QuietZone` = `Tests` (default, only while tests run), `Always` (also when you play by hand; a checkbox on the Player tab) or `Off`; a test can set it for itself with `setConfig`. An event a test starts on purpose still works, and the state reset now ends a running event.
- Meta tests M-41 to M-45 (M-45 runs the real spawners for 45 s).
- **Clear natural objects.** The test area is cleared of trees, stumps, logs, bushes, plants and rocks over a wider radius (`[Arena] ClearRadius`, default 70 m, at start-up and again once the world has loaded), so a test never finds a stray tree in reach. New `clearArea` step, and a `clearArea` field on a suite or test (cleared before the steps); `objectNear` checks can ask for a category of natural object; the `treeAt` library function adds the tree a test needs instead of relying on the landscape.
- **Flake suite** (`DrakesTestLab-Flake`): situations that only pass while the quiet zone and clearing work, with control tests; counter, raid-timer and `testlab.prefabsLike` hooks.
- **A crash inside one test fails that test** (the report says which stage it reached) and the run goes on, instead of the whole run ending silently.
- Orbit camera for screenshots of the player from any side (`invoke` `DrakesTestLab.Util.OrbitCamera.View(yaw, focus, dist, pitch)`, `.Off()`), and `.Stage(timeOfDay, radius)` to fix the time of day and clear a photo spot.
- **Experimental, off by default:** `[Experimental] LabCoat` adds a work-in-progress `Drake_LabCoat` chest item (a white lab coat built from the vanilla tunic, no extra mods). Not finished; leave it off unless you want to try it.

## 0.5.2

- **Icon.** Same brass knot as the other mods: DrakeMods, Test Lab, the health mead, the portrait, and "Valheim Mod QA tools".
- README: documents the 0.5 timing, load-time, frame-time and memory reports.

## 0.5.0

- **Timestamps everywhere.** Every log line in a test is stamped `[+3.2s]` from the start of that test. The reports (JSON, Markdown, HTML) show when each test started, how long its setup and each step took, how long the whole run took, how long the game took to reach the run, and how long the world took to be ready. The HTML report has a Timing section: slowest tests, slowest steps, mod load times.
- **Mod load times.** The report lists how long each mod took to load. Install the new optional preloader patcher (it ships in the package as `BepInEx/patchers/DrakesTestLab/DrakesTestLab.Preload.dll`) and every mod is timed, the very first included; without it only the mods that load after DrakesTestLab are listed individually, and the report says so. The last mod is timed to the end of chainloading, not to a frame later.
- **Frame times.** Every frame is recorded while tests run. Each test and step reports average fps, 1% low fps, the 95th and 99th percentile frame time, the worst frame and the number of hitches (frames over 50 ms). The HTML report lists the roughest tests and the steps with the worst single frames.
- **Memory.** Each test and step reports managed heap (start, end, peak), total memory, an allocation figure (churn) and GC counts per generation; the HTML report lists heap growth and the tests that allocate the most.
- **Object census (optional).** `Automation/CountObjects` counts every Unity object before and after each test and names the types that grew, for leak hunting. Off by default because it costs about a second per test.
- `Run-TestLabSuites.ps1` prints seconds per test, the run's time split, the roughest tests by fps, the biggest heap growers, the current memory and the slowest mod loads.
- Faster start-up: the settings are saved once instead of once each, and the optional Libs message-card hook is found without scanning every loaded type (about 1.1 s down to 0.5 s).
- Meta tests M-38 (timing), M-39 (frame times) and M-40 (memory).

## 0.4.6

- **The authoring guide and chat prompt now ship inside the mod** and are copied to `BepInEx/config/DrakesTestLab/docs/` at startup, so an AI assistant that cannot open GitHub pages can read them from disk. The first time, the lab logs where they are and the `raw.githubusercontent.com` links to give an assistant that can open links but not files, and writes the same note to `docs/READ-ME.txt`.

## 0.4.5

- **`uiHover` and `uiRelease` steps.** Rest the game's own virtual mouse (written into Unity's Input System: no operating-system mouse moves, nobody has to be at the PC) on a piece of UI, so tooltips and hover states open exactly as for a player. Pick the target by `icon` (an item prefab: the slot that draws its icon), `text`, `name`, or `x`/`y` (`fx`/`fy` as fractions of the screen). `until` waits for a text and tries every matching slot in turn (the hotbar and the inventory can draw the same icon); `nth`, `where`, `wait` and `hold` tune it. The step log says what the pointer is over.
- **`screenText` check.** Reads every text the UI shows right now (TextMeshPro, Text and UI Toolkit, rich text removed) and tests it with `contains`, `notContains` or `regex`; `under` limits it to objects whose path contains that text. With `uiHover` it reads any mod's tooltip, including UIs that draw their own (SeneaL UI).
- **Remote steps rewrite tags inside a hook's `args`.** A step tagged `"on": "player2"` now also turns `args.target` / `args.to` into prefab plus position, so a hook that takes its object from `args` finds it on Player 2.
- New meta tests M-37 (hover + read a tooltip) and N-13 (a hover with nothing to hover fails).
- **Fixed: `relog` lost its tagged objects.** After a relog the lab looked for each tagged object the moment the player was in, before the world had loaded it, so a saved chest was reported gone (Meta test M-28 failed on 0.4.3 and 0.4.4). It now looks for up to 8 s, and a miss logs where the object stood and how far the nearest one is.

## 0.4.4

- **`click` on UI Toolkit windows:** `"nth"` picks one of several elements with the same label (the up arrow on every row of a list); text is matched without rich text tags (a button drawn as a colored square plus a name is found by the name); and a disabled button now fails the step instead of being clicked, as a player could not click it.
- **`regex` compare field:** `hook` steps and checks can test the whole answer against a pattern, for readings like `40x34/12` where a range is part of the claim.
- **Cases can bring virtual second players:** a case's `peers` list (`name`, `dx`, `dz`, `proxy`) joins them when the case is applied, and the case's commands run after they have arrived.
- **Other mods can add a toolbox tab:** `DrakesTestLab.TestLabTabs.Register(title, group, draw)`, called by reflection, so a mod needs no reference to the lab.
- **Docs:** `ai/CHAT-PROMPT.md` now gives raw.githubusercontent.com links to the authoring guide, for assistants that can open links but not GitHub's `/blob/` pages or attachments.

## 0.4.3

- **`face` and `lookAt` can tilt the view.** New optional fields: `up` / `down` / `dy` (metres above or below the aim point), `left` / `right` (metres sideways), `pitch` (degrees, + looks up), `yawOffset` (degrees, + turns right) and, with `x`/`z`, an absolute `y` aim height. The view tilts like the mouse, third-person camera included (before, `face` only turned the player and always levelled the view). `lookAt` with a tilt holds the view a few frames instead of waiting for the crosshair to hover the target, so `{ "do": "lookAt", "target": "tree", "up": 1.5 }` aims 1.5 m up the trunk.
- A plain `face` (target, `x`/`z`, `dx`/`dz`, no tilt field) behaves exactly as before: existing tests are unchanged.
- New hook `testlab.cameraPitch` (`pitch`, `tolerance`): reads the real camera's angle, to prove a tilt. New meta test M-36; the Meta suite now requires 0.4.3.

## 0.4.2

Server control, server queries and three-way asserts. Everything here needs DrakesTestLabServer 0.1.1 with `[Control] Enabled = true` in its config.

- **New step `server`.** Player 1 sends a command to the dedicated server: `admin.add/remove/list/is`, `permit.*` (whitelist), `ban.*` (blacklist), `kick`, `players`, `config.get/set` (any BepInEx setting, with an optional `"force": true` that flips the value first so a setting set to its current value still syncs), `hook.call/list` (test hooks of mods on the server) and `server.quit`. `"who": "me"` means Player 1. Only Player 1 may control the server; Player 2 is refused.
- **New step `serverConfig`.** Sets a setting on the server and waits until Player 1 (and Player 2) report the new value, saying how long each took. A setting that never arrives fails the step with the value each client still has.
- **New step `agree`.** Reads one value from Player 1, the server and Player 2 and requires them to match (`"expect"` or `"equal": true`). Reads: `config`, a server query (`"cmd"`), or a hook.
- **`read` step** gets `config`, `count` and `owner` reads, as seen by that client.
- **Server queries:** `server.info`, `sync.info`, `znet.count/peers/peer`, `world.zdocount/time`, `zdo.count/owner/describe/value`, `rpc.count/last/reset`.
- **`setconfig` with `"asPlayer": true`** changes the value a player's client actually uses (the value the server last sent) instead of its own local value.
- **Config checks read the effective value** (what the mod really uses), not the local file value; `"local": true` reads the file value.
- Test suites `DrakesTestLab-Server`, `-ServerAsserts` and `-ConfigSync` need 0.4.2. Verified with two real clients on a dedicated server: all pass.
- Known: Jotunn "admin only" settings (for example DrakesServerTeams) are sent when a client connects or its admin status changes, not when the server later changes the value. The server still enforces them. ServerSync settings (LockSmith, Renameit) sync live.

## 0.4.1

- **Fixed: a failed check on Player 2 was reported as a pass.** A `check` step, or a `hook` step with `expect`, records a soft assertion. On Player 2 each command runs in its own context that nothing read, so a failed check there came back to Player 1 as "ok". A failed check on Player 2 now fails the command, and Player 1's step shows the reason. If you wrote tests with `"on": "player2"` on 0.4.0, run them again: checks that ran on Player 2 may have passed when they should not have.
- The `DrakesTestLab-Player2` suite now requires 0.4.1.
- Verified with two real clients on a dedicated server (a Game Pass client as Player 1 and a Steam client as Player 2): the lab's own Player 2 suite, LockSmith (a stranger is refused a private chest and gets in once it is public) and DrakesServerTeams (two real players join different teams and each reads the other's team) all pass.

## 0.4.0

Server mode and a real Player 2. The lab can now test against a dedicated server with two real players. The server half is a separate package, **DrakesTestLabServer** (server only), released on its own `server-v...` tags.

- **Server connect mode.** `[Bootstrap] Target = Server` joins the dedicated test server instead of building a local world. The server owns the world. Set the server's public `IP:port` in `[Connect] Address` and its password in `[Connect] Password`.
- **Joins through PlayFab on every platform.** The game's own join-by-IP picks Steam on a Steam client, which a crossplay (PlayFab-only) server never answers (error 5003). The lab looks the server up on PlayFab by its public IP and joins it the way the game's `-joincode` option does. A Game Pass / Xbox client only speaks PlayFab, so the server runs with crossplay on.
- **A failed connect fails cleanly.** If the server cannot be reached the lab writes a failed result (`ServerConnect/Connect`, assert "connected to the test server"), shows the reason, and closes the game (`[Connect] QuitOnFailure`, default on; off brings the main menu back). An unattended `-testlab-run` exits with code 1.
- **Player 1 and Player 2.** `[Connect] Role` is `Player1` (default, runs the test cases) or `Player2` (runs no tests, only does what Player 1 sends). The server gives each role to one client.
- **`"on": "player2"`.** Any step in a test case can be marked `"on": "player2"` to run on the real second client, through the server. A tagged object named in such a step is sent as its prefab plus Player 1's position, so Player 2 finds the same object. New `ping` step: checks Player 2 is connected and names it.
- **`zdoOwner` check:** `"expect": "other"` passes when the owner is some player who is not Player 1 (a real Player 2 has the same character name as Player 1).
- **New suite `DrakesTestLab-Player2`:** Player 2 answers a ping, runs steps on its own character, opens Player 1's chest (the chest opens and changes owner) and is refused a private chest.
- Needs the same game version and the same mods on the server and on both clients; the server refuses a client without them ("incompatible version" in the game).
- Design and test order: `docs/MULTIPLAYER.md`.

## 0.3.2

- **Fixed:** the shipped test world went missing when the mod was installed through Gale (or r2modman). Mod managers flatten every file that is not under a `plugins/` folder, so `Assets/Presets/templates/...` arrived as loose files and the mod reported "The shipped test world is missing". The package now keeps the DLL and `Assets/` under `plugins/`, which installs to the same `plugins/DrakeMods-DrakesTestLab/Assets/...` path as before.
- The release build now simulates Gale's install rules and fails if the world would not land with its folders intact.

## 0.3.1

- New screenshots of the 0.3 features in the README, the Hexium page and the wiki: a recording in progress, the recorded steps, a saved case, Player 2 in the world, the manual-check bar.
- `screenshot` step: `"clean": true` leaves the lab's Testing banner out of the picture. Meta test M-35 takes the feature pictures.

## 0.3.0

Record tests by playing them, save the game as a case, a cleaner lab window, and a second player without a second game.

- **Record tests:** F9 > Tests > Record turns what you do into test steps (crafting, building, pressing E, inventory clicks, dropping, chest moves, typing, console, menu clicks, setting changes, play-as) and saves them as a test, starting from a saved setup of the game as it was. Add checks while you play: what you look at (F7), your inventory (Shift+F7), screenshots (Ctrl+F7), pause (Alt+F7).
- **Save as case:** F9 > Cases saves the current game as a case: dials, modes, who you play as, inventory (with crafter and item data), skills, wards, the buildings around you (chests with contents, signs with text) and the mod settings you changed. New case fields `pieces` and `configs`; items gain `crafter` and `data`.
- **New toolbox layout:** tabs grouped down the side (Play, Scenario, Tests, Tools), cards instead of long pages, status chips (REC, Testing, Playing as), clearer checkboxes, a resizable window. Lab is now Rules.
- **Lab bar:** while recording, at a manual check or in step mode, a small bar at the top of the screen has the buttons and keys; the big window can stay closed. With the window open (F9) the bar moves to the bottom and its buttons can be clicked (Pause, Stop & save). Checkpoints no longer open the toolbox.
- **Window:** an Opacity slider in the header (`[Dev] UiOpacity`) to see the game through it; scrolling the window no longer zooms the camera.
- **Virtual players:** a second client in the test world without a second game. `peerJoin` connects Bjornita (test player 2, the new `[Automation] Player2`) or anyone through the game's own peer code, with a character she owns. `peerRpc` sends RPCs as her client (forged player ids and sender ids too), `peerReceived` checks what the server sent her, `zdoOwner` / `peerOwn` / `peerSet` / `peerMove` / `peerLeave` cover ownership, object data and leaving. Her client answers RPCs for objects she owns with the same mod code (proxy), so owner round trips complete. F9 > Wards > Player 2 connects her by hand.
- **Bjornita** (id 100005, female) joins the test roster: play-as, wards, cases and the Wards tab.
- `-Suites` / `-testlab-run` also take single tests: `"Suite/TestPrefix"` (start of the test name or file name), for quick checks.
- New steps and options: `take`, `teleport` `yaw`, `interact` `asPlayer`. Settings a test's setup changes now last only for that test. Cases move you to a near spot instantly and wait for a far teleport to land.

## 0.2.2

- `click` also works on UI Toolkit elements that are neither buttons nor toggles (DrakeModsLibs switches, cards): it sends a real click to the matching text.

## 0.2.1

- **Meta suite:** `DrakesTestLab-Meta` ships with the mod: about 40 tests that exercise every step and check against plain Valheim, readable as worked examples.
- **Negative tests:** `expectFailure` on a test (true, or the text the failure must contain) passes only when the test fails. Used to prove checks catch problems.
- **New:** `store` step (put a stack into a chest), `crafter` on `hasItem`, `submit` on `type` (confirms the game's text prompt), `station` on `craft` (real-cost craft at a placed station), `exact` on `uiVisible`, `type` `"field": "*"` for the game's own prompt, `testlab.keyHeld` hook, `launchConfig` in suites (settings read only at game start, applied by the run script).
- **Boot:** the shipped test world is checked after it is copied, found even when a mod manager nests the package one folder deeper, and copied again once if it went missing. The "world not found" warning is no longer logged every frame (every few seconds, with what the folders contain). An on-screen line says what is happening (loading the test world; baking a new template takes minutes; an old .fwl/.db template rebuilds on first load), and if the world cannot be loaded the main menu comes back with the reason instead of an empty screen.
- **Fixed:** a test that ran past its `timeout` during its last step was reported as passed. `lookAt` stood at your old height (below a raised floor, "too far" to use the piece) and measured from the piece's middle instead of its position; it now stands on the floor there, waits for a steady hover, and walks round to another side when a wall is in the way. `crosshair` also reads UI Toolkit hover panels (DrakeModsLibs' world hover). Windows are matched topmost first.

## 0.2.0

**Automated tests.** Suites of JSON tests that set up the world, act like a player, check the result and write a report, run from F9 > Tests, step by step, or unattended from the command line.

- **Suites:** one folder per mod (`config/DrakesTestLab/suites/<Suite>/`) with required mods, a config baseline, shared setup and one file per test. Ships a self-test suite, a commented `_TEMPLATE` and a function library (`_lib/valheim.json`).
- **Acting like a player:** `craft` (the game's crafting code, real owner; `by` crafts as someone else), `place` (builds with the hammer: build menu, materials unless free, you as creator), `give`, `drop`, `interact`, `itemClick` (inventory clicks with Shift/Ctrl held), `holdKey` / `pressKey` (keys the game and mods read as real), `lookAt` (aims the crosshair), `click` / `toggle` / `type` (Unity UI and UI Toolkit windows, fields found by their title), `playAs` (Alice, Bob, any name), `setLanguage`, `relog` (log out and load the same world back: persistence), plus teleport, face, wait/until, spawn, console, case, invoke, setConfig (this test only), screenshot, checkpoint.
- **Checks:** items and custom data, owner, objects, chests, saved values, windows, UI text, enabled buttons, hover and crosshair text, on-screen messages (including Libs message cards), unlock pop-ups, log lines, no errors per mod, config, skills, stats, ward access, test hooks. Checks can also sit between steps (`check` step, `expect` on hook steps).
- **Test hooks:** mods expose functions to tests with their own `[TestHook("name")]` attribute (found by name, no dependency) or `DrakesTestLab.TestHooks.Register`.
- **Reuse:** step blocks and functions with parameters and their own asserts (`{ "do": "craftAndCheck", "prefab": "Hammer" }` or `"craftAndCheck(\"Hammer\")"`), `include` for shared baselines and libraries, case files.
- **Results:** `results/latest.html` (every test, check, step log and screenshot), `latest.json` / `latest.md`, saved after every test. Screenshots Off / Failures / Always (proof); older runs cleaned up (`KeepRuns`). A requested suite that is missing fails instead of passing silently.
- **Tests tab:** run all / suite / test, re-run failed, stop, step mode, delay, screenshot mode, details per test, test hooks found, UI picker (hover a button, copy its name).
- **Unattended:** `[Automation] RunOnLaunch`, or command-line `-testlab-run <suites>` with `-testlab-quit` / `-testlab-stay` / `-testlab-attended` (manual suites) / `-testlab-delay` / `-testlab-screenshots`; exits 0 (passed) or 1. The repository's `tools/Run-TestLabSuites.ps1` launches a run through Steam and reads the results (not part of the mod).
- **Quiet switches** (F9 > Lab > Noise, `[Rules]`, per test case): hide unlock pop-ups and raven tutorials (still recorded for checks), turn auto-discovery off.
- **AI assistants:** the repository's `ai/` folder has an authoring guide, a Claude Code skill, a Cursor rule and a chat prompt for writing suites and test hooks.
- Config reload no longer warns about mods that never wrote a config file.

Known: saving results when the game is closed in the middle of a run is in place but not yet seen working.

## 0.1.1

- Removed the "hard reset" that relaunched valheim.exe (it started another process and could come back without your mods). Reset now always returns to the main menu inside the running game and loads a fresh world.
- Removed the `ValheimExePath`, `SaveBeforeRestart` and `ReloadInProcess` config options that went with it.
- The Cases and Mods tabs copy folder and log paths to the clipboard instead of opening them. The mod no longer starts any program.

## 0.1.0

First release.

- Fast boot into a throw-away test world and a brand-new clean character, recreated on every launch (`EphemeralFresh`; `EphemeralReuse` and `Persistent` also available)
- Pre-generated Valheim 1.0 world template, so there is no world generation wait; re-bake it from the Session tab
- Test arena: levels and clears the spawn area (standing stones kept), builds a roofed house with every crafting station, and puts the cauldron, mead ketill and cooking spit over lit fire pits
- Toolbox (F9): World, Player, Lab, Cases, Wards, Spawn, Inspect, Mods, Log and Session tabs; F10 info overlay
- Super stations, recipe cost multiplier, carry weight, vitals, speed and jump, fall damage (auto-safe), vanilla no-build zones (vanilla / off / scaled), discovery by biome, boss progression, fire fuel
- Crafting helper beside the crafting window and build menu (station level, cost, give materials)
- Share the test world with friends: `[Server]` config and Session tab (open to friends, public listing, crossplay, password), applied automatically because the game logs straight in
- No Jotunn or other library dependency; guests joining a shared test world do not need the mod
- In-process reset (back to the menu inside the running game) so mods stay loaded; test cases no longer rebuild the house on top of itself
- Test cases can reset the test state first (default on), so they never stack
- Ward test bench with fake owners, on/off, permitted players and ready-made scenarios
- JSON test cases, applied from the Cases tab or automatically on load; eight ship with the mod (ward-amy-owner, play-as-amy, builder-sandbox, bronze-age-start, boss-progress-all, vanilla-baseline, smithing-test, combat-dummies)
- Fixed for Valheim 1.0: save paths, world folder format, profile loading, console command binding, enum/stub mismatches
