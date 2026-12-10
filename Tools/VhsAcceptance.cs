using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using VhsInheritance;

// Run with: unity command script run --caller plugin --skill unity-cli -- --file Tools/VhsAcceptance.cs --entry VhsAcceptance.Run
public static class VhsAcceptance
{
    private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static object Call(VhsGameController game, string method, params object[] args)
        => typeof(VhsGameController).GetMethod(method, Private).Invoke(game, args);
    private static object Field(VhsGameController game, string name)
        => typeof(VhsGameController).GetField(name, Private).GetValue(game);
    private static void Check(bool value, string message)
    {
        if (!value) throw new Exception("Acceptance failed: " + message);
    }
    private static CassetteData Tape(CassetteGenre genre) => new CassetteData { id = Guid.NewGuid().ToString("N"), genre = genre };
    private static VisitorData Visitor(params CassetteGenre[] genres)
    {
        var visitor = new VisitorData { id = Guid.NewGuid().ToString("N"), patienceRemaining = 45, hasReadOrder = true };
        foreach (var genre in genres) { visitor.totalByGenre[(int)genre]++; visitor.remainingByGenre[(int)genre]++; }
        return visitor;
    }
    private static object Shelf(VhsGameController game, CassetteGenre genre)
        => ((IEnumerable)Field(game, "shelves")).Cast<object>().First(x => (CassetteGenre)x.GetType().GetField("genre").GetValue(x) == genre);
    private static void ResetOrder(VhsGameController game, params CassetteGenre[] genres)
    {
        game.CurrentSave.visitors.Clear();
        game.CurrentSave.visitors.Add(Visitor(genres));
    }

    private static void MovePlayerToTelevision(VhsGameController game)
    {
        ((Transform)Field(game, "player")).position = ((Transform)Field(game, "televisionPoint")).position;
    }

    public static object Run()
    {
        Check(Application.isPlaying, "Run in Play Mode");
        VhsSaveSystem.EditorSaveDirectory = Path.GetFullPath("Temp/verification/acceptance-save");
        var game = UnityEngine.Object.FindAnyObjectByType<VhsGameController>();
        game.NewGame();
        var checks = new List<string>();
        var data = game.CurrentSave;
        Check(game.CurrentPhase == GamePhase.MorningPrep, "New game starts in morning");
        game.StartDay();
        Check(game.CurrentPhase == GamePhase.DayPlay && data.dayTimeRemaining == 480, "Every shift starts at 480 seconds");
        checks.Add("Morning -> 480 second shift");

        data.upgradeLevels[(int)UpgradeType.CarryCapacity] = 2;
        data.pile.Clear();
        var ordered = new[] { Tape(CassetteGenre.Action), Tape(CassetteGenre.Comedy), Tape(CassetteGenre.Action), Tape(CassetteGenre.Comedy) };
        // Pointer selection is covered by VhsCassetteAcceptance using actual input.
        data.hands.AddRange(ordered);
        Call(game, "RefreshHandsVisual");
        Check(data.hands.Select(x => x.id).SequenceEqual(ordered.Select(x => x.id)), "Inventory preserves selection order at capacity 4");
        checks.Add("Inventory order and capacity 4");

        var actionShelf = Shelf(game, CassetteGenre.Action);
        int money = data.totalMoney;
        Call(game, "InteractWithShelf", actionShelf);
        Check(data.totalMoney == money + 1 && data.shelves[0].slots[0].cassette.id == ordered[0].id, "Correct placement uses first slot and pays");
        Call(game, "InteractWithShelf", actionShelf);
        Check(data.totalMoney == money + 1 && data.shelves[0].slots[1].cassette.isMisplaced, "Wrong genre stays on shelf without payment");
        checks.Add("Correct and misplaced sorting");
        data.hands.Clear();
        Call(game, "OpenShelfBrowser", actionShelf);
        Call(game, "TakeShelfSlot", 1);
        Call(game, "TakeShelfSlot", 0);
        Check(data.hands.Count == 2 && data.hands[0].genre == CassetteGenre.Comedy, "Can take multiple selected tapes in order");
        Call(game, "InteractWithShelf", actionShelf); // Wrong comedy.
        Call(game, "InteractWithShelf", actionShelf); // Correct action, already rewarded.
        Check(data.totalMoney == money + 1, "Placing the same tape again cannot farm money");
        checks.Add("Shelf selection, multiple pickups, no reward farming");

