using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using ConversationEngine.ConversationEditor.Graph;
using ConversationEngine.ConversationEditor.Helper;
using ConversationEngine.ConversationScheme;
using BodyPartData = ConversationEngine.ConversationScheme.BodyPart;
namespace ConversationEngine.ConversationEditor.Panel
{
    public class EditorInspector
    {
        #region Core Data
        private bool useGlobalCore = true;
        private ConversationEditorCore conversationEditorCore = ConversationEditorCore.GetSingleton();
        private ConversationData internalConversationData;
        private ConversationData conversationData
        {
            set { if (useGlobalCore) conversationEditorCore.conversationData = value; else internalConversationData = value; }
            get { return useGlobalCore ? conversationEditorCore.conversationData : internalConversationData; }
        }
        public bool isReadOnly { get; private set; }
        private readonly EditorWindow ownerWindow;
        private ConversationGraphView graphView;
        #endregion

        #region Inspector Drafts
        private string selectedFunctionCategory = "Custom";
        private string selectedFunctionName = "";
        private string customFunctionName = "";
        private Dictionary<string, string> pendingFunctionParameters = new Dictionary<string, string>();
        private string pendingCustomParameterName = "";
        private string pendingCustomParameterValue = "";
        private int pendingFunctionTimestamp = 0;
        private readonly Dictionary<ConversationFunction, bool> functionParameterFoldouts = new Dictionary<ConversationFunction, bool>();
        private readonly Dictionary<string, Actor> actorDataByAssetPath = new Dictionary<string, Actor>();
        private readonly Dictionary<ConversationNode, ConversationOption> pendingOptionsByNode = new Dictionary<ConversationNode, ConversationOption>();
        private readonly Dictionary<ConditionalBranch, ConditionRule> pendingConditionsByBranch = new Dictionary<ConditionalBranch, ConditionRule>();
        private static readonly ComparisonOperator[] comparisonOperatorValues =
        {
            ComparisonOperator.Equal,
            ComparisonOperator.NotEqual,
            ComparisonOperator.GreaterThan,
            ComparisonOperator.GreaterOrEqual,
            ComparisonOperator.LessThan,
            ComparisonOperator.LessOrEqual
        };
        private static readonly string[] comparisonOperatorLabels =
        {
            "Equal (=)",
            "NotEqual (!=)",
            "GreaterThan (>)",
            "GreaterOrEqual (>=)",
            "LessThan (<)",
            "LessOrEqual (<=)"
        };
        #endregion

        #region Zoom Controls
        private const float optionDefaultWidth = ConversationEditorCore.optionDefaultWidth;
        private const float optionDefaultHeight = ConversationEditorCore.optionDefaultHeight;
        private const float optionDefaultSpacing = ConversationEditorCore.optionDefaultSpacing;
        private const float minEditorNodeSize = ConversationEditorCore.minEditorNodeSize;
        #endregion

        #region UI State
        private Vector2 inspectorScrollPos;
        private const float inspectorMaxComponentWidth = 460f;
        private float inspectorCurrentContentWidth = inspectorMaxComponentWidth;
        private readonly Dictionary<Node, Language> selectedAlternateLanguageByNode = new Dictionary<Node, Language>();
        private readonly Dictionary<ConversationNode, Language> selectedAlternateLanguageByTitleNode = new Dictionary<ConversationNode, Language>();
        #endregion

        #region Events
        public System.Action OnDirty;
        #endregion

        #region Panel Lifecycle
        public EditorInspector(EditorWindow ownerWindow, ConversationGraphView graphView, bool isReadOnly = false, bool useGlobalCore = true)
        {
            this.ownerWindow = ownerWindow;
            this.graphView = graphView;
            this.useGlobalCore = useGlobalCore;
            this.isReadOnly = isReadOnly;
        }

        public void SetReadOnlyMode(bool readOnly)
        {
            isReadOnly = readOnly;
        }

        public void DrawInspectorPanel()
        {
            inspectorScrollPos = EditorGUILayout.BeginScrollView(inspectorScrollPos, false, false);
            inspectorCurrentContentWidth = Mathf.Min(inspectorMaxComponentWidth, Mathf.Max(0f, EditorGUIUtility.currentViewWidth - 70f));
            EditorGUILayout.BeginVertical(GUILayout.MaxWidth(inspectorCurrentContentWidth), GUILayout.ExpandWidth(true));
            EditorGUI.BeginDisabledGroup(isReadOnly);
            var graphSelectedNode = graphView?.SelectedNode;
            var graphSelectedOption = graphView?.SelectedOption;
            var graphSelectedBranch = graphView?.SelectedBranch;
            // Prefer showing option inspector when an option is selected (options also reference a parent node)
            if (graphSelectedOption != null)
            {
                DrawOptionInspector(graphSelectedOption);
            }
            else if (graphSelectedNode != null)
            {
                DrawNodeInspector(graphSelectedNode);
            }
            else if (graphSelectedBranch != null)
            {
                DrawBranchInspector(graphSelectedBranch);
            }
            else
            {
                EditorGUILayout.HelpBox("Select a node to edit its properties", MessageType.Info);
            }
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndScrollView();
        }
        #endregion

        #region Node Inspector UI
        private void DrawNodeInspector(Node node)
        {
            var conversationNode = node as ConversationNode;
            EditorGUILayout.LabelField("Node Inspector", EditorStyles.boldLabel);
            EditorGUILayout.Space();
            float oldLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = GetResponsiveLabelWidth();
            EditorGUI.BeginChangeCheck();
            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.IntField(new GUIContent("ID", "Unique node identifier."), node.Id, GUILayout.ExpandWidth(true));
            EditorGUI.EndDisabledGroup();
            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.EnumPopup(new GUIContent("Node Type", "Node behavior type (read-only)."), ConversationNodeUtility.ParseConversationNodeType(node.NodeType), GUILayout.ExpandWidth(true));
            EditorGUI.EndDisabledGroup();
            switch (ConversationNodeUtility.ParseConversationNodeType(node.NodeType))
            {
                case ConversationNodeType.Start:
                    DrawSectionSeparator();
                    EditorGUILayout.LabelField(new GUIContent("Connection", "Outgoing connection settings for start node."), EditorStyles.boldLabel);
                    conversationNode.NextNodeId = DrawNodeIdDropdown("Next Node", conversationNode.NextNodeId, conversationNode, "Target node for flow continuation.");
                    break;
                case ConversationNodeType.Conditional:
                    DrawSectionSeparator();
                    EditorGUILayout.LabelField(new GUIContent("Conditional Branches", "Condition-based outgoing branch settings."), EditorStyles.boldLabel);
                    DrawConditionalBranchSection(conversationNode);
                    break;
                case ConversationNodeType.End:
                    break;
                case ConversationNodeType.Observation:
                    EditorGUILayout.LabelField(new GUIContent("Text", "Observation text shown to the user."));
                    node.Text = EditorGUILayout.TextArea(node.Text, GUILayout.MinHeight(60), GUILayout.ExpandWidth(true));
                    DrawAlternateTextSection(node);
                    break;
                default:
                    DrawDialogueOrFunctionInspector(conversationNode);
                    break;
            }
            if (node.NodeType != ConversationNodeType.Observation.ToString())
            {
                DrawSectionSeparator();
                EditorGUILayout.LabelField(new GUIContent("Comment", "Comment for this node."));
                node.Comment = EditorGUILayout.TextArea(node.Comment, GUILayout.MinHeight(60), GUILayout.ExpandWidth(true));
            }
            DrawSectionSeparator();
            EditorGUILayout.LabelField("Editor Properties", EditorStyles.boldLabel);
            node.EditorPosition = EditorGUILayout.Vector2Field(new GUIContent("Position", "Graph center position for this node."), node.EditorPosition, GUILayout.ExpandWidth(true));
            if (RequiresSquareNodeSize(ConversationNodeUtility.ParseConversationNodeType(node.NodeType)))
            {
                EditorGUILayout.LabelField(new GUIContent("Size", "Graph size for this node. Y is locked to X."));
                EditorGUILayout.BeginHorizontal();
                float editedSizeX = EditorGUILayout.FloatField(new GUIContent("X", "Graph width for this node. Height stays equal to width."), node.EditorSize.x, GUILayout.ExpandWidth(true));
                Vector2 squareSize = ClampEditorSize(new Vector2(editedSizeX, editedSizeX));
                EditorGUI.BeginDisabledGroup(true);
                EditorGUILayout.FloatField(new GUIContent("Y", "Locked to X for this node type."), squareSize.x, GUILayout.ExpandWidth(true));
                EditorGUI.EndDisabledGroup();
                EditorGUILayout.EndHorizontal();
                node.EditorSize = squareSize;
            }
            else
            {
                node.EditorSize = ClampEditorSize(EditorGUILayout.Vector2Field(new GUIContent("Size", "Graph size for this node. Minimum X/Y is 20."), node.EditorSize, GUILayout.ExpandWidth(true)));
            }
            if (EditorGUI.EndChangeCheck()) MarkDirty();
            EditorGUIUtility.labelWidth = oldLabelWidth;
        }

