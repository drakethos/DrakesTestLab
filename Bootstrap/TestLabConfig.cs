using BepInEx.Configuration;

namespace DrakesTestLab.Bootstrap;

internal enum ArenaMode
{
    Spawn,
    FindFlat
}

internal enum Player2Mode
{
    /// <summary>A real second client when there is one, else the virtual player where she can do the steps.</summary>
    Auto,
    /// <summary>Only a real second client; without one the tests that need it are skipped.</summary>
    Real,
    /// <summary>One real player: never wait for a second client.</summary>
    Virtual
}

internal enum BootTarget
{
    /// <summary>The classic lab: a throw-away local world and character.</summary>
    LocalWorld,

    /// <summary>Server connect mode: join the dedicated server (DrakesTestLabServer) instead of making a local world.</summary>
    Server
}

internal sealed class TestLabConfig
{
    public static TestLabConfig Instance { get; private set; } = null!;

    public ConfigEntry<BootTarget> Target { get; private set; } = null!;
    public ConfigEntry<string> ConnectAddress { get; private set; } = null!;
    public ConfigEntry<string> ConnectPassword { get; private set; } = null!;
    public ConfigEntry<float> ConnectTimeout { get; private set; } = null!;
    public ConfigEntry<string> ConnectCharacter { get; private set; } = null!;
    public ConfigEntry<string> ConnectRole { get; private set; } = null!;
    public ConfigEntry<Player2Mode> ConnectPlayer2 { get; private set; } = null!;
    public ConfigEntry<bool> ConnectForceDirectJoin { get; private set; } = null!;
    public ConfigEntry<bool> ConnectQuitOnFailure { get; private set; } = null!;
    public ConfigEntry<float> ConnectQuitDelay { get; private set; } = null!;

    public ConfigEntry<bool> BootstrapEnabled { get; private set; } = null!;
    public ConfigEntry<bool> SkipIntro { get; private set; } = null!;
    public ConfigEntry<bool> SpawnFallback { get; private set; } = null!;
    public ConfigEntry<bool> FailOpenToMenu { get; private set; } = null!;

