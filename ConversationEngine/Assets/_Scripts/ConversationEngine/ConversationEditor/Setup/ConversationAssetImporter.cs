using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEditor.Callbacks;
using UnityEngine;
using System;
using System.IO;
using ConversationEngine.ConversationScheme;
namespace ConversationEngine.ConversationEditor.Setup
{
    /// <summary>
    /// Custom asset importer for conversation JSON files
    /// Opens the conversation editor when double-clicking a valid conversation file
    /// </summary>
    [ScriptedImporter(1, "conversation")]
    public class ConversationAssetImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext ctx)
        {
            // Read the JSON file
            string jsonContent = File.ReadAllText(ctx.assetPath);
            try
            {
                var conversationData = ConversationNodeUtility.DeserializeConversationData(jsonContent);
                if (conversationData != null && 
                    conversationData.ConversationManager != null && 
                    conversationData.ResourceManager != null)
                {
                    var textAsset = new UnityEngine.TextAsset(jsonContent);
                    ctx.AddObjectToAsset("conversation", textAsset);
                    ctx.SetMainObject(textAsset);
                }
            }
            catch
            {
                var textAsset = new UnityEngine.TextAsset(jsonContent);
                ctx.AddObjectToAsset("text", textAsset);
                ctx.SetMainObject(textAsset);
            }
        }
    }

    /// <summary>
    /// Custom callback handler for opening conversation files
    /// </summary>
    public class ConversationAssetHandler
    {
        [OnOpenAsset(1)]
        public static bool OnOpenAsset(int instanceID, int line)
        {
            string assetPath = AssetDatabase.GetAssetPath(instanceID);
            if (!assetPath.EndsWith(".conversation")) return false;
            try
            {
                string jsonContent = File.ReadAllText(assetPath);
                var conversationData = ConversationNodeUtility.DeserializeConversationData(jsonContent);
                if (conversationData != null && 
                    conversationData.ConversationManager != null && 
                    conversationData.ResourceManager != null)
                {
                    ConversationEditorWindow.OpenConversationFile(assetPath);
                    return true;
                }
            }
            catch
            {
            }
            return false;
        }
    }

    [InitializeOnLoad]
    public static class ConversationProjectIconHandler
    {
        private static Texture2D conversationIcon;
        static ConversationProjectIconHandler()
        {
            EditorApplication.projectWindowItemOnGUI += OnProjectWindowItemGUI;
            LoadIcons();
        }
        private static void LoadIcons()
        {
            if (conversationIcon != null) return;
            string iconPath = GetIconPathFromScriptFolder();
            if (string.IsNullOrEmpty(iconPath)) return;
            conversationIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
        }
        private static string GetIconPathFromScriptFolder()
        {
            string[] scriptGuids = AssetDatabase.FindAssets("ConversationAssetImporter t:Script");
            for (int i = 0; i < scriptGuids.Length; i++)
            {
                string scriptPath = AssetDatabase.GUIDToAssetPath(scriptGuids[i]);
                if (!scriptPath.EndsWith("ConversationAssetImporter.cs", StringComparison.OrdinalIgnoreCase)) continue;
                string scriptDirectory = Path.GetDirectoryName(scriptPath);
                if (string.IsNullOrEmpty(scriptDirectory)) return string.Empty;
                string iconsPath = Path.Combine(scriptDirectory, "Icons", "conversation.png").Replace("\\", "/");
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(iconsPath) != null) return iconsPath;
                string iconsLowerPath = Path.Combine(scriptDirectory, "icons", "conversation.png").Replace("\\", "/");
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(iconsLowerPath) != null) return iconsLowerPath;
                return string.Empty;
            }
            return string.Empty;
        }
        private static void OnProjectWindowItemGUI(string guid, Rect selectionRect)
        {
            LoadIcons();
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(assetPath)) return;
            Texture2D icon = GetIconForAssetPath(assetPath);
            if (icon == null) return;
            Rect iconRect = GetProjectIconRect(selectionRect);
            if (iconRect.width <= 0f || iconRect.height <= 0f) return;
            GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit, true);
        }
        private static Texture2D GetIconForAssetPath(string assetPath)
        {
            if (assetPath.EndsWith(".conversation", StringComparison.OrdinalIgnoreCase)) return conversationIcon;
            return null;
        }
        private static Rect GetProjectIconRect(Rect selectionRect)
        {
            bool isListMode = selectionRect.height <= 20f;
            if (isListMode) return new Rect(selectionRect.x, selectionRect.y, 16f, 16f);
            float size = Mathf.Min(32f, selectionRect.width - 6f);
            float x = selectionRect.x + (selectionRect.width - size) * 0.5f;
            float y = selectionRect.y + 2f;
            return new Rect(x, y, size, size);
        }
    }
}