        private void DrawDialogueOrFunctionInspector(ConversationNode node)
        {
            switch (ConversationNodeUtility.ParseConversationNodeType(node.NodeType))
            {
                case ConversationNodeType.Dialogue:
                    DrawSpeakerAndTextFields(node);
                    if (!HasNodeOptions(node)) node.NextNodeId = DrawNodeIdDropdown("Next Node", node.NextNodeId, node, "Default target node for flow continuation.");
                    DrawSectionSeparator();
                    DrawTitleSection(node);
                    DrawSectionSeparator();
                    EditorGUILayout.LabelField(new GUIContent("Functions", "Timed functions executed while this node is active."), EditorStyles.boldLabel);
                    if (node.Functions == null) node.Functions = new List<ConversationFunction>();
                    DrawFunctionList(node.Functions);
                    return;
                case ConversationNodeType.Function:
                    node.NextNodeId = DrawNodeIdDropdown("Next Node", node.NextNodeId, node, "Default target node for flow continuation.");
                    DrawSectionSeparator();
                    EditorGUILayout.LabelField(new GUIContent("Functions", "Timed functions executed while this node is active."), EditorStyles.boldLabel);
                    if (node.Functions == null) node.Functions = new List<ConversationFunction>();
                    DrawFunctionList(node.Functions);
                    return;
                default:
                    node.NextNodeId = DrawNodeIdDropdown("Next Node", node.NextNodeId, node, "Default target node for flow continuation.");
                    return;
            }
        }

        private void DrawSpeakerAndTextFields(ConversationNode node)
        {
            var actorIds = new List<string> { "" };
            if (conversationData?.ResourceManager?.Actors != null)
            {
                actorIds.AddRange(conversationData.ResourceManager.Actors
                    .Where(actor => actor != null && !string.IsNullOrWhiteSpace(actor.Id))
                    .Select(actor => actor.Id)
                    .Distinct());
            }
            if (!string.IsNullOrWhiteSpace(node.SpeakerActorId) && !actorIds.Contains(node.SpeakerActorId)) actorIds.Add(node.SpeakerActorId);
            var actorDisplayOptions = actorIds.Select(actorId => string.IsNullOrWhiteSpace(actorId) ? "(None)" : actorId).ToArray();
            int currentIndex = actorIds.IndexOf(node.SpeakerActorId ?? "");
            if (currentIndex < 0) currentIndex = 0;
            int newIndex = EditorGUILayout.Popup(new GUIContent("Speaker Actor ID", "Actor speaking in this node."), currentIndex, actorDisplayOptions, GUILayout.ExpandWidth(true));
            if (newIndex != currentIndex)
            {
                string selectedActorId = actorIds[newIndex];
                node.SpeakerActorId = selectedActorId;
                if (string.IsNullOrWhiteSpace(selectedActorId)) node.Title = "";
                else if (string.IsNullOrWhiteSpace(node.Title)) node.Title = "[@Actor]";
            }
            EditorGUILayout.LabelField(new GUIContent("Text", "Dialogue text shown to the player."));
            node.Text = EditorGUILayout.TextArea(node.Text, GUILayout.MinHeight(60), GUILayout.ExpandWidth(true));
            DrawAlternateTextSection(node);
        }

        private void DrawOptionInspector(ConversationOption option)
        {
            EditorGUILayout.LabelField("Option Inspector", EditorStyles.boldLabel);
            EditorGUILayout.Space();
            float oldLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = GetResponsiveLabelWidth();
            EditorGUI.BeginChangeCheck();
            int selectedOptionIndex = (graphView?.SelectedNode as ConversationNode)?.Options?.IndexOf(option) ?? 0;
            EnsureOptionEditorData(graphView?.SelectedNode as ConversationNode, option, Mathf.Max(0, selectedOptionIndex));
            EditorGUILayout.LabelField(new GUIContent("Text", "Option text shown to the player."));
            option.Text = EditorGUILayout.TextArea(option.Text ?? "", GUILayout.MinHeight(60), GUILayout.ExpandWidth(true));
            DrawAlternateTextSection(option);
            option.NextNodeId = DrawNodeIdDropdown("Next Node", option.NextNodeId, graphView?.SelectedNode as ConversationNode, "Target node for this option.");
            option.HideOption = EditorGUILayout.Toggle(new GUIContent("Hide Option", "If enabled, this option will stay hidden."), option.HideOption, GUILayout.ExpandWidth(true));
            EditorGUILayout.LabelField(new GUIContent("Block Text", "Text shown when this option is blocked."));
            option.BlockText = EditorGUILayout.TextArea(option.BlockText ?? "", GUILayout.MinHeight(48f), GUILayout.ExpandWidth(true));
            DrawSectionSeparator();
            EditorGUILayout.LabelField(new GUIContent("Comment", "Comment for this node."));
            option.Comment = EditorGUILayout.TextArea(option.Comment, GUILayout.MinHeight(60), GUILayout.ExpandWidth(true));
            option.EditorPosition = EditorGUILayout.Vector2Field(new GUIContent("Position", "Local graph position relative to the parent node."), option.EditorPosition, GUILayout.ExpandWidth(true));
            option.EditorSize = ClampEditorSize(EditorGUILayout.Vector2Field(new GUIContent("Size", "Graph size for this option node. Minimum X/Y is 20."), option.EditorSize, GUILayout.ExpandWidth(true)));
            EditorGUILayout.Space();
            if (EditorGUI.EndChangeCheck()) MarkDirty();
            EditorGUIUtility.labelWidth = oldLabelWidth;
        }

        private void DrawBranchInspector(ConditionalBranch branch)
        {
            EditorGUILayout.LabelField("Branch Inspector", EditorStyles.boldLabel);
            EditorGUILayout.Space();
            float oldLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = GetResponsiveLabelWidth();
            EditorGUI.BeginChangeCheck();
            branch.NextNodeIdTrue = DrawNodeIdDropdown("Next Node (True)", branch.NextNodeIdTrue, graphView?.SelectedNode as ConversationNode, "Target node when branch evaluates true.");
            branch.NextNodeIdFalse = DrawNodeIdDropdown("Next Node (False)", branch.NextNodeIdFalse, graphView?.SelectedNode as ConversationNode, "Target node when branch evaluates false.");
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Conditions", EditorStyles.boldLabel);
            DrawConditionList(branch.Conditions);
            if (EditorGUI.EndChangeCheck()) MarkDirty();
            EditorGUIUtility.labelWidth = oldLabelWidth;
        }
        #endregion

        #region Node Linking UI
        private int DrawNodeIdDropdown(string label, int currentNodeId, ConversationNode excludeNode, string tooltip = "")
        {
            var nodeOptions = new List<string>();
            var nodeIds = new List<int>();
            nodeOptions.Add("NINGUNO");
            nodeIds.Add(0);
            foreach (var node in conversationData.ConversationManager.Nodes)
            {
                if (node.NodeType == ConversationNodeType.Start.ToString() || node == excludeNode) continue;
                nodeOptions.Add(GetInspectorCompactText(ConversationEditorHelpers.GetNodeDropdownText(node), 40));
                nodeIds.Add(node.Id);
            }
            int currentIndex = nodeIds.IndexOf(currentNodeId);
            if (currentIndex < 0) currentIndex = 0;
            int newIndex = EditorGUILayout.Popup(new GUIContent(label, tooltip), currentIndex, nodeOptions.ToArray());
            int newNodeId = nodeIds[newIndex];
            return newNodeId;
        }

        private int DrawNodeIdDropdownCompact(string label, int currentNodeId, ConversationNode excludeNode, string tooltip)
        {
            var nodeOptions = new List<string>();
            var nodeIds = new List<int>();
            nodeOptions.Add("NINGUNO");
            nodeIds.Add(0);
            foreach (var node in conversationData.ConversationManager.Nodes)
            {
                if (node.NodeType == ConversationNodeType.Start.ToString() || node == excludeNode) continue;
                nodeOptions.Add(GetInspectorCompactText(ConversationEditorHelpers.GetNodeDropdownText(node), 32));
                nodeIds.Add(node.Id);
            }
            int currentIndex = nodeIds.IndexOf(currentNodeId);
            if (currentIndex < 0) currentIndex = 0;
            int newIndex = EditorGUILayout.Popup(new GUIContent(label, tooltip), currentIndex, nodeOptions.ToArray(), GUILayout.ExpandWidth(true));
            return nodeIds[newIndex];
        }
        #endregion

