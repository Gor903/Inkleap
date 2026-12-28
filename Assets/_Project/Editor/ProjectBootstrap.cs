using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Inkleap.Editor
{
    // Command-line entry for tools/bootstrap.sh; the log marker is what the script trusts, since a batch editor can exit 0 after a failure.
    public static class ProjectBootstrap
    {
        public const string OkMarker = "[Inkleap] SETUP OK";
        const int NewInputSystemOnly = 1;

        public static void CISetup()
        {
            try
            {
                UseNewInputSystemOnly();
                CheckUrp();
                GameConfigBuilder.EnsureAsset();
                SceneBuilder.Build();
                AssetDatabase.SaveAssets();
                Debug.Log(OkMarker);
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        // No PlayerSettings API exposes this switch, so the serialized field is written.
        static void UseNewInputSystemOnly()
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var handler = settings.FindProperty("activeInputHandler");
            if (handler == null) throw new InvalidOperationException("ProjectSettings has no activeInputHandler.");
            handler.intValue = NewInputSystemOnly;
            settings.ApplyModifiedProperties();
        }

        static void CheckUrp()
        {
            if (QualitySettings.renderPipeline is not UniversalRenderPipelineAsset)
                throw new InvalidOperationException("The active quality level does not use the URP asset.");
        }
    }
}
