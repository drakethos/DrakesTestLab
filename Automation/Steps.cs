using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using DrakesTestLab.Bootstrap;
using DrakesTestLab.Cases;
using DrakesTestLab.Util;
using HarmonyLib;
using UnityEngine;

namespace DrakesTestLab.Automation;

internal sealed class StepFailed : Exception
{
    public StepFailed(string message) : base(message)
    {
    }
}

/// <summary>The built-in step names. Kept apart from <see cref="Steps"/> so the suite loader can read them without game types.</summary>
internal static class StepNames
{
    public static readonly string[] All =
    {
        "teleport", "face", "wait", "spawn", "give", "craft", "clearInventory", "console", "playAs", "interact", "click", "toggle",
        "type", "pressKey", "closeUi", "invoke", "hook", "check", "checkpoint", "screenshot", "log", "case", "setConfig", "reset", "relog", "destroy", "holdKey", "releaseKeys", "itemClick", "uiHover", "uiRelease", "lookAt", "setLanguage", "drop", "place", "store", "take", "use",
        "clearArea", "peerJoin", "peerLeave", "peerMove", "peerRpc", "peerOwn", "peerSet", "peerClear", "peerMirror", "peerPose", "peerEquip", "chat", "peerChat", "peerEmote", "peerPing", "chatClear", "pvp", "peerPvp", "attack", "peerAttack", "peerHealth", "ping", "server", "serverConfig", "agree", "read"
    };
}

/// <summary>
/// Runs one test step. Instant steps do their work inside <see cref="Execute"/>; steps that take time return a coroutine.
/// A failure throws <see cref="StepFailed"/> with a message for the report.
/// </summary>
internal static class Steps
{
    public static string[] Names => StepNames.All;

    private static Player P => Player.m_localPlayer ?? throw new StepFailed("no player");

    /// <summary>
    /// A check in the middle of the steps: recorded with the test's checks. A failed check fails the test but the steps go on,
    /// unless "stop": true. "screenshot": true saves a picture right after it.
    /// </summary>
    private static IEnumerator? CheckNow(Dictionary<string, object?> step, RunContext ctx)
    {
        var r = Asserts.Evaluate(step, ctx);
        if (step.Has("label"))
            r.Description = step.Str("label") + ": " + r.Description;
        ctx.Result.Asserts.Add(r);
        ctx.Log($"  check {(r.Passed ? "ok" : "FAILED")}: {r.Description} -> {r.Detail}");
        if (step.Bool("screenshot"))
            TestRunner.Screenshot(ctx, step.Str("label", "check"));
        if (!r.Passed && step.Bool("stop"))
            throw new StepFailed($"{r.Description} -> {r.Detail}");
        return null;
    }

    private static IEnumerator ExpectRefused(IEnumerator inner, Dictionary<string, object?> step, RunContext ctx)
    {
        string? refusal = null;
        while (true)
        {
            bool more;
            try
            {
                more = inner.MoveNext();
            }
            catch (StepFailed ex)
            {
                refusal = ex.Message;
                break;
            }

            if (!more)
                break;
            yield return inner.Current;
        }

        var r = new AssertResult
        {
            Description = (step.Has("label") ? step.Str("label") + ": " : "") + "refused: " + J.Describe(step),
            Passed = refusal != null,
            Detail = refusal ?? "it was allowed"
        };
        ctx.Result.Asserts.Add(r);
        ctx.Log($"  check {(r.Passed ? "ok" : "FAILED")}: {r.Detail}");
    }

    /// <summary>
    /// Crafts through the game's own crafting code, so the item gets a real crafter (owner) like a player made it.
    /// "by": craft as someone else (Alice, Bob, Name:123), then switch back. "free": false = needs the materials
    /// (and the station level); default true = no cost. "count" crafts several times.
    /// </summary>
    private static void Craft(Dictionary<string, object?> step, RunContext ctx)
    {
        var prefab = Need(step, "prefab");
        var go = ObjectDB.instance != null ? ObjectDB.instance.GetItemPrefab(prefab) : null;
        var drop = go != null ? go.GetComponent<ItemDrop>() : null;
        if (drop == null)
            throw new StepFailed($"'{prefab}' is not an item");
        var recipe = ObjectDB.instance!.GetRecipe(drop.m_itemData) ?? throw new StepFailed($"'{prefab}' has no recipe");
        var gui = InventoryGui.instance ?? throw new StepFailed("no inventory window yet");

        var by = step.Str("by");
        var previous = WardTools.Me();
        if (by.Length > 0)
            WardTools.PlayAs(WardTools.Parse(by), applyLook: false);

        var player = P;
        // "station": a placed crafting station (tag or prefab) to craft at, as if its window were open. Its roof / fire requirement
        // is waived for this craft so a test can run anywhere.
        CraftingStation? station = null;
        bool oldRoof = false, oldFire = false;
        var stationName = step.Str("station");
        if (stationName.Length > 0)
        {
            var stationGo = Targets.Find(ctx, stationName) ?? throw new StepFailed($"no crafting station '{stationName}' nearby");
            station = stationGo.GetComponentInChildren<CraftingStation>() ?? throw new StepFailed($"'{stationName}' is not a crafting station");
            oldRoof = station.m_craftRequireRoof;
            oldFire = station.m_craftRequireFire;
            station.m_craftRequireRoof = false;
            station.m_craftRequireFire = false;
            AccessTools.Method(typeof(Player), "SetCraftingStation")?.Invoke(player, new object?[] { station });
        }

        var noCost = AccessTools.Field(typeof(Player), "m_noPlacementCost");
        var oldNoCost = noCost?.GetValue(player);
        var doCrafting = AccessTools.Method(typeof(InventoryGui), "DoCrafting") ?? throw new StepFailed("InventoryGui.DoCrafting not found");
        try
        {
            if (step.Bool("free", true))
                noCost?.SetValue(player, true);
            AccessTools.Field(typeof(InventoryGui), "m_craftRecipe")?.SetValue(gui, recipe);
            AccessTools.Field(typeof(InventoryGui), "m_craftUpgradeItem")?.SetValue(gui, null);
            AccessTools.Field(typeof(InventoryGui), "m_craftVariant")?.SetValue(gui, 0);
            var times = Mathf.Max(1, (int)step.Num("count", 1));
            var before = player.GetInventory().CountItems(drop.m_itemData.m_shared.m_name);
            for (var i = 0; i < times; i++)
                doCrafting.Invoke(gui, new object[] { player });
            if (player.GetInventory().CountItems(drop.m_itemData.m_shared.m_name) <= before)
                throw new StepFailed($"crafting {prefab} made nothing (materials, station or a full inventory?)");
        }
        finally
        {
            noCost?.SetValue(player, oldNoCost);
            AccessTools.Field(typeof(InventoryGui), "m_craftRecipe")?.SetValue(gui, null);
            if (station != null)
            {
                station.m_craftRequireRoof = oldRoof;
                station.m_craftRequireFire = oldFire;
                AccessTools.Method(typeof(Player), "SetCraftingStation")?.Invoke(player, new object?[] { null });
            }
            if (by.Length > 0)
                WardTools.PlayAs(previous, applyLook: false);
        }
    }

