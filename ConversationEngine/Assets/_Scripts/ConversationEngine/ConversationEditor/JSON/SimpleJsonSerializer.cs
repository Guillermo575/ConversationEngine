using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ConversationEngine.ConversationScheme;
using UnityEngine;
namespace ConversationEngine.ConversationEditor.JSON
{
    public static class SimpleJsonSerializer
    {
        public static string Serialize(ConversationData data)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine($"  \"Title\": \"{EscapeString(data.Title)}\",");
            sb.AppendLine($"  \"Description\": \"{EscapeString(data.Description)}\",");
            sb.AppendLine($"  \"language\": \"{data.language}\",");
            sb.AppendLine("  \"ResourceManager\": {");
            SerializeResourceManager(sb, data.ResourceManager);
            sb.AppendLine("  },");
            sb.AppendLine("  \"ConversationManager\": {");
            SerializeConversationManager(sb, data.ConversationManager);
            sb.AppendLine("  },");
            sb.AppendLine("  \"EditorSettings\": {");
            float zoom = data.EditorSettings != null ? data.EditorSettings.Zoom : 1f;
            bool isResourcePanelHidden = data.EditorSettings != null && data.EditorSettings.IsResourcePanelHidden;
            bool isReadOnly = data.EditorSettings != null && data.EditorSettings.IsReadOnly;
            Vector2 cameraPosition = data.EditorSettings != null ? data.EditorSettings.CameraPosition : Vector2.zero;
            sb.AppendLine($"    \"Zoom\": {zoom},");
            sb.AppendLine($"    \"IsResourcePanelHidden\": {(isResourcePanelHidden ? "true" : "false")},");
            sb.AppendLine($"    \"IsReadOnly\": {(isReadOnly ? "true" : "false")},");
            sb.AppendLine("    \"CameraPosition\": {");
            sb.AppendLine($"      \"x\": {cameraPosition.x},");
            sb.AppendLine($"      \"y\": {cameraPosition.y}");
            sb.AppendLine("    }");
            sb.AppendLine("  }");
            sb.AppendLine("}");
            return sb.ToString();
        }

        private static void SerializeResourceManager(StringBuilder sb, ResourceManager rm)
        {
            sb.AppendLine("    \"SceneBackgrounds\": [");
            for (int i = 0; i < rm.SceneBackgrounds.Count; i++)
            {
                var bg = rm.SceneBackgrounds[i];
                sb.AppendLine("      {");
                sb.AppendLine($"        \"Id\": \"{EscapeString(bg.Id)}\",");
                sb.AppendLine($"        \"Path\": \"{EscapeString(bg.Path)}\",");
                sb.AppendLine($"        \"GUID\": \"{EscapeString(bg.GUID)}\"");
                sb.Append("      }");
                if (i < rm.SceneBackgrounds.Count - 1) sb.Append(",");
                sb.AppendLine();
            }
            sb.AppendLine("    ],");
            sb.AppendLine("    \"AudioBackgrounds\": [");
            for (int i = 0; i < rm.AudioBackgrounds.Count; i++)
            {
                var audio = rm.AudioBackgrounds[i];
                sb.AppendLine("      {");
                sb.AppendLine($"        \"Id\": \"{EscapeString(audio.Id)}\",");
                sb.AppendLine($"        \"Path\": \"{EscapeString(audio.Path)}\",");
                sb.AppendLine($"        \"GUID\": \"{EscapeString(audio.GUID)}\",");
                sb.AppendLine($"        \"AudioType\": \"{audio.AudioType}\"");
                sb.Append("      }");
                if (i < rm.AudioBackgrounds.Count - 1) sb.Append(",");
                sb.AppendLine();
            }
            sb.AppendLine("    ],");
            sb.AppendLine("    \"Actors\": [");
            for (int i = 0; i < rm.Actors.Count; i++)
            {
                var actor = rm.Actors[i];
                sb.AppendLine("      {");
                sb.AppendLine($"        \"Id\": \"{EscapeString(actor.Id)}\",");
                sb.AppendLine($"        \"Path\": \"{EscapeString(actor.Path)}\",");
                sb.AppendLine($"        \"GUID\": \"{EscapeString(actor.GUID)}\",");
                sb.AppendLine($"        \"IconPath\": \"{EscapeString(actor.IconPath)}\",");
                sb.AppendLine($"        \"IconPathGUID\": \"{EscapeString(actor.IconPathGUID)}\",");
                sb.AppendLine("        \"SoundEffects\": [],");
                sb.AppendLine("        \"BodyParts\": []");
                sb.Append("      }");
                if (i < rm.Actors.Count - 1) sb.Append(",");
                sb.AppendLine();
            }
            sb.AppendLine("    ]");
        }