        ResetOrder(game, CassetteGenre.Action, CassetteGenre.Comedy);
        var activeId = data.visitors[0].id;
        money = data.totalMoney;
        Call(game, "DeliverCassette", Tape(CassetteGenre.Action), activeId, false);
        Check(data.totalMoney == money, "Partial orders are unpaid");
        Call(game, "DeliverCassette", Tape(CassetteGenre.Comedy), activeId, false);
        Check(data.totalMoney == money + 5 && data.dayStats.completedOrders == 1, "Completed diverse order pays rounded config formula");
        checks.Add("Correct multi-genre order and payout");
        ResetOrder(game, CassetteGenre.Action);
        data.visitors.Add(Visitor(CassetteGenre.Comedy));
        string queuedId = data.visitors[1].id;
        money = data.totalMoney;
        int failures = data.dayStats.failedOrders;
        Call(game, "DeliverCassette", Tape(CassetteGenre.Comedy), data.visitors[0].id, false);
        Check(data.visitors.Count == 1 && data.visitors[0].id == queuedId && data.dayStats.failedOrders == failures + 1 && data.totalMoney == money,
            "Wrong delivery fails immediately, promotes queue, no payment");
        checks.Add("Wrong tape failure and queue promotion");
        data.visitors[0].patienceRemaining = 0.01f;
        Call(game, "UpdateVisitors", 0.02f);
        Check(data.visitors.Count == 0 && data.totalMoney == money, "Impatient customer leaves without payment");
        checks.Add("Visitor timeout without payment");
        for (int i = 0; i < 12; i++) Call(game, "AddVisitor");
        Check(data.visitors.Count == 8 && data.visitors.All(x => x.TotalCount() <= 3), "Eight visible visitors and day 1 small orders");
        checks.Add("Queue cap and initial order difficulty");

        data.pile.Clear();
        for (int i = 0; i < 40; i++) data.pile.Add(Tape(CassetteGenre.Action));
        data.machineOverflow = 0;
        Call(game, "ProduceCassette");
        Check(data.pile.Count == 40 && data.machineOverflow == 1, "Machine retains overflow");
        var identity = Tape(CassetteGenre.Comedy);
        identity.placementRewardClaimed = true;
        Call(game, "ReturnCassetteToPile", identity);
        Check(data.machineStoredCassettes[0].id == identity.id, "Returned cassette identity is preserved when basket is full");
        data.pile.RemoveAt(0);
        data.machineTimer = 9;
        data.overflowDrainTimer = 0;
        Call(game, "UpdateMachine", 0.1f);
        Check(data.pile.Last().id == identity.id && data.machineOverflow == 1, "Identity cassette drains before unseen generated backlog");
        checks.Add("Full basket, machine backlog, preserved identity");

        var assistantTape = Tape(CassetteGenre.Action);
        data.assistantHeldCassette = assistantTape;
        data.hands.Add(Tape(CassetteGenre.Comedy));
        Call(game, "SaveNow", false);
        game.ContinueGame();
        data = game.CurrentSave;
        Check(data.hands.Count == 1 && data.machineStoredCassettes.Any(x => x.id == assistantTape.id), "Save/resume preserves player and assistant inventory");
        checks.Add("Pause-save-resume retains inventories");
        Call(game, "UpdateDay", 481f);
        Check(game.CurrentPhase == GamePhase.DayResults && data.hands.Count == 0, "Shift immediately ends and returns hands");
        Check(VhsSaveSystem.Load().phase == GamePhase.DayResults, "Results autosaved");
        checks.Add("Immediate timer end, hand return, results autosave");
        Call(game, "ProceedToEvening");
        Call(game, "ReceiveForeignCassette");
        Call(game, "ReceiveForeignCassette");
        Check(data.hands.Count(x => x.isForeign) == 1 && VhsSaveSystem.Load().foreignCassetteReceivedToday, "Exactly one guaranteed foreign cassette and evening autosave");
        Call(game, "BeginNight");
        Call(game, "InteractWithDoor");
        Check(data.currentDayIndex == 1 && game.CurrentPhase == GamePhase.NightPlay, "Door locked until viewing");
        MovePlayerToTelevision(game);
        Call(game, "InteractWithTelevision");
        Check(game.CurrentPhase == GamePhase.NightCutscene, "Television starts cutscene");
        checks.Add("Evening cassette, night transition, locked door, TV cutscene");
        // Completing the playback itself is tested by FinishPlayback after the real coroutine finishes.
        File.WriteAllText("Temp/verification/acceptance.json", JsonUtility.ToJson(new Report { checks = checks.ToArray(), passed = checks.Count }, true));
        return new { passed = checks.Count, checks, phase = game.CurrentPhase.ToString(), frame = Time.frameCount };
    }