    /// <summary>
    /// "materialsFor": an item (its recipe) or a building piece: gives what it costs, times "count", at "quality" (the
    /// upgrade cost for quality 2+). With a craft step "free": false this makes a real-cost craft.
    /// </summary>
    private static void GiveMaterials(Dictionary<string, object?> step)
    {
        var name = Need(step, "materialsFor");
        var times = Mathf.Max(1, (int)step.Num("count", 1));
        var quality = Mathf.Max(1, (int)step.Num("quality", 1));
        Piece.Requirement[]? requirements = null;
        var item = ObjectDB.instance != null ? ObjectDB.instance.GetItemPrefab(name) : null;
        var drop = item != null ? item.GetComponent<ItemDrop>() : null;
        if (drop != null)
            requirements = (ObjectDB.instance!.GetRecipe(drop.m_itemData) ?? throw new StepFailed($"'{name}' has no recipe")).m_resources;
        else
        {
            var go = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(name) : null;
            var piece = go != null ? go.GetComponent<Piece>() : null;
            requirements = piece != null ? piece.m_resources : throw new StepFailed($"'{name}' is neither an item with a recipe nor a building piece");
        }

        foreach (var req in requirements)
        {
            if (req.m_resItem == null || ItemGiver.IsUpgraderResource(req))
                continue;
            var amount = req.GetAmount(quality) * times;
            if (amount > 0 && ItemGiver.Give(req.m_resItem.gameObject.name, amount) == 0)
                throw new StepFailed($"could not give {amount} {req.m_resItem.gameObject.name} for {name}");
        }
    }

