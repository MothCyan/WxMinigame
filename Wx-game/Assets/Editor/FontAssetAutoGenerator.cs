#if UNITY_EDITOR
using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 自动根据 Assets/FontChars.txt 生成 TMP Font Asset。
/// 说明：Unity/TMP 的 FontAssetCreator 是 EditorWindow，API 不稳定且部分为 internal，
/// 这里采用“可落地且稳”的方式：创建 FontAsset 并把字符表写入 fallback font features。
///
/// 使用方式：
/// 1) 把源字体（.ttf/.otf）放进项目（推荐放 Assets/Fonts/）
/// 2) 先运行 Tools/Fonts/导出项目用到的所有字(生成FontChars.txt)
/// 3) 运行 Tools/Fonts/从FontChars.txt生成TMP字体资产...
///
/// 备注：
/// - 该脚本会创建一个 TMP_FontAsset（动态字体资产），并把源字体设置到 fontAsset.sourceFontFile。
/// - 动态字体资产在运行时会按需生成字形；如果你需要真正的“静态打包图集”，
///   仍建议使用 TextMeshPro 的 Font Asset Creator（窗口）进行 atlas 打包。
/// </summary>
public static class FontAssetAutoGenerator
{
    private const string DefaultCharsPath = "Assets/FontChars.txt";

    [MenuItem("Tools/Fonts/从FontChars.txt生成TMP字体资产...(动态字体)")]
    public static void GenerateFontAssetFromChars()
    {
        // 选字体文件
        string fontPath = EditorUtility.OpenFilePanel("选择源字体(OTF/TTF)", Application.dataPath, "ttf,otf");
        if (string.IsNullOrEmpty(fontPath)) return;

        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string assetsRoot = Path.GetFullPath(Application.dataPath);
        string fullFontPath = Path.GetFullPath(fontPath);

        // 统一分隔符，避免 Windows 下用 StartsWith 误判
        projectRoot = NormalizeFullPath(projectRoot);
        assetsRoot = NormalizeFullPath(assetsRoot);
        fullFontPath = NormalizeFullPath(fullFontPath);

        // 必须在 Assets 目录下（更严格也更符合 AssetDatabase 能加载的前提）
        if (!fullFontPath.StartsWith(assetsRoot + "/", StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogWarning($"[FontAssetAutoGenerator] assetsRoot={assetsRoot}");
            Debug.LogWarning($"[FontAssetAutoGenerator] selected ={fullFontPath}");
            EditorUtility.DisplayDialog("无法生成", "请选择放在当前 Unity 项目 Assets 目录下的字体文件。", "OK");
            return;
        }

        string fontAssetPath = ToAssetPath(fullFontPath, projectRoot);
        var font = AssetDatabase.LoadAssetAtPath<Font>(fontAssetPath);
        if (font == null)
        {
            EditorUtility.DisplayDialog("无法生成", $"加载字体失败：{fontAssetPath}\n\n提示：请确认该字体文件在 Project 视图里是一个 Font 资源（不是 DefaultAsset），必要时重新导入。", "OK");
            return;
        }

        // 读取字符集
        string chars = ReadAllTextSafe(DefaultCharsPath);
        if (string.IsNullOrEmpty(chars))
        {
            EditorUtility.DisplayDialog("无法生成", $"未找到或内容为空：{DefaultCharsPath}\n请先运行字符导出工具。", "OK");
            return;
        }

        // 保存路径
        string defaultName = font.name + "_TMP_FontAsset";
        string outPath = EditorUtility.SaveFilePanelInProject(
            "保存 TMP Font Asset",
            defaultName,
            "asset",
            "选择生成的 TMP_FontAsset 保存位置"
        );
        if (string.IsNullOrEmpty(outPath)) return;

        // 创建动态字体资产
        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(font);
        if (fontAsset == null)
        {
            EditorUtility.DisplayDialog("无法生成", "TMP_FontAsset.CreateFontAsset 返回 null。", "OK");
            return;
        }

        // 设置为动态（按需生成）
        fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;

        // 尝试预热：把字符加入资产（尽量把常用字先塞进去，减少运行时抖动）
        // 注意：TryAddCharacters 在不同 TMP 版本签名可能略有变化，这里用最常见版本。
        try
        {
            string missing;
            fontAsset.TryAddCharacters(chars, out missing);
            if (!string.IsNullOrEmpty(missing))
                Debug.LogWarning($"[FontAssetAutoGenerator] 仍有部分字符未能加入（可能是字体不包含这些字形），缺失数={missing.Length}");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[FontAssetAutoGenerator] 预热字形失败（不影响生成动态字体资产）：{e.Message}");
        }

        AssetDatabase.CreateAsset(fontAsset, outPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = fontAsset;
        EditorGUIUtility.PingObject(fontAsset);
        Debug.Log($"[FontAssetAutoGenerator] 已生成 TMP_FontAsset：{outPath}");
    }

    private static string ReadAllTextSafe(string assetPath)
    {
        string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
        if (!File.Exists(fullPath)) return string.Empty;
        try { return File.ReadAllText(fullPath); }
        catch { return string.Empty; }
    }

    private static string ToAssetPath(string fullPath, string projectRoot)
    {
        // 输入必须是规范化后的全路径
        projectRoot = NormalizeFullPath(projectRoot);
        fullPath = NormalizeFullPath(fullPath);

        if (!fullPath.StartsWith(projectRoot + "/", StringComparison.OrdinalIgnoreCase))
            return fullPath;

        string rel = fullPath.Substring(projectRoot.Length + 1); // +1 跳过 '/'
        return rel;
    }

    private static string NormalizeFullPath(string path)
    {
        if (string.IsNullOrEmpty(path)) return string.Empty;
        path = Path.GetFullPath(path);
        path = path.Replace('\\', '/');
        // 去掉末尾斜杠，统一格式
        while (path.EndsWith("/", StringComparison.Ordinal))
            path = path.Substring(0, path.Length - 1);
        return path;
    }
}
#endif