        #region Option Helpers
        private void DrawOptionSection(ConversationNode node)
        {
            if (node.Options == null) node.Options = new List<ConversationOption>();
            if (!pendingOptionsByNode.TryGetValue(node, out var pendingOption))
            {
                pendingOption = new ConversationOption { Text = "", NextNodeId = 0, Conditions = new List<ConditionRule>() };
                pendingOptionsByNode[node] = pendingOption;
            }
            EditorGUILayout.BeginHorizontal();
            pendingOption.Text = EditorGUILayout.TextField(new GUIContent("", "New option text."), pendingOption.Text ?? "", GUILayout.ExpandWidth(true));
            pendingOption.NextNodeId = DrawNodeIdDropdownCompact("", pendingOption.NextNodeId, node, "Target node for the new option.");
            Color oldColor = GUI.backgroundColor;
            GUI.backgroundColor = Color.green;
            if (!isReadOnly && GUILayout.Button(new GUIContent("+", "Add option."), GUILayout.Width(28)))
            {
                if (string.IsNullOrWhiteSpace(pendingOption.Text)) EditorUtility.DisplayDialog("Invalid Option", "Option text cannot be empty.", "OK");
                else
                {
                    RegisterUndoState("Add Option");
                    node.Options.Add(CreateOptionForNode(node, pendingOption.Text.Trim(), pendingOption.NextNodeId, node.Options.Count));
                    pendingOption.Text = "";
                    pendingOption.NextNodeId = 0;
                    MarkDirty();
                }
            }
            GUI.backgroundColor = oldColor;
            EditorGUILayout.EndHorizontal();
            for (int i = 0; i < node.Options.Count; i++)
            {
                if (node.Options[i].Conditions == null) node.Options[i].Conditions = new List<ConditionRule>();
                EnsureOptionEditorData(node, node.Options[i], i);
                EditorGUILayout.BeginHorizontal("box");
                node.Options[i].Text = EditorGUILayout.TextField(new GUIContent("", "Option text."), node.Options[i].Text ?? "", GUILayout.ExpandWidth(true));
                node.Options[i].NextNodeId = DrawNodeIdDropdownCompact("", node.Options[i].NextNodeId, node, "Target node for this option.");
                oldColor = GUI.backgroundColor;
                GUI.backgroundColor = Color.red;
                if (!isReadOnly && GUILayout.Button(new GUIContent("X", "Remove this option."), GUILayout.Width(28)))
                {
                    RegisterUndoState("Remove Option");
                    node.Options.RemoveAt(i);
                    MarkDirty();
                    GUI.backgroundColor = oldColor;
                    EditorGUILayout.EndHorizontal();
                    break;
                }
                GUI.backgroundColor = oldColor;
                EditorGUILayout.EndHorizontal();
            }
        }

        private ConversationOption CreateOptionForNode(ConversationNode node, string text, int nextNodeId, int optionIndex)
        {
            return new ConversationOption
            {
                Text = text,
                NextNodeId = nextNodeId,
                Conditions = new List<ConditionRule>(),
                HideOption = false,
                BlockText = "",
                EditorPosition = GenerateOptionPosition(node, optionIndex),
                EditorSize = new Vector2(optionDefaultWidth, optionDefaultHeight)
            };
        }

        private void EnsureOptionEditorData(ConversationNode node, ConversationOption option, int optionIndex)
        {
            if (node == null || option == null) return;
            option.EditorSize = ClampEditorSize(option.EditorSize);
            if (option.EditorPosition == Vector2.zero) option.EditorPosition = GenerateOptionPosition(node, optionIndex);
        }

        private Vector2 ClampEditorSize(Vector2 size)
        {
            return new Vector2(Mathf.Max(minEditorNodeSize, size.x), Mathf.Max(minEditorNodeSize, size.y));
        }

        private Vector2 GenerateOptionPosition(ConversationNode node, int optionIndex)
        {
            if (node == null) return new Vector2(optionDefaultWidth + optionDefaultSpacing, optionDefaultSpacing);
            float x = node.EditorSize.x + optionDefaultSpacing + Random.Range(10f, 45f);
            float y = (optionDefaultHeight + optionDefaultSpacing) * optionIndex + Random.Range(-20f, 20f);
            return new Vector2(x, y);
        }

        private bool HasNodeOptions(ConversationNode node)
        {
            return node?.Options != null && node.Options.Any();
        }
        #endregion

        #region Node Size Rules
        private bool RequiresSquareNodeSize(ConversationNodeType nodeType)
        {
            switch (nodeType)
            {
                case ConversationNodeType.Start:
                case ConversationNodeType.End:
                case ConversationNodeType.Function:
                case ConversationNodeType.Conditional:
                    return true;
                default:
                    return false;
            }
        }
        #endregion

        #region Conditional UI
        private void DrawConditionalBranchSection(ConversationNode node)
        {
            // Ensure singular conditionalBranch exists for conditional nodes
            if (node.conditionalBranch == null) node.conditionalBranch = new ConditionalBranch { Conditions = new List<ConditionRule>(), NextNodeIdTrue = 0, NextNodeIdFalse = 0 };
            var branch = node.conditionalBranch;
            if (branch.Conditions == null) branch.Conditions = new List<ConditionRule>();
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Conditional Branch", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            branch.NextNodeIdTrue = DrawNodeIdDropdownCompact("Next Node (True)", branch.NextNodeIdTrue, node, "Target node when branch evaluates true.");
            branch.NextNodeIdFalse = DrawNodeIdDropdownCompact("Next Node (False)", branch.NextNodeIdFalse, node, "Target node when branch evaluates false.");
            EditorGUILayout.EndHorizontal();
            DrawConditionAddSection(branch);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Conditions", EditorStyles.boldLabel);
            DrawExistingConditionList(branch.Conditions);
            EditorGUILayout.EndVertical();
            node.DefaultBranchNodeId = DrawNodeIdDropdown("Default Branch Node", node.DefaultBranchNodeId, node, "Fallback target node when no branch matches.");
        }

        private void DrawConditionAddSection(ConditionalBranch branch)
        {
            if (!pendingConditionsByBranch.TryGetValue(branch, out var pendingCondition))
            {
                pendingCondition = new ConditionRule
                {
                    VariableName = "",
                    Operator = ComparisonOperator.Equal.ToString(),
                    ValueDataType = ValueType.String.ToString(),
                    Value = "",
                    IsValueVariable = false
                };
                pendingConditionsByBranch[branch] = pendingCondition;
            }
            EditorGUILayout.BeginVertical("box");
            pendingCondition.ValueDataType = EditorGUILayout.EnumPopup(new GUIContent("Value Type", "Data type expected for the condition value."), ConversationNodeUtility.ParseValueType(pendingCondition.ValueDataType), GUILayout.ExpandWidth(true)).ToString();
            pendingCondition.VariableName = EditorGUILayout.TextField(new GUIContent("Variable", "Variable name for this condition."), pendingCondition.VariableName ?? "", GUILayout.ExpandWidth(true));
            pendingCondition.Operator = DrawComparisonOperatorDropdown(new GUIContent("Operator", "Comparison operator."), ConversationNodeUtility.ParseComparisonOperator(pendingCondition.Operator));
            DrawConditionValueRow(pendingCondition, false);
            if (!isReadOnly && GUILayout.Button(new GUIContent("Add", "Add this condition to the branch."), GUILayout.ExpandWidth(true)))
            {
                if (string.IsNullOrWhiteSpace(pendingCondition.VariableName)) EditorUtility.DisplayDialog("Invalid Condition", "Variable name cannot be empty.", "OK");
                else if (!IsConditionValueValid(pendingCondition)) EditorUtility.DisplayDialog("Invalid Condition", "Value does not match the selected value type.", "OK");
                else
                {
                    RegisterUndoState("Add Condition");
                    branch.Conditions.Add(new ConditionRule
                    {
                        VariableName = pendingCondition.VariableName.Trim(),
                        Operator = pendingCondition.Operator,
                        ValueDataType = pendingCondition.ValueDataType,
                        Value = pendingCondition.ValueDataType == ValueType.Boolean.ToString() ? ConversationEditorHelpers.NormalizeBooleanValue(pendingCondition.Value) : (pendingCondition.Value ?? ""),
                        IsValueVariable = pendingCondition.ValueDataType == ValueType.Boolean.ToString() ? false : pendingCondition.IsValueVariable
                    });
                    pendingCondition.Operator = ComparisonOperator.Equal.ToString();
                    pendingCondition.Value = pendingCondition.ValueDataType == ValueType.Boolean.ToString() ? "true" : "";
                    pendingCondition.IsValueVariable = false;
                    MarkDirty();
                }
            }
            EditorGUILayout.EndVertical();
        }

