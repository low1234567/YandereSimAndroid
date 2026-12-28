using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class AutoPortBuilder
{
    public static void BuildAndroid()
    {
        string apkOutputPath = GetCommandLineArg("-apkOutputPath=", "./Builds/YandereSimulator_Android.apk");
        Debug.Log($"[AutoPortBuilder] Starting Android port build -> {apkOutputPath}");

        ConfigureAndroidPlayerSettings();
        OptimizeTexturesForMobile();
        FixBrokenDesktopShaders();

        string[] enabledScenes = EditorBuildSettings.scenes
            .Where(s => s.enabled && !string.IsNullOrEmpty(s.path))
            .Select(s => s.path)
            .ToArray();

        if (enabledScenes.Length == 0)
        {
            // Fallback: grab all scenes inside Assets/Scenes if BuildSettings wasn't populated by AssetRipper
            enabledScenes = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .ToArray();
        }

        if (enabledScenes.Length == 0)
        {
            Debug.LogError("[AutoPortBuilder] No scenes found to build! Check AssetRipper export.");
            EditorApplication.Exit(1);
            return;
        }

        string outputDir = Path.GetDirectoryName(apkOutputPath);
        if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
        {
            Directory.CreateDirectory(outputDir);
        }

        BuildPlayerOptions buildOptions = new BuildPlayerOptions
        {
            scenes = enabledScenes,
            locationPathName = apkOutputPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"[AutoPortBuilder] Build SUCCEEDED! Size: {summary.totalSize / (1024 * 1024)} MB");
            EditorApplication.Exit(0);
        }
        else
        {
            Debug.LogError($"[AutoPortBuilder] Build FAILED with result: {summary.result}");
            EditorApplication.Exit(1);
        }
    }

    private static void ConfigureAndroidPlayerSettings()
    {
        Debug.Log("[AutoPortBuilder] Configuring ARM64, IL2CPP, Vulkan, and ASTC settings...");

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        }

        // Hardware ASTC compression (ideal for Snapdragon 870 / Adreno 650)
        EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

        // 64-bit ARM64 + IL2CPP
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel30; // Android 11+

        // Set Vulkan first with OpenGLES3 fallback
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[]
        {
            GraphicsDeviceType.Vulkan,
            GraphicsDeviceType.OpenGLES3
        });

        PlayerSettings.companyName = "CommunityPort";
        PlayerSettings.productName = "YandereSimulatorAndroid";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.community.yansimandroid");
    }

    private static void FixBrokenDesktopShaders()
    {
        Debug.Log("[AutoPortBuilder] Scanning materials for broken/desktop shaders...");

        // Prefer our custom mobile toon shader if present, otherwise fall back to Unity's built-in Mobile/Diffuse
        Shader fallbackShader = Shader.Find("Custom/MobileToon");
        if (fallbackShader == null)
        {
            fallbackShader = Shader.Find("Mobile/Diffuse");
        }
        if (fallbackShader == null)
        {
            fallbackShader = Shader.Find("Standard");
        }

        string[] materialGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets" });
        int swappedCount = 0;

        foreach (string guid in materialGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) continue;

            bool isBroken = mat.shader == null
                || mat.shader.name == "Hidden/InternalErrorShader"
                || !mat.shader.isSupported
                || mat.shader.name.Contains("DirectX")
                || mat.shader.name.Contains("PostProcessing");

            if (isBroken && fallbackShader != null)
            {
                Texture mainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                Color mainColor = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;

                mat.shader = fallbackShader;

                if (mainTex != null && mat.HasProperty("_MainTex"))
                {
                    mat.SetTexture("_MainTex", mainTex);
                }
                if (mat.HasProperty("_Color"))
                {
                    mat.SetColor("_Color", mainColor);
                }

                EditorUtility.SetDirty(mat);
                swappedCount++;
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[AutoPortBuilder] Remapped {swappedCount} incompatible desktop materials to '{fallbackShader?.name}'.");
    }

    private static void OptimizeTexturesForMobile()
    {
        Debug.Log("[AutoPortBuilder] Applying ASTC compression and 2048px cap to textures...");

        string[] textureGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" });
        int updatedCount = 0;

        foreach (string guid in textureGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;

            TextureImporterPlatformSettings androidSettings = importer.GetPlatformTextureSettings("Android");
            if (!androidSettings.overridden || androidSettings.maxTextureSize > 2048)
            {
                androidSettings.overridden = true;
                androidSettings.maxTextureSize = 2048;
                androidSettings.format = TextureImporterFormat.ASTC_6x6;
                importer.SetPlatformTextureSettings(androidSettings);
                importer.SaveAndReimport();
                updatedCount++;
            }
        }

        Debug.Log($"[AutoPortBuilder] Updated Android ASTC import settings on {updatedCount} textures.");
    }

    private static string GetCommandLineArg(string prefix, string defaultValue)
    {
        string[] args = Environment.GetCommandLineArgs();
        foreach (string arg in args)
        {
            if (arg.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return arg.Substring(prefix.Length).Trim('"');
            }
        }
        return defaultValue;
    }
}
