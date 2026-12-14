using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using VhsInheritance;

public static class VhsUpgradeTreePreview
{
    public static object Inspect()
    {
        var tree = UnityEngine.Object.FindAnyObjectByType<VhsUpgradeTree>();
        var details = tree.transform.Find("UpgradeDetails");
        var report = tree.Nodes.Select(node =>
        {
            tree.ShowDetails(node); Canvas.ForceUpdateCanvases();
            foreach (var text in details.GetComponentsInChildren<TMPro.TMP_Text>()) text.ForceMeshUpdate();
            return new { upgrade = node.Upgrade.ToString(), stage = node.StageNumber,
                position = ((RectTransform)node.transform).anchoredPosition,
                sprite = UnityEditor.AssetDatabase.GetAssetPath(node.GetComponent<UnityEngine.UI.Image>().sprite),
                overflow = details.GetComponentsInChildren<TMPro.TMP_Text>().Where(text => text.isTextOverflowing).Select(text => text.name).ToArray() };
        }).ToArray();
        tree.HideDetails(tree.Hovered);
        return string.Join("\n", report.Select(item => $"{item.upgrade} {item.stage}: {item.position}, {item.sprite}, overflow: {string.Join(",", item.overflow)}"));
    }

    public static object Show()
    {
        var game = UnityEngine.Object.FindAnyObjectByType<VhsGameController>();
        game.NewGame(); game.CurrentSave.totalMoney = 125;
        typeof(VhsGameController).GetMethod("UpdateHud", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(game, null);
        typeof(VhsGameController).GetMethod("OpenUpgradeMenu", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(game, null);
        var tree = game.GetComponentInChildren<VhsUpgradeTree>();
        tree.ShowDetails(tree.Nodes.First(node => node.Upgrade == UpgradeType.CarryCapacity && node.TargetLevel == 1));
        return new { nodes = tree.Nodes.Count, phase = game.CurrentPhase.ToString() };
    }

    public static object Capture()
    {
        var camera = Camera.main;
        var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        var oldMode = canvas.renderMode; var oldCamera = canvas.worldCamera; float oldDistance = canvas.planeDistance;
        var target = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32);
        var oldTarget = RenderTexture.active;
        var picture = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        try
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
            Canvas.ForceUpdateCanvases();
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,
                new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest { destination = target });
            RenderTexture.active = target;
            picture.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); picture.Apply();
            Directory.CreateDirectory("Temp/verification");
            File.WriteAllBytes("Temp/verification/upgrade-tree.png", picture.EncodeToPNG());
            return new { screenshot = "Temp/verification/upgrade-tree.png" };
        }
        finally
        {
            canvas.renderMode = oldMode; canvas.worldCamera = oldCamera; canvas.planeDistance = oldDistance;
            RenderTexture.active = oldTarget; RenderTexture.ReleaseTemporary(target); UnityEngine.Object.Destroy(picture);
        }
    }

    public static object CaptureSalonJunction()
    {
        Show();
        var tree = UnityEngine.Object.FindAnyObjectByType<VhsUpgradeTree>();
        tree.ShowDetails(tree.Nodes.First(node => node.Upgrade == UpgradeType.ExtraGenre));
        Capture();
        File.Copy("Temp/verification/upgrade-tree.png", "Temp/verification/upgrade-tree-salon.png", true);
        return new { screenshot = "Temp/verification/upgrade-tree-salon.png" };
    }
}