    /// <summary>
    /// Persistence check: save, log out to the main menu and load the same world and character back in (no process restart,
    /// nothing reset). Tagged objects are found again afterwards (same prefab at the same spot). "timeout" default 180 s.
    /// </summary>
    private static IEnumerator Relog(Dictionary<string, object?> step, RunContext ctx)
    {
        // remember tagged objects by prefab + position: the old instances are destroyed with the scene
        var marks = new List<(string tag, string prefab, Vector3 pos, bool spawned)>();
        foreach (var kv in ctx.Tags)
        {
            if (kv.Value != null)
                marks.Add((kv.Key, Utils.GetPrefabName(kv.Value), kv.Value.transform.position, ctx.Spawned.Contains(kv.Value)));
        }

        // A fresh character id (0:0) makes Valheim respawn at the world start, which on this seed is the ocean.
        // The saved pieces are still at the logout spot; go back there before looking for them, or the zone never loads.
        var home = Player.m_localPlayer != null ? Player.m_localPlayer.transform.position : Vector3.zero;
        if (Photo.PhotoMode.On)
            home = Photo.PhotoMode.Home; // logging out leaves the stage first
        var homeRot = Player.m_localPlayer != null ? Player.m_localPlayer.transform.rotation : Quaternion.identity;

        var timeout = step.Num("timeout", 180f);
        var started = Time.realtimeSinceStartup;
        if (!SessionRelog.Begin())
            throw new StepFailed("no world is running to log out of");
        ctx.Log("  logging out...");

        try
        {
            while (Player.m_localPlayer != null)
            {
                if (Time.realtimeSinceStartup - started > timeout)
                    throw new StepFailed("the game did not log out");
                yield return null;
            }

            ctx.Log("  at the main menu, loading the same world...");
            var stable = 0f;
            while (stable < 2f)
            {
                if (Time.realtimeSinceStartup - started > timeout)
                    throw new StepFailed($"the world did not load again within {timeout:0} s");
                var p = Player.m_localPlayer;
                stable = p != null && !p.InIntro() && !p.IsTeleporting() && ZNetScene.instance != null ? stable + Time.unscaledDeltaTime : 0f;
                yield return null;
            }

            var back = Player.m_localPlayer;
            var away = back != null ? Vector3.Distance(back.transform.position, home) : 0f;
            if (back != null && away > 4f)
            {
                var dest = home + Vector3.up * 0.5f;
                ctx.Log($"  respawned {away:0} m from the logout spot; going back");
                if (away < 100f)
                {
                    // A respawn has just used the teleport cooldown, so TeleportTo is refused and the player
                    // stays put. A short hop can be a direct move; the zone is already loaded.
                    back.transform.position = dest;
                    back.transform.rotation = homeRot;
                    var body = back.GetComponent<Rigidbody>();
                    if (body != null)
                    {
                        body.position = dest;
                        body.velocity = Vector3.zero;
                    }
                    Physics.SyncTransforms();
                }
                else
                {
                    var cool = 0f;
                    while (cool < 2.5f && back.IsTeleporting())
                    {
                        cool += Time.unscaledDeltaTime;
                        yield return null;
                    }
                    cool = 0f;
                    while (cool < 3f)
                    {
                        cool += Time.unscaledDeltaTime;
                        yield return null;
                    }
                    back.TeleportTo(dest, homeRot, true);
                    var wait = 0f;
                    while (wait < 20f && Player.m_localPlayer != null
                           && (Player.m_localPlayer.IsTeleporting()
                               || Vector3.Distance(Player.m_localPlayer.transform.position, home) > 8f))
                    {
                        if (Time.realtimeSinceStartup - started > timeout)
                            throw new StepFailed($"the world did not load again within {timeout:0} s");
                        wait += Time.unscaledDeltaTime;
                        yield return null;
                    }
                }
            }
        }
        finally
        {
            SessionRelog.Finished();
        }

        // Zones stream in after the teleport. Keep looking until the saved spots exist, or 12 s.
        var settle = 0f;
        while (settle < 12f && !MarksLoaded(marks))
        {
            settle += Mathf.Min(Time.unscaledDeltaTime, 0.5f);
            yield return null;
        }

        // the reloaded world's objects replace the old tags
        ctx.Spawned.RemoveAll(go => go == null);
        foreach (var (tag, prefab, pos, spawned) in marks)
        {
            // the world's objects appear over a few frames after the player is in: look for up to 8 s before calling it gone
            GameObject? best = null;
            var nearest = float.MaxValue;
            var lookUntil = Time.realtimeSinceStartup + 8f;
            while (true)
            {
                var bestD = 1.5f;
                foreach (var v in Targets.AllViews())
                {
                    if (!Utils.GetPrefabName(v.gameObject).Equals(prefab, StringComparison.OrdinalIgnoreCase))
                        continue;
                    var d = Vector3.Distance(v.transform.position, pos);
                    nearest = Mathf.Min(nearest, d);
                    if (d < bestD)
                    {
                        best = v.gameObject;
                        bestD = d;
                    }
                }

                if (best != null || Time.realtimeSinceStartup > lookUntil || ctx.TimedOut)
                    break;
                yield return null;
            }

            if (best == null)
            {
                ctx.Tags.Remove(tag);
                ctx.Log($"  '{tag}' ({prefab}) is gone after the relog (it stood at {pos.x:0.0}, {pos.y:0.0}, {pos.z:0.0}; the nearest {prefab} now is {(nearest < float.MaxValue ? nearest.ToString("0.0") + " m away" : "none loaded")})");
                continue;
            }

            ctx.Tags[tag] = best;
            if (spawned)
                ctx.Spawned.Add(best);
        }

        ctx.Log($"  back in after {Time.realtimeSinceStartup - started:0} s");
    }

    /// <summary>True when every tagged object from before the relog is loaded again within 1.5 m of where it was.</summary>
    private static bool MarksLoaded(List<(string tag, string prefab, Vector3 pos, bool spawned)> marks)
    {
        if (marks.Count == 0)
            return true;
        foreach (var mark in marks)
        {
            if (FindMarked(mark.prefab, mark.pos) == null)
                return false;
        }

        return true;
    }

    private static GameObject? FindMarked(string prefab, Vector3 pos)
    {
        foreach (var v in Targets.AllViews())
        {
            if (v == null || !Utils.GetPrefabName(v.gameObject).Equals(prefab, StringComparison.OrdinalIgnoreCase))
                continue;
            if (Vector3.Distance(v.transform.position, pos) < 1.5f)
                return v.gameObject;
        }

        return null;
    }