    [Serializable] private class Report { public int passed; public string[] checks; }

    public static object FinishPlayback()
    {
        var game = UnityEngine.Object.FindAnyObjectByType<VhsGameController>();
        var button = (UnityEngine.UI.Button)Field(game, "cutsceneContinueButton");
        Check(button.gameObject.activeSelf, "Actual playback coroutine has finished revealing lore");
        button.onClick.Invoke();
        Check(game.CurrentSave.foreignCassetteWatchedToday && game.CurrentSave.hands.All(x => !x.isForeign), "Viewed tape consumed");
        MovePlayerToTelevision(game);
        Call(game, "InteractWithTelevision");
        Check(game.CurrentPhase == GamePhase.NightPlay, "Event does not repeat");
        int money = game.CurrentSave.totalMoney;
        int pile = game.CurrentSave.pile.Count;
        int machine = game.CurrentSave.machineOverflow;
        Call(game, "InteractWithDoor");
        Check(game.CurrentSave.currentDayIndex == 2 && game.CurrentPhase == GamePhase.MorningPrep && game.CurrentSave.totalMoney == money &&
            game.CurrentSave.pile.Count == pile && game.CurrentSave.machineOverflow == machine, "Door advances to day two with persistent economy and backlog");
        Check(game.CurrentSave.upgradeLevels[(int)UpgradeType.CarryCapacity] == 2, "Upgrade retained between days");
        return new { passed = 4, checks = new[] { "Real playback finishes", "Tape consumed and event cannot repeat", "Door -> morning day 2", "Economy, upgrades, basket and machine persisted" } };
    }

    public static object TelevisionRequiresFrontApproach()
    {
        Check(Application.isPlaying && !string.IsNullOrEmpty(VhsSaveSystem.EditorSaveDirectory), "Run in Play Mode with an isolated save root");
        var game = UnityEngine.Object.FindAnyObjectByType<VhsGameController>();
        game.NewGame();
        game.StartDay();
        Call(game, "EndDay");
        Call(game, "ProceedToEvening");
        Call(game, "ReceiveForeignCassette");

        var player = (Transform)Field(game, "player");
        var point = (Transform)Field(game, "televisionPoint");
        var footprint = point.parent.GetComponent<BoxCollider2D>().bounds;
        Vector2 rear = new Vector2(footprint.center.x, footprint.max.y + 0.35f);
        Check((bool)Call(game, "CanPlayerStand", rear) && (bool)Call(game, "CanPlayerStand", (Vector2)point.position),
            "Both comparison points are walkable");

        player.position = rear;
        Call(game, "Update");
        Check(game.CurrentPhase == GamePhase.EveningPrep && !(bool)Call(game, "CanReachTelevision", 2f),
            "A rear approach cannot trigger night, even if in range");
        Call(game, "BeginNight");
        Call(game, "FindNearestInteraction");
        var nearest = Field(game, "nearestInteraction");
        Check(nearest == null || (Transform)nearest.GetType().GetField("point").GetValue(nearest) != point,
            "No television prompt behind the cabinet");
        Call(game, "InteractWithTelevision");
        Check(game.CurrentPhase == GamePhase.NightPlay, "Television cannot start playback from behind");

        Call(game, "SetPhase", GamePhase.EveningPrep, true);
        MovePlayerToTelevision(game);
        Call(game, "Update");
        Check(game.CurrentPhase == GamePhase.NightPlay, "Front approach starts night");
        Call(game, "FindNearestInteraction");
        Call(game, "Interact");
        Check(game.CurrentPhase == GamePhase.NightCutscene, "Interacting in front starts playback");
        Call(game, "FinishNightCutscene");
        return new { passed = true };
    }

    public static object ShowUpgrades()
    {
        var game = UnityEngine.Object.FindAnyObjectByType<VhsGameController>();
        game.CurrentSave.totalMoney = 300;
        Call(game, "OpenUpgradeMenu");
        return new { phase = game.CurrentPhase.ToString() };
    }

