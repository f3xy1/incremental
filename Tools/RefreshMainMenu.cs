using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VhsInheritance;

public static class RefreshMainMenu
{
    public static object Import()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (string file in Directory.GetFiles("Assets/VhsInheritance/Resources/Art/MainMenu", "*.png"))
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(file);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }
        const string fontPath = "Assets/VhsInheritance/Resources/Fonts/Fet.asset";
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
        if (font == null)
        {
            var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/VhsInheritance/Art/Fonts/Fet/Fet_Regular.ttf");
            font = TMP_FontAsset.CreateFontAsset(source, 64, 8,
                UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            font.name = "Fet";
            AssetDatabase.CreateAsset(font, fontPath);
            font.atlasTextures[0].name = "Fet Atlas";
            AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
            font.material.name = "Fet Material";
            AssetDatabase.AddObjectToAsset(font.material, font);
            string chars = string.Concat(Enumerable.Range(32, 95).Concat(Enumerable.Range(0x410, 64)).Select(x => (char)x)) + "Ёё—·«»№";
            font.TryAddCharacters(chars, out _);
            EditorUtility.SetDirty(font);
        }
        AssetDatabase.SaveAssets();
        return new { imported = true, font = font.name };
    }

    public static object Apply()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode before updating the scene.");
        const string path = "Assets/VhsInheritance/Scenes/VhsMainMenu.unity";
        var scene = EditorSceneManager.GetSceneByPath(path);
        if (!scene.IsValid() || !scene.isLoaded) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        var controller = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<VhsMainMenuController>(true)).Single();
        controller.AuthorMainMenuArtwork();
        controller.AuthorSettingsArtwork();
        var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
        if (canvas == null) throw new InvalidOperationException("Main menu canvas was not found.");
        controller.AuthorSaveManagementArtwork(canvas.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return new { updated = path };
    }

    public static object Verify()
    {
        var owner = UnityEngine.Object.FindAnyObjectByType<VhsMainMenuController>();
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        T Field<T>(string name) => (T)typeof(VhsMainMenuController).GetField(name, flags).GetValue(owner);
        var root = Field<GameObject>("mainMenuPanel");
        var buttons = root.GetComponentsInChildren<UnityEngine.UI.Button>();
        if (buttons.Length != 5) throw new Exception("Expected five main menu buttons.");
        foreach (var label in root.GetComponentsInChildren<TMP_Text>())
        {
            label.ForceMeshUpdate();
            if (label.font.name != "Fet" || label.isTextOverflowing || label.color != (Color)VhsUITheme.TextColor)
                throw new Exception("Invalid menu label: " + label.name);
        }
        Field<UnityEngine.UI.Button>("settingsButton").onClick.Invoke();
        if (!Field<GameObject>("settingsPanel").activeSelf) throw new Exception("Settings did not open.");
        Field<UnityEngine.UI.Button>("settingsClose").onClick.Invoke();
        Field<UnityEngine.UI.Button>("savesButton").onClick.Invoke();
        if (!Field<GameObject>("saveManagementPanel").activeSelf) throw new Exception("Saves did not open.");
        Field<UnityEngine.UI.Button>("browserClose").onClick.Invoke();
        Field<UnityEngine.UI.Button>("newGameButton").onClick.Invoke();
        var dialog = Field<VhsNameDialog>("nameDialog");
        if (!dialog.IsOpen) throw new Exception("New game dialog did not open.");
        dialog.Close();
        return new { buttons = buttons.Length, font = "Fet", textColor = VhsUITheme.TextColorHex,
            settings = true, saves = true, newGameDialog = true };
    }

    public static object OpenSettings()
    {
        var owner = UnityEngine.Object.FindAnyObjectByType<VhsMainMenuController>();
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var button = (UnityEngine.UI.Button)typeof(VhsMainMenuController).GetField("settingsButton", flags).GetValue(owner);
        button.onClick.Invoke();
        return new { opened = true };
    }

    public static object VerifySettings()
    {
        var panel = UnityEngine.Object.FindAnyObjectByType<VhsSettingsPanel>();
        var sliders = panel.GetComponentsInChildren<UnityEngine.UI.Slider>();
        if (sliders.Length != 2) throw new Exception("Expected two settings sliders.");
        sliders[0].value = 47;
        sliders[1].value = 83;
        if (VhsAudioSettings.MusicVolume != 47 || VhsAudioSettings.SoundsVolume != 83)
            throw new Exception("Settings were not saved.");
        return new { sliders = sliders.Length, music = VhsAudioSettings.MusicVolume, sounds = VhsAudioSettings.SoundsVolume };
    }

    public static object ResetSettings()
    {
        VhsAudioSettings.SetMusic(100);
        VhsAudioSettings.SetSounds(100);
        return new { music = VhsAudioSettings.MusicVolume, sounds = VhsAudioSettings.SoundsVolume };
    }

    public static object CloseSettings()
    {
        var owner = UnityEngine.Object.FindAnyObjectByType<VhsMainMenuController>();
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var button = (UnityEngine.UI.Button)typeof(VhsMainMenuController).GetField("settingsClose", flags).GetValue(owner);
        button.onClick.Invoke();
        return new { closed = true };
    }

    public static object OpenSaves()
    {
        var owner = UnityEngine.Object.FindAnyObjectByType<VhsMainMenuController>();
        owner.OpenSaveManagement();
        return new { opened = true };
    }
}