    public static IEnumerator? Execute(Dictionary<string, object?> step, RunContext ctx)
    {
        // "on": "player2" sends the step to the real second client through the server (server connect mode)
        if (RemotePeers.IsRemote(step))
            return RemotePeers.RunRemote(step, ctx);

        var action = step.First("do", "action", "step").Trim();
        switch (action.ToLowerInvariant())
        {
            // run here it does nothing; with "on": "player2" it checks that Player 2 is connected and names it
            case "ping": ctx.Log("ping"); return null;
            // ask the dedicated server to change a condition (server connect mode, Player 1; needs Control.Enabled on the server)
            case "server": return RemotePeers.RunServer(step, ctx);
            // change a mod's setting on the server and wait until both clients have it (reports the sync time of each)
            case "serverconfig": return RemotePeers.RunServerConfig(step, ctx);
            // a three-way assert: read Player 1, the server and Player 2 and require them to agree (or match "expect")
            case "agree": return RemotePeers.RunAgree(step, ctx);
            // read a value into the step's result (used by agree on Player 2): { "config": { "guid", "section", "key" } }
            case "read":
            {
                // config: this client's copy of a setting. count: how many of a prefab this client has within radius of its player.
                // owner: the name of the player who owns the nearest one (as this client sees it), "none", or "server".
                var cfg = step.Obj("config");
                if (cfg != null)
                {
                    var entry = ModEnvironment.FindEntry(cfg.Str("guid"), cfg.Str("section"), cfg.Str("key"))
                                ?? throw new StepFailed($"no setting [{cfg.Str("section")}] {cfg.Str("key")} of {cfg.Str("guid")} on this client");
                    // the value in effect (what the server pushed, for a synced setting); "local": true reads the player's own saved value
                    ctx.LastResult = cfg.Bool("local") ? entry.GetSerializedValue() : ModEnvironment.EffectiveValue(entry);
                    return null;
                }

                var count = step.Obj("count");
                if (count != null)
                {
                    var around = ctx.AroundHint ?? P.transform.position;
                    ctx.LastResult = Targets.Count(count.Str("prefab"), around, count.Num("radius", 10f));
                    return null;
                }

                var own = step.Obj("owner");
                if (own != null)
                {
                    var go = Targets.Find(ctx, own.Str("prefab"), own.Num("radius", 10f)) ?? throw new StepFailed($"no '{own.Str("prefab")}' within {own.Num("radius", 10f):0} m of this client");
                    var zdo = (go.GetComponentInParent<ZNetView>() ?? go.GetComponentInChildren<ZNetView>())?.GetZDO() ?? throw new StepFailed("that object has no ZDO");
                    ctx.LastResult = OwnerName(zdo.GetOwner());
                    return null;
                }

                throw new StepFailed("read needs \"config\", \"count\" or \"owner\"");
            }
            case "teleport": return Teleport(step, ctx);
            case "face": return Face(step, ctx);
            case "wait": return Wait(step, ctx);
            case "spawn": Spawn(step, ctx); return null;
            case "cleararea":
            {
                var spec = ClearSpec.Read(step) ?? new ClearSpec();
                var n = spec.Apply();
                ctx.LastResult = n;
                ctx.Log($"  -> removed {n}");
                return null;
            }
            case "give":
                if (step.Has("materialsFor"))
                {
                    GiveMaterials(step);
                    return null;
                }

                // "crafter": "me" / "Alice" / "Name:123" = crafted by that player; left out = unowned (like loot or console spawns)
                var crafter = step.Str("crafter");
                var maker = crafter.Length > 0 ? WardTools.Parse(crafter) : null;
                if (ItemGiver.Give(Need(step, "prefab"), Mathf.Max(1, (int)step.Num("count", 1)), Mathf.Max(1, (int)step.Num("quality", 1)), step.Bool("equip"),
                        maker?.Id ?? 0L, maker?.Name ?? "") == 0)
                    throw new StepFailed($"could not give '{step.Str("prefab")}'");
                return null;
            case "craft": Craft(step, ctx); return null;
            case "clearinventory":
                P.UnequipAllItems();
                P.GetInventory().RemoveAll();
                return null;
            case "console": GameRefs.RunConsoleCommand(Need(step, "command")); return null;
            case "playas":
            {
                var who = step.First("who", "name");
                if (who.Length == 0 || who.Equals("me", StringComparison.OrdinalIgnoreCase))
                    WardTools.RestoreOriginal();
                else if (!WardTools.PlayAs(WardTools.Parse(who), step.Bool("look", true)))
                    throw new StepFailed("play-as failed (no player yet?)");
                return null;
            }
            case "interact": Interact(step, ctx); return null;
            case "click": Ok(UiDriver.Click(step.First("button", "target", "name"), (int)step.Num("nth", 0))); return null;
            case "toggle": Ok(UiDriver.SetToggle(step.First("toggle", "target", "name"), step.Bool("value", true))); return null;
            case "type":
                Ok(UiDriver.Type(step.First("field", "target", "name"), step.Str("text")));
                // "submit": true = confirm the game's text prompt (its OK / Enter), e.g. a sign saves its text
                if (step.Bool("submit") && TextInput.instance != null && TextInput.IsVisible())
                    (AccessTools.Method(typeof(TextInput), "OnEnter") ?? throw new StepFailed("TextInput.OnEnter not found")).Invoke(TextInput.instance, null);
                return null;
            case "presskey": return PressKey(step);
            case "closeui":
                if (InventoryGui.instance != null && InventoryGui.IsVisible()) InventoryGui.instance.Hide();
                if (TextInput.instance != null && TextInput.IsVisible()) TextInput.instance.Hide();
                // a test that pressed Esc may have opened the game menu
                if (Menu.instance != null && Menu.IsVisible()) AccessTools.Method(typeof(Menu), "Hide")?.Invoke(Menu.instance, null);
                return null;
            case "invoke": ctx.LastResult = Invoke(step); ctx.Log($"  -> {Convert.ToString(ctx.LastResult, CultureInfo.InvariantCulture) ?? "null"}"); return null;
            case "hook":
            {
                var args = step.Obj("args") ?? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                ctx.LastResult = TestHooks.Call(Need(step, "name"), args, ctx);
                ctx.Log($"  -> {Convert.ToString(ctx.LastResult, CultureInfo.InvariantCulture) ?? "null"}");
                var tag = step.First("as", "tag");
                if (tag.Length > 0 && ctx.LastResult is GameObject made)
                {
                    ctx.Tags[tag] = made;
                    if (!step.Bool("keep"))
                        ctx.Spawned.Add(made);
                }

                // "expect" / "contains" / "notContains" on the step: also record the answer as a check (like a check step)
                if (step.Has("expect") || step.Has("contains") || step.Has("notContains") || step.Has("regex"))
                {
                    var text = Convert.ToString(ctx.LastResult, CultureInfo.InvariantCulture) ?? "null";
                    var r = new AssertResult
                    {
                        Description = (step.Has("label") ? step.Str("label") + ": " : "") + J.Describe(step),
                        Passed = Asserts.Matches(text, step),
                        Detail = $"hook returned '{text}'"
                    };
                    ctx.Result.Asserts.Add(r);
                    ctx.Log($"  check {(r.Passed ? "ok" : "FAILED")}: {r.Detail}");
                    if (!r.Passed && step.Bool("stop"))
                        throw new StepFailed($"{r.Description} -> {r.Detail}");
                }

                return null;
            }
            case "checkpoint": return Checkpoint(step, ctx);
            case "check": return CheckNow(step, ctx);
            case "screenshot":
                // "clean": true leaves the lab's own "Testing ..." banner out of this picture (for docs)
                if (step.Bool("clean"))
                    TestRunner.CleanShotUntilFrame = Time.frameCount + 2;
                // the file is named from "name"; many suites only give a "label", which used to leave every picture called "shot"
                TestRunner.Screenshot(ctx, step.Str("name", step.Str("label", "shot")));
                return null;
            case "log": ctx.Log("  " + step.Str("message")); return null;
            case "case": return ApplyCase(step);
            case "setconfig":
            {
                // guid defaults to the suite's first required mod; "values": { "Section/Key": value, ... } sets several at once
                var guid = step.Str("guid");
                if (guid.Length == 0 && ctx.Suite.RequireMods.Count > 0)
                    guid = ctx.Suite.RequireMods[0].Guid;
                if (guid.Length == 0)
                    throw new StepFailed("setConfig needs a guid (or a suite with requireMods)");
                var many = step.Obj("values");
                if (many != null)
                {
                    foreach (var kv in many)
                    {
                        var slash = kv.Key.LastIndexOf('/');
                        if (slash <= 0)
                            throw new StepFailed($"'{kv.Key}': use \"Section/Key\"");
                        Ok(ModEnvironment.Set(guid, kv.Key.Substring(0, slash), kv.Key.Substring(slash + 1), J.Value(kv.Value), step.Bool("asPlayer")));
                    }
                }
                else
                {
                    Ok(ModEnvironment.Set(guid, Need(step, "section"), Need(step, "key"), step.Str("value"), step.Bool("asPlayer")));
                }

                return null;
            }
            case "reset": StateReset.Run(); return null;
            case "relog": return Relog(step, ctx);
            case "holdkey": UiSteps.HoldKey(step); return null;
            case "releasekeys": HeldKeys.ReleaseAll(); return null;
            case "itemclick": return UiSteps.ItemClick(step, ctx);
            case "uihover": return UiHover.Hover(step, ctx);
            case "uirelease": UiHover.Release(); return null;
            case "lookat": return UiSteps.LookAt(step, ctx);
            case "setlanguage": LanguageSwitch.Set(Need(step, "language")); return null;
            case "drop": UiSteps.Drop(step, ctx); return null;
            case "place":
                // "expect": false = the game should refuse it (hidden piece, admin-only, missing materials): recorded as a check
                return step.Has("expect") && !step.Bool("expect") ? ExpectRefused(UiSteps.Place(step, ctx), step, ctx) : UiSteps.Place(step, ctx);
            case "store":
                Store(step, ctx);
                return null;
            case "take":
                Take(step, ctx);
                return null;
            case "destroy":
            {
                var go = Targets.Find(ctx, Need(step, "target")) ?? throw new StepFailed($"nothing named '{step.Str("target")}' to destroy");
                ZNetScene.instance?.Destroy(go);
                return null;
            }
            case "use":
                // blocks are replaced by their steps when the suite loads (SuiteLoader / BlockExpander)
                throw new StepFailed($"block '{step.Str("block")}' was not expanded; reload the suites");
            default:
                if (PeerSteps.Handles(action))
                    return PeerSteps.Execute(action, step, ctx);
                throw new StepFailed($"unknown step '{action}' (known: {string.Join(", ", Names)})");
        }
    }

