#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

/// <summary>
/// 将一张图片注册为 Addressable 资源并执行 Addressables 内容打包（Build Player Content）。
/// 使用前请把 <see cref="ImageAssetPath"/> 改成你项目里真实的图片路径（需在 Assets 下）。
/// </summary>
public static class AddressablesBuildSingleImage
{
    /// <summary>要打包的图片在工程内的路径，例如 Assets/Sprites/hero.png</summary>
    public const string ImageAssetPath = "Assets/Art/AddressablesSample.png";

    /// <summary>运行时加载使用的 Address，例如 Addressables.Load&lt;Texture2D&gt;("Sample/Hero");</summary>
    public const string Address = "Sample/SingleImage";

    const string MenuPath = "Tools/Addressables/将图片加入 Addressables 并打包";

    [MenuItem(MenuPath, priority = 0)]
    public static void BuildFromMenu()
    {
        if (!TryBuild(ImageAssetPath, Address, out var error))
        {
            EditorUtility.DisplayDialog("Addressables 打包失败", error, "确定");
            return;
        }

        EditorUtility.DisplayDialog("Addressables 打包完成", "已将图片写入分组并生成内容。\n详见 Console 输出。", "确定");
    }

    /// <summary>
    /// 供命令行 / CI 使用，例如：
    /// Unity.exe -quit -batchmode -projectPath "..." -executeMethod AddressablesBuildSingleImage.BuildFromCommandLine
    /// 可选环境变量：ADDRESSABLES_IMAGE_PATH、ADDRESSABLES_ADDRESS（未设置则使用脚本内常量）。
    /// </summary>
    public static void BuildFromCommandLine()
    {
        var path = Environment.GetEnvironmentVariable("ADDRESSABLES_IMAGE_PATH");
        if (string.IsNullOrWhiteSpace(path))
            path = ImageAssetPath;

        var addr = Environment.GetEnvironmentVariable("ADDRESSABLES_ADDRESS");
        if (string.IsNullOrWhiteSpace(addr))
            addr = Address;

        var ok = TryBuild(path, addr, out var error);
        if (!ok)
            Debug.LogError(error);

        EditorApplication.Exit(ok ? 0 : 1);
    }

    /// <summary>
    /// 仅执行 Addressables 内容构建（不修改分组与条目）。适用于你已在 Groups 窗口里手动标记好资源的情况。
    /// </summary>
    [MenuItem("Tools/Addressables/仅执行 Build Player Content", priority = 11)]
    public static void BuildPlayerContentOnly()
    {
        if (!TryBuildPlayerContent(out var error))
        {
            EditorUtility.DisplayDialog("Addressables 打包失败", error, "确定");
            return;
        }

        EditorUtility.DisplayDialog("Addressables 打包完成", "内容已生成。\n详见 Console 输出。", "确定");
    }

    public static bool TryBuild(string imageAssetPath, string address, out string error)
    {
        error = null;

        if (string.IsNullOrWhiteSpace(imageAssetPath))
        {
            error = "图片路径为空。";
            return false;
        }

        if (!imageAssetPath.StartsWith("Assets/", StringComparison.Ordinal))
        {
            error = $"图片路径必须以 Assets/ 开头：{imageAssetPath}";
            return false;
        }

        if (!File.Exists(imageAssetPath))
        {
            error = $"找不到资源文件：{imageAssetPath}";
            return false;
        }

        var main = AssetDatabase.LoadMainAssetAtPath(imageAssetPath);
        if (main == null)
        {
            error = $"无法加载主资源：{imageAssetPath}";
            return false;
        }

        if (main is not Texture2D && main is not Sprite)
        {
            error = $"该资源主对象不是 Texture2D / Sprite（当前类型：{main.GetType().Name}）。请换一张图片或调整导入设置。";
            return false;
        }

        var settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
        {
            error = "未找到 Addressables 设置。请先通过 Window → Asset Management → Addressables → Groups 初始化 Addressables。";
            return false;
        }

        var guid = AssetDatabase.AssetPathToGUID(imageAssetPath);
        if (string.IsNullOrEmpty(guid))
        {
            error = $"无法解析资源的 GUID：{imageAssetPath}";
            return false;
        }

        var group = settings.DefaultGroup;
        if (group == null)
        {
            error = "Addressables 默认分组（Default Group）为空。";
            return false;
        }

        var entry = settings.CreateOrMoveEntry(guid, group);
        if (entry == null)
        {
            error = "CreateOrMoveEntry 失败，未能创建 Addressable 条目。";
            return false;
        }

        entry.SetAddress(string.IsNullOrWhiteSpace(address) ? Path.GetFileNameWithoutExtension(imageAssetPath) : address);

        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();

        return TryBuildPlayerContent(out error);
    }

    static bool TryBuildPlayerContent(out string error)
    {
        error = null;

        var settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
        {
            error = "未找到 Addressables 设置。";
            return false;
        }

        AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult result);

        if (result == null)
        {
            error = "BuildPlayerContent 返回结果为 null。";
            return false;
        }

        if (!string.IsNullOrEmpty(result.Error))
        {
            error = result.Error;
            return false;
        }

        Debug.Log($"[Addressables] 打包成功。输出：{result.OutputPath}，LocationCount={result.LocationCount}，耗时 {result.Duration:F2}s");
        return true;
    }
}
#endif
