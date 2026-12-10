using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using VhsInheritance;

public static class VhsSceneAcceptance
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    const string PoseFile = "Temp/verification/authored-poses.txt";
    [Serializable] public class Pose { public string path; public Vector3 position; public float size; }
    [Serializable] public class Poses { public Pose[] items; public int originalSprites; public Vector3 spawn; }
    static object Field(object game, string name) => game.GetType().GetField(name, Private).GetValue(game);
    static object Call(object game, string name, params object[] args) => game.GetType().GetMethod(name, Private).Invoke(game, args);
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    public static object Prepare()
    {
        Check(!EditorApplication.isPlaying, "Stop Play before Prepare");
        EditorSceneManager.OpenScene(VhsInheritance.Editor.VhsPrototypeBuilder.ScenePath);
        var game = UnityEngine.Object.FindAnyObjectByType<VhsGameController>();
        string[] names = { "World/Боевик Shelf", "World/Mystic Machine", "World/Individual Cassette Pile", "World/Television", "World/Counter", "World/Initial Player Spawn", "Main Camera" };
        var poses = new Poses { items = names.Select(n => new Pose { path = n, position = game.transform.Find(n).position,
            size = n == "Main Camera" ? game.transform.Find(n).GetComponent<Camera>().orthographicSize : 0 }).ToArray(), originalSprites = game.GetComponentsInChildren<SpriteRenderer>(true).Length };
        Directory.CreateDirectory("Temp/verification");
        File.WriteAllLines(PoseFile, poses.items.Select(x => x.path + "|" + x.position.x.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" + x.position.y.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" + x.position.z.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" + x.size.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        foreach (var pose in poses.items) game.transform.Find(pose.path).position += new Vector3(0.3f, 0.2f, 0);
        game.transform.Find("Main Camera").GetComponent<Camera>().orthographicSize = 7f;
        EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
        EditorSceneManager.SaveScene(game.gameObject.scene);
        EditorSceneManager.OpenScene(VhsInheritance.Editor.VhsPrototypeBuilder.ScenePath);
        System.Environment.SetEnvironmentVariable("VHS_TEST_SAVE_ROOT", Path.GetFullPath("Temp/verification/editability-" + Guid.NewGuid().ToString("N")));
        VhsSaveSystem.EditorSaveDirectory = System.Environment.GetEnvironmentVariable("VHS_TEST_SAVE_ROOT");
        return new { savedAndReopened = true, originalSprites = poses.originalSprites };
    }
    public static object Run()
    {
        var game = UnityEngine.Object.FindAnyObjectByType<VhsGameController>();
        Check(game != null && game.CurrentSave != null, "Authored controller initializes after scene reload");
        var poses = ReadPoses();
        foreach (var pose in poses.items.Where(x => x.path != "World/Initial Player Spawn"))
            Check(Vector3.Distance(game.transform.Find(pose.path).position, pose.position + new Vector3(0.3f, 0.2f, 0)) < 0.001f, "Moved object remains moved: " + pose.path);
        var camera = (Camera)Field(game, "gameCamera");
        Check(camera.orthographicSize == 7f, "Authored camera size remains 7");
        Check(Vector3.Distance(((Transform)Field(game, "player")).position, game.transform.Find("World/Initial Player Spawn").position) < 0.001f, "New game uses moved spawn");
        var pile = (Transform)Field(game, "pileVisualRoot");
        Check(pile.childCount == game.CurrentSave.pile.Count + 1, "Dynamic pile and authored interaction remain in same root");
        Check(pile.GetComponentsInChildren<VhsPileCassette>().All(x => Mathf.Abs(x.transform.localPosition.x) < 1.3f), "Cassette positions use moved pile root");
        Check(UnityEngine.Object.FindObjectsByType<Canvas>().Length == 1, "UI is not duplicated at runtime");
        ((UnityEngine.UI.Button)Field(game, "startDayButton")).onClick.Invoke();
        Check(game.CurrentPhase == GamePhase.DayPlay, "Authored start button listener survives reopening");
        game.CurrentSave.foreignCassetteReceivedToday = true;
        Call(game, "SetPhase", GamePhase.NightPlay, true);
        ((Transform)Field(game, "player")).position = ((Transform)Field(game, "televisionPoint")).position;
        Call(game, "InteractWithTelevision");
        return new { passed = 8, zoomStarted = true };
    }
    public static object Finish()
    {
        var game = UnityEngine.Object.FindAnyObjectByType<VhsGameController>();
        var camera = (Camera)Field(game, "gameCamera");
        var screen = (Transform)Field(game, "televisionScreen");
        Check(Vector2.Distance(camera.transform.position, screen.position) < 0.02f, "Camera zoom follows moved TV screen");
        Call(game, "FinishNightCutscene");
        var poses = ReadPoses();
        var home = poses.items.First(x => x.path == "Main Camera");
        Check(Vector3.Distance(camera.transform.position, home.position + new Vector3(0.3f, 0.2f, 0)) < 0.001f && camera.orthographicSize == 7f, "Camera returns to authored pose and size");
        return new { passed = 2 };
    }
    public static object Restore()
    {
        Check(!EditorApplication.isPlaying, "Stop Play before Restore");
        var game = UnityEngine.Object.FindAnyObjectByType<VhsGameController>();
        var poses = ReadPoses();
        foreach (var pose in poses.items)
        {
            var t = game.transform.Find(pose.path);
            t.position = pose.position;
            if (pose.size != 0) t.GetComponent<Camera>().orthographicSize = pose.size;
        }
        EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
        EditorSceneManager.SaveScene(game.gameObject.scene);
        Environment.SetEnvironmentVariable("VHS_TEST_SAVE_ROOT", null);
        VhsSaveSystem.EditorSaveDirectory = null;
        return new { restored = true };
    }
    private static Poses ReadPoses() => new Poses { items = File.ReadAllLines(PoseFile).Select(line =>
    {
        var parts = line.Split('|');
        float Read(int index) => float.Parse(parts[index], System.Globalization.CultureInfo.InvariantCulture);
        return new Pose { path = parts[0], position = new Vector3(Read(1), Read(2), Read(3)), size = Read(4) };
    }).ToArray() };
}