        private void DrawExistingConditionList(List<ConditionRule> conditions)
        {
            if (conditions == null) return;
            for (int i = 0; i < conditions.Count; i++)
            {
                var condition = conditions[i];
                EditorGUILayout.BeginVertical("box");
                EditorGUI.BeginDisabledGroup(true);
                condition.ValueDataType = EditorGUILayout.EnumPopup(new GUIContent("Value Type", "Data type used by this condition."), ConversationNodeUtility.ParseValueType(condition.ValueDataType), GUILayout.ExpandWidth(true)).ToString();
                condition.VariableName = EditorGUILayout.TextField(new GUIContent("Variable", "Variable name used by this condition."), condition.VariableName ?? "", GUILayout.ExpandWidth(true));
                EditorGUI.EndDisabledGroup();
                condition.Operator = DrawComparisonOperatorDropdown(new GUIContent("Operator", "Comparison operator."), ConversationNodeUtility.ParseComparisonOperator(condition.Operator));
                DrawConditionValueRow(condition, true);
                if (!isReadOnly && GUILayout.Button(new GUIContent("Remove", "Remove this condition."), GUILayout.ExpandWidth(true)))
                {
                    RegisterUndoState("Remove Condition");
                    conditions.RemoveAt(i);
                    MarkDirty();
                    EditorGUILayout.EndVertical();
                    break;
                }
                EditorGUILayout.EndVertical();
            }
        }

        private void DrawConditionValueRow(ConditionRule condition, bool lockTypeSpecificFields)
        {
            if (condition.ValueDataType == ValueType.Boolean.ToString())
            {
                bool currentBool = ConversationEditorHelpers.ParseBooleanCondition(condition.Value);
                bool newBool = EditorGUILayout.ToggleLeft(new GUIContent("Is true", "Boolean value for this condition."), currentBool);
                condition.Value = newBool ? "true" : "false";
                condition.IsValueVariable = false;
                return;
            }
            EditorGUILayout.BeginHorizontal();
            condition.Value = EditorGUILayout.TextField(new GUIContent("Value", "Value to compare against."), condition.Value ?? "", GUILayout.ExpandWidth(true));
            bool previousGuiState = GUI.enabled;
            if (lockTypeSpecificFields) GUI.enabled = true;
            condition.IsValueVariable = EditorGUILayout.ToggleLeft(new GUIContent("variable", "Treat value as a variable name."), condition.IsValueVariable, GUILayout.Width(80));
            GUI.enabled = previousGuiState;
            EditorGUILayout.EndHorizontal();
        }

        private string DrawComparisonOperatorDropdown(GUIContent label, ComparisonOperator value)
        {
            int index = System.Array.IndexOf(comparisonOperatorValues, value);
            if (index < 0) index = 0;
            int newIndex = EditorGUILayout.Popup(label, index, comparisonOperatorLabels, GUILayout.ExpandWidth(true));
            return comparisonOperatorValues[newIndex].ToString();
        }

        private bool IsConditionValueValid(ConditionRule condition)
        {
            if (condition == null) return false;
            if (condition.IsValueVariable) return !string.IsNullOrWhiteSpace(condition.Value);
            switch (ConversationNodeUtility.ParseValueType(condition.ValueDataType))
            {
                case ValueType.Integer:
                    return int.TryParse(condition.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);
                case ValueType.Decimal:
                    return decimal.TryParse(condition.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out _);
                case ValueType.Boolean:
                    return true;
                default:
                    return true;
            }
        }
        #endregion

        #region Localization UI
        private void DrawAlternateTextSection(Node node)
        {
            if (node == null) return;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(new GUIContent("Alternate Text", "Configure text entries by language."), EditorStyles.boldLabel);
            Language selectedLanguage = GetSelectedAlternateLanguage(node);
            Language newSelectedLanguage = (Language)EditorGUILayout.EnumPopup(new GUIContent("Language", "Language to edit in alternate texts."), selectedLanguage, GUILayout.ExpandWidth(true));
            if (newSelectedLanguage != selectedLanguage) selectedAlternateLanguageByNode[node] = newSelectedLanguage;
            AlternateText selectedAlternateText = GetAlternateText(node, selectedAlternateLanguageByNode[node]);
            string oldText = selectedAlternateText?.Text ?? "";
            string newText = EditorGUILayout.TextArea(oldText, GUILayout.MinHeight(60), GUILayout.ExpandWidth(true));
            if (newText == oldText) return;
            if (selectedAlternateText == null)
            {
                if (string.IsNullOrWhiteSpace(newText)) return;
                RegisterUndoState("Add Alternate Text");
                if (node.lstAlternateText == null) node.lstAlternateText = new List<AlternateText>();
                node.lstAlternateText.Add(new AlternateText { language = selectedAlternateLanguageByNode[node].ToString(), Text = newText });
                MarkDirty();
                return;
            }
            RegisterUndoState("Edit Alternate Text");
            if (string.IsNullOrWhiteSpace(newText))
            {
                node.lstAlternateText.Remove(selectedAlternateText);
                MarkDirty();
                return;
            }
            selectedAlternateText.Text = newText;
            MarkDirty();
        }

        private void DrawTitleSection(ConversationNode node)
        {
            if (node == null) return;
            string oldTitle = node.Title ?? "";
            string newTitle = EditorGUILayout.TextField(new GUIContent("Title", "Dialogue title shown to the player."), oldTitle, GUILayout.ExpandWidth(true));
            if (newTitle != oldTitle)
            {
                RegisterUndoState("Edit Title");
                node.Title = newTitle;
                MarkDirty();
            }
            DrawAlternateTitleSection(node);
        }

        private void DrawAlternateTitleSection(ConversationNode node)
        {
            if (node == null) return;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(new GUIContent("Alternate Title", "Configure title entries by language."), EditorStyles.boldLabel);
            Language selectedLanguage = GetSelectedAlternateTitleLanguage(node);
            EditorGUILayout.BeginHorizontal();
            float languageFieldWidth = Mathf.Clamp(GetResponsiveLabelWidth() + 28f, 96f, 140f);
            Language newSelectedLanguage = (Language)EditorGUILayout.EnumPopup(new GUIContent("", "Language to edit in alternate titles."), selectedLanguage, GUILayout.Width(languageFieldWidth));
            if (newSelectedLanguage != selectedLanguage) selectedAlternateLanguageByTitleNode[node] = newSelectedLanguage;
            AlternateText selectedAlternateTitle = GetAlternateTitle(node, selectedAlternateLanguageByTitleNode[node]);
            string oldTitle = selectedAlternateTitle?.Text ?? "";
            string newTitle = EditorGUILayout.TextField(new GUIContent("", "Alternate title text for the selected language."), oldTitle, GUILayout.ExpandWidth(true));
            EditorGUILayout.EndHorizontal();
            if (newTitle == oldTitle) return;
            if (selectedAlternateTitle == null)
            {
                if (string.IsNullOrWhiteSpace(newTitle)) return;
                RegisterUndoState("Add Alternate Title");
                if (node.lstAlternateTitle == null) node.lstAlternateTitle = new List<AlternateText>();
                node.lstAlternateTitle.Add(new AlternateText { language = selectedAlternateLanguageByTitleNode[node].ToString(), Text = newTitle });
                MarkDirty();
                return;
            }
            RegisterUndoState("Edit Alternate Title");
            if (string.IsNullOrWhiteSpace(newTitle))
            {
                node.lstAlternateTitle.Remove(selectedAlternateTitle);
                MarkDirty();
                return;
            }
            selectedAlternateTitle.Text = newTitle;
            MarkDirty();
        }

        private Language GetSelectedAlternateLanguage(Node node)
        {
            if (selectedAlternateLanguageByNode.TryGetValue(node, out var selectedLanguage)) return selectedLanguage;
            Language defaultLanguage = conversationData != null ? ConversationNodeUtility.ParseLanguage(conversationData.language) : Language.English;
            selectedAlternateLanguageByNode[node] = defaultLanguage;
            return defaultLanguage;
        }

        private Language GetSelectedAlternateTitleLanguage(ConversationNode node)
        {
            if (selectedAlternateLanguageByTitleNode.TryGetValue(node, out var selectedLanguage)) return selectedLanguage;
            Language defaultLanguage = conversationData != null ? ConversationNodeUtility.ParseLanguage(conversationData.language) : Language.English;
            selectedAlternateLanguageByTitleNode[node] = defaultLanguage;
            return defaultLanguage;
        }

        private AlternateText GetAlternateText(Node node, Language language)
        {
            if (node?.lstAlternateText == null) return null;
            for (int i = 0; i < node.lstAlternateText.Count; i++)
            {
                AlternateText alternateText = node.lstAlternateText[i];
                if (alternateText == null) continue;
                if (alternateText.language == language.ToString()) return alternateText;
            }
            return null;
        }

        private AlternateText GetAlternateTitle(ConversationNode node, Language language)
        {
            if (node?.lstAlternateTitle == null) return null;
            for (int i = 0; i < node.lstAlternateTitle.Count; i++)
            {
                AlternateText alternateTitle = node.lstAlternateTitle[i];
                if (alternateTitle == null) continue;
                if (alternateTitle.language == language.ToString()) return alternateTitle;
            }
            return null;
        }
        #endregion