    public static object AssistantDepthMatchesPlayer()
    {
        Check(Application.isPlaying && !string.IsNullOrEmpty(VhsSaveSystem.EditorSaveDirectory), "Run in Play Mode with an isolated save root");
        var game = UnityEngine.Object.FindAnyObjectByType<VhsGameController>();
        game.NewGame();
        game.CurrentSave.totalMoney = 180;
        Check(game.TryPurchaseUpgrade(UpgradeType.CounterAssistant, 1), "Hire the starter assistant");
        game.StartDay();

        var assistant = (GameObject)Field(game, "assistantObject");
        var player = (Transform)Field(game, "player");
        var assistantGroup = (UnityEngine.Rendering.SortingGroup)Field(game, "assistantDepthGroup");
        var playerGroup = (UnityEngine.Rendering.SortingGroup)Field(game, "playerDepthGroup");
        var held = (SpriteRenderer)Field(game, "assistantHandCassetteRenderer");
        Check(held.GetComponentInParent<UnityEngine.Rendering.SortingGroup>(true) == assistantGroup,
            "The carried tape follows the assistant's sorting group");
        var television = ((Transform)Field(game, "televisionPoint")).parent;
        var actionShelf = Shelf(game, CassetteGenre.Action);
        var shelf = (GameObject)actionShelf.GetType().GetField("root").GetValue(actionShelf);
        foreach (var fixture in new[] { television, shelf.transform })
        {
            var fixtureGroup = fixture.GetComponent<UnityEngine.Rendering.SortingGroup>();
            var bounds = fixture.GetComponent<BoxCollider2D>().bounds;
            var front = new Vector2(bounds.center.x, bounds.min.y - 0.45f);
            var rear = new Vector2(bounds.center.x, bounds.max.y + 0.35f);
            Check((bool)Call(game, "CanPlayerStand", front) && (bool)Call(game, "CanPlayerStand", rear),
                "Both sides are walkable for " + fixture.name);

            assistant.transform.position = player.position = front;
            Call(game, "UpdateCharacterDepth");
            Check(assistantGroup.sortingLayerID == playerGroup.sortingLayerID && playerGroup.sortingLayerID == fixtureGroup.sortingLayerID &&
                assistantGroup.sortingOrder == playerGroup.sortingOrder && assistantGroup.sortingOrder > fixtureGroup.sortingOrder,
                "Assistant and player both appear in front of " + fixture.name);
            assistant.transform.position = player.position = rear;
            Call(game, "UpdateCharacterDepth");
            Check(assistantGroup.sortingOrder == playerGroup.sortingOrder && assistantGroup.sortingOrder < fixtureGroup.sortingOrder,
                "Assistant and player both appear behind " + fixture.name);
        }
        return new { passed = 4 };
    }

    public static object AssistantAsksAndSorts()
    {
        Check(Application.isPlaying && !string.IsNullOrEmpty(VhsSaveSystem.EditorSaveDirectory), "Run in Play Mode with an isolated save root");
        var game = UnityEngine.Object.FindAnyObjectByType<VhsGameController>();
        game.NewGame();
        var data = game.CurrentSave;
        data.totalMoney = 180;
        Check(game.TryPurchaseUpgrade(UpgradeType.CounterAssistant, 1), "Hire the starter assistant");
        game.StartDay();

        var assistant = (GameObject)Field(game, "assistantObject");
        var held = (SpriteRenderer)Field(game, "assistantHandCassetteRenderer");
        var counter = (Transform)Field(game, "counterPoint");

        var visitor = Visitor(CassetteGenre.Action, CassetteGenre.Comedy);
        visitor.hasReadOrder = false;
        data.visitors.Clear();
        data.visitors.Add(visitor);
        var action = data.shelves.First(shelf => shelf.genre == CassetteGenre.Action);
        var comedy = data.shelves.First(shelf => shelf.genre == CassetteGenre.Comedy);
        var forbidden = Tape(CassetteGenre.Action);
        forbidden.isForeign = true;
        action.slots[0] = new ShelfSlotData { occupied = true, cassette = forbidden };
        action.slots[1] = new ShelfSlotData { occupied = true, cassette = Tape(CassetteGenre.Action) };
        comedy.slots[0] = new ShelfSlotData { occupied = true, cassette = Tape(CassetteGenre.Comedy) };
        var floor = new FloorCassetteData { cassette = Tape(CassetteGenre.Action), x = 10.5f, y = -5.3f };
        data.floorCassettes.Add(floor);