    private static string Need(Dictionary<string, object?> step, string key)
    {
        var v = step.Str(key);
        if (v.Length == 0)
            throw new StepFailed($"step is missing '{key}'");
        return v;
    }

    private static void Ok(string error)
    {
        if (error.Length > 0)
            throw new StepFailed(error);
    }

    /// <summary>
    /// Puts items from your inventory into a container, as dragging them in does (custom data, crafter and quality come along):
    /// target, prefab, count (default the whole stack), index / match for which stack.
    /// </summary>
    private static void Store(Dictionary<string, object?> step, RunContext ctx)
    {
        var go = Targets.Find(ctx, Need(step, "target")) ?? throw new StepFailed($"nothing named '{step.Str("target")}' to store into");
        var container = go.GetComponentInChildren<Container>() ?? go.GetComponentInParent<Container>() ?? throw new StepFailed($"'{step.Str("target")}' is not a container");
        var prefab = Need(step, "prefab");
        var match = step.Str("match");
        var stacks = P.GetInventory().GetAllItems()
            .Where(i => i.m_dropPrefab != null && i.m_dropPrefab.name.Equals(prefab, StringComparison.OrdinalIgnoreCase)
                        && (match.Length == 0 || Localization.instance.Localize(i.m_shared.m_name).IndexOf(match, StringComparison.OrdinalIgnoreCase) >= 0))
            .ToList();
        var index = (int)step.Num("index", 0);
        if (stacks.Count <= index)
            throw new StepFailed($"no {prefab} in the inventory to store");
        var item = stacks[index];
        var count = Mathf.Min((int)step.Num("count", item.m_stack), item.m_stack);
        var moved = item.Clone();
        moved.m_stack = count;
        if (!container.GetInventory().AddItem(moved))
            throw new StepFailed($"'{step.Str("target")}' has no room for {count} {prefab}");
        P.GetInventory().RemoveItem(item, count);
    }

