using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class BundleInspector
{
    public static void Run()
    {
        string bundlePath = @"D:\SteamLibrary\steamapps\workshop\content\544550\3849297801\StandaloneWindows\simplereactor.assets";
        string outputPath = @"C:\Users\AMPW\source\repos\StationeersDeepCooling\simplereactor-inspection.txt";
        AssetBundle bundle = AssetBundle.LoadFromFile(bundlePath);
        StringBuilder output = new StringBuilder();
        foreach (string assetName in bundle.GetAllAssetNames())
        {
            Object asset = bundle.LoadAsset(assetName);
            output.AppendLine($"ASSET {assetName} :: {(asset == null ? "null" : asset.GetType().FullName)} :: {(asset == null ? "" : asset.name)}");
            GameObject gameObject = asset as GameObject;
            if (gameObject != null)
            {
                DumpGameObject(gameObject, output);
            }
        }
        bundle.Unload(true);
        File.WriteAllText(outputPath, output.ToString());
        Debug.Log("Bundle inspection written to " + outputPath);
    }

    private static void DumpGameObject(GameObject root, StringBuilder output)
    {
        DumpTransform(root.transform, output, 0);
    }

    private static void DumpTransform(Transform transform, StringBuilder output, int depth)
    {
        string indent = new string(' ', depth * 2);
        output.AppendLine($"{indent}OBJECT {transform.name} pos={transform.localPosition} rot={transform.localEulerAngles} scale={transform.localScale}");
        foreach (Component component in transform.GetComponents<Component>())
        {
            if (component == null)
            {
                output.AppendLine($"{indent}  COMPONENT <missing>");
                continue;
            }
            output.AppendLine($"{indent}  COMPONENT {component.GetType().FullName}");
            if (component is Transform)
            {
                continue;
            }
            DumpSerialized(component, output, indent + "    ");
        }
        for (int i = 0; i < transform.childCount; i++)
        {
            DumpTransform(transform.GetChild(i), output, depth + 1);
        }
    }

    private static string GetPropertyValue(SerializedProperty property)
    {
        switch (property.propertyType)
        {
            case SerializedPropertyType.Integer: return property.longValue.ToString();
            case SerializedPropertyType.Boolean: return property.boolValue.ToString();
            case SerializedPropertyType.Float: return property.doubleValue.ToString();
            case SerializedPropertyType.String: return property.stringValue;
            case SerializedPropertyType.Enum: return property.enumNames != null && property.enumValueIndex >= 0 && property.enumValueIndex < property.enumNames.Length ? property.enumNames[property.enumValueIndex] : property.enumValueIndex.ToString();
            case SerializedPropertyType.Vector3: return property.vector3Value.ToString();
            case SerializedPropertyType.Vector2: return property.vector2Value.ToString();
            case SerializedPropertyType.Quaternion: return property.quaternionValue.ToString();
            case SerializedPropertyType.Color: return property.colorValue.ToString();
            case SerializedPropertyType.Bounds: return property.boundsValue.ToString();
            default: return "<" + property.propertyType + ">";
        }
    }

    private static void DumpSerialized(Object target, StringBuilder output, string indent)
    {
        SerializedObject serializedObject;
        try
        {
            serializedObject = new SerializedObject(target);
        }
        catch
        {
            return;
        }
        SerializedProperty property = serializedObject.GetIterator();
        while (property.NextVisible(true))
        {
            string value;
            if (property.propertyType == SerializedPropertyType.ObjectReference)
            {
                value = property.objectReferenceValue == null
                    ? "null"
                    : $"{property.objectReferenceValue.GetType().Name}:{property.objectReferenceValue.name}";
            }
            else
            {
                value = GetPropertyValue(property);
            }
            output.AppendLine($"{indent}{property.propertyPath} [{property.propertyType}] = {value}");
        }
    }
}
