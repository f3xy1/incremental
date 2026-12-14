using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using VhsInheritance;

public static class VhsUpgradeTreeAcceptance
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    const string ReportPath = "Temp/verification/upgrade-tree-acceptance.json";
    static Keyboard keyboard, oldKeyboard;
    static Mouse mouse, oldMouse;
    static InputSettings.BackgroundBehavior background;
    static InputSettings.EditorInputBehaviorInPlayMode editorInput;
    static Vector2 position;
    static InputActionAsset uiActions;
    static InputDevice[] originalUiDevices;
    [Serializable] public class Report { public bool complete; public int passed; public string error; public string[] checks; }
    static object Field(object target, string name) => target.GetType().GetField(name, Private).GetValue(target);
    static object Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, Private).Invoke(target, args);
    static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    static IEnumerator Frames() { for (int i = 0; i < 8; i++) yield return null; }
    static void Point(VhsUpgradeNode node)
    {
        Canvas.ForceUpdateCanvases();
        var canvas = node.GetComponentInParent<Canvas>();
        position = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,
            node.transform.position);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
    }
    static void Current() { keyboard.MakeCurrent(); mouse.MakeCurrent(); }
    static void RestoreInput()
    {
        InputSystem.onAfterUpdate -= Current;
        uiActions.devices = originalUiDevices;
        InputSystem.RemoveDevice(keyboard); InputSystem.RemoveDevice(mouse);
        InputSystem.settings.backgroundBehavior = background;
        InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
        oldKeyboard?.MakeCurrent(); oldMouse?.MakeCurrent();
    }

    public static object Run()
    {
        Check(Application.isPlaying, "Run in Play mode with an isolated save root");
        oldKeyboard = Keyboard.current; oldMouse = Mouse.current;
        background = InputSystem.settings.backgroundBehavior;
        editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        keyboard = InputSystem.AddDevice<Keyboard>("Upgrade Tree Test Keyboard");
        mouse = InputSystem.AddDevice<Mouse>("Upgrade Tree Test Mouse");
        uiActions = UnityEngine.Object.FindAnyObjectByType<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().actionsAsset;
        originalUiDevices = uiActions.devices?.ToArray();
        uiActions.devices = new InputDevice[] { keyboard, mouse };
        InputSystem.onAfterUpdate += Current; Current();
        var game = UnityEngine.Object.FindAnyObjectByType<VhsGameController>();
        game.NewGame();
        Directory.CreateDirectory("Temp/verification");
        File.WriteAllText(ReportPath, JsonUtility.ToJson(new Report()));
        game.StartCoroutine(Guard(Verify(game)));
        return new { started = true, report = ReportPath };
    }

    static IEnumerator Guard(IEnumerator inner)
    {
        while (true)
        {
            bool more; object value = null;
            try { more = inner.MoveNext(); if (more) value = inner.Current; }
            catch (Exception ex)
            {
                RestoreInput();
                File.WriteAllText(ReportPath, JsonUtility.ToJson(new Report { complete = true, error = ex.ToString() }, true));
                yield break;
            }
            if (!more) { RestoreInput(); yield break; }
            yield return value;
        }
    }

    static IEnumerator Verify(VhsGameController game)
    {
        var checks = new List<string>();
        game.CurrentSave.totalMoney = 200;
        Call(game, "OpenUpgradeMenu");
        var tree = game.GetComponentInChildren<VhsUpgradeTree>(true);
        Check(tree != null && tree.Nodes.Count == 27, "Tree contains configured stages in all ten tracks");
        Check(tree.Nodes.Select(node => node.Upgrade).Distinct().Count() == 10, "All ten upgrade branches exist");
        Check(tree.Nodes.Select(node => node.Sector).Distinct().Count() == 4, "Four sectors exist");
        Check(tree.transform.parent.Find("UpgradeGrid") == null, "Old list is removed");
        Check(UnityEngine.Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>().Length == 1,
            "Exactly one EventSystem");
        Check(tree.Nodes.All(node => AssetDatabase.Contains(node.GetComponent<UnityEngine.UI.Image>().sprite)),
            "Upgrade icons use saved sprite assets");
        checks.Add("Four sectors, ten branches, 27 stages, saved icons, one EventSystem");

        var capacity = tree.Nodes.Where(node => node.Upgrade == UpgradeType.CarryCapacity).OrderBy(node => node.TargetLevel).ToArray();
        Check(tree.Nodes.All(node => node.transform.Find("Locked").gameObject.activeSelf == (node.TargetLevel > 0)
            && node.transform.Find("Locked/Level").GetComponent<TMP_Text>().text == node.StageNumber.ToString()),
            "Unpurchased upgrades show their stage number");
        Check(capacity.Length == 3 && !capacity[0].Button.interactable && capacity[1].Button.interactable && !capacity[2].Button.interactable,
            "I is base, II purchasable, III depends on II");
        Check(!game.TryPurchaseUpgrade(UpgradeType.CarryCapacity, 2) && game.CurrentSave.totalMoney == 200, "Cannot buy future stage directly");
        Point(capacity[1]); yield return Frames();
        Check(tree.Hovered == capacity[1], "Actual pointer enters next upgrade: mouse=" + mouse.position.ReadValue() +
            ", expected=" + position + ", actual=" + tree.Hovered + ", enabled=" + mouse.enabled);
        var tip = (RectTransform)Field(tree, "tooltip");
        Check(tip.gameObject.activeSelf && ((TMP_Text)Field(tree, "tooltipTitle")).text == "Вместимость", "Hover opens titled tooltip");
        Check(((TMP_Text)Field(tree, "tooltipEffect")).text.Contains("1 кассета") && ((TMP_Text)Field(tree, "tooltipEffect")).text.Contains("2 кассеты"),
            "Tooltip shows previous and next values");
        Check(((TMP_Text)Field(tree, "tooltipPrice")).text == "$20", "Tooltip uses config price");
        Check(((List<TextMeshProUGUI>)Field(tree, "sectorLabels")).Count(label => label.gameObject.activeSelf) == 1,
            "Only hovered sector heading appears");
        yield return new WaitForSecondsRealtime(0.25f);
        var hoverPath = tree.transform.Find("HoverPath").GetComponent<VhsUpgradePath>();
        Check(hoverPath.gameObject.activeSelf && Vector4.Distance(hoverPath.color, capacity[1].SectorColor) < 0.05f, "Path lights in sector color");
        Check(hoverPath.GetComponent<CanvasRenderer>() != null && hoverPath.canvasRenderer.GetMesh().vertexCount > 0,
            "Hovered path has visible rendering geometry");
        Check(tree.Nodes.All(node => node.transform.GetSiblingIndex() > hoverPath.transform.GetSiblingIndex()),
            "Entire highlighted route stays underneath upgrade icons");
        checks.Add("Actual hover shows effect, price, sector name and illuminated path");

        Point(capacity[2]); yield return Frames();
        Check(tree.Hovered == capacity[2] && ((TMP_Text)Field(tree, "tooltipStatus")).text.Contains("предыдущую"),
            "Locked nodes also expose hover details");
        Point(capacity[1]); yield return Frames();
        InputSystem.QueueStateEvent(mouse, new MouseState { position = position }.WithButton(MouseButton.Left)); yield return Frames();
        InputSystem.QueueStateEvent(mouse, new MouseState { position = position }); yield return Frames();
        Check(game.CurrentSave.upgradeLevels[0] == 1 && game.CurrentSave.totalMoney == 180, "Actual click purchases only II for $20");
        Check(!capacity[1].transform.Find("Locked").gameObject.activeSelf && ((TMP_Text)Field(game, "upgradeMoneyText")).text == "180$",
            "Purchase removes the overlay and updates the balance");
        Check(capacity[2].Button.interactable && !capacity[1].Button.interactable, "Purchase unlocks III and disables purchased node");
        Check(!game.TryPurchaseUpgrade(UpgradeType.CarryCapacity, 1) && game.CurrentSave.totalMoney == 180, "Cannot buy same node twice");
        checks.Add("Actual click buys correct tier, unlocks successor, rejects duplicates");

        game.CurrentSave.totalMoney = 0; tree.Refresh();
        Point(capacity[2]); yield return Frames();
        Check(!capacity[2].Button.interactable && ((TMP_Text)Field(tree, "tooltipStatus")).text == "Недостаточно денег",
            "Unaffordable node is disabled but explains price on hover");
        Call(game, "SaveNow", false); game.ContinueGame(); Call(game, "OpenUpgradeMenu");
        Check(game.CurrentSave.upgradeLevels[0] == 1 && !capacity[1].Button.interactable, "Saved purchase restores learned node");
        checks.Add("Affordability guard and purchased stages persist after save/load");

        game.CurrentSave.totalMoney = 10000; tree.Refresh();
        var assistant = tree.Nodes.Where(node => node.Upgrade == UpgradeType.CounterAssistant).OrderBy(node => node.TargetLevel).ToArray();
        Check(assistant.Length == 4 && assistant[0].Button.interactable && assistant.Skip(1).All(node => !node.Button.interactable),
            "Assistant training starts locked");
        Check(!game.TryPurchaseUpgrade(UpgradeType.CounterAssistant, 2), "Cannot train the assistant before hiring");
        foreach (var stage in assistant)
        {
            Check(stage.Button.interactable && game.TryPurchaseUpgrade(stage.Upgrade, stage.TargetLevel), "Buy assistant stage " + stage.TargetLevel);
            Check(!stage.Button.interactable, "Cannot buy an owned assistant stage again");
        }
        game.ContinueGame(); Call(game, "OpenUpgradeMenu");
        Check(game.CurrentSave.upgradeLevels[(int)UpgradeType.CounterAssistant] == 4, "Assistant training persists after reloading the save");
        checks.Add("Assistant has four sequential stages that persist after reload");
        foreach (var node in tree.Nodes.Where(node => node.Upgrade != UpgradeType.CarryCapacity && node.Upgrade != UpgradeType.CounterAssistant).OrderBy(node => node.TargetLevel))
            if (node.TargetLevel > 0) Check(game.TryPurchaseUpgrade(node.Upgrade, node.TargetLevel), "Tree can purchase " + node.Upgrade + " " + node.TargetLevel);
        Check(game.CurrentSave.upgradeLevels.Skip(1).SequenceEqual(game.Config.upgrades.Skip(1).Select(track => track.values.Count - 1)),
            "Every other branch reaches configured maximum");
        Point(tree.Nodes.First(node => node.Upgrade == UpgradeType.CounterAssistant)); yield return Frames();
        Check(tree.Hovered.Sector == 3 && ((TMP_Text)Field(tree, "tooltipTitle")).text == "Помощник", "Other sector hover works");
        foreach (var node in tree.Nodes)
        {
            tree.ShowDetails(node); Canvas.ForceUpdateCanvases();
            foreach (var text in tip.GetComponentsInChildren<TMP_Text>())
            {
                text.ForceMeshUpdate();
                Check(!text.isTextOverflowing, "Full tooltip text fits for " + node.Upgrade + ": " + text.name);
            }
            var tooltipBounds = new Rect(tip.anchoredPosition + tip.rect.position, tip.rect.size);
            foreach (var other in tree.Nodes)
            {
                var rect = (RectTransform)other.transform;
                Check(!tooltipBounds.Overlaps(new Rect(rect.anchoredPosition + rect.rect.position, rect.rect.size)),
                    "Tooltip leaves every node visible when hovering " + node.Upgrade);
            }
            var close = (RectTransform)tree.transform.Find("Close");
            Check(!tooltipBounds.Overlaps(new Rect(close.anchoredPosition + close.rect.position, close.rect.size)),
                "Tooltip leaves the back button visible");
        }
        checks.Add("Every tooltip fits its full text and leaves all stages and back button visible");
        tree.HideDetails(tree.Hovered);
        Point(assistant[3]); yield return Frames();
        Check(tree.Hovered == assistant[3], "Pointer enters the final assistant stage");
        InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(10, 10) }); yield return Frames();
        Check(tree.Hovered == null && !tip.gameObject.activeSelf, "Pointer exit hides tooltip and sector heading");
        checks.Add("All ten tracks purchase correctly; other sector and pointer exit work");

        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape)); yield return Frames();
        Check(!tree.gameObject.activeInHierarchy && !(bool)Field(game, "paused"), "Esc closes tree without opening pause");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return Frames();
        Call(game, "OpenUpgradeMenu");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E)); yield return Frames();
        Check(!tree.gameObject.activeInHierarchy, "E closes tree");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return Frames();
        game.StartDay();
        Check(!game.TryPurchaseUpgrade(UpgradeType.CarryCapacity, 2), "Purchasing forbidden outside morning");
        checks.Add("Real Esc/E close tree; daytime purchases forbidden");
        File.WriteAllText(ReportPath, JsonUtility.ToJson(new Report { complete = true, passed = checks.Count, checks = checks.ToArray() }, true));
    }
}
