#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 一键把指定 TMP_FontAsset 应用到项目内所有 TextMeshProUGUI / TextMeshPro 组件。
/// - 会修改 Prefab 资源
/// - 会逐个打开 Scene（可保存），修改场景内对象
///
/// 注意：
/// - 建议先提交版本控制再执行。
/// - 如果你只想改 Prefab，不改 Scene，可以在菜单里选“仅 Prefab”。
/// </summary>
public static class TMPFontApplier
{
    private enum ApplyScope
    {
        PrefabsOnly,
        PrefabsAndScenes,
    }

    [MenuItem("Tools/Fonts/TMP/一键应用字体到所有TMP...(Prefab+Scene)")]
    private static void ApplyAll()
    {
        Apply(ApplyScope.PrefabsAndScenes);
    }

    [MenuItem("Tools/Fonts/TMP/一键应用字体到所有TMP...(仅Prefab)")]
    private static void ApplyPrefabsOnly()
    {
        Apply(ApplyScope.PrefabsOnly);
    }

    private static void Apply(ApplyScope scope)
    {
        TMP_FontAsset font = PromptSelectFontAsset();
        if (font == null) return;

        int changed = 0;
        int scanned = 0;
        int changedPrefabs = 0;
        int changedScenes = 0;

        try
        {
            AssetDatabase.StartAssetEditing();

            changedPrefabs = ApplyToAllPrefabs(font, ref scanned, ref changed);
            if (scope == ApplyScope.PrefabsAndScenes)
                changedScenes = ApplyToAllScenes(font, ref scanned, ref changed);
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        EditorUtility.DisplayDialog(
            "完成",
            $"扫描组件数：{scanned}\n修改数：{changed}\nPrefab 修改：{changedPrefabs}\nScene 修改：{changedScenes}",
            "OK");

        Debug.Log($"[TMPFontApplier] Done. scanned={scanned}, changed={changed}, prefabsChanged={changedPrefabs}, scenesChanged={changedScenes}");
    }

    private static TMP_FontAsset PromptSelectFontAsset()
    {
        // 优先用当前选中对象
        if (Selection.activeObject is TMP_FontAsset selected)
            return selected;

        // 退化：弹对象选择器（用户可在 Project 里点一下也行）
        string guid = EditorUtility.OpenFilePanel("选择 TMP_FontAsset (asset)", Application.dataPath, "asset");
        if (string.IsNullOrEmpty(guid)) return null;

        string assetPath = ToAssetPath(guid);
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (font == null)
        {
            EditorUtility.DisplayDialog("无法读取", "选择的不是 TMP_FontAsset，请在 Project 里选中一个 TMP 字体资产后再执行。", "OK");
            return null;
        }
        return font;
    }

    private static int ApplyToAllPrefabs(TMP_FontAsset font, ref int scanned, ref int changed)
    {
        int changedPrefabs = 0;
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab");
        for (int i = 0; i < prefabGuids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
            if (string.IsNullOrEmpty(path)) continue;

            EditorUtility.DisplayProgressBar("应用字体到 Prefab", path, (float)i / Math.Max(1, prefabGuids.Length));

            // 载入 Prefab contents（不会实例化到场景）
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) continue;

            bool dirty = false;
            try
            {
                ApplyToGameObjectHierarchy(root, font, ref scanned, ref changed, ref dirty);

                if (dirty)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    changedPrefabs++;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        EditorUtility.ClearProgressBar();
        return changedPrefabs;
    }

    private static int ApplyToAllScenes(TMP_FontAsset font, ref int scanned, ref int changed)
    {
        int changedScenes = 0;

        // 只扫描 Assets 下的场景
        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene");
        for (int i = 0; i < sceneGuids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(sceneGuids[i]);
            if (string.IsNullOrEmpty(path)) continue;
            if (!path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase)) continue;
            if (!path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase)) continue;

            EditorUtility.DisplayProgressBar("应用字体到 Scene", path, (float)i / Math.Max(1, sceneGuids.Length));

            var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            if (sceneAsset == null) continue;

            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
            bool dirty = false;

            foreach (var root in scene.GetRootGameObjects())
                ApplyToGameObjectHierarchy(root, font, ref scanned, ref changed, ref dirty);

            if (dirty)
            {
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
                changedScenes++;
            }
        }

        EditorUtility.ClearProgressBar();
        return changedScenes;
    }

    private static void ApplyToGameObjectHierarchy(GameObject root, TMP_FontAsset font, ref int scanned, ref int changed, ref bool dirty)
    {
        if (root == null) return;

        // UGUI
        foreach (var t in root.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (t == null) continue;
            scanned++;
            if (t.font == font) continue;

            Undo.RecordObject(t, "Apply TMP Font");
            t.font = font;
            EditorUtility.SetDirty(t);
            changed++;
            dirty = true;
        }

        // Mesh
        foreach (var t in root.GetComponentsInChildren<TextMeshPro>(true))
        {
            if (t == null) continue;
            scanned++;
            if (t.font == font) continue;

            Undo.RecordObject(t, "Apply TMP Font");
            t.font = font;
            EditorUtility.SetDirty(t);
            changed++;
            dirty = true;
        }
    }

    private static string ToAssetPath(string fullPath)
    {
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        fullPath = Path.GetFullPath(fullPath);
        projectRoot = projectRoot.Replace('\\', '/');
        fullPath = fullPath.Replace('\\', '/');

        if (!fullPath.StartsWith(projectRoot, StringComparison.OrdinalIgnoreCase))
            return fullPath;

        string rel = fullPath.Substring(projectRoot.Length);
        if (rel.StartsWith("/")) rel = rel.Substring(1);
        return rel;
    }
}
#endif