        #region Legacy Condition UI
        private void DrawConditionList(List<ConditionRule> conditions)
        {
            if (conditions == null) return;
            for (int i = 0; i < conditions.Count; i++)
            {
                EditorGUILayout.BeginVertical("box");
                var condition = conditions[i];
                EditorGUILayout.LabelField($"Condition {i + 1}", EditorStyles.boldLabel);
                condition.VariableName = EditorGUILayout.TextField(new GUIContent("Variable", "Variable name for this condition."), condition.VariableName ?? "", GUILayout.ExpandWidth(true));
                condition.Operator = DrawComparisonOperatorDropdown(new GUIContent("Operator", "Comparison operator."), ConversationNodeUtility.ParseComparisonOperator(condition.Operator));
                condition.ValueDataType = EditorGUILayout.EnumPopup(new GUIContent("Value Type", "Data type expected for this condition."), ConversationNodeUtility.ParseValueType(condition.ValueDataType), GUILayout.ExpandWidth(true)).ToString();
                DrawConditionValueRow(condition, false);
                if (!isReadOnly && GUILayout.Button(new GUIContent("Remove", "Remove this condition."), GUILayout.ExpandWidth(true)))
                {
                    RegisterUndoState("Remove Condition");
                    conditions.RemoveAt(i);
                    MarkDirty();
                    EditorGUILayout.EndVertical();
                    break;
                }
                EditorGUILayout.EndVertical();
            }
            if (!isReadOnly && GUILayout.Button(new GUIContent("Add", "Add a new condition."), GUILayout.ExpandWidth(true), GUILayout.Height(25)))
            {
                RegisterUndoState("Add Condition");
                var newCondition = new ConditionRule
                {
                    VariableName = "newVariable",
                    Operator = ComparisonOperator.Equal.ToString(),
                    ValueDataType = ValueType.String.ToString(),
                    Value = "",
                    IsValueVariable = false
                };
                conditions.Add(newCondition);
                MarkDirty();
            }
        }
        #endregion

        #region Function UI
        private void DrawFunctionList(List<ConversationFunction> functions)
        {
            if (functions == null) return;
            DrawFunctionAddSection(functions);
            DrawSectionSeparator();
            for (int i = 0; i < functions.Count; i++)
            {
                var func = functions[i];
                if (func.Parameters == null) func.Parameters = new List<ParameterItem>();
                EditorGUILayout.BeginVertical("box");
                EditorGUI.BeginDisabledGroup(true);
                EditorGUILayout.TextField(new GUIContent("Function", "Captured function name."), func.MethodName ?? "", GUILayout.ExpandWidth(true));
                EditorGUI.EndDisabledGroup();
                if (!functionParameterFoldouts.TryGetValue(func, out var isExpanded)) isExpanded = false;
                isExpanded = EditorGUILayout.Foldout(isExpanded, new GUIContent("Parameters", "Show or hide parameter values."), true);
                functionParameterFoldouts[func] = isExpanded;
                if (isExpanded)
                {
                    var parameterOrder = GetFunctionParameterOrder(func);
                    foreach (var parameterName in parameterOrder)
                    {
                        ConversationNodeUtility.EnsureFunctionParameterItem(func.Parameters, parameterName, "");
                        EditorGUILayout.BeginHorizontal();
                        EditorGUI.BeginDisabledGroup(true);
                        EditorGUILayout.TextField(new GUIContent("", "Parameter name."), parameterName, GUILayout.Width(130));
                        EditorGUI.EndDisabledGroup();
                        string parameterTooltip = GetFunctionParameterTooltip(func.MethodName, parameterName);
                        string currentValue = ConversationNodeUtility.GetFunctionParameterValue(func.Parameters, parameterName);
                        string updatedValue = DrawFunctionParameterValueField("", func.MethodName, parameterName, parameterTooltip, currentValue ?? "", func.Parameters);
                        ConversationNodeUtility.SetFunctionParameterValue(func.Parameters, parameterName, updatedValue);
                        EditorGUILayout.EndHorizontal();
                    }
                }
                func.Timestamp = EditorGUILayout.IntField(new GUIContent("Timestamp", "Execution order for this function."), func.Timestamp, GUILayout.ExpandWidth(true));
                Color oldColor = GUI.backgroundColor;
                GUI.backgroundColor = Color.red;
                if (!isReadOnly && GUILayout.Button(new GUIContent("Remove", "Remove this function."), GUILayout.ExpandWidth(true)))
                {
                    RegisterUndoState("Remove Function");
                    functionParameterFoldouts.Remove(func);
                    functions.RemoveAt(i);
                    MarkDirty();
                    GUI.backgroundColor = oldColor;
                    EditorGUILayout.EndVertical();
                    break;
                }
                GUI.backgroundColor = oldColor;
                EditorGUILayout.EndVertical();
            }
        }

        private void DrawFunctionAddSection(List<ConversationFunction> functions)
        {
            var categoryNames = ConversationFunctionLibrary.GetFunctionCategoryNames();
            if (categoryNames.Length == 0) categoryNames = new[] { "Custom" };
            if (!categoryNames.Contains(selectedFunctionCategory)) selectedFunctionCategory = categoryNames[0];
            int categoryIndex = System.Array.IndexOf(categoryNames, selectedFunctionCategory);
            if (categoryIndex < 0) categoryIndex = 0;
            int newCategoryIndex = EditorGUILayout.Popup(new GUIContent("Category", "Function category filter."), categoryIndex, categoryNames, GUILayout.ExpandWidth(true));
            if (newCategoryIndex != categoryIndex)
            {
                selectedFunctionCategory = categoryNames[newCategoryIndex];
                selectedFunctionName = "";
                pendingFunctionParameters = new Dictionary<string, string>();
            }
            bool isCustomCategory = selectedFunctionCategory == "Custom";
            if (isCustomCategory)
            {
                customFunctionName = EditorGUILayout.TextField(new GUIContent("Function", "Custom function name."), customFunctionName ?? "", GUILayout.ExpandWidth(true));
                EditorGUILayout.BeginHorizontal();
                pendingCustomParameterName = EditorGUILayout.TextField(new GUIContent("", "Custom parameter name."), pendingCustomParameterName ?? "", GUILayout.ExpandWidth(true));
                pendingCustomParameterValue = EditorGUILayout.TextField(new GUIContent("", "Custom parameter value."), pendingCustomParameterValue ?? "", GUILayout.ExpandWidth(true));
                Color oldColor = GUI.backgroundColor;
                GUI.backgroundColor = Color.green;
                if (!isReadOnly && GUILayout.Button(new GUIContent("+", "Add custom parameter."), GUILayout.Width(28)))
                {
                    if (string.IsNullOrWhiteSpace(pendingCustomParameterName)) EditorUtility.DisplayDialog("Invalid Parameter", "Parameter name cannot be empty.", "OK");
                    else
                    {
                        string parameterName = pendingCustomParameterName.Trim();
                        pendingFunctionParameters[parameterName] = pendingCustomParameterValue ?? "";
                        pendingCustomParameterName = "";
                        pendingCustomParameterValue = "";
                    }
                }
                GUI.backgroundColor = oldColor;
                EditorGUILayout.EndHorizontal();
                foreach (var key in pendingFunctionParameters.Keys.ToList())
                {
                    EditorGUILayout.BeginHorizontal();
                    EditorGUI.BeginDisabledGroup(true);
                    EditorGUILayout.TextField(new GUIContent("", "Captured parameter name."), key, GUILayout.Width(130));
                    EditorGUI.EndDisabledGroup();
                    pendingFunctionParameters[key] = EditorGUILayout.TextField(new GUIContent("", "Captured parameter value."), pendingFunctionParameters[key] ?? "", GUILayout.ExpandWidth(true));
                    oldColor = GUI.backgroundColor;
                    GUI.backgroundColor = Color.red;
                    if (!isReadOnly && GUILayout.Button(new GUIContent("X", "Remove custom parameter."), GUILayout.Width(28)))
                    {
                        pendingFunctionParameters.Remove(key);
                        GUI.backgroundColor = oldColor;
                        EditorGUILayout.EndHorizontal();
                        break;
                    }
                    GUI.backgroundColor = oldColor;
                    EditorGUILayout.EndHorizontal();
                }
            }
            else
            {
                var functionsByCategory = ConversationFunctionLibrary.GetFunctionsForCategory(selectedFunctionCategory);
                if (functionsByCategory.Length == 0)
                {
                    selectedFunctionName = "";
                    pendingFunctionParameters.Clear();
                    EditorGUILayout.HelpBox("No functions available in this category.", MessageType.Info);
                }
                else
                {
                    if (!functionsByCategory.Contains(selectedFunctionName))
                    {
                        selectedFunctionName = functionsByCategory[0];
                        SetupPendingParametersForFunction(selectedFunctionName);
                    }
                    int selectedIndex = System.Array.IndexOf(functionsByCategory, selectedFunctionName);
                    if (selectedIndex < 0) selectedIndex = 0;
                    int newFunctionIndex = EditorGUILayout.Popup(new GUIContent("Function", "Function name filtered by category."), selectedIndex, functionsByCategory, GUILayout.ExpandWidth(true));
                    if (newFunctionIndex != selectedIndex)
                    {
                        selectedFunctionName = functionsByCategory[newFunctionIndex];
                        SetupPendingParametersForFunction(selectedFunctionName);
                    }
                    var parameterDefinitions = ConversationFunctionLibrary.GetFunctionParameters(selectedFunctionName);
                    if (parameterDefinitions != null)
                    {
                        foreach (var parameterDefinition in parameterDefinitions)
                        {
                            if (!pendingFunctionParameters.ContainsKey(parameterDefinition.Key)) pendingFunctionParameters[parameterDefinition.Key] = "";
                            pendingFunctionParameters[parameterDefinition.Key] = DrawFunctionParameterValueField(selectedFunctionCategory, selectedFunctionName, parameterDefinition.Key, parameterDefinition.Value, pendingFunctionParameters[parameterDefinition.Key] ?? "", pendingFunctionParameters);
                        }
                    }
                }
            }
            pendingFunctionTimestamp = EditorGUILayout.IntField(new GUIContent("Timestamp", "Execution order for the new function."), pendingFunctionTimestamp, GUILayout.ExpandWidth(true));
            if (!isReadOnly && GUILayout.Button(new GUIContent("Add", "Add function to this node."), GUILayout.ExpandWidth(true), GUILayout.Height(25)))
            {
                string methodName = isCustomCategory ? (customFunctionName ?? "").Trim() : selectedFunctionName;
                if (string.IsNullOrWhiteSpace(methodName))
                {
                    EditorUtility.DisplayDialog("Invalid Function", "Function name cannot be empty.", "OK");
                    return;
                }
                if (pendingFunctionParameters.Keys.Any(string.IsNullOrWhiteSpace))
                {
                    EditorUtility.DisplayDialog("Invalid Parameters", "Parameter names cannot be empty.", "OK");
                    return;
                }
                RegisterUndoState("Add Function");
                var newFunction = new ConversationFunction
                {
                    MethodName = methodName,
                    Parameters = pendingFunctionParameters
                        .Select(parameter => new ParameterItem { Key = parameter.Key, Value = parameter.Value ?? "" })
                        .ToList(),
                    Timestamp = pendingFunctionTimestamp
                };
                functions.Add(newFunction);
                functionParameterFoldouts[newFunction] = false;
                if (isCustomCategory)
                {
                    customFunctionName = "";
                    pendingFunctionParameters.Clear();
                    pendingCustomParameterName = "";
                    pendingCustomParameterValue = "";
                }
                else
                {
                    SetupPendingParametersForFunction(selectedFunctionName);
                }
                pendingFunctionTimestamp = 0;
                MarkDirty();
            }
        }

