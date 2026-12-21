using System;
using System.IO;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif
namespace ConversationEngine.SceneBuilder
{
    public static class SceneBuilderHelper
    {
        #region Transform Helpers
        public static void SetSiblingIndex(Transform parent, Transform target, int index)
        {
            if (parent == null || target == null) return;
            if (target.parent != parent) target.SetParent(parent, false);
            target.SetSiblingIndex(index);
        }
        public static GameObject CreateChildObject(Transform parent, string objectName)
        {
            if (parent == null) return null;
            GameObject childObject = new GameObject(objectName);
            childObject.transform.SetParent(parent, false);
            if (parent is RectTransform && childObject.GetComponent<RectTransform>() == null) childObject.AddComponent<RectTransform>();
            return childObject;
        }
        public static void ClearChildren(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (child == null) continue;
                UnityEngine.Object.Destroy(child.gameObject);
            }
        }
        public static void PlaceActorForPreview(GameObject actorObject, int index, int totalCount)
        {
            if (actorObject == null) return;
            float spacing = 320f;
            int row = index / 4;
            int column = index % 4;
            float centeredColumn = column - 1.5f;
            float x = centeredColumn * spacing;
            float y = -row * 220f;
            RectTransform rectTransform = actorObject.transform as RectTransform;
            if (rectTransform != null)
            {
                rectTransform.anchorMin = new Vector2(0.5f, 0f);
                rectTransform.anchorMax = new Vector2(0.5f, 0f);
                rectTransform.pivot = new Vector2(0.5f, 0f);
                rectTransform.anchoredPosition = new Vector2(x, y);
                return;
            }
            actorObject.transform.localPosition = new Vector3(x * 0.01f, row * 0.01f, 0f);
        }
        #endregion

        #region Resource Paths
        public static string ResolveResourceExtension(string guid, string path)
        {
            string resolvedPath = ResolveAssetPath(guid, path);
            if (string.IsNullOrWhiteSpace(resolvedPath)) return "";
            return Path.GetExtension(resolvedPath).ToLowerInvariant();
        }
        public static string ResolveAssetPath(string guid, string path)
        {
#if UNITY_EDITOR
            if (!string.IsNullOrWhiteSpace(guid))
            {
                string pathByGuid = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrWhiteSpace(pathByGuid)) return NormalizePath(pathByGuid);
            }
#endif
            return NormalizePath(path);
        }
        public static string NormalizePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return "";
            return path.Replace('\\', '/').Trim();
        }
        public static string ToResourcesPath(string fullPath)
        {
            string normalizedPath = NormalizePath(fullPath);
            if (string.IsNullOrWhiteSpace(normalizedPath)) return "";
            int resourcesIndex = normalizedPath.IndexOf("/Resources/", StringComparison.OrdinalIgnoreCase);
            if (resourcesIndex >= 0)
            {
                int startIndex = resourcesIndex + "/Resources/".Length;
                if (startIndex >= normalizedPath.Length) return "";
                normalizedPath = normalizedPath.Substring(startIndex);
            }
            string extension = Path.GetExtension(normalizedPath);
            if (!string.IsNullOrWhiteSpace(extension)) normalizedPath = normalizedPath.Substring(0, normalizedPath.Length - extension.Length);
            return normalizedPath;
        }
        #endregion
    }
}