        void TickUntil(Func<bool> condition, string description)
        {
            for (int step = 0; step < 2400 && !condition(); step++) Call(game, "UpdateAssistant", 0.05f);
            Check(condition(), description);
        }

        Call(game, "UpdateAssistant", 0.05f);
        Check(!visitor.hasReadOrder && action.slots[1].occupied, "Order remains unknown while the assistant is walking to the counter");
        TickUntil(() => visitor.hasReadOrder, "Assistant asks the current visitor");
        Check(Vector2.Distance(assistant.transform.position, counter.position) < 0.02f && action.slots[1].occupied,
            "Assistant only learns the order at the counter, before fetching");
        TickUntil(() => visitor.RemainingCount() == 1, "Assistant delivers one requested tape");
        Check(data.floorCassettes.Contains(floor) && action.slots[0].cassette == forbidden && !action.slots[1].occupied,
            "Assistant ignores floor and foreign tapes while serving");
        TickUntil(() => data.dayStats.completedOrders == 1, "Assistant delivers the other requested genre");

        TickUntil(() => data.assistantHeldFloorCassette == floor, "Assistant picks up the floor cassette outside the old movement bounds");
        Check(!data.floorCassettes.Contains(floor) && held.gameObject.activeInHierarchy && held.sprite == VhsSpriteFactory.Cassette(floor.cassette.genre),
            "Picked up floor tape appears in hand and is no longer available to the player");
        data.visitorSpawnTimer = 0.01f;
        Call(game, "UpdateDay", 0.05f);
        var next = data.visitors.Single();
        Check(data.assistantHeldFloorCassette == floor && !next.hasReadOrder, "Visitor arrives without interrupting the carried tape");
        TickUntil(() => action.slots.Any(slot => slot.cassette == floor.cassette), "Assistant shelves the tape before changing tasks");
        Check(!next.hasReadOrder && !data.floorCassettes.Contains(floor) && !held.gameObject.activeSelf,
            "Finishes sorting and hides the held tape before asking the visitor");
        TickUntil(() => next.hasReadOrder, "Assistant approaches and asks the new visitor after sorting");
        data.visitors.Clear();

        var player = (Transform)Field(game, "player");
        player.position = new Vector3(-2f, -0.6f, 0f);
        data.hands.Add(Tape(CassetteGenre.Action));
        Call(game, "DropHeldCassette");
        floor = data.floorCassettes.Single();
        TickUntil(() => data.assistantHeldFloorCassette == floor, "Assistant picks up a tape dropped by the player");
        Call(game, "SaveNow", false);
        game.ContinueGame();
        data = game.CurrentSave;
        Check(data.assistantHeldFloorCassette == null && data.floorCassettes.Count(tape => tape.cassette.id == floor.cassette.id) == 1 &&
            data.floorCassettes[0].x == floor.x && data.floorCassettes[0].y == floor.y,
            "Loading a save during sorting restores the single tape to its original floor position");

        action = data.shelves.First(shelf => shelf.genre == CassetteGenre.Action);
        comedy = data.shelves.First(shelf => shelf.genre == CassetteGenre.Comedy);
        foreach (var slot in comedy.slots) { slot.occupied = true; slot.cassette = Tape(CassetteGenre.Comedy); }
        data.floorCassettes.Insert(0, new FloorCassetteData { cassette = Tape(CassetteGenre.Comedy), x = -2f, y = -3f });
        data.floorCassettes.Insert(0, new FloorCassetteData { cassette = Tape(CassetteGenre.Drama), x = -3f, y = -3f });
        int money = data.totalMoney;
        TickUntil(() => action.slots.Any(slot => slot.cassette?.id == floor.cassette.id), "Assistant sorts into the matching shelf despite full or locked shelves");
        var sorted = action.slots.Single(slot => slot.cassette?.id == floor.cassette.id).cassette;
        Check(data.floorCassettes.Count == 2 && data.assistantHeldFloorCassette == null && sorted.placementRewardClaimed &&
            data.totalMoney == money + game.Config.correctShelfReward, "Sorted cassette preserves identity and receives its one-time reward");
        return new { passed = true, checks = new[] { "Ask at counter before fetching", "Deliver requested genres", "Sort tapes dropped by the player",
            "Finish sorting before asking a new visitor", "Restore carried tape after reload", "Full and locked shelves are skipped" } };
    }