        private string GetFunctionParameterTooltip(string functionName, string parameterName)
        {
            var definitions = ConversationFunctionLibrary.GetFunctionParameters(functionName);
            if (definitions == null) return "Parameter value.";
            return definitions.TryGetValue(parameterName, out string description) ? description : "Parameter value.";
        }

        private string DrawFunctionParameterValueField(string selectedCategory, string functionName, string parameterName, string parameterTooltip, string currentValue, List<ParameterItem> parameters)
        {
            if (!IsBodyPartsFunction(selectedCategory, functionName)) return EditorGUILayout.TextField(new GUIContent(parameterName, parameterTooltip), currentValue ?? "", GUILayout.ExpandWidth(true));
            switch (GetBodyPartParameterType(parameterName))
            {
                case "actor":
                    return DrawActorParameterDropdown(new GUIContent(parameterName, parameterTooltip), currentValue);
                case "bodypart":
                    return DrawBodyPartParameterDropdown(new GUIContent(parameterName, parameterTooltip), currentValue, parameters);
                case "pivot":
                    return DrawPivotPointParameterDropdown(new GUIContent(parameterName, parameterTooltip), currentValue, parameters);
                case "resource":
                    return DrawNestedResourceParameterDropdown(new GUIContent(parameterName, parameterTooltip), currentValue, parameters);
                default:
                    return EditorGUILayout.TextField(new GUIContent(parameterName, parameterTooltip), currentValue ?? "", GUILayout.ExpandWidth(true));
            }
        }

        private string DrawFunctionParameterValueField(string selectedCategory, string functionName, string parameterName, string parameterTooltip, string currentValue, Dictionary<string, string> parameters)
        {
            if (!IsBodyPartsFunction(selectedCategory, functionName)) return EditorGUILayout.TextField(new GUIContent(parameterName, parameterTooltip), currentValue ?? "", GUILayout.ExpandWidth(true));
            switch (GetBodyPartParameterType(parameterName))
            {
                case "actor":
                    return DrawActorParameterDropdown(new GUIContent(parameterName, parameterTooltip), currentValue);
                case "bodypart":
                    return DrawBodyPartParameterDropdown(new GUIContent(parameterName, parameterTooltip), currentValue, parameters);
                case "pivot":
                    return DrawPivotPointParameterDropdown(new GUIContent(parameterName, parameterTooltip), currentValue, parameters);
                case "resource":
                    return DrawNestedResourceParameterDropdown(new GUIContent(parameterName, parameterTooltip), currentValue, parameters);
                default:
                    return EditorGUILayout.TextField(new GUIContent(parameterName, parameterTooltip), currentValue ?? "", GUILayout.ExpandWidth(true));
            }
        }

        private bool IsBodyPartsFunction(string selectedCategory, string functionName)
        {
            if (selectedCategory == "Body Parts") return true;
            var bodyPartsFunctions = ConversationFunctionLibrary.GetFunctionsForCategory("Body Parts");
            return bodyPartsFunctions.Contains(functionName);
        }

        private string GetBodyPartParameterType(string parameterName)
        {
            string normalized = ConversationNodeUtility.NormalizeParameterName(parameterName);
            if (normalized.Contains("actor")) return "actor";
            if (normalized.Contains("bodypart")) return "bodypart";
            if (normalized.Contains("pivot")) return "pivot";
            if (normalized.Contains("nestedresource") || normalized.Contains("resource")) return "resource";
            return "text";
        }

        private string DrawActorParameterDropdown(GUIContent label, string currentValue)
        {
            var actorValues = new List<string> { "" };
            var actorLabels = new List<string> { "(None)" };
            if (conversationData?.ResourceManager?.Actors != null)
            {
                var actors = conversationData.ResourceManager.Actors
                    .Where(actor => actor != null && !string.IsNullOrWhiteSpace(actor.Id))
                    .GroupBy(actor => actor.Id)
                    .Select(group => group.First())
                    .OrderBy(actor => actor.Id)
                    .ToList();
                foreach (var actor in actors)
                {
                    actorValues.Add(actor.Id);
                    actorLabels.Add(actor.Id);
                }
            }
            return DrawDropdownField(label, currentValue, actorValues, actorLabels, true);
        }

        private string DrawBodyPartParameterDropdown(GUIContent label, string currentValue, List<ParameterItem> parameters)
        {
            string selectedActorId = GetParameterValue(parameters, "actorId", "actor");
            var bodyParts = GetBodyPartsForActor(selectedActorId);
            var values = new List<string> { "" };
            var labels = new List<string> { "(None)" };
            foreach (var bodyPart in bodyParts)
            {
                values.Add(bodyPart.Id.ToString(CultureInfo.InvariantCulture));
                labels.Add($"{bodyPart.Id} - {bodyPart.Name}");
            }
            bool hasActor = !string.IsNullOrWhiteSpace(selectedActorId);
            return DrawDropdownField(label, currentValue, values, labels, hasActor);
        }

        private string DrawBodyPartParameterDropdown(GUIContent label, string currentValue, Dictionary<string, string> parameters)
        {
            string selectedActorId = GetParameterValue(parameters, "actorId", "actor");
            var bodyParts = GetBodyPartsForActor(selectedActorId);
            var values = new List<string> { "" };
            var labels = new List<string> { "(None)" };
            foreach (var bodyPart in bodyParts)
            {
                values.Add(bodyPart.Id.ToString(CultureInfo.InvariantCulture));
                labels.Add($"{bodyPart.Id} - {bodyPart.Name}");
            }
            bool hasActor = !string.IsNullOrWhiteSpace(selectedActorId);
            return DrawDropdownField(label, currentValue, values, labels, hasActor);
        }

        private string DrawPivotPointParameterDropdown(GUIContent label, string currentValue, List<ParameterItem> parameters)
        {
            string selectedActorId = GetParameterValue(parameters, "actorId", "actor");
            string selectedBodyPartId = GetParameterValue(parameters, "bodyPartId", "bodypart");
            BodyPartData selectedBodyPart = GetSelectedBodyPart(selectedActorId, selectedBodyPartId);
            var values = new List<string> { "" };
            var labels = new List<string> { "(None)" };
            if (selectedBodyPart != null)
            {
                var pivotPoints = new List<PivotPoint>();
                if (selectedBodyPart.PivotPoints != null) pivotPoints.AddRange(selectedBodyPart.PivotPoints.Where(pivot => pivot != null));
                if (selectedBodyPart.NestedResources != null)
                {
                    foreach (var nestedResource in selectedBodyPart.NestedResources.Where(resource => resource != null && resource.PivotPoints != null))
                    {
                        foreach (var pivotPoint in nestedResource.PivotPoints.Where(pivot => pivot != null && pivotPoints.All(existing => existing.Id != pivot.Id))) pivotPoints.Add(pivotPoint);
                    }
                }
                foreach (var pivotPoint in pivotPoints.OrderBy(pivot => pivot.Id))
                {
                    values.Add(pivotPoint.Id.ToString(CultureInfo.InvariantCulture));
                    labels.Add($"{pivotPoint.Id} - {pivotPoint.Name}");
                }
            }
            bool canEdit = !string.IsNullOrWhiteSpace(selectedActorId) && selectedBodyPart != null;
            return DrawDropdownField(label, currentValue, values, labels, canEdit);
        }

