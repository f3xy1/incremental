using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using VhsInheritance;

public static class VhsMenuAcceptance
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static object Field(object target, string name) => target.GetType().GetField(name, Private).GetValue(target);
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    static void Click(object target, string name) => ((Button)Field(target, name)).onClick.Invoke();
    static VhsMainMenuController Menu() => UnityEngine.Object.FindAnyObjectByType<VhsMainMenuController>();
    static void Submit(VhsNameDialog dialog, string name)
    {
        ((TMP_InputField)Field(dialog, "input")).text = name;
        Click(dialog, "confirm");
    }
    public static object Prepare()
    {
        Check(!Application.isPlaying, "Prepare outside Play");
        string root = Path.GetFullPath("Temp/verification/menu-slots-" + Guid.NewGuid().ToString("N"));
        Environment.SetEnvironmentVariable("VHS_TEST_SAVE_ROOT", root);
        VhsSaveSystem.EditorSaveDirectory = root;
        var first = VhsSaveSystem.CreateSlot("Выбранный салон", new VhsSaveData { totalMoney = 321, currentDayIndex = 3, dayTimeRemaining = 480 });
        File.WriteAllText("Temp/verification/menu-first-id.txt", first);
        for (int i = 0; i < 11; i++) VhsSaveSystem.CreateSlot("Салон " + (i + 2), new VhsSaveData { currentDayIndex = i % 4 + 1, totalMoney = i * 10 });
        VhsSaveSystem.SelectSlot(first);
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(VhsInheritance.Editor.VhsPrototypeBuilder.MenuScenePath);
        return new { slots = VhsSaveSystem.ListSlots().Count, menu = true };
    }
    public static object Browser()
    {
        var menu = Menu();
        Check(menu != null && UnityEngine.Object.FindAnyObjectByType<VhsGameController>() == null, "Separate main menu has no gameplay controller");
        Click(menu, "continueButton");
        Canvas.ForceUpdateCanvases();
        var content = (RectTransform)Field(menu, "saveListContent");
        Check(content.GetComponentsInChildren<VhsSaveSlotRow>().Length == 12, "12 slots rendered from prefab");
        Check(content.rect.height > content.parent.GetComponent<RectTransform>().rect.height, "Scrollable list supports more than one screen");
        string first = File.ReadAllText("Temp/verification/menu-first-id.txt");
        Check((string)Field(menu, "selectedId") == first, "Remembered selection restored");
        Click(menu, "browserRename");
        Submit((VhsNameDialog)Field(menu, "renameDialog"), "Мой архив");
        Check(VhsSaveSystem.LoadSlot(first).saveDisplayName == "Мой архив", "Rename writes selected slot");
        Click(menu, "browserDelete");
        Check(((GameObject)Field(menu, "deleteConfirmation")).activeSelf, "Delete requires explicit confirmation");
        Click(menu, "deleteCancel");
        Check(VhsSaveSystem.ListSlots().Count == 12, "Cancel preserves slot");
        Click(menu, "browserContinue");
        return new { passed = 6, loadingSalon = true };
    }
    public static object Salon()
    {
        var game = UnityEngine.Object.FindAnyObjectByType<VhsGameController>();
        Check(game.CurrentSave.totalMoney == 321 && game.CurrentSave.currentDayIndex == 3, "Continue loaded selected progress");
        var bindings = (IEnumerable)Field(game, "buttonBindings");
        Button Find(string action) => bindings.Cast<object>().Where(x => (string)x.GetType().GetField("action").GetValue(x) == action)
            .Select(x => (Button)x.GetType().GetField("button").GetValue(x)).First();
        Find("Pause").onClick.Invoke();
        Check(((GameObject)Field(game, "pausePanel")).activeSelf && Time.timeScale == 0, "Authored pause buttons bound");
        Find("SaveAs").onClick.Invoke();
        Submit((VhsNameDialog)Field(game, "saveNameDialog"), "Копия архива");
        Check(VhsSaveSystem.ListSlots().Count == 13, "Pause save-as creates independent slot");
        Check(game.CurrentSave.saveDisplayName == "Копия архива", "New copy becomes active");
        string first = File.ReadAllText("Temp/verification/menu-first-id.txt");
        Check(VhsSaveSystem.LoadSlot(first).saveDisplayName == "Мой архив", "Original remains intact");
        Find("Menu").onClick.Invoke();
        return new { passed = 5, loadingMenu = true };
    }
    public static object Returned()
    {
        var menu = Menu();
        Check(menu != null && UnityEngine.Object.FindAnyObjectByType<VhsGameController>() == null && Time.timeScale == 1, "Return unloads salon and restores time");
        menu.OpenSaveManagement();
        Check((string)Field(menu, "selectedId") == VhsSaveSystem.ActiveSlotId, "Copy selected after return");
        Click(menu, "browserDelete");
        Click(menu, "deleteConfirm");
        Check(VhsSaveSystem.ListSlots().Count == 12, "Confirmed deletion removes only copy");
        menu.NewGame();
        Submit((VhsNameDialog)Field(menu, "nameDialog"), "Совсем новый салон");
        return new { passed = 3, loadingNewGame = true };
    }
    public static object NewSalon()
    {
        var game = UnityEngine.Object.FindAnyObjectByType<VhsGameController>();
        Check(game.CurrentSave.totalMoney == 0 && game.CurrentSave.currentDayIndex == 1, "New game begins fresh");
        Check(game.CurrentSave.saveDisplayName == "Совсем новый салон", "Name from dialog passed to salon");
        Check(VhsSaveSystem.ListSlots().Count == 13, "New game creates slot without overwriting");
        return new { passed = 3, slots = 13 };
    }
    public static object Restore()
    {
        Check(!Application.isPlaying, "Stop Play before restoring storage");
        Environment.SetEnvironmentVariable("VHS_TEST_SAVE_ROOT", null);
        VhsSaveSystem.EditorSaveDirectory = null;
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(VhsInheritance.Editor.VhsPrototypeBuilder.ScenePath);
        return new { restored = true };
    }
}