    public static object AssistantDeliversLooseTapesDirectly()
    {
        Check(Application.isPlaying && !string.IsNullOrEmpty(VhsSaveSystem.EditorSaveDirectory), "Run in Play Mode with an isolated save root");
        var game = UnityEngine.Object.FindAnyObjectByType<VhsGameController>();
        foreach (bool fromFloor in new[] { false, true })
        {
            string source = fromFloor ? "floor" : "machine pile";
            game.NewGame();
            var data = game.CurrentSave;
            data.totalMoney = 180;
            Check(game.TryPurchaseUpgrade(UpgradeType.CounterAssistant, 1), "Hire the starter assistant");
            game.StartDay();
            ResetOrder(game, CassetteGenre.Action);
            var visitor = data.visitors[0];
            visitor.hasReadOrder = false;
            data.pile.Clear();
            var other = Tape(CassetteGenre.Comedy);
            var requested = Tape(CassetteGenre.Action);
            data.pile.Add(other);
            var action = data.shelves.First(shelf => shelf.genre == CassetteGenre.Action);
            if (fromFloor)
            {
                foreach (var slot in action.slots)
                {
                    slot.occupied = true;
                    slot.cassette = Tape(CassetteGenre.Comedy);
                    slot.cassette.isMisplaced = true;
                }
                ((Transform)Field(game, "player")).position = new Vector3(2f, -0.4f, 0f);
                data.hands.Add(requested);
                Call(game, "DropHeldCassette");
            }
            else data.pile.Add(requested);

            bool CarryingRequested() => fromFloor ? data.assistantHeldFloorCassette?.cassette == requested : data.assistantHeldCassette == requested;
            for (int step = 0; step < 900 && !CarryingRequested(); step++) Call(game, "UpdateDay", 0.05f);
            var held = (SpriteRenderer)Field(game, "assistantHandCassetteRenderer");
            Check(visitor.hasReadOrder && CarryingRequested() && held.gameObject.activeInHierarchy,
                "Assistant asks, collects and shows the requested tape from " + source);
            var route = (List<Vector2>)Field(game, "assistantPath");
            var counter = (Transform)Field(game, "counterPoint");
            Check(route.Count > 0 && Vector2.Distance(route[route.Count - 1], counter.position) < 0.001f,
                "After picking up from " + source + ", the destination is the counter, not the shelf");
            for (int step = 0; step < 600 && data.dayStats.completedOrders == 0; step++) Call(game, "UpdateDay", 0.05f);
            Check(data.dayStats.completedOrders == 1 && data.dayStats.correctlyShelved == 0 && data.pile.Contains(other) &&
                !data.pile.Contains(requested) && !data.floorCassettes.Any(tape => tape.cassette == requested) &&
                !action.slots.Any(slot => slot.cassette == requested) && !CarryingRequested() && !held.gameObject.activeSelf,
                "Direct delivery consumes only the requested tape without shelving: " + source);
        }
        return new { passed = 2, sources = new[] { "machine pile", "floor" } };
    }

    public static object AssistantCarriesTapeAndResumesQuickly()
    {
        Check(Application.isPlaying && !string.IsNullOrEmpty(VhsSaveSystem.EditorSaveDirectory), "Run in Play Mode with an isolated save root");
        var game = UnityEngine.Object.FindAnyObjectByType<VhsGameController>();
        game.NewGame();
        var data = game.CurrentSave;
        data.totalMoney = 1000;
        for (int level = 1; level <= 4; level++)
            Check(game.TryPurchaseUpgrade(UpgradeType.CounterAssistant, level), "Purchase assistant tier " + level);
        game.StartDay();
        Check((float)Field(game, "assistantDeliveryCooldown") == 0f, "First order has no previous delivery cooldown");
        ResetOrder(game, CassetteGenre.Action, CassetteGenre.Action);
        var visitor = data.visitors[0];
        visitor.hasReadOrder = false;
        var action = data.shelves.First(shelf => shelf.genre == CassetteGenre.Action);
        var first = Tape(CassetteGenre.Action);
        var second = Tape(CassetteGenre.Action);
        action.slots[0] = new ShelfSlotData { occupied = true, cassette = first };
        action.slots[1] = new ShelfSlotData { occupied = true, cassette = second };

