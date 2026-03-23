#if UNITY_EDITOR
using System;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 一键修复项目内 TMP_FontAsset 的常见问题：
/// 1) Atlas 纹理引用丢失（Font Atlas Texture is missing）
/// 2) 由于丢失纹理导致的 MissingReferenceException
///
/// 修复策略：
/// - 找到所有 TMP_FontAsset
/// - 若 atlasTextures 为空/存在 null，则调用 ReadFontAssetDefinition() 尝试重建引用
/// - 若仍无法恢复，则提示你用源字体重新生成（无法自动还原丢失的贴图资源）
///
/// 注意：
/// - 这不是“重新打图集”。如果 atlas 贴图资源本身被删了，只能重新生成字体资产。
/// - 建议先提交版本控制再执行。
/// </summary>
public static class TMPFontAssetRepairer
{
    [MenuItem("Tools/Fonts/TMP/一键修复TMP字体资产(Atlas丢失/空引用)")]
    public static void RepairAllTmpFontAssets()
    {
        string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
        int scanned = 0;
        int repaired = 0;
        int stillBroken = 0;

        try
        {
            AssetDatabase.StartAssetEditing();

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (fa == null) continue;

                scanned++;
                EditorUtility.DisplayProgressBar("修复 TMP_FontAsset", path, (float)i / Math.Max(1, guids.Length));

                bool broken = IsAtlasBroken(fa);
                if (!broken) continue;

                // 尝试让 TMP 重新读取定义并刷新内部引用
                try
                {
                    fa.ReadFontAssetDefinition();
                }
                catch
                {
                    // ignore
                }

                // 尝试强制刷新一次
                try
                {
                   
                }
                catch
                {
                    // 某些 TMP 版本没有该 API
                }

                if (!IsAtlasBroken(fa))
                {
                    repaired++;
                    EditorUtility.SetDirty(fa);
                }
                else
                {
                    stillBroken++;
                    Debug.LogWarning($"[TMPFontAssetRepairer] 字体资产仍然缺少 Atlas 纹理（需要重新生成）：{path}", fa);
                }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            EditorUtility.ClearProgressBar();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        EditorUtility.DisplayDialog(
            "完成",
            $"扫描：{scanned}\n已修复：{repaired}\n仍缺失（需重新生成）：{stillBroken}\n\n提示：仍缺失的字体资产，请用源字体重新 Create TMP Font Asset。",
            "OK");

        Debug.Log($"[TMPFontAssetRepairer] Done. scanned={scanned}, repaired={repaired}, stillBroken={stillBroken}");
    }

    private static bool IsAtlasBroken(TMP_FontAsset fa)
    {
        if (fa == null) return true;

        // atlasTextures 在不同 TMP 版本可能为空数组或包含 null
        try
        {
            var arr = fa.atlasTextures;
            if (arr == null || arr.Length == 0) return true;
            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i] == null) return true;
            }
        }
        catch
        {
            // 如果访问 atlasTextures 就抛异常，也视为损坏
            return true;
        }

        // material 对应主材质也要存在
        if (fa.material == null) return true;

        return false;
    }
}
#endif
