using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Лише для пробної збірки: вимикає старий режим рендера, з яким Unity 6.3 не збирає гру
class CiUpgrade : IPreprocessBuildWithReport
{
    public int callbackOrder => int.MinValue;

    public void OnPreprocessBuild(BuildReport report)
    {
        foreach (var guid in AssetDatabase.FindAssets("UniversalRenderPipelineGlobalSettings", new[] { "Assets" }))
        {
            var asset = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            var data  = new SerializedObject(asset);
            var p     = data.GetIterator();
            while (p.Next(true))
                if (p.name == "m_EnableRenderCompatibilityMode")
                {
                    Debug.Log($"CIUPGRADE {asset.name} {p.propertyPath} {p.boolValue} -> False");
                    p.boolValue = false;
                }
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }
        AssetDatabase.SaveAssets();
    }
}