        private static void SerializeConversationManager(StringBuilder sb, ConversationManager cm)
        {
            sb.AppendLine("    \"Nodes\": [");
            for (int i = 0; i < cm.Nodes.Count; i++) SerializeNode(sb, cm.Nodes[i], i < cm.Nodes.Count - 1);
            sb.AppendLine("    ],");
            sb.AppendLine("    \"Observations\": [");
            if (cm.Observations != null)
            {
                for (int i = 0; i < cm.Observations.Count; i++)
                {
                    var obs = cm.Observations[i];
                    sb.AppendLine("      {");
                    sb.AppendLine($"        \"Id\": \"{obs.Id.ToString()}\",");
                    sb.AppendLine($"        \"NodeType\": \"{obs.NodeType}\",");
                    sb.AppendLine($"        \"Text\": \"{EscapeString(obs.Text)}\",");
                    sb.AppendLine("        \"EditorPosition\": {");
                    sb.AppendLine($"          \"x\": {obs.EditorPosition.x},");
                    sb.AppendLine($"          \"y\": {obs.EditorPosition.y}");
                    sb.AppendLine("        },");
                    sb.AppendLine("        \"EditorSize\": {");
                    sb.AppendLine($"          \"x\": {obs.EditorSize.x},");
                    sb.AppendLine($"          \"y\": {obs.EditorSize.y}");
                    sb.AppendLine("        }");
                    sb.Append("      }");
                    if (i < cm.Observations.Count - 1) sb.Append(",");
                    sb.AppendLine();
                }
            }
            sb.AppendLine("    ]");
        }

        private static void SerializeNode(StringBuilder sb, ConversationNode node, bool addComma)
        {
            sb.AppendLine("      {");
            sb.AppendLine($"        \"Id\": {node.Id},");
            sb.AppendLine($"        \"NodeType\": \"{node.NodeType}\",");
            sb.AppendLine($"        \"SpeakerActorId\": \"{EscapeString(node.SpeakerActorId)}\",");
            sb.AppendLine($"        \"Text\": \"{EscapeString(node.Text)}\",");
            sb.AppendLine("        \"lstAlternateText\": [");
            if (node.lstAlternateText != null)
            {
                for (int i = 0; i < node.lstAlternateText.Count; i++)
                {
                    if (String.IsNullOrEmpty(node.lstAlternateText[i].Text)) continue;
                    var opt = node.lstAlternateText[i];
                    sb.AppendLine("          {");
                    sb.AppendLine($"            \"language\": \"{opt.language}\",");
                    sb.AppendLine($"            \"Text\": \"{EscapeString(opt.Text)}\"");
                    sb.Append("          }");
                    if (i < node.lstAlternateText.Count - 1) sb.Append(",");
                    sb.AppendLine();
                }
            }
            sb.AppendLine("        ],");
            if (!String.IsNullOrEmpty(node.Comment)) sb.AppendLine($"        \"Comment\": \"{EscapeString(node.Comment)}\",");
            sb.AppendLine($"        \"NextNodeId\": {node.NextNodeId},");
            sb.AppendLine("        \"Options\": [");
            if (node.Options != null)
            {
                for (int i = 0; i < node.Options.Count; i++)
                {
                    var opt = node.Options[i];
                    sb.AppendLine("          {");
                    sb.AppendLine($"            \"Text\": \"{EscapeString(opt.Text)}\",");
                    if (!String.IsNullOrEmpty(node.Comment)) sb.AppendLine($"        \"Comment\": \"{EscapeString(opt.Comment)}\",");
                    sb.AppendLine($"            \"NextNodeId\": {opt.NextNodeId},");
                    sb.AppendLine($"            \"HideOption\": {(opt.HideOption ? "true" : "false")},");
                    sb.AppendLine($"            \"BlockText\": \"{EscapeString(opt.BlockText)}\",");
                    sb.AppendLine("            \"EditorPosition\": {");
                    sb.AppendLine($"              \"x\": {opt.EditorPosition.x},");
                    sb.AppendLine($"              \"y\": {opt.EditorPosition.y}");
                    sb.AppendLine("            },");
                    sb.AppendLine("            \"EditorSize\": {");
                    sb.AppendLine($"              \"x\": {opt.EditorSize.x},");
                    sb.AppendLine($"              \"y\": {opt.EditorSize.y}");
                    sb.AppendLine("            },");
                    sb.AppendLine("            \"Conditions\": []");
                    sb.Append("          }");
                    if (i < node.Options.Count - 1) sb.Append(",");
                    sb.AppendLine();
                }
            }
            sb.AppendLine("        ],");
            sb.AppendLine("        \"Functions\": [");
            if (node.Functions != null)
            {
                for (int i = 0; i < node.Functions.Count; i++)
                {
                    var func = node.Functions[i];
                    sb.AppendLine("          {");
                    sb.AppendLine($"            \"MethodName\": \"{EscapeString(func.MethodName)}\",");
                    sb.AppendLine("            \"Parameters\": {");
                    if (func.Parameters != null && func.Parameters.Count > 0)
                    {
                        var keys = func.Parameters.Select(p => p.Key).ToList();
                        for (int j = 0; j < keys.Count; j++)
                        {
                            sb.Append($"              \"{EscapeString(keys[j])}\": \"{EscapeString(func.Parameters.First(p => p.Key == keys[j]).Value)}\"");
                            if (j < keys.Count - 1) sb.Append(",");
                            sb.AppendLine();
                        }
                    }
                    sb.AppendLine("            },");
                    sb.AppendLine($"            \"Timestamp\": {func.Timestamp}");
                    sb.Append("          }");
                    if (i < node.Functions.Count - 1) sb.Append(",");
                    sb.AppendLine();
                }
            }
            sb.AppendLine("        ],");
            if (ConversationNodeUtility.ParseConversationNodeType(node.NodeType) == ConversationNodeType.Conditional && node.conditionalBranch != null)
            {
                sb.AppendLine("        \"conditionalBranch\": {");
                sb.AppendLine("          \"Conditions\": [],");
                sb.AppendLine($"          \"NextNodeIdTrue\": {node.conditionalBranch.NextNodeIdTrue},");
                sb.AppendLine($"          \"NextNodeIdFalse\": {node.conditionalBranch.NextNodeIdFalse}");
                sb.AppendLine("        },");
            }
            else
            {
                sb.AppendLine("        \"conditionalBranch\": {},");
            }
            sb.AppendLine($"        \"DefaultBranchNodeId\": {node.DefaultBranchNodeId},");
            sb.AppendLine("        \"EditorPosition\": {");
            sb.AppendLine($"          \"x\": {node.EditorPosition.x},");
            sb.AppendLine($"          \"y\": {node.EditorPosition.y}");
            sb.AppendLine("        },");
            sb.AppendLine("        \"EditorSize\": {");
            sb.AppendLine($"          \"x\": {node.EditorSize.x},");
            sb.AppendLine($"          \"y\": {node.EditorSize.y}");
            sb.AppendLine("        }");
            sb.Append("      }");
            if (addComma) sb.Append(",");
            sb.AppendLine();
        }