    /// <summary>Takes items out of a container into your inventory, as dragging them out does: target, prefab, count (default all).</summary>
    private static void Take(Dictionary<string, object?> step, RunContext ctx)
    {
        var go = Targets.Find(ctx, Need(step, "target")) ?? throw new StepFailed($"nothing named '{step.Str("target")}' to take from");
        var container = go.GetComponentInChildren<Container>() ?? go.GetComponentInParent<Container>() ?? throw new StepFailed($"'{step.Str("target")}' is not a container");
        var prefab = Need(step, "prefab");
        var inv = container.GetInventory();
        var want = (int)step.Num("count", int.MaxValue);
        var taken = 0;
        foreach (var item in inv.GetAllItems().Where(i => i.m_dropPrefab != null && i.m_dropPrefab.name.Equals(prefab, StringComparison.OrdinalIgnoreCase)).ToList())
        {
            if (taken >= want)
                break;
            var n = Mathf.Min(item.m_stack, want - taken);
            var moved = item.Clone();
            moved.m_stack = n;
            if (!P.GetInventory().AddItem(moved))
                throw new StepFailed($"no room in your inventory for {n} {prefab}");
            inv.RemoveItem(item, n);
            taken += n;
        }

        if (taken == 0)
            throw new StepFailed($"'{step.Str("target")}' has no {prefab}");
    }

    private static IEnumerator Teleport(Dictionary<string, object?> step, RunContext ctx)
    {
        var p = P;
        Vector3 pos;
        var target = step.First("to", "target");
        if (target.Length > 0)
        {
            var go = Targets.Find(ctx, target, 2000f) ?? throw new StepFailed($"teleport target '{target}' not found");
            var away = step.Num("distance", 2f);
            pos = go.transform.position - go.transform.forward * away;
        }
        else
        {
            pos = Targets.PointFrom(step, new Vector3(float.NaN, 0, 0));
            if (float.IsNaN(pos.x))
                throw new StepFailed("teleport needs x/z, dx/dz or to");
        }

        pos.y = Mathf.Max(pos.y, ZoneSystem.instance != null ? ZoneSystem.instance.GetGroundHeight(pos) : pos.y) + 0.3f;
        if (Vector3.Distance(p.transform.position, pos) < 120f)
        {
            // short hops: move directly, no loading screen or teleport cooldown
            p.transform.position = pos;
            var body = p.GetComponent<Rigidbody>();
            if (body != null)
            {
                body.position = pos;
                body.velocity = Vector3.zero;
            }

            // "yaw": face this way (degrees), e.g. a recorded test standing where it was recorded
            if (step.Has("yaw"))
            {
                p.transform.rotation = Quaternion.Euler(0f, step.Num("yaw"), 0f);
                AccessTools.Field(typeof(Player), "m_lookYaw")?.SetValue(p, p.transform.rotation);
            }

            Physics.SyncTransforms();
            yield return null;
            yield break;
        }

        p.TeleportTo(pos, p.transform.rotation, true);
        yield return null;
        while (!ctx.TimedOut && Player.m_localPlayer != null && Player.m_localPlayer.IsTeleporting())
            yield return null;
    }

    private static readonly MethodInfo? SetLookDir = AccessTools.Method(typeof(Character), "SetLookDir");

    /// <summary>Point the view (camera pitch included) along <paramref name="dir"/>.</summary>
    /// <summary>The name of the player who owns a ZDO, as this client can tell: "none" (0), "server" (the server's session), the name of a
    /// connected player (their character's ZDO carries their peer id), else the raw id.</summary>
    private static string OwnerName(long owner)
    {
        if (owner == 0L)
            return "none";
        foreach (var info in ZNet.instance.GetPlayerList())
            if (info.m_characterID.UserID == owner)
                return info.m_name;
        if (Player.m_localPlayer != null && Player.m_localPlayer.GetZDOID().UserID == owner)
            return Player.m_localPlayer.GetPlayerName();
        return owner == ZDOMan.GetSessionID() ? "this client" : "server";
    }

    internal static void SetLook(Player p, Vector3 dir)
    {
        if (SetLookDir == null)
            return;
        var ps = SetLookDir.GetParameters();
        var args = new object[ps.Length];
        args[0] = dir;
        for (var i = 1; i < ps.Length; i++) args[i] = 0f;
        SetLookDir.Invoke(p, args);
    }

    /// <summary>
    /// face: turn the view. Plain (target, to, x/z, dx/dz) stays level. Optional, any combination: up/down/dy (metres above or below the
    /// aim point; "y" with x/z is an absolute aim height), left/right (metres sideways), pitch (degrees, + looks up) and yawOffset
    /// (degrees, + turns right). Any of those tilts the view like a player's mouse, camera included.
    /// </summary>
    private static IEnumerator Face(Dictionary<string, object?> step, RunContext ctx)
    {
        var p = P;
        Vector3 at;
        var hasPoint = true;
        var target = step.First("target", "to");
        if (target.Length > 0)
        {
            var go = Targets.Find(ctx, target) ?? throw new StepFailed($"face target '{target}' not found");
            at = go.transform.position;
        }
        else
        {
            at = Targets.PointFrom(step, p.transform.position + p.transform.forward);
            hasPoint = step.Has("x") || step.Has("z") || step.Has("dx") || step.Has("dz");
            if (hasPoint && step.Has("y"))
                at.y = step.Num("y");
        }

        var tilt = UiSteps.HasViewOffsets(step) || (target.Length == 0 && hasPoint && step.Has("y"));
        if (!hasPoint && !tilt)
            yield break;

        // the camera settles over a few frames, so the aim is set again each frame until it holds
        for (var frame = 0; frame < 4; frame++)
        {
            p = P;
            Vector3 dir;
            if (!hasPoint)
                dir = p.transform.forward;
            else if (!tilt)
            {
                dir = at - p.transform.position;
                dir.y = 0f;
            }
            else
            {
                var from = GameCamera.instance != null ? GameCamera.instance.transform.position : p.GetEyePoint();
                var aim = at + UiSteps.PointOffset(step, at - from);
                dir = aim - from;
            }

            if (dir.sqrMagnitude < 0.0001f)
                yield break;
            dir.Normalize();
            if (tilt)
                dir = UiSteps.ApplyAngles(step, dir);
            UiSteps.Aim(p, dir);
            if (!tilt)
                yield break;
            yield return null;
        }
    }