    public ConfigEntry<SaveModeKind> SaveMode { get; private set; } = null!;
    public ConfigEntry<string> EphemeralWorldName { get; private set; } = null!;
    public ConfigEntry<string> EphemeralCharacterName { get; private set; } = null!;
    public ConfigEntry<string> RunOnLaunch { get; private set; } = null!;
    public ConfigEntry<bool> QuitWhenDone { get; private set; } = null!;
    public ConfigEntry<int> LogMaxLines { get; private set; } = null!;
    public ConfigEntry<int> LogUiLines { get; private set; } = null!;
    public ConfigEntry<int> RepeatCount { get; private set; } = null!;
    public ConfigEntry<bool> RepeatStopOnFailure { get; private set; } = null!;
    public ConfigEntry<bool> HotMode { get; private set; } = null!;
    public ConfigEntry<bool> CombatSkipDeath { get; private set; } = null!;
    public ConfigEntry<float> CombatArenaRadius { get; private set; } = null!;
    public ConfigEntry<float> CombatMaxFightSeconds { get; private set; } = null!;
    public ConfigEntry<float> CombatTimeScale { get; private set; } = null!;
    public ConfigEntry<string> CombatTierSkills { get; private set; } = null!;
    public ConfigEntry<bool> CombatAutoRuns { get; private set; } = null!;
    public ConfigEntry<float> CombatSkillPerQuality { get; private set; } = null!;
    public ConfigEntry<bool> CombatLean { get; private set; } = null!;
    public ConfigEntry<float> CombatMaxRunMinutes { get; private set; } = null!;
    public ConfigEntry<float> StepDelay { get; private set; } = null!;
    public ConfigEntry<bool> CountObjects { get; private set; } = null!;
    public ConfigEntry<string> Screenshots { get; private set; } = null!;
    public ConfigEntry<int> KeepRuns { get; private set; } = null!;
    public ConfigEntry<string> Player2 { get; private set; } = null!;
    public ConfigEntry<float> TestTimeout { get; private set; } = null!;
    public ConfigEntry<string> PickerKey { get; private set; } = null!;
    public ConfigEntry<string> NextStepKey { get; private set; } = null!;
    public ConfigEntry<string> StopTestsKey { get; private set; } = null!;
    public ConfigEntry<string> RecorderCheckKey { get; private set; } = null!;
    public ConfigEntry<string> RecorderInventoryKey { get; private set; } = null!;
    public ConfigEntry<string> RecorderScreenshotKey { get; private set; } = null!;
    public ConfigEntry<string> RecorderPauseKey { get; private set; } = null!;
    public ConfigEntry<string> ManualPassKey { get; private set; } = null!;
    public ConfigEntry<string> ManualFailKey { get; private set; } = null!;
    public ConfigEntry<bool> OpenToFriends { get; private set; } = null!;
    public ConfigEntry<bool> PublicListing { get; private set; } = null!;
    public ConfigEntry<bool> Crossplay { get; private set; } = null!;
    public ConfigEntry<string> ServerPassword { get; private set; } = null!;
    public ConfigEntry<NoBuildMode> NoBuildZones { get; private set; } = null!;
    public ConfigEntry<float> NoBuildScale { get; private set; } = null!;
    public ConfigEntry<float> NoBuildRadius { get; private set; } = null!;
    public ConfigEntry<float> FallDamage { get; private set; } = null!;
    public ConfigEntry<bool> HideUnlockPopups { get; private set; } = null!;
    public ConfigEntry<bool> HideTutorials { get; private set; } = null!;
    public ConfigEntry<bool> AutoDiscovery { get; private set; } = null!;
    public ConfigEntry<bool> FallAutoSafe { get; private set; } = null!;
    public ConfigEntry<ArenaMode> ArenaPlacement { get; private set; } = null!;
    public ConfigEntry<float> ArenaRadius { get; private set; } = null!;
    public ConfigEntry<float> ClearRadius { get; private set; } = null!;
    public ConfigEntry<string> HideClutter { get; private set; } = null!;
    public ConfigEntry<QuietZoneMode> QuietZone { get; private set; } = null!;
    public ConfigEntry<float> QuietZoneRadius { get; private set; } = null!;
    public ConfigEntry<float> KeepRadius { get; private set; } = null!;
    public ConfigEntry<bool> ClearRocks { get; private set; } = null!;
    public ConfigEntry<bool> LabCoat { get; private set; } = null!;
    public ConfigEntry<bool> LabCoatOnSpawn { get; private set; } = null!;
    public ConfigEntry<bool> LabGear { get; private set; } = null!;
    public ConfigEntry<bool> LabGearOnSpawn { get; private set; } = null!;
    public ConfigEntry<float> GlassesRange { get; private set; } = null!;
    public ConfigEntry<bool> BuildHouse { get; private set; } = null!;
    public ConfigEntry<float> HouseOffsetX { get; private set; } = null!;
    public ConfigEntry<float> HouseOffsetZ { get; private set; } = null!;
    public ConfigEntry<string> CaseOnLoad { get; private set; } = null!;
    public ConfigEntry<bool> CaseResetFirst { get; private set; } = null!;
    public ConfigEntry<bool> AutoBuildArena { get; private set; } = null!;
    public ConfigEntry<bool> LiftTerrainLimit { get; private set; } = null!;
    public ConfigEntry<bool> KeepWorld { get; private set; } = null!;
    public ConfigEntry<bool> KeepCharacter { get; private set; } = null!;
    public ConfigEntry<bool> FreshCharacter { get; private set; } = null!;
    public ConfigEntry<string> CharacterDisplayName { get; private set; } = null!;
    public ConfigEntry<string> OverlayKey { get; private set; } = null!;
    public ConfigEntry<bool> ShowOverlay { get; private set; } = null!;
    public ConfigEntry<float> UiScale { get; private set; } = null!;
    public ConfigEntry<bool> LabWindowsUseGamePointer { get; private set; } = null!;
    public ConfigEntry<float> UiOpacity { get; private set; } = null!;
    public ConfigEntry<string> TemplateWorldFile { get; private set; } = null!;
    public ConfigEntry<string> TemplateCharacterFile { get; private set; } = null!;
    public ConfigEntry<string> PersistentWorldName { get; private set; } = null!;
    public ConfigEntry<string> PersistentCharacterName { get; private set; } = null!;

    public ConfigEntry<bool> HotReloadEnabled { get; private set; } = null!;
    public ConfigEntry<int> HotReloadDebounceMs { get; private set; } = null!;
    public ConfigEntry<string> MenuKey { get; private set; } = null!;
    public ConfigEntry<bool> PanelWritesConfig { get; private set; } = null!;
    public ConfigEntry<string> PhotoHideKey { get; private set; } = null!;
    public ConfigEntry<string> PhotoShotKey { get; private set; } = null!;