        var assistant = (GameObject)Field(game, "assistantObject");
        var body = (SpriteRenderer)Field(game, "assistantRenderer");
        var held = (SpriteRenderer)Field(game, "assistantHandCassetteRenderer");
        var playerHand = (SpriteRenderer)Field(game, "handCassetteRenderer");
        Check(!held.gameObject.activeSelf && held.transform.parent == assistant.transform && held.sortingOrder > body.sortingOrder &&
            held.transform.localPosition == playerHand.transform.localPosition && held.transform.localScale == playerHand.transform.localScale,
            "Assistant starts empty with the same hand pose as the player and the cassette above the body");

        const float tick = 1f / 60f;
        for (int step = 0; step < 1800 && data.assistantHeldCassette != first; step++) Call(game, "UpdateAssistant", tick);
        Check(data.assistantHeldCassette == first && held.gameObject.activeInHierarchy && held.sprite == VhsSpriteFactory.Cassette(first.genre),
            "Shelf pickup shows the correct cassette in the assistant's hand");
        for (int step = 0; step < 1800 && visitor.RemainingCount() == 2; step++) Call(game, "UpdateAssistant", tick);
        Check(visitor.RemainingCount() == 1 && data.assistantHeldCassette == null && !held.gameObject.activeSelf,
            "Delivery clears the carried item and its display");

        Vector3 deliveredAt = assistant.transform.position;
        int waitTicks = 0;
        while (waitTicks < 100 && assistant.transform.position == deliveredAt)
        {
            Call(game, "UpdateAssistant", tick);
            waitTicks++;
        }
        float wait = waitTicks * tick;
        Check(wait >= 1f - tick && wait <= 1.15f, "An available next delivery starts after about one second; actual " + wait);
        for (int step = 0; step < 1800 && data.assistantHeldCassette != second; step++) Call(game, "UpdateAssistant", tick);
        Check(data.assistantHeldCassette == second && held.gameObject.activeInHierarchy, "Next pickup shows the cassette again");
        Call(game, "EndDay");
        Check(data.assistantHeldCassette == null && !held.gameObject.activeSelf, "Ending a shift returns the cassette and clears its display");
        return new { secondsBeforeNextTrip = wait };
    }

    public static object ShelfAccessFromEverySide()
    {
        Check(Application.isPlaying && !string.IsNullOrEmpty(VhsSaveSystem.EditorSaveDirectory), "Run in Play Mode with an isolated save root");
        var game = UnityEngine.Object.FindAnyObjectByType<VhsGameController>();
        game.NewGame();
        game.StartDay();
        var data = game.CurrentSave;
        var shelf = Shelf(game, CassetteGenre.Action);
        var footprint = (BoxCollider2D)shelf.GetType().GetField("footprint").GetValue(shelf);
        var bounds = footprint.bounds;
        var shadow = footprint.transform.Find("Painted Shadow").GetComponent<SpriteRenderer>();
        var marker = (SpriteRenderer)Field(game, "interactionHalo");
        var defaultScale = marker.transform.localScale;
        var player = (Transform)Field(game, "player");
        var browser = (GameObject)Field(game, "shelfBrowserPanel");
        var action = data.shelves.First(item => item.genre == CassetteGenre.Action);
        var approaches = new[]
        {
            new Vector2(bounds.min.x - 0.5f, bounds.center.y), new Vector2(bounds.max.x + 0.5f, bounds.center.y),
            new Vector2(bounds.center.x, bounds.min.y - 0.5f), new Vector2(bounds.center.x, bounds.max.y + 0.5f)
        };

        foreach (var position in approaches)
        {
            Check((bool)Call(game, "CanPlayerStand", position), "Expected a walkable shelf approach: " + position);
            player.position = position;
            var tape = Tape(CassetteGenre.Action);
            action.slots[0] = new ShelfSlotData { occupied = true, cassette = tape };
            Call(game, "FindNearestInteraction");
            Call(game, "UpdateInteractionPrompt");
            Check(marker.gameObject.activeSelf && marker.sprite == shadow.sprite &&
                Vector3.Distance(marker.bounds.center, shadow.bounds.center) < 0.001f &&
                Vector3.Distance(marker.bounds.size, shadow.bounds.size) < 0.001f,
                "Highlight covers the whole shelf shadow from " + position);
            Call(game, "Interact");
            Check(browser.activeSelf && !marker.gameObject.activeSelf, "Shelf opens and hides highlight from " + position);
            Call(game, "TakeShelfSlot", 0);
            Check(data.hands.Count == 1 && data.hands[0] == tape, "Take cassette from " + position);
            browser.SetActive(false);
            data.hands.Clear();
        }
        var counter = (Transform)Field(game, "counterPoint");
        player.position = counter.position;
        Call(game, "FindNearestInteraction");
        Call(game, "UpdateInteractionPrompt");
        Check(marker.gameObject.activeSelf && marker.transform.position == counter.position &&
            Vector3.Distance(marker.transform.localScale, defaultScale) < 0.001f, "Other interactions retain the original point highlight");
        return new { passed = approaches.Length };
    }

