using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Inkleap.Editor
{
    // A scene's content as text, with references named by path instead of file ID, so a rebuild that changes nothing compares equal.
    public static class SceneDump
    {
        const string LocalPosition = "m_LocalPosition";
        const string FontMaxSize = "m_FontData.m_MaxSize";

        public static string Of(Scene scene)
        {
            var sb = new StringBuilder();
            foreach (GameObject root in scene.GetRootGameObjects()) Dump(root.transform, 0, sb);
            return sb.ToString();
        }

        static void Dump(Transform t, int depth, StringBuilder sb)
        {
            sb.Append(' ', depth).Append(t.name).Append(t.gameObject.activeSelf ? " +" : " -")
                .Append(" layer ").Append(t.gameObject.layer).Append('\n');
            foreach (Component c in t.GetComponents<Component>())
            {
                if (c == null)
                {
                    sb.Append(' ', depth + 1).Append("<missing script>\n");
                    continue;
                }
                sb.Append(' ', depth + 1).Append(c.GetType().Name).Append('\n');
                // A root canvas sizes its own rect to the screen when the scene loads, so its numbers say nothing about the build.
                if (c is RectTransform && t.TryGetComponent(out Canvas canvas) && canvas.isRootCanvas) continue;
                var it = new SerializedObject(c).GetIterator();
                for (bool enter = true; it.NextVisible(enter); enter = true)
                {
                    // A rect's position follows from its anchors and its parent's size, which the root canvas takes from the screen.
                    if (c is RectTransform && it.propertyPath.StartsWith(LocalPosition)) continue;
                    // Text raises its best-fit ceiling to the font size only as it is written to disk.
                    if (it.propertyPath == FontMaxSize) continue;
                    string value = Value(it);
                    if (value != null) sb.Append(' ', depth + 2).Append(it.propertyPath).Append(" = ").Append(value).Append('\n');
                }
            }
            for (int i = 0; i < t.childCount; i++) Dump(t.GetChild(i), depth + 1, sb);
        }

        static string Value(SerializedProperty p)
        {
            var inv = CultureInfo.InvariantCulture;
            switch (p.propertyType)
            {
                case SerializedPropertyType.Integer:
                case SerializedPropertyType.LayerMask:
                case SerializedPropertyType.ArraySize:
                case SerializedPropertyType.Character:
                    return p.longValue.ToString(inv);
                case SerializedPropertyType.Boolean: return p.boolValue ? "true" : "false";
                case SerializedPropertyType.Float: return p.doubleValue.ToString("R", inv);
                case SerializedPropertyType.String: return p.stringValue;
                case SerializedPropertyType.Enum: return p.enumValueFlag.ToString(inv);
                case SerializedPropertyType.Color: return p.colorValue.ToString("R");
                case SerializedPropertyType.Vector2: return p.vector2Value.ToString("R");
                case SerializedPropertyType.Vector3: return p.vector3Value.ToString("R");
                case SerializedPropertyType.Vector4: return p.vector4Value.ToString("R");
                case SerializedPropertyType.Quaternion: return p.quaternionValue.ToString("R");
                case SerializedPropertyType.Rect: return p.rectValue.ToString("R");
                case SerializedPropertyType.Bounds: return p.boundsValue.ToString("R");
                case SerializedPropertyType.ObjectReference: return Reference(p.objectReferenceValue);
                default: return null;
            }
        }

        static string Reference(Object o)
        {
            if (o == null) return "null";
            string asset = AssetDatabase.GetAssetPath(o);
            if (!string.IsNullOrEmpty(asset)) return asset + ":" + o.name + ":" + o.GetType().Name;
            Transform t = o is Component c ? c.transform : o is GameObject g ? g.transform : null;
            if (t == null) return o.GetType().Name + ":" + o.name;
            var path = new StringBuilder(t.name);
            for (Transform up = t.parent; up != null; up = up.parent) path.Insert(0, up.name + "/");
            return path + ":" + o.GetType().Name;
        }
    }
}
