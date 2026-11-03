#if VHS_PLAYER_SMOKE
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;

namespace VhsInheritance.Tests
{
    // Compiled only into an isolated smoke-test player, never into the game shipped to players.
    public sealed class VhsPlayerSmoke : MonoBehaviour
    {
        [Serializable] private sealed class Report
        {
            public bool passed;
            public string error;
            public int frame;
            public int sprites;
            public int pileObjects;
            public string phase;
            public string font;
            public int cassetteChecks;
        }
        private const string ReportDirectory = "D:/Games/Unity/Projects/incremental/Temp/verification";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Configure()
        {
            Application.runInBackground = true;
            VhsSaveSystem.EditorSaveDirectory = Path.Combine(ReportDirectory, "standalone-save");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartSmoke()
        {
            var runner = new GameObject("Isolated Player Smoke");
            DontDestroyOnLoad(runner);
            runner.AddComponent<VhsPlayerSmoke>();
        }

        private IEnumerator Start()
        {
            yield return null;
            var report = new Report();
            if (UnityEngine.Object.FindAnyObjectByType<VhsMainMenuController>() == null)
                report.error = "Main menu scene missing at startup";
            VhsSceneFlow.NewGame("Проверка билда");
            yield return null;
            yield return null;
            try
            {
                if (report.error != null) throw new Exception(report.error);
                var game = UnityEngine.Object.FindAnyObjectByType<VhsGameController>();
                if (game == null) throw new Exception("Controller missing");
                var sprites = game.GetComponentsInChildren<SpriteRenderer>(true);
                if (sprites.Any(x => x.sprite == null)) throw new Exception("Sprite asset missing in player");
                var labels = game.GetComponentsInChildren<TMP_Text>(true);
                var roundedFont = Resources.Load<TMP_FontAsset>("Fonts/SalonRounded");
                if (roundedFont == null || labels.Any(x => x.font != roundedFont))
                    throw new Exception("Rounded Cyrillic font missing: " + string.Join(", ", labels.Select(x => x.name + "=" + (x.font == null ? "null" : x.font.name)).Distinct()));
                var tapes = game.GetComponentsInChildren<VhsPileCassette>();
                if (tapes.Length != game.CurrentSave.pile.Count) throw new Exception("Pile object count differs from data");
                report.sprites = sprites.Length;
                report.pileObjects = tapes.Length;
                report.font = labels.First().font.name;
                report.phase = game.CurrentPhase.ToString();
                report.cassetteChecks = ValidateCassettes(game);
                report.passed = true;
            }
            catch (Exception ex) { report.error = ex.ToString(); }
            yield return new WaitForSecondsRealtime(2);
            report.frame = Time.frameCount;
            Directory.CreateDirectory(ReportDirectory);
            if (report.passed)
            {
                try { CaptureSalon(); }
                catch (Exception ex) { report.passed = false; report.error = ex.ToString(); }
            }
            File.WriteAllText(Path.Combine(ReportDirectory, "standalone-smoke.json"), JsonUtility.ToJson(report, true));
            yield return new WaitForSecondsRealtime(2);
            Application.Quit(report.passed ? 0 : 2);
        }

        private static void CaptureSalon()
        {
            var camera = Camera.main;
            var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            Canvas.ForceUpdateCanvases();
            var target = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32);
            var original = RenderTexture.active;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            try
            {
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,
                    new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest { destination = target });
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                image.Apply();
                File.WriteAllBytes(Path.Combine(ReportDirectory, "standalone-salon.png"), image.EncodeToPNG());
                var pixels = image.GetPixels32();
                if (pixels.All(x => x.r == pixels[0].r && x.g == pixels[0].g && x.b == pixels[0].b))
                    throw new Exception("Player camera produced a flat frame");
            }
            finally
            {
                RenderTexture.active = original;
                RenderTexture.ReleaseTemporary(target);
                Destroy(image);
            }
        }

        private static int ValidateCassettes(VhsGameController game)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            object Call(string method, params object[] arguments) => typeof(VhsGameController).GetMethod(method, flags).Invoke(game, arguments);
            var held = (SpriteRenderer)typeof(VhsGameController).GetField("handCassetteRenderer", flags).GetValue(game);
            if (held.transform.localPosition.y >= 0.6f || held.transform.localPosition.x <= 0.3f)
                throw new Exception("Held cassette still covers face in built scene");
            game.StartDay();
            game.CurrentSave.machineTimer = game.CurrentSave.visitorSpawnTimer = 999;
            var dropped = new CassetteData { id = "player-dropped", genre = CassetteGenre.Action, placementRewardClaimed = true };
            var carried = new CassetteData { id = "player-carried", genre = CassetteGenre.Comedy };
            game.CurrentSave.hands.Add(dropped);
            game.CurrentSave.hands.Add(carried);
            Call("RefreshHandsVisual");
            Call("DropHeldCassette");
            if (game.CurrentSave.floorCassettes.Single().cassette.id != dropped.id || game.CurrentSave.hands.Single().id != carried.id)
                throw new Exception("Dropping cassette loses identity or remaining inventory in player");
            Call("SaveNow", false);
            game.ContinueGame();
            var floor = game.CurrentSave.floorCassettes.Single();
            if (floor.cassette.id != dropped.id || !floor.cassette.placementRewardClaimed ||
                game.GetComponentsInChildren<VhsPileCassette>().Count(view => view.CassetteId == dropped.id) != 1)
                throw new Exception("Player does not restore floor cassette object and properties");
            var visitor = new VisitorData { id = "player-order", hasReadOrder = true, patienceRemaining = 999 };
            visitor.totalByGenre[0] = visitor.remainingByGenre[0] = 1;
            visitor.totalByGenre[1] = visitor.remainingByGenre[1] = 1;
            game.CurrentSave.visitors.Clear(); game.CurrentSave.visitors.Add(visitor);
            if (!((string)Call("BuildOrderHudText")).Contains("Комедия: 0/1")) throw new Exception("Player order starts with nonzero delivered count");
            Call("InteractWithCounter");
            if (!((string)Call("BuildOrderHudText")).Contains("Комедия: 1/1")) throw new Exception("Player HUD does not count delivered cassette");
            // Keep a carried tape in the visual capture to check the hand anchor.
            game.CurrentSave.hands.Add(new CassetteData { id = "player-hand-preview", genre = CassetteGenre.Action });
            Call("RefreshHandsVisual");
            return 4;
        }
    }
}
#endif