    public static object UpgradesAssistantAndFourDays()
    {
        var game = UnityEngine.Object.FindAnyObjectByType<VhsGameController>();
        VhsSaveSystem.EditorSaveDirectory = Path.GetFullPath("Temp/verification/upgrade-save");
        game.NewGame();
        var data = game.CurrentSave;
        data.totalMoney = 10000;
        for (int i = 0; i < 10; i++)
        {
            UpgradeType upgrade = (UpgradeType)i;
            var track = game.Config.GetTrack(upgrade);
            for (int level = 1; level < track.values.Count; level++) Call(game, "PurchaseUpgrade", upgrade);
            Check(data.upgradeLevels[i] == track.values.Count - 1, "Purchase max level " + upgrade);
        }
        Check(data.shelves.All(x => x.slots.Count == 60), "All four shelves expanded to 60 slots");
        Check(((IEnumerable)Call(game, "UnlockedGenres")).Cast<object>().Count() == 4, "Drama and audio both unlocked");
        int money = data.totalMoney;
        Call(game, "PurchaseUpgrade", UpgradeType.CarryCapacity);
        Check(data.totalMoney == money, "Maxed upgrade cannot be bought again");
        game.StartDay();
        Call(game, "PurchaseUpgrade", UpgradeType.WalkSpeed);
        Check(data.totalMoney == money, "Upgrades inaccessible during shift");
        data.shelves[0].slots[0] = new ShelfSlotData { occupied = true, cassette = Tape(CassetteGenre.Action) };
        ResetOrder(game, CassetteGenre.Action);
        typeof(VhsGameController).GetField("assistantCooldown", Private).SetValue(game, 0f);
        for (int i = 0; i < 800 && data.dayStats.completedOrders == 0; i++) Call(game, "UpdateAssistant", 0.05f);
        Check(data.dayStats.completedOrders == 1 && data.assistantHeldCassette == null, "Assistant walks around furniture, picks up at shelf, delivers order");
        for (int day = 1; day <= 4; day++)
        {
            Check(data.dayTimeRemaining == 480, "Shift duration fixed on day " + day);
            data.visitors.Clear();
            for (int i = 0; i < 8; i++) Call(game, "AddVisitor");
            int max = game.Config.orderMaximumByDay[day - 1];
            Check(data.visitors.All(x => x.TotalCount() >= 1 && x.TotalCount() <= max), "Order size progression day " + day);
            Check(Mathf.Approximately((float)Call(game, "MachineInterval"), 9f - 0.5f * (day - 1)), "Machine accelerates between days");
            Call(game, "EndDay");
            Call(game, "ProceedToEvening");
            Call(game, "ReceiveForeignCassette");
            Call(game, "BeginNight");
            MovePlayerToTelevision(game);
            Call(game, "InteractWithTelevision");
            Call(game, "FinishNightCutscene");
            Call(game, "InteractWithDoor");
            if (day < 4) game.StartDay();
        }
        Check(data.currentDayIndex == 5 && game.CurrentPhase == GamePhase.MorningPrep, "Four complete day-evening-night cycles");
        Call(game, "SaveNow", false);
        var reloaded = VhsSaveSystem.Load();
        Check(reloaded.currentDayIndex == 5 && reloaded.upgradeLevels.SequenceEqual(data.upgradeLevels), "Four-day progress persisted on disk");
        return new { passed = 8, checks = new[] { "All ten tracks purchased to maximum", "Four genres and 60 shelf slots", "Upgrade phase and max-level guards",
            "Actual assistant path, pickup, delivery", "Four full game cycles", "480-second days", "Order and machine progression", "JSON persistence after day four" } };
    }
}
