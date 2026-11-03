using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using VhsInheritance;

// Regression checks for actual E/Q input, screen-space pointing and persisted floor tapes.
public static class VhsCassetteAcceptance
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    const string ReportPath = "Temp/verification/cassette-acceptance.json";
    static Keyboard testKeyboard, originalKeyboard;
    static Mouse testMouse, originalMouse;
    static InputSettings.BackgroundBehavior originalBackground;
    static InputSettings.EditorInputBehaviorInPlayMode originalEditorInput;
    [Serializable] public sealed class Report { public bool complete; public int passed; public string error; public string[] checks; }
    static object Field(object target, string name) => target.GetType().GetField(name, Private).GetValue(target);
    static object Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, Private).Invoke(target, args);
    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    static void Keys(params Key[] keys) => InputSystem.QueueStateEvent(testKeyboard, new KeyboardState(keys));
    static void Point(Camera camera, Vector3 world) => InputSystem.QueueStateEvent(testMouse, new MouseState { position = camera.WorldToScreenPoint(world) });
    static CassetteData Tape(CassetteGenre genre) => new CassetteData { id = Guid.NewGuid().ToString("N"), genre = genre };

    public static object ConfigureScene()
    {
        Check(!EditorApplication.isPlaying, "Stop Play before updating authored hand anchors");
        var game = UnityEngine.Object.FindAnyObjectByType<VhsGameController>();
        var cover = (SpriteRenderer)Field(game, "handCassetteRenderer");
        var label = (TextMeshPro)Field(game, "handWorldLabel");
        Undo.RecordObjects(new UnityEngine.Object[] { cover.transform, label.transform, label }, "Place VHS in player's hand");
        cover.transform.localPosition = new Vector3(0.48f, 0.36f, 0);
        cover.transform.localScale = Vector3.one * 0.29f;
        label.transform.localPosition = new Vector3(0.62f, 0.59f, 0);
        label.rectTransform.sizeDelta = new Vector2(0.6f, 0.3f);
        label.fontSize = 1.2f;
        var controls = game.GetComponentsInChildren<TextMeshProUGUI>(true).Single(text => text.name == "Controls");
        Undo.RecordObject(controls, "Add cassette drop shortcut");
        controls.text = "WASD ходьба · Q сброс · ПКМ осмотр · Esc пауза";
        EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
        EditorSceneManager.SaveScene(game.gameObject.scene);
        return new { handAnchorSaved = true };
    }

    public static object Prepare()
    {
        Check(!EditorApplication.isPlaying, "Stop Play before Prepare");
        SessionState.SetString("VhsCassetteAcceptance.PreviousRoot", Environment.GetEnvironmentVariable("VHS_TEST_SAVE_ROOT") ?? "");
        SessionState.SetString("VhsCassetteAcceptance.PreviousDirectory", VhsSaveSystem.EditorSaveDirectory ?? "");
        var root = Path.GetFullPath("Temp/verification/cassette-save-" + Guid.NewGuid().ToString("N"));
        Environment.SetEnvironmentVariable("VHS_TEST_SAVE_ROOT", root);
        VhsSaveSystem.EditorSaveDirectory = root;
        return new { isolatedSave = root };
    }

    public static object Restore()
    {
        Check(!EditorApplication.isPlaying, "Stop Play before Restore");
        var root = SessionState.GetString("VhsCassetteAcceptance.PreviousRoot", "");
        Environment.SetEnvironmentVariable("VHS_TEST_SAVE_ROOT", string.IsNullOrEmpty(root) ? null : root);
        var directory = SessionState.GetString("VhsCassetteAcceptance.PreviousDirectory", "");
        VhsSaveSystem.EditorSaveDirectory = string.IsNullOrEmpty(directory) ? null : directory;
        return new { restored = true };
    }

    public static object Run()
    {
        Check(EditorApplication.isPlaying, "Play mode required");
        var game = UnityEngine.Object.FindAnyObjectByType<VhsGameController>();
        Directory.CreateDirectory("Temp/verification");
        File.WriteAllText(ReportPath, JsonUtility.ToJson(new Report()));
        originalKeyboard = Keyboard.current; originalMouse = Mouse.current;
        originalBackground = InputSystem.settings.backgroundBehavior;
        originalEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        testKeyboard = InputSystem.AddDevice<Keyboard>("VHS Acceptance Keyboard");
        testMouse = InputSystem.AddDevice<Mouse>("VHS Acceptance Mouse");
        InputSystem.onAfterUpdate += UseTestInput;
        UseTestInput();
        game.NewGame();
        game.StartCoroutine(Guard(Verify(game)));
        return new { started = true, report = ReportPath };
    }

    static IEnumerator Guard(IEnumerator inner)
    {
        while (true)
        {
            bool more;
            object current = null;
            try { more = inner.MoveNext(); if (more) current = inner.Current; }
            catch (Exception ex)
            {
                RestoreInput();
                File.WriteAllText(ReportPath, JsonUtility.ToJson(new Report { complete = true, error = ex.ToString() }, true));
                yield break;
            }
            if (!more) { RestoreInput(); yield break; }
            yield return current;
        }
    }

    static void UseTestInput()
    {
        testKeyboard.MakeCurrent(); testMouse.MakeCurrent();
    }

    static void RestoreInput()
    {
        InputSystem.onAfterUpdate -= UseTestInput;
        InputSystem.RemoveDevice(testKeyboard); InputSystem.RemoveDevice(testMouse);
        InputSystem.settings.backgroundBehavior = originalBackground;
        InputSystem.settings.editorInputBehaviorInPlayMode = originalEditorInput;
        originalKeyboard?.MakeCurrent(); originalMouse?.MakeCurrent();
    }

    static IEnumerator InputFrames()
    {
        for (int i = 0; i < 6; i++) yield return null;
    }

    static IEnumerator Verify(VhsGameController game)
    {
        var checks = new List<string>();
        game.StartDay();
        var data = game.CurrentSave;
        data.machineTimer = data.visitorSpawnTimer = 999;
        data.visitors.Clear();
        data.upgradeLevels[(int)UpgradeType.CarryCapacity] = 2;
        var player = (Transform)Field(game, "player");
        var camera = (Camera)Field(game, "gameCamera");
        var pile = (Transform)Field(game, "pileVisualRoot");
        var cover = (SpriteRenderer)Field(game, "handCassetteRenderer");
        Check(cover.transform.localPosition.x > 0.3f && cover.transform.localPosition.y < 0.6f && cover.transform.localScale.x < 0.35f,
            "Held tape is at wrist height and does not cover face");
        checks.Add("Authored cassette anchor is beside hand, below face");

        data.pile.Clear();
        var tapes = new[] { Tape(CassetteGenre.Action), Tape(CassetteGenre.Comedy), Tape(CassetteGenre.Action) };
        data.pile.AddRange(tapes);
        Call(game, "RefreshPileVisual");
        yield return new WaitForSecondsRealtime(0.8f);
        var views = pile.GetComponentsInChildren<VhsPileCassette>().ToDictionary(view => view.CassetteId);
        // Separate the covers to exercise selecting the middle tape, rather than list[0].
        for (int i = 0; i < tapes.Length; i++) views[tapes[i].id].SetTarget(new Vector3((i - 1) * 0.9f, 0, 0), i);
        yield return new WaitForSecondsRealtime(0.3f);
        player.position = pile.position + new Vector3(0, 0.6f, 0);
        Point(camera, views[tapes[1].id].transform.position);
        Keys(); yield return InputFrames();
        Check(((VhsPileCassette)Field(game, "hoveredCassette"))?.CassetteId == tapes[1].id, "Pointer highlights the specific middle cover: actual=" +
            Field(game, "hoveredCassette") + ", phase=" + game.CurrentPhase + ", blocked=" + Call(game, "IsBlockingPanelOpen") +
            ", inspect=" + ((GameObject)Field(game, "inspectPanel")).activeSelf + ", mouse=" + Mouse.current.position.ReadValue() +
            ", expected=" + camera.WorldToScreenPoint(views[tapes[1].id].transform.position) + ", hit=" +
            views[tapes[1].id].ContainsPoint(camera.ScreenToWorldPoint(Mouse.current.position.ReadValue())) + ", ui=" +
            Call(game, "PointerOverUi", Mouse.current.position.ReadValue()) + ", player=" + player.position);
        Keys(Key.E); yield return InputFrames();
        Check(data.hands.Count == 1 && data.hands[0].id == tapes[1].id && data.pile.Count == 2,
            "E picks only pointed cassette, even with upgraded capacity");
        Keys(); yield return new WaitForSecondsRealtime(0.3f);
        checks.Add("Real pointer + E picks middle tape by ID, one per press");

        // After restacking, the highest drawn cover must win where covers overlap.
        var remaining = pile.GetComponentsInChildren<VhsPileCassette>().OrderBy(view => view.StackIndex).ToArray();
        var top = remaining.Last();
        Point(camera, top.transform.position);
        Keys(); yield return InputFrames();
        string topId = top.CassetteId;
        Keys(Key.E); yield return InputFrames();
        Check(data.hands.Count == 2 && data.hands[1].id == topId, "Top visible cover wins overlaps and selection order is preserved");
        Keys(); yield return new WaitForSecondsRealtime(0.3f);
        checks.Add("Overlap follows sprite drawing order; hands keep chosen order");

        var last = pile.GetComponentsInChildren<VhsPileCassette>().Single();
        Point(camera, last.transform.position);
        player.position = Vector3.zero;
        Keys(); yield return InputFrames();
        Keys(Key.E); yield return InputFrames();
        Check(data.hands.Count == 2 && data.pile.Count == 1, "E cannot pick a distant cassette");
        Keys(); yield return InputFrames();
        player.position = new Vector3(0, -0.85f, 0);
        string droppedId = data.hands[0].id;
        Keys(Key.Q); yield return InputFrames();
        Check(data.hands.Count == 1 && data.hands[0].id == topId && data.floorCassettes.Single().cassette.id == droppedId,
            "Q drops first carried cassette on floor without losing remaining hands");
        Keys(); yield return new WaitForSecondsRealtime(0.7f);
        var floor = data.floorCassettes.Single();
        var floorView = game.GetComponentsInChildren<VhsPileCassette>().Single(view => view.CassetteId == droppedId);
        Check(Vector2.Distance(player.position, floorView.transform.position) < 0.8f &&
            Vector2.Distance(floorView.transform.position, new Vector2(floor.x, floor.y)) < 0.01f,
            "Dropped tape lands beside player at saved position");
        checks.Add("Distance gates pickup; real Q drops upper tape at reachable floor position");

        Call(game, "SaveNow", false);
        game.ContinueGame();
        yield return new WaitForSecondsRealtime(0.3f);
        data = game.CurrentSave;
        Check(data.floorCassettes.Single().cassette.id == droppedId && data.hands.Single().id == topId,
            "Save/load preserves floor tape and carried tape independently");
        floorView = game.GetComponentsInChildren<VhsPileCassette>().Single(view => view.CassetteId == droppedId);
        Point(camera, floorView.transform.position);
        Keys(); yield return InputFrames();
        Keys(Key.E); yield return InputFrames();
        Check(data.floorCassettes.Count == 0 && data.hands.Count == 2 && data.hands[1].id == droppedId,
            "Floor tape can be selected and retrieved after loading");
        Keys(); yield return InputFrames();
        checks.Add("Saved floor position/identity reload and E retrieves same tape");

        Call(game, "TogglePause");
        Keys(Key.Q); yield return InputFrames();
        Check(data.hands.Count == 2 && data.floorCassettes.Count == 0, "Q does not mutate inventory while paused");
        Keys(); yield return InputFrames();
        Call(game, "TogglePause");
        checks.Add("Pause blocks Q");

        data.hands.Clear();
        var visitor = new VisitorData { id = "progress-visitor", patienceRemaining = 999 };
        visitor.totalByGenre[0] = visitor.remainingByGenre[0] = 2;
        visitor.totalByGenre[1] = visitor.remainingByGenre[1] = 1;
        data.visitors.Clear(); data.visitors.Add(visitor);
        Call(game, "InteractWithCounter");
        Check(((string)Call(game, "BuildOrderHudText")).Contains("Боевик: 0/2") &&
            ((string)Call(game, "BuildOrderHudText")).Contains("Комедия: 0/1"), "Read order starts at zero delivered");
        data.hands.Add(Tape(CassetteGenre.Action));
        Call(game, "InteractWithCounter");
        Check(((string)Call(game, "BuildOrderHudText")).Contains("Боевик: 1/2"), "Actual delivery raises HUD to 1/2");
        Call(game, "DeliverCassette", Tape(CassetteGenre.Comedy), visitor.id, true);
        Check(((string)Call(game, "BuildOrderHudText")).Contains("Комедия: 1/1"), "Assistant delivery completes its genre counter");
        Call(game, "SaveNow", false); game.ContinueGame();
        Check(((string)Call(game, "BuildOrderHudText")).Contains("Боевик: 1/2"), "Delivery progress survives loading");
        data = game.CurrentSave;
        data.hands.Add(Tape(CassetteGenre.Action)); Call(game, "InteractWithCounter");
        Check(data.visitors.Count == 0 && data.dayStats.completedOrders == 1, "Final cassette completes and pays for order");
        checks.Add("HUD 0/2 -> 1/2 and 0/1 -> 1/1; assistant/load/final payout agree");

        data.hands.Add(Tape(CassetteGenre.Action)); Keys(Key.Q);
        yield return InputFrames();
        Keys(); yield return InputFrames();
        string overnightId = data.floorCassettes.Single().cassette.id;
        Call(game, "EndDay"); Call(game, "ProceedToEvening"); Call(game, "ReceiveForeignCassette");
        int hands = data.hands.Count;
        Keys(Key.Q); yield return InputFrames();
        Check(data.hands.Count == hands && data.hands.Any(tape => tape.isForeign), "Q cannot discard evening story cassette");
        Keys(); yield return InputFrames();
        Call(game, "SetPhase", GamePhase.NightPlay, false);
        data.foreignCassetteWatchedToday = true; Call(game, "InteractWithDoor"); game.StartDay();
        Check(data.floorCassettes.Single().cassette.id == overnightId, "Floor tape survives next day");
        checks.Add("Floor tape remains across days; foreign cassette is protected outside shift");

        File.WriteAllText(ReportPath, JsonUtility.ToJson(new Report { complete = true, passed = checks.Count, checks = checks.ToArray() }, true));
    }
}