        private string DrawPivotPointParameterDropdown(GUIContent label, string currentValue, Dictionary<string, string> parameters)
        {
            string selectedActorId = GetParameterValue(parameters, "actorId", "actor");
            string selectedBodyPartId = GetParameterValue(parameters, "bodyPartId", "bodypart");
            BodyPartData selectedBodyPart = GetSelectedBodyPart(selectedActorId, selectedBodyPartId);
            var values = new List<string> { "" };
            var labels = new List<string> { "(None)" };
            if (selectedBodyPart != null)
            {
                var pivotPoints = new List<PivotPoint>();
                if (selectedBodyPart.PivotPoints != null) pivotPoints.AddRange(selectedBodyPart.PivotPoints.Where(pivot => pivot != null));
                if (selectedBodyPart.NestedResources != null)
                {
                    foreach (var nestedResource in selectedBodyPart.NestedResources.Where(resource => resource != null && resource.PivotPoints != null))
                    {
                        foreach (var pivotPoint in nestedResource.PivotPoints.Where(pivot => pivot != null && pivotPoints.All(existing => existing.Id != pivot.Id))) pivotPoints.Add(pivotPoint);
                    }
                }
                foreach (var pivotPoint in pivotPoints.OrderBy(pivot => pivot.Id))
                {
                    values.Add(pivotPoint.Id.ToString(CultureInfo.InvariantCulture));
                    labels.Add($"{pivotPoint.Id} - {pivotPoint.Name}");
                }
            }
            bool canEdit = !string.IsNullOrWhiteSpace(selectedActorId) && selectedBodyPart != null;
            return DrawDropdownField(label, currentValue, values, labels, canEdit);
        }

        private string DrawNestedResourceParameterDropdown(GUIContent label, string currentValue, List<ParameterItem> parameters)
        {
            string selectedActorId = GetParameterValue(parameters, "actorId", "actor");
            string selectedBodyPartId = GetParameterValue(parameters, "bodyPartId", "bodypart");
            BodyPartData selectedBodyPart = GetSelectedBodyPart(selectedActorId, selectedBodyPartId);
            var values = new List<string> { "" };
            var labels = new List<string> { "(None)" };
            if (selectedBodyPart?.NestedResources != null)
            {
                foreach (var resource in selectedBodyPart.NestedResources.Where(resource => resource != null && !string.IsNullOrWhiteSpace(resource.Id)).GroupBy(resource => resource.Id).Select(group => group.First()).OrderBy(resource => resource.Id))
                {
                    values.Add(resource.Id);
                    labels.Add(resource.Id);
                }
            }
            bool canEdit = !string.IsNullOrWhiteSpace(selectedActorId) && selectedBodyPart != null;
            return DrawDropdownField(label, currentValue, values, labels, canEdit);
        }

        private string DrawNestedResourceParameterDropdown(GUIContent label, string currentValue, Dictionary<string, string> parameters)
        {
            string selectedActorId = GetParameterValue(parameters, "actorId", "actor");
            string selectedBodyPartId = GetParameterValue(parameters, "bodyPartId", "bodypart");
            BodyPartData selectedBodyPart = GetSelectedBodyPart(selectedActorId, selectedBodyPartId);
            var values = new List<string> { "" };
            var labels = new List<string> { "(None)" };
            if (selectedBodyPart?.NestedResources != null)
            {
                foreach (var resource in selectedBodyPart.NestedResources.Where(resource => resource != null && !string.IsNullOrWhiteSpace(resource.Id)).GroupBy(resource => resource.Id).Select(group => group.First()).OrderBy(resource => resource.Id))
                {
                    values.Add(resource.Id);
                    labels.Add(resource.Id);
                }
            }
            bool canEdit = !string.IsNullOrWhiteSpace(selectedActorId) && selectedBodyPart != null;
            return DrawDropdownField(label, currentValue, values, labels, canEdit);
        }

        private string DrawDropdownField(GUIContent label, string currentValue, List<string> values, List<string> labels, bool enabled)
        {
            if (values == null || labels == null || values.Count != labels.Count || values.Count == 0) return EditorGUILayout.TextField(label, currentValue ?? "", GUILayout.ExpandWidth(true));
            string safeCurrentValue = currentValue ?? "";
            int currentIndex = values.IndexOf(safeCurrentValue);
            if (currentIndex < 0)
            {
                values.Add(safeCurrentValue);
                labels.Add(string.IsNullOrWhiteSpace(safeCurrentValue) ? "(None)" : safeCurrentValue);
                currentIndex = values.Count - 1;
            }
            EditorGUI.BeginDisabledGroup(!enabled);
            int newIndex = EditorGUILayout.Popup(label, currentIndex, labels.ToArray(), GUILayout.ExpandWidth(true));
            EditorGUI.EndDisabledGroup();
            if (newIndex < 0 || newIndex >= values.Count) return safeCurrentValue;
            return values[newIndex];
        }

        private string GetParameterValue(Dictionary<string, string> parameters, params string[] aliases)
        {
            if (parameters == null || aliases == null || aliases.Length == 0) return "";
            foreach (var alias in aliases)
            {
                string normalizedAlias = ConversationNodeUtility.NormalizeParameterName(alias);
                var keyMatch = parameters.Keys.FirstOrDefault(key => ConversationNodeUtility.NormalizeParameterName(key) == normalizedAlias);
                if (string.IsNullOrWhiteSpace(keyMatch)) continue;
                return parameters[keyMatch] ?? "";
            }
            return "";
        }

        private string GetParameterValue(List<ParameterItem> parameters, params string[] aliases)
        {
            if (parameters == null || aliases == null || aliases.Length == 0) return "";
            foreach (var alias in aliases)
            {
                string normalizedAlias = ConversationNodeUtility.NormalizeParameterName(alias);
                var parameter = parameters.FirstOrDefault(item => item != null && ConversationNodeUtility.NormalizeParameterName(item.Key) == normalizedAlias);
                if (parameter == null) continue;
                return parameter.Value ?? "";
            }
            return "";
        }

        private BodyPartData GetSelectedBodyPart(string actorId, string bodyPartIdValue)
        {
            var bodyParts = GetBodyPartsForActor(actorId);
            if (!bodyParts.Any()) return null;
            if (int.TryParse(bodyPartIdValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out int bodyPartId))
            {
                return bodyParts.FirstOrDefault(bodyPart => bodyPart != null && bodyPart.Id == bodyPartId);
            }
            return bodyParts.FirstOrDefault(bodyPart => bodyPart != null && string.Equals(bodyPart.Name, bodyPartIdValue, System.StringComparison.OrdinalIgnoreCase));
        }

        private List<BodyPartData> GetBodyPartsForActor(string actorId)
        {
            if (string.IsNullOrWhiteSpace(actorId)) return new List<BodyPartData>();
            Actor actorResource = conversationData?.ResourceManager?.Actors?.FirstOrDefault(actor => actor != null && actor.Id == actorId);
            if (actorResource == null) return new List<BodyPartData>();
            if (actorResource.BodyParts != null && actorResource.BodyParts.Any(bodyPart => bodyPart != null)) return actorResource.BodyParts.Where(bodyPart => bodyPart != null).ToList();
            Actor actorFromAsset = LoadActorFromAsset(actorResource);
            if (actorFromAsset?.BodyParts == null) return new List<BodyPartData>();
            return actorFromAsset.BodyParts.Where(bodyPart => bodyPart != null).ToList();
        }

        private Actor LoadActorFromAsset(Actor actorResource)
        {
            string assetPath = ResolveActorAssetPath(actorResource);
            if (string.IsNullOrWhiteSpace(assetPath)) return null;
            if (actorDataByAssetPath.TryGetValue(assetPath, out var cachedActor) && cachedActor != null) return cachedActor;
            Actor loadedActor = null;
            string extension = Path.GetExtension(assetPath).ToLowerInvariant();
            switch (extension)
            {
                case ".actor":
                    loadedActor = LoadActorFromActorAsset(assetPath);
                    break;
                case ".prefab":
                    loadedActor = LoadActorFromPrefabAsset(assetPath, actorResource);
                    break;
            }
            if (loadedActor != null) actorDataByAssetPath[assetPath] = loadedActor;
            return loadedActor;
        }