    /// <summary>
    /// A long wait writes nothing, and the unattended runner stops a game whose log is silent for 60 s as frozen. Waits
    /// over 20 s log a short line every 15 s, so an intentional hold (a look-around test) is not mistaken for a hang.
    /// </summary>
    private sealed class WaitHeartbeat
    {
        private readonly bool _on;
        private float _next;

        public WaitHeartbeat(float seconds)
        {
            _on = seconds > 20f;
            _next = Time.realtimeSinceStartup + 15f;
        }

        public void Tick(float end)
        {
            if (!_on || Time.realtimeSinceStartup < _next)
                return;
            _next = Time.realtimeSinceStartup + 15f;
            TestLabPlugin.Log?.LogInfo($"[wait] still waiting, {Mathf.Max(0f, end - Time.realtimeSinceStartup):0} s left");
        }
    }

    private static IEnumerator Wait(Dictionary<string, object?> step, RunContext ctx)
    {
        var until = step.Obj("until");
        if (until == null)
        {
            var seconds = step.Num("seconds", step.Num("time", 1f));
            var end = Time.realtimeSinceStartup + seconds;
            var beat = new WaitHeartbeat(seconds);
            while (Time.realtimeSinceStartup < end && !ctx.TimedOut)
            {
                beat.Tick(end);
                yield return null;
            }

            yield break;
        }

        var timeout = step.Num("timeout", 10f);
        var limit = Time.realtimeSinceStartup + timeout;
        var waitBeat = new WaitHeartbeat(timeout);
        var last = new AssertResult();
        while (Time.realtimeSinceStartup < limit && !ctx.TimedOut)
        {
            last = Asserts.Evaluate(until, ctx);
            if (last.Passed)
                yield break;
            waitBeat.Tick(limit);
            yield return null;
        }

        throw new StepFailed($"waited for '{last.Description}' but it never happened ({last.Detail})");
    }

    private static void Spawn(Dictionary<string, object?> step, RunContext ctx)
    {
        var prefabName = Need(step, "prefab");
        var prefab = ZNetScene.instance?.GetPrefab(prefabName) ?? throw new StepFailed($"no prefab '{prefabName}'");
        var p = P;
        var count = Mathf.Max(1, (int)step.Num("count", 1));
        var basePos = Targets.PointFrom(step, p.transform.position + p.transform.forward * 3f);
        var owner = step.Str("owner");
        for (var i = 0; i < count; i++)
        {
            var pos = basePos + p.transform.right * (i * 2f);
            if (ZoneSystem.instance != null)
                pos.y = ZoneSystem.instance.GetGroundHeight(pos);

            GameObject go;
            if (prefab.GetComponent<PrivateArea>() != null)
            {
                var permitted = new List<WardTools.Identity>();
                foreach (var who in step.Arr("permitted"))
                    if (who is string s) permitted.Add(WardTools.Parse(s));
                var ward = WardTools.Spawn(pos, WardTools.Parse(owner.Length == 0 ? "me" : owner), step.Bool("enabled"), permitted, step.Num("radius", -1f));
                go = ward != null ? ward.gameObject : throw new StepFailed("ward spawn failed");
            }
            else
            {
                go = UnityEngine.Object.Instantiate(prefab, pos, Quaternion.Euler(0f, step.Num("yaw"), 0f));
                var piece = go.GetComponent<Piece>();
                if (piece != null)
                {
                    WardTools.SetPieceOwner(piece, WardTools.Parse(owner.Length == 0 ? "me" : owner));
                    // A piece's origin is not always its bottom (a target or a table can have it in the middle), so a piece at
                    // ground height can be half buried. Stand it on the ground like the build tool does ("sink": true keeps the origin on the ground).
                    if (!step.Bool("sink"))
                        RestOnGround(go);
                }

                var character = go.GetComponent<Character>();
                if (character != null && step.Num("level", 1) > 1)
                    character.SetLevel((int)step.Num("level", 1));
            }

            if (step.Has("dy"))
                go.transform.position += Vector3.up * step.Num("dy");
            if (!step.Bool("keep"))
                ctx.Spawned.Add(go);
            var tag = step.First("as", "tag");
            if (tag.Length > 0)
                ctx.Tags[count == 1 ? tag : $"{tag}{i + 1}"] = go;
        }
    }

    /// <summary>Lifts a spawned piece until its lowest solid part rests on the ground (only when it is clearly sunk into it).</summary>
    private static void RestOnGround(GameObject go)
    {
        if (ZoneSystem.instance == null)
            return;
        // A new object's colliders report stale bounds (near the world origin) until physics has seen its transform.
        Physics.SyncTransforms();
        var lowest = float.MaxValue;
        foreach (var collider in go.GetComponentsInChildren<Collider>())
        {
            if (collider.enabled && !collider.isTrigger)
                lowest = Mathf.Min(lowest, collider.bounds.min.y);
        }

        if (lowest == float.MaxValue)
            return;
        var ground = ZoneSystem.instance.GetGroundHeight(go.transform.position);
        if (lowest < ground - 0.05f)
            go.transform.position += Vector3.up * (ground - lowest + 0.02f);
    }