    public ConfigEntry<bool> HijackLogout { get; private set; } = null!;
    public ConfigEntry<bool> LogoutMeansReset { get; private set; } = null!;
    public ConfigEntry<bool> ShowMenuOnLogout { get; private set; } = null!;

    public ConfigEntry<bool> AutoEnableDevCommands { get; private set; } = null!;
    public ConfigEntry<bool> AutoEnableDebugMode { get; private set; } = null!;
    public ConfigEntry<bool> CreaturesHostile { get; private set; } = null!;
    public ConfigEntry<bool> ApplyControlsOnWorldReady { get; private set; } = null!;

    public ConfigEntry<float> StartTimeOfDay { get; private set; } = null!;
    public ConfigEntry<bool> OverrideSpawnPosition { get; private set; } = null!;
    public ConfigEntry<float> SpawnX { get; private set; } = null!;
    public ConfigEntry<float> SpawnY { get; private set; } = null!;
    public ConfigEntry<float> SpawnZ { get; private set; } = null!;

    public ConfigEntry<bool> GodMode { get; private set; } = null!;
    public ConfigEntry<string> SkillLevels { get; private set; } = null!;
    public ConfigEntry<string> StartingItems { get; private set; } = null!;

    private SaveModeKind _lastSaveMode;
    private bool _lastBootstrapEnabled;