        private string ResolveActorAssetPath(Actor actorResource)
        {
            if (actorResource == null) return "";
            string assetPath = "";
            if (!string.IsNullOrWhiteSpace(actorResource.GUID)) assetPath = AssetDatabase.GUIDToAssetPath(actorResource.GUID);
            if (!string.IsNullOrWhiteSpace(assetPath)) return assetPath;
            if (string.IsNullOrWhiteSpace(actorResource.Path)) return "";
            string normalizedPath = actorResource.Path.Replace("\\", "/");
            if (normalizedPath.StartsWith("Assets/")) return normalizedPath;
            if (!Path.IsPathRooted(normalizedPath)) return "";
            string dataPath = Application.dataPath.Replace("\\", "/");
            if (!normalizedPath.StartsWith(dataPath, System.StringComparison.OrdinalIgnoreCase)) return "";
            return "Assets" + normalizedPath.Substring(dataPath.Length);
        }

        private Actor LoadActorFromActorAsset(string assetPath)
        {
            TextAsset actorAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(assetPath);
            if (actorAsset == null || string.IsNullOrWhiteSpace(actorAsset.text)) return null;
            try
            {
                var actorData = JsonUtility.FromJson<Actor>(actorAsset.text);
                if (actorData == null) return null;
                if (actorData.BodyParts == null) actorData.BodyParts = new List<BodyPartData>();
                return actorData;
            }
            catch
            {
                return null;
            }
        }

        private Actor LoadActorFromPrefabAsset(string assetPath, Actor actorResource)
        {
            GameObject prefabRoot = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefabRoot == null) return null;
            Component actorBuiltActorComponent = prefabRoot.GetComponent("ActorBuiltActor");
            if (actorBuiltActorComponent == null) return null;
            var actorData = new Actor
            {
                Id = actorResource?.Id ?? "",
                BodyParts = new List<BodyPartData>()
            };
            SerializedObject actorSerializedObject = new SerializedObject(actorBuiltActorComponent);
            SerializedProperty bodyPartsProperty = actorSerializedObject.FindProperty("bodyParts");
            if (bodyPartsProperty == null || !bodyPartsProperty.isArray) return actorData;
            for (int i = 0; i < bodyPartsProperty.arraySize; i++)
            {
                Object bodyPartObject = bodyPartsProperty.GetArrayElementAtIndex(i).objectReferenceValue;
                if (!(bodyPartObject is Component bodyPartComponent)) continue;
                BodyPartData bodyPart = ParseBodyPartFromBuiltComponent(bodyPartComponent);
                if (bodyPart != null) actorData.BodyParts.Add(bodyPart);
            }
            return actorData;
        }

        private BodyPartData ParseBodyPartFromBuiltComponent(Component bodyPartComponent)
        {
            SerializedObject bodyPartSerializedObject = new SerializedObject(bodyPartComponent);
            SerializedProperty idProperty = bodyPartSerializedObject.FindProperty("bodyPartId");
            SerializedProperty nameProperty = bodyPartSerializedObject.FindProperty("bodyPartName");
            SerializedProperty attachToPivotProperty = bodyPartSerializedObject.FindProperty("attachToPivotId");
            SerializedProperty currentResourceProperty = bodyPartSerializedObject.FindProperty("currentResourceId");
            var bodyPart = new BodyPartData
            {
                Id = idProperty == null ? 0 : idProperty.intValue,
                Name = nameProperty == null ? "" : nameProperty.stringValue,
                AttachToPivotId = attachToPivotProperty == null ? 0 : attachToPivotProperty.intValue,
                CurrentResourceId = currentResourceProperty == null ? "" : currentResourceProperty.stringValue,
                NestedResources = new List<BodyPartResource>(),
                PivotPoints = new List<PivotPoint>()
            };
            SerializedProperty pivotsProperty = bodyPartSerializedObject.FindProperty("pivotPoints");
            if (pivotsProperty != null && pivotsProperty.isArray)
            {
                for (int i = 0; i < pivotsProperty.arraySize; i++)
                {
                    Object pivotObject = pivotsProperty.GetArrayElementAtIndex(i).objectReferenceValue;
                    if (!(pivotObject is Component pivotComponent)) continue;
                    SerializedObject pivotSerializedObject = new SerializedObject(pivotComponent);
                    SerializedProperty pivotIdProperty = pivotSerializedObject.FindProperty("pivotId");
                    SerializedProperty pivotNameProperty = pivotSerializedObject.FindProperty("pivotName");
                    bodyPart.PivotPoints.Add(new PivotPoint
                    {
                        Id = pivotIdProperty == null ? 0 : pivotIdProperty.intValue,
                        Name = pivotNameProperty == null ? "" : pivotNameProperty.stringValue,
                        X = 0f,
                        Y = 0f
                    });
                }
            }
            SerializedProperty resourcesProperty = bodyPartSerializedObject.FindProperty("resources");
            if (resourcesProperty == null || !resourcesProperty.isArray) return bodyPart;
            for (int i = 0; i < resourcesProperty.arraySize; i++)
            {
                SerializedProperty resourceElement = resourcesProperty.GetArrayElementAtIndex(i);
                if (resourceElement == null) continue;
                SerializedProperty resourceIdProperty = resourceElement.FindPropertyRelative("ResourceId");
                var nestedResource = new BodyPartResource
                {
                    Id = resourceIdProperty == null ? "" : resourceIdProperty.stringValue,
                    PivotPoints = new List<PivotPoint>()
                };
                SerializedProperty overridePivotProperty = resourceElement.FindPropertyRelative("OverridePivotPoints");
                if (overridePivotProperty != null && overridePivotProperty.isArray)
                {
                    for (int pivotIndex = 0; pivotIndex < overridePivotProperty.arraySize; pivotIndex++)
                    {
                        SerializedProperty pivotElement = overridePivotProperty.GetArrayElementAtIndex(pivotIndex);
                        if (pivotElement == null) continue;
                        SerializedProperty idValue = pivotElement.FindPropertyRelative("Id");
                        SerializedProperty nameValue = pivotElement.FindPropertyRelative("Name");
                        SerializedProperty xValue = pivotElement.FindPropertyRelative("X");
                        SerializedProperty yValue = pivotElement.FindPropertyRelative("Y");
                        nestedResource.PivotPoints.Add(new PivotPoint
                        {
                            Id = idValue == null ? 0 : idValue.intValue,
                            Name = nameValue == null ? "" : nameValue.stringValue,
                            X = xValue == null ? 0f : xValue.floatValue,
                            Y = yValue == null ? 0f : yValue.floatValue
                        });
                    }
                }
                bodyPart.NestedResources.Add(nestedResource);
            }
            return bodyPart;
        }

        private void RegisterUndoState(string actionName)
        {
            if (ownerWindow is ConversationEditorWindow editorWindow) editorWindow.RegisterUndoState(actionName);
        }

        private void SetupPendingParametersForFunction(string functionName)
        {
            pendingFunctionParameters = new Dictionary<string, string>();
            var parameterDefinitions = ConversationFunctionLibrary.GetFunctionParameters(functionName);
            if (parameterDefinitions == null) return;
            foreach (var parameter in parameterDefinitions) pendingFunctionParameters[parameter.Key] = "";
        }

        private IEnumerable<string> GetFunctionParameterOrder(ConversationFunction function)
        {
            if (function.Parameters == null) function.Parameters = new List<ParameterItem>();
            var predefinedParameters = ConversationFunctionLibrary.GetFunctionParameters(function.MethodName);
            if (predefinedParameters != null)
            {
                foreach (var key in predefinedParameters.Keys)
                {
                    ConversationNodeUtility.EnsureFunctionParameterItem(function.Parameters, key, "");
                }
                function.Parameters.RemoveAll(parameter => parameter == null || string.IsNullOrWhiteSpace(parameter.Key) || !predefinedParameters.ContainsKey(parameter.Key));
                return predefinedParameters.Keys;
            }
            return function.Parameters
                .Where(parameter => parameter != null && !string.IsNullOrWhiteSpace(parameter.Key))
                .Select(parameter => parameter.Key)
                .Distinct()
                .OrderBy(key => key)
                .ToList();
        }
        #endregion

        #region Inspector Helpers
        private void DrawSectionSeparator()
        {
            EditorGUILayout.Space(4);
            Rect separatorRect = EditorGUILayout.GetControlRect(false, 1f);
            EditorGUI.DrawRect(separatorRect, new Color(0.35f, 0.35f, 0.35f, 1f));
            EditorGUILayout.Space(6);
        }

        private string GetInspectorCompactText(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value) || maxLength <= 3) return value;
            if (value.Length <= maxLength) return value;
            return value.Substring(0, maxLength - 3) + "...";
        }

        private float GetResponsiveLabelWidth()
        {
            return Mathf.Clamp(inspectorCurrentContentWidth * 0.30f, 78f, 100f);
        }

        private void MarkDirty()
        {
            OnDirty?.Invoke();
        }
        #endregion
    }
}