    private static void Interact(Dictionary<string, object?> step, RunContext ctx)
    {
        var target = step.First("target", "prefab");
        var go = Targets.Find(ctx, target) ?? throw new StepFailed($"nothing named '{target}' within reach");
        var interactable = go.GetComponentInChildren<Interactable>() ?? go.GetComponentInParent<Interactable>()
            ?? throw new StepFailed($"'{target}' cannot be interacted with");
        // "asPlayer": press E through the player's own interact path (cooldowns and all), as a real key press does
        var asPlayer = step.Bool("asPlayer") ? AccessTools.Method(typeof(Player), "Interact", new[] { typeof(GameObject), typeof(bool), typeof(bool) }) : null;
        if (asPlayer != null)
        {
            var root = ((Component)interactable).gameObject;
            ctx.LastResult = asPlayer.Invoke(P, new object[] { root, step.Bool("hold"), step.Bool("alt") });
            ctx.Log($"  -> {ctx.LastResult} (as the player)");
            return;
        }

        // the game's answer (true = it did something) becomes lastResult, e.g. false when a lock or ward refused
        ctx.LastResult = interactable.Interact(P, step.Bool("hold"), step.Bool("alt"));
        ctx.Log($"  -> {ctx.LastResult}");
    }

    /// <summary>
    /// pressKey: "key" (a Unity KeyCode name) or "button" (a game button: Use, Jump...); "frames" held after the first;
    /// "down": false = held-only (reads as held the whole time, the key-down flag is never set); "input": both (default),
    /// unity (Unity's Input.GetKey / GetKeyDown only) or game (the game's ZInput only; buttons are always game).
    /// </summary>
    private static IEnumerator PressKey(Dictionary<string, object?> step)
    {
        var down = step.Bool("down", true);
        var input = step.Str("input", "both").ToLowerInvariant();
        var layers = input switch
        {
            "both" or "" => InputLayer.Both,
            "unity" or "legacy" => InputLayer.Unity,
            "game" or "zinput" => InputLayer.Game,
            _ => throw new StepFailed($"pressKey: \"input\" is both, unity or game, not '{input}'")
        };
        var button = step.Str("button");
        if (button.Length > 0)
        {
            if (layers == InputLayer.Unity)
                throw new StepFailed("pressKey: game buttons only exist in the game's input (\"input\": \"game\" or leave it out)");
            InputInjector.PressButton(button, (int)step.Num("frames", 0), down);
        }
        else
        {
            var keyName = Need(step, "key");
            if (!Enum.TryParse<KeyCode>(keyName, true, out var key))
                throw new StepFailed($"unknown key '{keyName}' (use Unity KeyCode names: E, Tab, Escape, Alpha1...)");
            InputInjector.PressKey(key, (int)step.Num("frames", 0), down, layers);
        }

        while (InputInjector.Busy)
            yield return null;
    }

    private static object? Invoke(Dictionary<string, object?> step)
    {
        var full = Need(step, "method");
        var dot = full.LastIndexOf('.');
        if (dot <= 0)
            throw new StepFailed("method must be 'Namespace.Type.Method'");
        var type = AccessTools.TypeByName(full.Substring(0, dot)) ?? throw new StepFailed($"type '{full.Substring(0, dot)}' not found");
        var name = full.Substring(dot + 1);
        var args = step.Arr("args");

        foreach (var m in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
        {
            if (m.Name != name || m.GetParameters().Length != args.Count)
                continue;
            var ps = m.GetParameters();
            var values = new object?[ps.Length];
            for (var i = 0; i < ps.Length; i++)
                values[i] = ConvertArg(args[i], ps[i].ParameterType);
            return m.Invoke(null, values);
        }

        var prop = type.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        if (prop != null && args.Count == 0)
            return prop.GetValue(null, null);
        var field = type.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        if (field != null && args.Count == 0)
            return field.GetValue(null);

        throw new StepFailed($"no static method {name} with {args.Count} argument(s) on {type.FullName}");
    }

    private static object? ConvertArg(object? raw, Type t)
    {
        if (raw == null)
            return null;
        if (t == typeof(string))
            return Convert.ToString(raw, CultureInfo.InvariantCulture);
        if (t.IsEnum)
            return Enum.Parse(t, Convert.ToString(raw, CultureInfo.InvariantCulture)!, true);
        return Convert.ChangeType(raw, t, CultureInfo.InvariantCulture);
    }

    private static IEnumerator Checkpoint(Dictionary<string, object?> step, RunContext ctx)
    {
        var message = step.Str("message", "Does it look right?");
        if (ctx.Unattended)
        {
            ctx.Result.Asserts.Add(new AssertResult { Description = $"checkpoint: {message}", Passed = true, Detail = "skipped (unattended run)" });
            yield break;
        }

        TestRunner.AskCheckpoint(message);
        var askedAt = Time.realtimeSinceStartup;
        while (TestRunner.CheckpointPending && !TestRunner.StopRequested)
            yield return null;
        ctx.Deadline += Time.realtimeSinceStartup - askedAt; // a person answering does not use up the test's time
        ctx.Result.Asserts.Add(new AssertResult
        {
            Description = $"checkpoint: {message}",
            Passed = TestRunner.CheckpointAnswer,
            Detail = TestRunner.CheckpointAnswer ? "tester said pass" : "tester said fail"
        });
    }

    private static IEnumerator ApplyCase(Dictionary<string, object?> step)
    {
        var name = Need(step, "name");
        var c = CaseRunner.Load(name) ?? throw new StepFailed($"case '{name}' could not be read");
        if (c.reset < 0)
            c.reset = 0;
        return CaseRunner.ApplyCase(c, name, quick: true);
    }

    public static string CasePathHint => Path.Combine(CaseRunner.Folder, "<name>.json");
}