    public static void Bind(ConfigFile config)
    {
        Instance = new TestLabConfig();
        var c = Instance;

        c.BootstrapEnabled = config.Bind("Bootstrap", "Enabled", true, "Auto-skip menu and load test world/character.");
        c.Target = config.Bind("Bootstrap", "Target", BootTarget.LocalWorld,
            "LocalWorld = the classic throw-away local test world. Server = server connect mode: join the dedicated test server (see the [Connect] section) and run tests against it. If the server cannot be reached the run fails with a failed assert.");
        c.ConnectAddress = config.Bind("Connect", "Address", "127.0.0.1:2456",
            "Server connect mode: the server's address as host:port. A server on the crossplay (PlayFab) backend is found through its public IP, which the server prints at start (\"serverIP used to register the server\").");
        c.ConnectPassword = config.Bind("Connect", "Password", "", "Server connect mode: the server's password (empty = none).");
        c.ConnectTimeout = config.Bind("Connect", "TimeoutSeconds", 90f, "Server connect mode: seconds to wait for the connection and the spawn before the connect check fails.");
        c.ConnectCharacter = config.Bind("Connect", "Character", PresetDeployer.DefaultEphemeralCharacterName,
            "Server connect mode: the fresh character file used on the server (recreated on every launch so each run starts with a clean character).");
        c.ConnectRole = config.Bind("Connect", "Role", "Player1",
            "Server connect mode: Player1 runs the test cases (and sends steps marked \"on\": \"player2\" to the second client); Player2 runs no tests and only does what Player 1 sends. The server gives each role to one client.");
        c.ConnectPlayer2 = config.Bind("Connect", "Player2", Player2Mode.Auto,
            "Server connect mode, who is Player 2. Auto = a real second client when one is connected, otherwise the virtual player ([Automation] Player2, Bjornita) for everything she can do, so one real player is enough. Real = only a real second client. Virtual = never wait for one. Needs DrakesTestLabServer with virtual players ([Control] VirtualPlayers) for her.");
        c.ConnectForceDirectJoin = config.Bind("Connect", "ForceDirectJoin", false,
            "Server connect mode: skip the PlayFab lookup and join Address directly, the way the game's own Join IP screen does. PlayFab only finds a server that registered itself there (crossplay on); a Steam-only / LAN / non-crossplay server never will, so the normal PlayFab-first join fails with \"EndPointNotOnInternet\" even though the server is reachable. Turn this on for that case.");
        c.ConnectQuitOnFailure = config.Bind("Connect", "QuitOnFailure", true,
            "Server connect mode: when the server cannot be reached, write the failed result and close the game. False = bring the main menu back and stay there (you can quit from it).");
        c.ConnectQuitDelay = config.Bind("Connect", "QuitDelaySeconds", 10f,
            "Server connect mode: seconds the failure notice stays up before the game closes (an unattended -testlab-run closes after 1 second).");
        c.SkipIntro = config.Bind("Bootstrap", "SkipIntro", true, "Try to skip intro logos when bootstrapping.");
        c.SpawnFallback = config.Bind("Bootstrap", "SpawnFallback", true, "When the test world has no start temple the game can find, spawn the fresh test character at the world centre instead of waiting on the loading screen forever.");
        c.FailOpenToMenu = config.Bind("Bootstrap", "FailOpenToMenu", true, "If fast boot fails, leave the main menu available.");

        c.SaveMode = config.Bind("Save", "Mode", SaveModeKind.EphemeralFresh,
            "EphemeralFresh = new world + character every launch. EphemeralReuse = copy templates once, then keep them. Persistent = separate persistent world/character names.");
        c.EphemeralWorldName = config.Bind("Save", "EphemeralWorldName", PresetDeployer.DefaultEphemeralWorldName,
            "World file basename copied into worlds_local for ephemeral modes (e.g. NACHO_WORLD). Empty = TestLab.");
        c.EphemeralCharacterName = config.Bind("Save", "EphemeralCharacterName", PresetDeployer.DefaultEphemeralCharacterName,
            "Character file basename copied into characters_local for ephemeral modes (e.g. NACHO_TEST_BOI). Empty = TestBjorn.");
        c.RunOnLaunch = config.Bind("Automation", "RunOnLaunch", "",
            "Run automated test suites by themselves once the world is ready: empty = off, all = every suite, or suite folder names separated by commas.");
        c.QuitWhenDone = config.Bind("Automation", "QuitWhenDone", true,
            "After a RunOnLaunch run, quit the game with exit code 0 (all passed) or 1 (something failed). Results are in config/DrakesTestLab/results.");
        c.CombatArenaRadius = config.Bind("Combat", "ArenaRadius", 26f,
            new ConfigDescription("Combat Lab: radius in metres of the flat, cleared fighting ground and its ring of unbreakable stakes (20 to 30).", new AcceptableValueRange<float>(20f, 30f)));
        c.CombatLean = config.Bind("Combat", "Lean", false,
            "Combat Lab: draw nothing while fights run (cameras off, vsync and frame cap off, no shadows) so a small GPU spends its time on the simulation. Put back after each fight. A scenario's own \"lean\" overrides it.");
        c.CombatTimeScale = config.Bind("Combat", "TimeScale", 1f,
            new ConfigDescription("Combat Lab: speed of the game clock during fights (1 = normal, up to 4). Damage rolls, AI and the bot all run on game time, so a faster clock shortens the wait, not the fight. A scenario's own \"timeScale\" overrides it.", new AcceptableValueRange<float>(1f, 4f)));
        c.CombatAutoRuns = config.Bind("Combat", "AutoRuns", true,
            "Combat Lab: stop a scenario early once its numbers are settled: at least 3 runs; the outcome is unanimous over 5 runs or the win rate's 95% range is under 30 points; " +
            "and the mean fight time and damage taken are known to within 10% (95%). The scenario's \"runs\" is then the cap. Off = always run the full count.");
        c.CombatTierSkills = config.Bind("Combat", "TierSkills",
            "meadows=1, bronze=15, blackforest=15, iron=25, swamp=25, silver=35, mountain=35, blackmetal=45, plains=45, mistlands=55, ashlands=65, deepnorth=75",
            "Combat Lab: starting level of every skill (weapons, Blocking, Jump, Run...) for a loadout that names no skills, by the loadout's tier: a player who has reached that biome. " +
            "The equipped weapon's skill and Blocking then move by [Combat] SkillPerQuality per weapon level above or below 2.");
        c.CombatSkillPerQuality = config.Bind("Combat", "SkillPerQuality", 5f,
            new ConfigDescription("Combat Lab: weapon skill and Blocking points per weapon level above or below 2 (bronze, 15 base: level 1 = 10, 2 = 15, 3 = 20, 4 = 25).", new AcceptableValueRange<float>(0f, 30f)));
        c.CombatMaxFightSeconds = config.Bind("Combat", "MaxFightSeconds", 300f,
            "Combat Lab: hard cap in real seconds for one fight, whatever the scenario's own timeout says. A fight that hits it is recorded as a timeout.");
        c.CombatMaxRunMinutes = config.Bind("Combat", "MaxRunMinutes", 240f,
            "Combat Lab: hard cap in real minutes for a whole combat run. When it is reached the run stops, the report so far is written and the game closes (0 = no cap).");
        c.CombatSkipDeath = config.Bind("Combat", "SkipDeathReload", true,
            "Combat Lab: when the player's side \"dies\" in a fight, record the death and carry on at once (the player is healed and put back) " +
            "instead of playing the real death: no death screen, tombstone or respawn wait. Turn off to test real deaths and respawns.");
        c.LogMaxLines = config.Bind("Logging", "MaxLines", 1500,
            new ConfigDescription("How many log lines the lab keeps (the Log tab, the noErrors / log checks and Export log read them). The newest lines win. " +
                "1500 is the old fixed size; raise it (up to 500000) when a debug run of many mods writes tens of thousands of lines. About 0.5 KB of memory per line.",
                new AcceptableValueRange<int>(100, 500000)));
        c.LogUiLines = config.Bind("Logging", "UiLines", 600,
            new ConfigDescription("How many of the newest kept lines the Log tab draws at most. Separate from MaxLines so a big buffer does not slow the window down; Export log still writes everything kept.",
                new AcceptableValueRange<int>(50, 3000)));
        c.RepeatCount = config.Bind("Automation", "RepeatCount", 1,
            new ConfigDescription("Run every test run (a test, a suite, all) this many times in the same game, to hunt flaky tests and leaks. 1 = once, as before. " +
                "The -testlab-repeat N command line, or the Repeat field on the Tests tab, overrides it for one run. Reports say 'iteration x/N' and add a pass/fail summary over all iterations.",
                new AcceptableValueRange<int>(1, 1000)));
        c.RepeatStopOnFailure = config.Bind("Automation", "RepeatStopOnFailure", false,
            "With RepeatCount above 1: stop the whole repeat run at the first failed test instead of going on (the report keeps everything done so far).");
        c.HotMode = config.Bind("Automation", "HotMode", false,
            "Keep the game open after a RunOnLaunch run and take requests from config/DrakesTestLab/requests (run.txt = rerun 'failed' or a suite list, reset.txt = fresh world, quit.txt = close). " +
            "For test scripts that keep one game warm between runs. Off by default; the -testlab-hot command line also turns it on. Reads files only; needs no other plugin.");
        c.CountObjects = config.Bind("Automation", "CountObjects", false, "Count every Unity object before and after each test, to report which types grew (leak hunting). Costs about a second per test, so it is off by default; turn on to hunt a leak. Early tests also see the world still streaming in.");
        c.StepDelay = config.Bind("Automation", "StepDelay", 0.25f, "Pause in seconds between test steps (0 = as fast as possible; raise it to watch).");
        c.Screenshots = config.Bind("Automation", "Screenshots", "Failures",
            new ConfigDescription("Screenshots saved with the results: Off, Failures (a test that failed), or Always (proof of every test's end state).",
                new AcceptableValueList<string>("Off", "Failures", "Always")));
        c.KeepRuns = config.Bind("Automation", "KeepRuns", 5,
            "How many runs' screenshot folders (results/run-<date>) to keep; older ones are deleted when a run starts. 0 = keep all.");
        c.Player2 = config.Bind("Automation", "Player2", "Bjornita",
            "Test player 2: the virtual player a peerJoin step without a name connects, and the one the Wards tab connects. A known test player (Bjornita, Alice, Amy, Bob, Carol) or any name.");
        c.TestTimeout = config.Bind("Automation", "TestTimeout", 120f, "Seconds a single test may take before it fails (a test can set its own \"timeout\").");
        c.PickerKey = config.Bind("Automation", "PickerKey", "F8", "With the UI picker on, this key copies the name of the game button or window under the mouse.");
        c.NextStepKey = config.Bind("Automation", "NextStepKey", "F7", "In step mode, run the next test step.");
        c.StopTestsKey = config.Bind("Automation", "StopTestsKey", "F6", "Stop the running tests.");
        c.RecorderCheckKey = config.Bind("Automation", "RecorderCheckKey", "F7", "While recording a test: add checks for what the crosshair is on (hover text, who built it, what a chest holds). Keys can have modifiers: Shift+F7, Ctrl+F7, Alt+F7.");
        c.RecorderInventoryKey = config.Bind("Automation", "RecorderInventoryKey", "Shift+F7", "While recording: add checks for everything you carry.");
        c.RecorderScreenshotKey = config.Bind("Automation", "RecorderScreenshotKey", "Ctrl+F7", "While recording: add a screenshot step.");
        c.RecorderPauseKey = config.Bind("Automation", "RecorderPauseKey", "Alt+F7", "While recording: pause / resume (nothing is recorded while paused).");
        c.ManualPassKey = config.Bind("Automation", "ManualPassKey", "F7", "At a manual check (checkpoint): it passed.");
        c.ManualFailKey = config.Bind("Automation", "ManualFailKey", "Shift+F7", "At a manual check (checkpoint): it failed.");
        c.OpenToFriends = config.Bind("Server", "OpenToFriends", false,
            "Share the test world: friends can join through Steam (Friends list > Join game) while you play. Off = single player. Applied when the world starts (use Reset to apply). The server terms must have been accepted once in the normal Start Game screen.");
        c.PublicListing = config.Bind("Server", "PublicListing", false,
            "List the world in the community server browser. Needs a password of 5+ characters (a default is used if ServerPassword is shorter).");
        c.Crossplay = config.Bind("Server", "Crossplay", false,
            "Allow crossplay (PlayFab) joiners. Needs a PlayFab login and uses join codes instead of the Steam friends list.");
        c.ServerPassword = config.Bind("Server", "ServerPassword", "",
            "Password guests must enter. Empty = none (fine for friends-only). Must be 5+ characters if PublicListing is on.");
        c.NoBuildZones = config.Bind("Rules", "NoBuildZones", NoBuildMode.Off,
            "Vanilla = keep the game's no-build zones around the spawn temple/altars. Off = build anywhere. Scaled = use NoBuildScale / NoBuildRadius.");
        c.NoBuildScale = config.Bind("Rules", "NoBuildScale", 1f, "Scaled mode: multiplier for every no-build zone radius (0.5 half, 2 double).");
        c.NoBuildRadius = config.Bind("Rules", "NoBuildRadius", 0f, "Scaled mode: if above 0, every no-build zone uses exactly this radius (metres).");
        c.HideUnlockPopups = config.Bind("Rules", "HideUnlockPopups", true,
            "Hide the 'New crafting recipe / item / station' pop-ups (noise when the test house is built). Tests can still check them with unlockShown.");
        c.HideTutorials = config.Bind("Rules", "HideTutorials", true, "Hide the raven (Hugin) tutorial pop-ups. Tests can still check them with the message check.");
        c.AutoDiscovery = config.Bind("Rules", "AutoDiscovery", true,
            "Off = picking items up no longer teaches materials and recipes; only the toolbox and test cases discover things.");
        c.FallDamage = config.Bind("Rules", "FallDamageMultiplier", 1f, "1 = vanilla fall damage, 0 = none.");
        c.FallAutoSafe = config.Bind("Rules", "FallAutoSafe", true, "With a raised jump multiplier, falls up to the height you can jump do no damage.");
        c.ArenaPlacement = config.Bind("Arena", "Placement", ArenaMode.Spawn,
            "Spawn = level and clear the area around where you spawn (standing stones kept). FindFlat = search for naturally flat meadow and teleport there.");
        c.QuietZone = config.Bind("Arena", "QuietZone", QuietZoneMode.Tests,
            "No-fly zone against flaky tests. Inside it nothing wild spawns, wild creatures that are there or wander in are removed, and the game's random events (raids) do not start. Creatures a test or a mod makes itself are never removed. Tests = while the lab runs tests (default), Always = also when you play by hand, Off = never.");
        c.QuietZoneRadius = config.Bind("Arena", "QuietZoneRadius", 80f,
            "Radius of the quiet zone in metres, around the arena and around you. Wider than the arena so creatures cannot aggro from just outside it.");
        c.ClearRadius = config.Bind("Arena", "ClearRadius", 70f,
            "Radius in metres around the arena that is cleared of trees, stumps, logs, bushes, plants and rocks (at start-up and again once the world has loaded). Wider than the levelled arena, so a test never finds a stray tree or stump in reach. Tests add the trees they need themselves. 0 = only the arena Radius.");
        c.HideClutter = config.Bind("Arena", "HideClutter", "shrub,ormbunke,groundcover,rock,flowers,brush,vass",
            "Ground clutter hidden while the lab runs tests: small bushes, ferns, saplings-like plants, pebbles. Clutter is drawn in bulk with no object per plant, so ClearRadius and clearArea cannot remove it. Comma-separated words matched against the clutter's name and prefab (meadows shrubs = shrub, ferns = ormbunke). Grass stays unless you add grass. Empty = hide nothing.");
        c.ArenaRadius = config.Bind("Arena", "Radius", 40f, "Radius of the levelled, cleared test area in metres.");
        c.KeepRadius = config.Bind("Arena", "KeepRadius", 20f,
            "Spawn mode: nothing within this many metres of the spawn point is removed (keeps the spawn standing stones).");
        c.ClearRocks = config.Bind("Arena", "ClearRocks", true, "Also remove boulders and mineable rocks from the test area (outside KeepRadius).");
        c.LabCoat = config.Bind("Experimental", "LabCoat", true,
            "Adds the Drake_LabCoat chest item (a white lab coat built from the vanilla tunic). On by default; set to false to exclude it entirely. Takes effect on the next game start.");
        c.LabCoatOnSpawn = config.Bind("Experimental", "GiveOnSpawn", true,
            "Put the lab coat in the inventory when the test character spawns (needs [Experimental] LabCoat on). On by default; set to false to leave it out of the starting kit without disabling the item.");
        c.LabGear = config.Bind("Gear", "LabGear", true,
            "Adds the lab gear items: Drake_Clipboard (a tool that edits what you look at: left click copies its values, shift + left click pastes them, right click opens the editor) and Drake_LabGlasses (worn on the face, utility slot: a hands-free readout of anything you look at). Both are free to craft by hand; the Player tab and 'testlab.gear' hand them out. On by default; set to false to exclude them entirely. Takes effect on the next game start.");
        c.LabGearOnSpawn = config.Bind("Gear", "GiveOnSpawn", true,
            "Put the clipboard and the glasses in the inventory when the test character spawns. On by default; set to false to leave them out of the starting kit without disabling the items.");
        c.GlassesRange = config.Bind("Gear", "GlassesRange", 60f, new ConfigDescription("How far the glasses read (metres). The clipboard alone reads to 12 m.", new AcceptableValueRange<float>(5f, 300f)));
        c.BuildHouse = config.Bind("Arena", "BuildHouse", true, "Build the test house with all crafting stations in the arena.");
        c.HouseOffsetX = config.Bind("Arena", "HouseOffsetX", 0f, "Spawn mode: east/west offset of the test house from the spawn point.");
        c.HouseOffsetZ = config.Bind("Arena", "HouseOffsetZ", 26f, "Spawn mode: north/south offset of the test house from the spawn point.");
        c.CaseResetFirst = config.Bind("Case", "ResetFirst", true,
            "Reset the test state (rules, modes, inventory, skills, discovery, boss keys, wards, identity, time) before applying a test case, so cases never stack on each other.");
        c.CaseOnLoad = config.Bind("Case", "OnLoad", "",
            "Name (no .json) of a test case in config/DrakesTestLab/cases to apply on every world load.");
        c.LiftTerrainLimit = config.Bind("World", "LiftTerrainLimit", true,
            "On = terrain edits may move the ground far more than vanilla's +-8 m from the generated height. Needed by template worlds baked with big edits (KydlFlat's flat disk and cliffs); off = vanilla limit.");
        c.AutoBuildArena = config.Bind("Arena", "AutoBuild", true,
            "On load (when no OnLoad case is set): build the test arena and house the way Placement says (levelled spawn area, or a flat-ground search).");
        c.KeepWorld = config.Bind("Save", "KeepWorld", false,
            "On = do not reset the test world between launches (or on Reset): whatever you built stays. Off = a fresh world every launch.");
        c.KeepCharacter = config.Bind("Save", "KeepCharacter", false,
            "On = do not reset the test character between launches: inventory, skills and position stay. Off = a fresh character every launch.");
        c.FreshCharacter = config.Bind("Save", "FreshCharacter", true,
            "Create a brand-new clean character on every reset instead of copying the template .fch (which carries gear/skills).");
        c.CharacterDisplayName = config.Bind("Save", "CharacterDisplayName", "Bjorn",
            "In-game name of the freshly created test character.");
        c.OverlayKey = config.Bind("Dev", "OverlayKey", "F10", "Key to toggle the compact info overlay (Unity KeyCode name).");
        c.ShowOverlay = config.Bind("Dev", "ShowOverlay", false, "Show the compact info overlay (FPS, position, biome, time).");
        c.UiScale = config.Bind("Dev", "UiScale", 1f, new ConfigDescription("Toolbox UI scale.", new AcceptableValueRange<float>(0.6f, 2.5f)));
        c.LabWindowsUseGamePointer = config.Bind("Dev", "LabWindowsUseGamePointer", true,
            "The lab windows (F9, lab bar, clipboard) take the mouse from the game's own pointer, so clicks land right on Linux when the game renders below the screen's resolution in borderless fullscreen. Turn off only to compare.");
        c.UiOpacity = config.Bind("Dev", "UiOpacity", 1f, new ConfigDescription("How solid the lab window's panels are (lower = see the game through it). Text stays readable. Also a slider in the window header.", new AcceptableValueRange<float>(0.3f, 1f)));
        c.TemplateWorldFile = config.Bind("Save", "TemplateWorldFile", PresetDeployer.DefaultTemplateWorldFile,
            "Template world name in Assets/Presets/templates/: a Valheim 1.0 world folder (preferred) or a legacy .fwl/.db pair. Empty = TestLab.");
        c.TemplateCharacterFile = config.Bind("Save", "TemplateCharacterFile", PresetDeployer.DefaultTemplateCharacterFile,
            "Template character basename in Assets/Presets/templates/ (.fch). Empty = MasterBjorn. Falls back if missing.");
        c.PersistentWorldName = config.Bind("Save", "PersistentWorldName", "TestWorldPersistent",
            "World file basename copied from TemplateWorldFile for Persistent mode. Empty = TestWorldPersistent.");
        c.PersistentCharacterName = config.Bind("Save", "PersistentCharacterName", "BjornPersistent",
            "Character file basename copied from TemplateCharacterFile for Persistent mode. Empty = BjornPersistent.");

        c.HotReloadEnabled = config.Bind("Dev", "HotReloadEnabled", true, "Watch cfg file and reload on save.");
        c.HotReloadDebounceMs = config.Bind("Dev", "HotReloadDebounceMs", 500, "Debounce ms for cfg file watcher.");
        c.MenuKey = config.Bind("Dev", "MenuKey", "F9", "Key to open test control panel (Unity KeyCode name).");
        c.PanelWritesConfig = config.Bind("Dev", "PanelWritesConfig", true, "Panel toggles write back to cfg file.");
        c.PhotoHideKey = config.Bind("Photo", "HideUiKey", "F8", "Photo mode: hide the UI, and bring it back (Esc also brings it back).");
        c.PhotoShotKey = config.Bind("Photo", "TakePhotoKey", "F7", "Photo mode: save a picture without any UI to config/DrakesTestLab/photos.");

        c.HijackLogout = config.Bind("Menu", "HijackLogout", true, "Intercept logout-to-main-menu.");
        c.LogoutMeansReset = config.Bind("Menu", "LogoutMeansReset", true, "Vanilla logout triggers hard reset instead of FejdStartup.");
        c.ShowMenuOnLogout = config.Bind("Menu", "ShowMenuOnLogout", false, "Open test panel on logout instead of immediate reset.");

        c.AutoEnableDevCommands = config.Bind("TestControls", "AutoEnableDevCommands", true, "Run devcommands on local host.");
        c.AutoEnableDebugMode = config.Bind("TestControls", "AutoEnableDebugMode", true, "Run debugmode on local host.");
        c.CreaturesHostile = config.Bind("TestControls", "CreaturesHostile", false, "When false, suppress monster aggro (creatures flagged DrakeMods_AlwaysHostile, like Combat Trainer arena foes, still fight).");
        c.ApplyControlsOnWorldReady = config.Bind("TestControls", "ApplyOnWorldReady", true, "Apply controls after local player exists.");

        c.StartTimeOfDay = config.Bind("Spawn", "StartTimeOfDay", 0.5f,
            "Freeze the world clock at this fraction of the day on load (0 midnight, 0.5 noon). -1 = leave the clock running.");
        c.OverrideSpawnPosition = config.Bind("Spawn", "OverridePosition", false, "Teleport local player after spawn.");
        c.SpawnX = config.Bind("Spawn", "PositionX", 0f, "Spawn X.");
        c.SpawnY = config.Bind("Spawn", "PositionY", 30f, "Spawn Y.");
        c.SpawnZ = config.Bind("Spawn", "PositionZ", 0f, "Spawn Z.");

        c.GodMode = config.Bind("Player", "GodMode", false, "Enable god mode on local player.");
        c.SkillLevels = config.Bind("Player", "SkillLevels", "", "Skills e.g. run:10,jump:5");
        c.StartingItems = config.Bind("Player", "StartingItems", "", "Items e.g. Hammer:1,Wood:50 (inventory only).");

        c._lastSaveMode = c.SaveMode.Value;
        c._lastBootstrapEnabled = c.BootstrapEnabled.Value;
    }

    public void CaptureWarmTierBaseline()
    {
        _lastSaveMode = SaveMode.Value;
        _lastBootstrapEnabled = BootstrapEnabled.Value;
    }

    public bool WarmTierChanged()
    {
        return SaveMode.Value != _lastSaveMode || BootstrapEnabled.Value != _lastBootstrapEnabled;
    }

    public void SyncWarmTierBaseline()
    {
        _lastSaveMode = SaveMode.Value;
        _lastBootstrapEnabled = BootstrapEnabled.Value;
    }
}