        private static string EscapeString(string str)
        {
            if (string.IsNullOrEmpty(str)) return "";
            return str.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r").Replace("\t", "\\t");
        }

        public static ConversationData Deserialize(string json)
        {
            json = NormalizeJsonForUnity(json);
            try
            {
                var data = JsonUtility.FromJson<ConversationData>(json);
                if (data != null && data.EditorSettings == null) data.EditorSettings = new ConversationEditorSettings();
                return data;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to deserialize conversation data: {ex.Message}");
                return null;
            }
        }

        private static string NormalizeJsonForUnity(string json)
        {
            json = json.Replace("\"X\":", "\"x\":");
            json = json.Replace("\"Y\":", "\"y\":");
            try
            {
                string patternWithObject = "\"ConditionalBranches\"\\s*:\\s*\\[(?<inner>\\{.*?\\})\\s*\\]";
                json = Regex.Replace(json, patternWithObject, "\"conditionalBranch\": ${inner}", RegexOptions.Singleline);
                json = Regex.Replace(json, "\"ConditionalBranches\"\\s*:\\s*\\[\\s*\\]", "\"conditionalBranch\": {}");
            }
            catch
            {
            }
            json = ConvertEnumsToNumbers(json);
            return json;
        }

        private static string ConvertEnumsToNumbers(string json)
        {
            var enumMappings = new Dictionary<Type, string>
            {
                //{ typeof(ConversationNodeType), "NodeType" },
                //{ typeof(AudioChannelType), "AudioType" },
                //{ typeof(ComparisonOperator), "Operator" },
                //{ typeof(ConversationScheme.ValueType), "ValueDataType" },
                //{ typeof(Language), "language" }
            };
            foreach (var mapping in enumMappings)
            {
                var enumType = mapping.Key;
                var jsonPropertyName = mapping.Value;
                var enumNames = Enum.GetNames(enumType);
                var enumValues = Enum.GetValues(enumType);
                for (int i = 0; i < enumNames.Length; i++)
                {
                    string enumName = enumNames[i];
                    int enumValue = (int)enumValues.GetValue(i);
                    string pattern = $"\"{jsonPropertyName}\":\\s*\"{enumName}\"";
                    string replacement = $"\"{jsonPropertyName}\": {enumValue}";
                    json = Regex.Replace(json, pattern, replacement);
                }
            }
            return json;
        }
    }
}
