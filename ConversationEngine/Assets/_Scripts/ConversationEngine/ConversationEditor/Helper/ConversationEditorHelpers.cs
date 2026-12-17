using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using ConversationEngine.ConversationScheme;
namespace ConversationEngine.ConversationEditor.Helper
{
    /// <summary>
    /// Helper methods for the Conversation Editor Window
    /// </summary>
    public static class ConversationEditorHelpers
    {
        #region Deprecated code
        /// <summary>
        /// Check if a point is near a bezier curve
        /// </summary>
        public static bool IsPointNearBezierCurve(Vector2 point, Vector2 start, Vector2 end, float threshold = 10f)
        {
            Vector2 startTangent = start + Vector2.right * 50;
            Vector2 endTangent = end + Vector2.left * 50;
            int samples = 20;
            for (int i = 0; i <= samples; i++)
            {
                float t = i / (float)samples;
                Vector2 curvePoint = CalculateBezierPoint(t, start, startTangent, endTangent, end);
                if (Vector2.Distance(point, curvePoint) < threshold)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Calculate a point on a cubic bezier curve
        /// </summary>
        public static Vector2 CalculateBezierPoint(float t, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3)
        {
            float u = 1 - t;
            float tt = t * t;
            float uu = u * u;
            float uuu = uu * u;
            float ttt = tt * t;
            Vector2 p = uuu * p0;
            p += 3 * uu * t * p1;
            p += 3 * u * tt * p2;
            p += ttt * p3;
            return p;
        }

        /// <summary>
        /// Auto-arrange nodes in a horizontal or vertical layout
        /// </summary>
        public static void AutoArrangeNodes(List<ConversationNode> nodes, float spacing, bool horizontal = true)
        {
            if (nodes == null || nodes.Count == 0) return;
            var startNode = nodes.FirstOrDefault(n => ConversationNodeUtility.ParseConversationNodeType(n.NodeType) == ConversationNodeType.Start);
            if (startNode == null) return;
            Dictionary<int, List<ConversationNode>> layers = new Dictionary<int, List<ConversationNode>>();
            HashSet<int> visited = new HashSet<int>();
            Queue<(ConversationNode node, int layer)> queue = new Queue<(ConversationNode, int)>();
            queue.Enqueue((startNode, 0));
            visited.Add(startNode.Id);
            int maxLayer = 0;
            while (queue.Count > 0)
            {
                var (currentNode, layer) = queue.Dequeue();
                if (!layers.ContainsKey(layer))
                    layers[layer] = new List<ConversationNode>();
                layers[layer].Add(currentNode);
                maxLayer = Mathf.Max(maxLayer, layer);
                List<int> connectedIds = new List<int>();
                if (currentNode.NextNodeId > 0)
                    connectedIds.Add(currentNode.NextNodeId);
                if (currentNode.Options != null)
                {
                    foreach (var option in currentNode.Options)
                    {
                        if (option.NextNodeId > 0)
                            connectedIds.Add(option.NextNodeId);
                    }
                }
                if (currentNode.conditionalBranch != null)
                {
                    var branch = currentNode.conditionalBranch;
                    if (branch.NextNodeIdTrue > 0) connectedIds.Add(branch.NextNodeIdTrue);
                    if (branch.NextNodeIdFalse > 0) connectedIds.Add(branch.NextNodeIdFalse);
                }
                foreach (var id in connectedIds)
                {
                    if (!visited.Contains(id))
                    {
                        var nextNode = nodes.FirstOrDefault(n => n.Id == id);
                        if (nextNode != null)
                        {
                            visited.Add(id);
                            queue.Enqueue((nextNode, layer + 1));
                        }
                    }
                }
            }
            float currentOffset = 0;
            foreach (var layer in layers.OrderBy(kvp => kvp.Key))
            {
                int layerIndex = layer.Key;
                var layerNodes = layer.Value;
                float layerHeight = layerNodes.Count * 120;
                float startY = -layerHeight / 2;
                for (int i = 0; i < layerNodes.Count; i++)
                {
                    var node = layerNodes[i];
                    if (horizontal)
                    {
                        node.EditorPosition = new Vector2(layerIndex * spacing, startY + i * 120);
                    }
                    else
                    {
                        node.EditorPosition = new Vector2(startY + i * 120, layerIndex * spacing);
                    }
                }
            }
        }

        /// <summary>
        /// Check if a rect contains a point, accounting for zoom and pan
        /// </summary>
        public static bool RectContainsPoint(Rect rect, Vector2 point, Vector2 panOffset, float zoom)
        {
            Rect transformedRect = new Rect(
                rect.x * zoom + panOffset.x,
                rect.y * zoom + panOffset.y,
                rect.width * zoom,
                rect.height * zoom
            );
            return transformedRect.Contains(point);
        }
        #endregion

        #region Connections
        public static Rect EncapsulateRect(Rect a, Rect b)
        {
            float xMin = Mathf.Min(a.xMin, b.xMin);
            float yMin = Mathf.Min(a.yMin, b.yMin);
            float xMax = Mathf.Max(a.xMax, b.xMax);
            float yMax = Mathf.Max(a.yMax, b.yMax);
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }
        public static Rect GetNodeWorldRect(Vector2 nodeCenter, Vector2 nodeSize)
        {
            return new Rect(nodeCenter - nodeSize * 0.5f, nodeSize);
        }
        public static Rect GetOptionWorldRect(Vector2 parentCenter, Vector2 parentSize, Vector2 optionLocalPosition, Vector2 optionSize)
        {
            Rect parentRect = GetNodeWorldRect(parentCenter, parentSize);
            return new Rect(parentRect.position + optionLocalPosition, optionSize);
        }
        public static void DrawConnectionLine(Vector2 startCenter, Vector2 startSize, Vector2 endCenter, Vector2 endSize, float lineThickness, Color lineColor, System.Func<Vector2, Vector2> worldToGraph, ConversationNodeType startType = ConversationNodeType.Dialogue, ConversationNodeType endType = ConversationNodeType.Dialogue)
        {
            DrawConnectionLine(GetNodeWorldRect(startCenter, startSize), GetNodeWorldRect(endCenter, endSize), lineThickness, lineColor, worldToGraph, startType, endType);
        }
        public static void DrawConnectionLine(Rect startRect, Rect endRect, float lineThickness, Color lineColor, System.Func<Vector2, Vector2> worldToGraph, ConversationNodeType startType = ConversationNodeType.Dialogue, ConversationNodeType endType = ConversationNodeType.Dialogue)
        {
            if (worldToGraph == null) return;
            Vector2 startPoint = GetConnectionPoint(startRect, endRect.center, startType);
            Vector2 endPoint = GetConnectionPoint(endRect, startRect.center, endType);
            DrawBezierConnection(worldToGraph(startPoint), worldToGraph(endPoint), lineThickness, lineColor);
        }
        private static Vector2 GetConnectionPoint(Rect nodeRect, Vector2 fromWorldPosition, ConversationNodeType nodeType)
        {
            if (nodeRect.width <= 0f || nodeRect.height <= 0f) return nodeRect.center;
            Vector2 center = nodeRect.center;
            Vector2 direction = fromWorldPosition - center;
            switch (nodeType)
            {
                case ConversationNodeType.Conditional:
                    float halfWidth = nodeRect.width * 0.5f;
                    float halfHeight = nodeRect.height * 0.5f;
                    if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
                        return direction.x < 0f ? new Vector2(center.x - halfWidth, center.y) : new Vector2(center.x + halfWidth, center.y);
                    return direction.y < 0f ? new Vector2(center.x, center.y - halfHeight) : new Vector2(center.x, center.y + halfHeight);
                default:
                    if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
                        return direction.x < 0f ? new Vector2(nodeRect.xMin, center.y) : new Vector2(nodeRect.xMax, center.y);
                    return direction.y < 0f ? new Vector2(center.x, nodeRect.yMin) : new Vector2(center.x, nodeRect.yMax);
            }
        }
        private static void DrawBezierConnection(Vector2 start, Vector2 end, float lineThickness, Color lineColor)
        {
            Handles.color = lineColor;
            Vector2 delta = end - start;
            Vector2 startTangent;
            Vector2 endTangent;
            if (delta.sqrMagnitude < 0.0001f)
            {
                Vector2 fallback = Vector2.right * 50f;
                startTangent = start + fallback;
                endTangent = end - fallback;
            }
            else
            {
                float distance = delta.magnitude;
                float tangentLength = Mathf.Clamp(distance * 0.5f, 50f, 200f);
                Vector2 tangent = delta.normalized * tangentLength;
                startTangent = start + tangent;
                endTangent = end - tangent;
            }
            Handles.DrawBezier(start, end, startTangent, endTangent, lineColor, null, lineThickness);
            Vector2 direction = (end - endTangent).normalized;
            if (direction.sqrMagnitude < 0.0001f) direction = Vector2.down;
            float arrowLength = Mathf.Max(10f, lineThickness * 2f);
            float arrowWidth = Mathf.Max(5f, lineThickness);
            Vector2 arrowPoint1 = end - direction * arrowLength + new Vector2(-direction.y, direction.x) * arrowWidth;
            Vector2 arrowPoint2 = end - direction * arrowLength - new Vector2(-direction.y, direction.x) * arrowWidth;
            Handles.DrawAAPolyLine(lineThickness, end, arrowPoint1);
            Handles.DrawAAPolyLine(lineThickness, end, arrowPoint2);
        }
        #endregion

        #region Text Formatting
        /// <summary>
        /// Get a formatted node description for dropdowns
        /// </summary>
        public static string GetNodeDropdownText(ConversationNode node)
        {
            if (node == null) return "NINGUNO";
            string actorPart = string.IsNullOrEmpty(node.SpeakerActorId) ? "" : $" - {node.SpeakerActorId}";
            string textPart = string.IsNullOrEmpty(node.Text) ? "" : $" - {(node.Text.Length > 30 ? node.Text.Substring(0, 30) + "..." : node.Text)}";
            string nodeTypePart = "";
            switch (ConversationNodeUtility.ParseConversationNodeType(node.NodeType))
            {
                case ConversationNodeType.Start:
                    nodeTypePart = " [START]";
                    break;
                case ConversationNodeType.End:
                    nodeTypePart = " [END]";
                    break;
                case ConversationNodeType.Function:
                    nodeTypePart = " [FUNC]";
                    break;
                case ConversationNodeType.Conditional:
                    nodeTypePart = " [COND]";
                    break;
            }
            return $"{node.Id}{actorPart}{textPart}{nodeTypePart}";
        }
        public static bool ParseBooleanCondition(string value)
        {
            return NormalizeBooleanValue(value) == "true";
        }
        public static string NormalizeBooleanValue(string rawValue)
        {
            string value = (rawValue ?? "").Trim();
            if (string.IsNullOrEmpty(value)) return "true";
            string lowerValue = value.ToLowerInvariant();
            if (lowerValue == "true" || lowerValue == "1") return "true";
            if (lowerValue == "false" || lowerValue == "0") return "false";
            if ("true".StartsWith(lowerValue) || lowerValue.StartsWith("true")) return "true";
            if ("false".StartsWith(lowerValue) || lowerValue.StartsWith("false")) return "false";
            if (lowerValue[0] == 't') return "true";
            if (lowerValue[0] == 'f') return "false";
            return "true";
        }
        public static string BuildPreviewText(string sourceText, int maxLength, string emptyFallback = "")
        {
            if (string.IsNullOrEmpty(sourceText)) return emptyFallback;
            int safeLength = Mathf.Max(1, maxLength);
            if (sourceText.Length <= safeLength) return sourceText;
            int trimmedLength = Mathf.Max(1, safeLength - 3);
            return sourceText.Substring(0, trimmedLength) + "...";
        }
        #endregion

        #region Resource Paths
        public static bool TryResolveResourceAssetPath(string conversationFilePath, string resourceGuid, string resourcePath, out string resolvedAssetPath, out bool resolvedByGuid)
        {
            resolvedAssetPath = "";
            resolvedByGuid = false;
            string normalizedGuid = string.IsNullOrWhiteSpace(resourceGuid) ? "" : resourceGuid.Trim();
            if (!string.IsNullOrWhiteSpace(normalizedGuid))
            {
                string guidAssetPath = AssetDatabase.GUIDToAssetPath(normalizedGuid);
                if (IsValidAssetPath(guidAssetPath))
                {
                    resolvedAssetPath = guidAssetPath;
                    resolvedByGuid = true;
                    return true;
                }
            }
            if (string.IsNullOrWhiteSpace(resourcePath)) return false;
            string normalizedPath = resourcePath.Replace("\\", "/");
            if (normalizedPath.StartsWith("Assets/"))
            {
                if (!IsValidAssetPath(normalizedPath)) return false;
                resolvedAssetPath = normalizedPath;
                return true;
            }
            if (string.IsNullOrWhiteSpace(conversationFilePath)) return false;
            string conversationAbsolutePath = Path.GetFullPath(conversationFilePath);
            string conversationRootFolder = Path.GetDirectoryName(conversationAbsolutePath);
            if (string.IsNullOrWhiteSpace(conversationRootFolder)) return false;
            string combinedAbsolutePath = Path.Combine(conversationRootFolder, normalizedPath);
            string assetPath = ToAssetPath(combinedAbsolutePath);
            if (!IsValidAssetPath(assetPath)) return false;
            resolvedAssetPath = assetPath;
            return true;
        }
        public static int SyncResourcePathAndGuid(Resource resource, string conversationFilePath)
        {
            if (resource == null) return 0;
            if (!TryResolveResourceAssetPath(conversationFilePath, resource.GUID, resource.Path, out string resolvedAssetPath, out bool _)) return 0;
            int updatedFields = 0;
            if (string.IsNullOrWhiteSpace(resource.GUID))
            {
                string guid = AssetDatabase.AssetPathToGUID(resolvedAssetPath);
                if (!string.IsNullOrWhiteSpace(guid))
                {
                    resource.GUID = guid;
                    updatedFields++;
                }
            }
            if (string.IsNullOrWhiteSpace(resource.Path))
            {
                if (TryGetPathRelativeToConversation(conversationFilePath, resolvedAssetPath, out string relativePath))
                {
                    resource.Path = relativePath;
                    updatedFields++;
                }
            }
            return updatedFields;
        }
        public static int SyncPathAndGuid(string conversationFilePath, ref string path, ref string guid)
        {
            if (!TryResolveResourceAssetPath(conversationFilePath, guid, path, out string resolvedAssetPath, out bool _)) return 0;
            int updatedFields = 0;
            if (string.IsNullOrWhiteSpace(guid))
            {
                string newGuid = AssetDatabase.AssetPathToGUID(resolvedAssetPath);
                if (!string.IsNullOrWhiteSpace(newGuid))
                {
                    guid = newGuid;
                    updatedFields++;
                }
            }
            if (string.IsNullOrWhiteSpace(path))
            {
                if (TryGetPathRelativeToConversation(conversationFilePath, resolvedAssetPath, out string relativePath))
                {
                    path = relativePath;
                    updatedFields++;
                }
            }
            return updatedFields;
        }
        public static int SyncConversationResourceIdentifiers(ConversationData conversationData, string conversationFilePath)
        {
            if (conversationData?.ResourceManager == null) return 0;
            int updatedFields = 0;
            if (conversationData.ResourceManager.SceneBackgrounds != null)
            {
                foreach (var background in conversationData.ResourceManager.SceneBackgrounds) updatedFields += SyncResourcePathAndGuid(background, conversationFilePath);
            }
            if (conversationData.ResourceManager.AudioBackgrounds != null)
            {
                foreach (var audioBackground in conversationData.ResourceManager.AudioBackgrounds) updatedFields += SyncResourcePathAndGuid(audioBackground, conversationFilePath);
            }
            if (conversationData.ResourceManager.Actors == null) return updatedFields;
            foreach (var actor in conversationData.ResourceManager.Actors)
            {
                updatedFields += SyncResourcePathAndGuid(actor, conversationFilePath);
                if (actor == null) continue;
                updatedFields += SyncPathAndGuid(conversationFilePath, ref actor.IconPath, ref actor.IconPathGUID);
            }
            return updatedFields;
        }
        public static string GetResourceGuidFromPath(string conversationFilePath, string resourcePath)
        {
            if (!TryResolveResourceAssetPath(conversationFilePath, "", resourcePath, out string resolvedAssetPath, out bool _)) return "";
            return AssetDatabase.AssetPathToGUID(resolvedAssetPath);
        }
        public static bool IsMissingResource(Resource resource, string conversationFilePath)
        {
            if (resource == null) return true;
            return !TryResolveResourceAssetPath(conversationFilePath, resource.GUID, resource.Path, out string _, out bool _);
        }
        public static bool IsMissingResource(string conversationFilePath, string resourceGuid, string resourcePath)
        {
            return !TryResolveResourceAssetPath(conversationFilePath, resourceGuid, resourcePath, out string _, out bool _);
        }
        public static bool IsValidActorAssetReference(string conversationFilePath, string actorGuid, string actorPath, out string validationMessage)
        {
            validationMessage = "";
            bool hasReferenceData = !string.IsNullOrWhiteSpace(actorGuid) || !string.IsNullOrWhiteSpace(actorPath);
            if (!hasReferenceData) return true;
            if (!TryResolveResourceAssetPath(conversationFilePath, actorGuid, actorPath, out string resolvedAssetPath, out bool _))
            {
                validationMessage = "Missing actor file: the asset cannot be resolved by GUID or Path.";
                return false;
            }
            string extension = Path.GetExtension(resolvedAssetPath).ToLowerInvariant();
            switch (extension)
            {
                case ".actor":
                    return true;
                case ".prefab":
                    GameObject prefabRoot = AssetDatabase.LoadAssetAtPath<GameObject>(resolvedAssetPath);
                    if (prefabRoot == null)
                    {
                        validationMessage = "Invalid actor file: prefab root object could not be loaded.";
                        return false;
                    }
                    if (prefabRoot.GetComponent("ActorBuiltActor") == null)
                    {
                        validationMessage = "Invalid actor file: prefab root must contain ActorBuiltActor.";
                        return false;
                    }
                    return true;
                default:
                    validationMessage = "Invalid actor file: only .actor or .prefab files are allowed.";
                    return false;
            }
        }
        public static int ApplyActorMetadataFromAsset(Actor targetActor, string conversationFilePath, string actorGuid, string actorPath)
        {
            if (targetActor == null) return 0;
            if (!TryResolveResourceAssetPath(conversationFilePath, actorGuid, actorPath, out string resolvedActorPath, out bool _)) return 0;
            string extension = Path.GetExtension(resolvedActorPath).ToLowerInvariant();
            switch (extension)
            {
                case ".actor":
                    return ApplyActorMetadataFromActorFile(targetActor, resolvedActorPath);
                case ".prefab":
                    return ApplyActorMetadataFromPrefab(targetActor, resolvedActorPath);
                default:
                    return 0;
            }
        }
        private static int ApplyActorMetadataFromActorFile(Actor targetActor, string actorAssetPath)
        {
            if (targetActor == null || string.IsNullOrWhiteSpace(actorAssetPath)) return 0;
            TextAsset actorTextAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(actorAssetPath);
            if (actorTextAsset == null) return 0;
            string jsonContent = actorTextAsset.text;
            if (string.IsNullOrWhiteSpace(jsonContent)) return 0;
            Actor actorData = JsonUtility.FromJson<Actor>(jsonContent);
            if (actorData == null) return 0;
            int updatedFields = 0;
            updatedFields += ApplyNonEmptyValue(ref targetActor.Id, actorData.Id);
            string importedIconPath = actorData.IconPath ?? "";
            string importedIconGuid = actorData.IconPathGUID ?? "";
            if (TryResolveResourceAssetPath(actorAssetPath, importedIconGuid, importedIconPath, out string resolvedIconPath, out bool _))
            {
                importedIconPath = resolvedIconPath;
                if (string.IsNullOrWhiteSpace(importedIconGuid)) importedIconGuid = AssetDatabase.AssetPathToGUID(resolvedIconPath);
            }
            else if (!string.IsNullOrWhiteSpace(importedIconPath) && importedIconPath.StartsWith("Assets/"))
            {
                if (string.IsNullOrWhiteSpace(importedIconGuid)) importedIconGuid = AssetDatabase.AssetPathToGUID(importedIconPath);
            }
            updatedFields += ApplyNonEmptyValue(ref targetActor.IconPath, importedIconPath);
            updatedFields += ApplyNonEmptyValue(ref targetActor.IconPathGUID, importedIconGuid);
            return updatedFields;
        }
        private static int ApplyActorMetadataFromPrefab(Actor targetActor, string prefabAssetPath)
        {
            if (targetActor == null || string.IsNullOrWhiteSpace(prefabAssetPath)) return 0;
            GameObject prefabRoot = AssetDatabase.LoadAssetAtPath<GameObject>(prefabAssetPath);
            if (prefabRoot == null) return 0;
            Component actorDataComponent = prefabRoot.GetComponent("ActorData");
            if (actorDataComponent == null) return 0;
            int updatedFields = 0;
            string actorId = GetStringFieldValue(actorDataComponent, "Id");
            updatedFields += ApplyNonEmptyValue(ref targetActor.Id, actorId);
            string iconPath = "";
            string iconPathGuid = "";
            Sprite iconSprite = GetObjectFieldValue<Sprite>(actorDataComponent, "IconObject");
            if (iconSprite != null)
            {
                string spritePath = AssetDatabase.GetAssetPath(iconSprite);
                if (!string.IsNullOrWhiteSpace(spritePath))
                {
                    iconPath = spritePath;
                    iconPathGuid = AssetDatabase.AssetPathToGUID(spritePath);
                }
            }
            updatedFields += ApplyNonEmptyValue(ref targetActor.IconPath, iconPath);
            updatedFields += ApplyNonEmptyValue(ref targetActor.IconPathGUID, iconPathGuid);
            return updatedFields;
        }
        private static string GetStringFieldValue(Component sourceComponent, string fieldName)
        {
            if (sourceComponent == null || string.IsNullOrWhiteSpace(fieldName)) return "";
            SerializedObject serializedObject = new SerializedObject(sourceComponent);
            SerializedProperty fieldProperty = serializedObject.FindProperty(fieldName);
            if (fieldProperty == null || fieldProperty.propertyType != SerializedPropertyType.String) return "";
            return fieldProperty.stringValue ?? "";
        }
        private static T GetObjectFieldValue<T>(Component sourceComponent, string fieldName) where T : UnityEngine.Object
        {
            if (sourceComponent == null || string.IsNullOrWhiteSpace(fieldName)) return null;
            SerializedObject serializedObject = new SerializedObject(sourceComponent);
            SerializedProperty fieldProperty = serializedObject.FindProperty(fieldName);
            if (fieldProperty == null || fieldProperty.propertyType != SerializedPropertyType.ObjectReference) return null;
            return fieldProperty.objectReferenceValue as T;
        }
        private static int ApplyNonEmptyValue(ref string targetField, string sourceValue)
        {
            if (string.IsNullOrWhiteSpace(sourceValue)) return 0;
            if (string.Equals(targetField, sourceValue)) return 0;
            targetField = sourceValue;
            return 1;
        }
        private static bool TryGetPathRelativeToConversation(string conversationFilePath, string resolvedAssetPath, out string relativePath)
        {
            relativePath = "";
            if (string.IsNullOrWhiteSpace(conversationFilePath)) return false;
            string conversationAbsolutePath = Path.GetFullPath(conversationFilePath).Replace("\\", "/");
            string conversationRootFolder = Path.GetDirectoryName(conversationAbsolutePath);
            if (string.IsNullOrWhiteSpace(conversationRootFolder)) return false;
            string absoluteAssetPath = resolvedAssetPath;
            if (!Path.IsPathRooted(absoluteAssetPath))
            {
                absoluteAssetPath = Path.GetFullPath(resolvedAssetPath);
            }
            absoluteAssetPath = absoluteAssetPath.Replace("\\", "/");
            conversationRootFolder = conversationRootFolder.Replace("\\", "/");
            if (!absoluteAssetPath.StartsWith(conversationRootFolder + "/") && absoluteAssetPath != conversationRootFolder) return false;
            relativePath = absoluteAssetPath.Substring(conversationRootFolder.Length).TrimStart('/');
            return !string.IsNullOrWhiteSpace(relativePath);
        }
        private static string ToAssetPath(string absolutePath)
        {
            if (string.IsNullOrWhiteSpace(absolutePath)) return "";
            string normalizedAbsolutePath = Path.GetFullPath(absolutePath).Replace("\\", "/");
            string dataPath = Application.dataPath.Replace("\\", "/");
            if (!normalizedAbsolutePath.StartsWith(dataPath)) return "";
            return "Assets" + normalizedAbsolutePath.Substring(dataPath.Length);
        }
        private static bool IsValidAssetPath(string assetPath)
        {
            if (string.IsNullOrWhiteSpace(assetPath)) return false;
            return AssetDatabase.LoadMainAssetAtPath(assetPath) != null;
        }
        #endregion
    }
}
