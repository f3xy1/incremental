using System.IO;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VhsInheritance.Editor
{
    public static class VhsPrototypeBuilder
    {
        public const string ConfigPath = "Assets/VhsInheritance/Resources/VhsGameConfig.asset";
        public const string ScenePath = "Assets/VhsInheritance/Scenes/VhsSalon.unity";
        public const string MenuScenePath = "Assets/VhsInheritance/Scenes/VhsMainMenu.unity";
        public const string WindowsBuildPath = "Builds/VhsInheritance/VhsInheritance.exe";
        private const string RowPath = "Assets/VhsInheritance/Prefabs/UI/SaveSlotRow.prefab";

        [MenuItem("Tools/VHS Prototype/Create Missing Scene Objects")]
        public static void BuildPrototypeScene()
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Stop Play mode before authoring.");
            EditorSceneManager.SaveOpenScenes();
            EnsureFolder("Assets/VhsInheritance/Prefabs/UI");
            EnsureFolder("Assets/VhsInheritance/Resources/Art/UI");
            VhsGameConfig gameConfig = AssetDatabase.LoadAssetAtPath<VhsGameConfig>(ConfigPath);
            if (gameConfig == null) throw new FileNotFoundException("Balance config is missing", ConfigPath);

            Scene salon = File.Exists(ScenePath) ? EditorSceneManager.OpenScene(ScenePath) :
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var controller = Object.FindAnyObjectByType<VhsGameController>();
            if (controller == null) controller = new GameObject("Salon Gameplay").AddComponent<VhsGameController>();
            controller.Config = gameConfig;
            if (!controller.HasAuthoredScene)
            {
                controller.name = "Salon Gameplay";
                controller.AuthorScene();
                PersistVisualAssets(salon);
                EditorUtility.SetDirty(controller);
                EditorSceneManager.SaveScene(salon, ScenePath);
            }

            if (!File.Exists(MenuScenePath))
            {
                var menu = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var row = VhsSaveSlotRow.Author(null);
                PersistVisualAssets(menu);
                var prefab = PrefabUtility.SaveAsPrefabAsset(row.gameObject, RowPath);
                Object.DestroyImmediate(row.gameObject);
                var menuController = new GameObject("Main Menu").AddComponent<VhsMainMenuController>();
                menuController.AuthorScene(prefab.GetComponent<VhsSaveSlotRow>());
                PersistVisualAssets(menu);
                EditorUtility.SetDirty(menuController);
                EditorSceneManager.SaveScene(menu, MenuScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MenuScenePath, true), new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenePath);
            var salonCamera = Object.FindAnyObjectByType<Camera>();
            if (SceneView.lastActiveSceneView != null && salonCamera != null)
            {
                SceneView.lastActiveSceneView.in2DMode = true;
                SceneView.lastActiveSceneView.LookAt(Vector3.zero, Quaternion.identity, 11f, true, true);
            }
            Selection.activeGameObject = Object.FindAnyObjectByType<VhsGameController>().gameObject;
            Debug.Log("[VHS] Editable salon and separate main menu ready. Existing authored scenes are preserved.");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        [MenuItem("Tools/VHS Prototype/Create Upgrade Tree")]
        public static void CreateUpgradeTree()
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Stop Play before editing upgrade UI.");
            var game = Object.FindAnyObjectByType<VhsGameController>();
            if (game == null) throw new System.InvalidOperationException("Open VhsSalon before creating the upgrade tree.");
            game.AuthorUpgradeTreeInPlace();
            PersistVisualAssets(game.gameObject.scene);
            EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
            EditorSceneManager.SaveScene(game.gameObject.scene);
            AssetDatabase.SaveAssets();
        }

        // Store code-drawn UI sprites as ordinary imported PNG assets, with their slicing metadata.
        private static void PersistVisualAssets(Scene scene)
        {
            var sprites = new Dictionary<Sprite, Sprite>();
            Sprite Persist(Sprite source)
            {
                if (source == null || AssetDatabase.Contains(source)) return source;
                if (sprites.TryGetValue(source, out var cached)) return cached;
                string name = source.texture.width == 2 ? "White" : string.IsNullOrEmpty(source.name) ? "PanelBorder" : source.name.Replace("Vector ", "").Replace(' ', '_');
                string path = "Assets/VhsInheritance/Resources/Art/UI/" + name + ".png";
                if (!File.Exists(path))
                {
                    File.WriteAllBytes(path, source.texture.EncodeToPNG());
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = source.pixelsPerUnit;
                    importer.spriteBorder = source.border;
                    importer.spritePivot = source.pivot / source.rect.size;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.alphaIsTransparency = true;
                    var settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    importer.SetTextureSettings(settings);
                    importer.SaveAndReimport();
                }
                cached = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                sprites[source] = cached;
                return cached;
            }
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>(true)) renderer.sprite = Persist(renderer.sprite);
                foreach (var image in root.GetComponentsInChildren<UnityEngine.UI.Image>(true)) image.sprite = Persist(image.sprite);
                foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (text.fontSharedMaterial != null && !AssetDatabase.Contains(text.fontSharedMaterial))
                        text.fontSharedMaterial = text.font.material;
                }
            }
        }

        [MenuItem("Tools/VHS Prototype/Build Windows Player")]
        public static void BuildWindowsPlayer()
        {
            BuildPrototypeScene();
            ValidatePrototype();
            Directory.CreateDirectory(Path.GetDirectoryName(WindowsBuildPath));
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 });
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { MenuScenePath, ScenePath },
                locationPathName = WindowsBuildPath, target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("VHS build failed: " + report.summary.result);
            Debug.Log("[VHS] Windows build ready: " + WindowsBuildPath);
        }

        [MenuItem("Tools/VHS Prototype/Validate Prototype")]
        public static void ValidatePrototype()
        {
            var config = AssetDatabase.LoadAssetAtPath<VhsGameConfig>(ConfigPath);
            if (config == null || config.upgrades.Count != 10) throw new InvalidDataException("Ten upgrade tracks required.");
            if (!File.Exists(ScenePath) || !File.Exists(MenuScenePath)) throw new FileNotFoundException("Both scenes are required.");
            if (EditorBuildSettings.scenes.Length < 2 || EditorBuildSettings.scenes[0].path != MenuScenePath)
                throw new InvalidDataException("Main menu must be the first build scene.");
            var scene = SceneManager.GetActiveScene();
            if (scene.path == ScenePath)
            {
                var controller = Object.FindAnyObjectByType<VhsGameController>();
                if (controller == null || !controller.HasAuthoredScene || Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include).Length < 20)
                    throw new InvalidDataException("Salon objects must be authored in the scene.");
            }
            Debug.Log("[VHS] Validation passed: editable salon, main menu, save row prefab, ten upgrades.");
        }
    }
}
