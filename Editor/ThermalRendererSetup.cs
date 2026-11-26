using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class ThermalRendererSetup
{
    private const string HotFeatureName = "ThermalHotPass";
    private const string FullscreenFeatureName = "ThermalFullscreenPass";
    private const string ThermalLayerName = "ThermalHot";

    [MenuItem("Tools/Thermal Camera/Setup Renderer Features")]
    public static string SetupRendererFeatures()
    {
        var hotMat = FindMaterial("M_ThermalHotObject");
        var fsMat = FindMaterial("M_ThermalFullscreen");
        if (hotMat == null || fsMat == null)
        {
            return "ERROR: Could not find M_ThermalHotObject.mat or M_ThermalFullscreen.mat in Assets/.";
        }

        int hotLayer = EnsureLayerExists(ThermalLayerName);
        if (hotLayer < 0)
        {
            return $"ERROR: Could not find or create layer '{ThermalLayerName}' in ProjectSettings/TagManager.asset.";
        }

        string[] rendererGuids = AssetDatabase.FindAssets("t:UniversalRendererData");
        int updated = 0;

        foreach (string guid in rendererGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.StartsWith("Assets/")) continue;

            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            if (rd == null) continue;

            var so = new SerializedObject(rd);
            var featuresProp = so.FindProperty("m_RendererFeatures");
            var mapProp = so.FindProperty("m_RendererFeatureMap");

            for (int i = featuresProp.arraySize - 1; i >= 0; i--)
            {
                var elem = featuresProp.GetArrayElementAtIndex(i);
                var obj = elem.objectReferenceValue;
                if (obj == null || obj.name == HotFeatureName || obj.name == FullscreenFeatureName)
                {
                    elem.objectReferenceValue = null;
                    featuresProp.DeleteArrayElementAtIndex(i);
                    if (i < mapProp.arraySize)
                    {
                        mapProp.DeleteArrayElementAtIndex(i);
                    }
                    so.ApplyModifiedProperties();
                    if (obj != null)
                    {
                        Object.DestroyImmediate(obj, true);
                    }
                }
            }

            var hotPass = ScriptableObject.CreateInstance<RenderObjects>();
            hotPass.name = HotFeatureName;
            hotPass.settings.passTag = HotFeatureName;
            hotPass.settings.Event = RenderPassEvent.AfterRenderingOpaques;
            hotPass.settings.filterSettings.RenderQueueType = RenderQueueType.Opaque;
            hotPass.settings.filterSettings.LayerMask = 1 << hotLayer;
            hotPass.settings.overrideMode = RenderObjects.RenderObjectsSettings.OverrideMaterialMode.Material;
            hotPass.settings.overrideMaterial = hotMat;
            hotPass.SetActive(true);
            AddFeatureToRenderer(rd, so, featuresProp, mapProp, hotPass);

            var fsPass = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
            fsPass.name = FullscreenFeatureName;
            fsPass.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing;
            fsPass.fetchColorBuffer = true;
            fsPass.requirements = ScriptableRenderPassInput.Color;
            fsPass.passMaterial = fsMat;
            fsPass.passIndex = 0;
            fsPass.SetActive(true);
            AddFeatureToRenderer(rd, so, featuresProp, mapProp, fsPass);

            rd.SetDirty();
            EditorUtility.SetDirty(rd);
            updated++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return $"OK: Configured thermal renderer features on {updated} URP renderer asset(s).";
    }

    private static Material FindMaterial(string materialName)
    {
        string[] guids = AssetDatabase.FindAssets($"{materialName} t:Material");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null && mat.name == materialName) return mat;
        }
        return null;
    }

    private static int EnsureLayerExists(string layerName)
    {
        int existing = LayerMask.NameToLayer(layerName);
        if (existing >= 0) return existing;

        var tagManagerAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (tagManagerAssets == null || tagManagerAssets.Length == 0) return -1;

        var tagManager = new SerializedObject(tagManagerAssets[0]);
        var layersProp = tagManager.FindProperty("layers");
        if (layersProp == null) return -1;

        for (int i = 8; i < layersProp.arraySize; i++)
        {
            var slot = layersProp.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(slot.stringValue))
            {
                slot.stringValue = layerName;
                tagManager.ApplyModifiedProperties();
                return i;
            }
        }
        return -1;
    }

    private static void AddFeatureToRenderer(
        UniversalRendererData rd,
        SerializedObject so,
        SerializedProperty featuresProp,
        SerializedProperty mapProp,
        ScriptableRendererFeature feature)
    {
        so.Update();
        AssetDatabase.AddObjectToAsset(feature, rd);
        EditorUtility.SetDirty(feature);
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId);

        featuresProp.arraySize++;
        featuresProp.GetArrayElementAtIndex(featuresProp.arraySize - 1).objectReferenceValue = feature;

        mapProp.arraySize++;
        mapProp.GetArrayElementAtIndex(mapProp.arraySize - 1).longValue = localId;

        so.ApplyModifiedProperties();
    }
}
