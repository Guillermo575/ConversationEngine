using ConversationEngine.ConversationScheme;
using ConversationEngine.SceneBuilder;
using ConversationEngine.SceneBuilder.ActorBuilder;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif
namespace Game.ConversationBox
{
    public class SceneBuilderManager : MonoBehaviour
    {
        #region Public Variables
        //[ConversationFileFilter]
        public TextAsset conversationFile;

        [Header("Text Containers")]
        public TextMeshProUGUI txtTile;
        public TextContainer textContainer;
        public GameObject pnlNext;

        [Header("Options")]
        public Transform optionContainer;
        public GameObject btnOption;

        [Header("Resource Manager")]
        public SoundLibrary audioLibrary;
        public ActorManager actorManager;
        public SingleImageManager imageBackgroundManager;
        public SingleImageManager imageTitleManager;
        public GameObject backImage;
        public GameObject frontImage;
        #endregion

        #region Private Variables
        private bool TypingOptions = false;
        private List<ConversationNode> lstNodes = new List<ConversationNode>();
        private ConversationNode CursorNode;
        private bool Finalizado = false;
        private GameManager gameManager;
        private ConversationFunctions conversationFunctions;
        #endregion

        #region Unity Methods
        private void Start()
        {
            gameManager = GameManager.GetSingleton();
            conversationFunctions = new ConversationFunctions();
            conversationFunctions.Configure(this);
            EnsureResourceObjects();
            LoadConversationFromAsset();
        }
        void Update()
        {
            if (gameManager.IsTriggered("Pause"))
            {
                textContainer.PauseOrResumeTyping();
            }
            var IsPressed = gameManager.IsTriggered("Submit");
            Debug.Log($"IsPressed: {IsPressed}");
            pnlNext.SetActive(textContainer.IsTextFinished);
            if (!string.IsNullOrEmpty(textContainer.fullText))
            {
                if (textContainer.IsTextFinished)
                {
                    if (actorManager != null && CursorNode != null) actorManager.StopTalkingActor(CursorNode.SpeakerActorId);
                    if (CursorNode.Options != null && CursorNode.Options.Count > 0)
                    {
                        if (!TypingOptions)
                        {
                            LoadOptions(CursorNode.Options);
                            TypingOptions = true;
                        }
                        if (IsPressed)
                        {
                            var objSelectedOption = GetCurrentSelectedOption();
                            if (objSelectedOption != null)
                            {
                                objSelectedOption.onClick.Invoke();
                            }
                        }
                    }
                    else
                    {
                        if (IsPressed)
                        {
                            ProcessNode(CursorNode.NextNode);
                        }
                    }
                }
                else
                {
                    if (IsPressed)
                    {
                        textContainer.StopTyping();
                    }
                }
            }
        }
        private void LoadConversationFromAsset()
        {
            if (conversationFile == null) return;
            ConversationData data = JsonUtility.FromJson<ConversationData>(conversationFile.text);
            if (data == null) return;
            LoadResourceManager(data.ResourceManager);
            if (data.ConversationManager == null) return;
            LoadConversation(data.ConversationManager);
        }
        #endregion

        #region Resource Setup
        private void EnsureResourceObjects()
        {
            audioLibrary = EnsureComponentChild<SoundLibrary>(audioLibrary, "AudioLibrary");
            imageBackgroundManager = EnsureSingleImageManager(imageBackgroundManager, "BackgroundImages");
            backImage = EnsureChildObject(backImage, "BackImages");
            actorManager = EnsureComponentChild<ActorManager>(actorManager, "Actors");
            frontImage = EnsureChildObject(frontImage, "FrontImages");
            imageTitleManager = EnsureSingleImageManager(imageTitleManager, "ImageTitles");
            SetResourceObjectsSiblingOrder();
        }
        private void SetResourceObjectsSiblingOrder()
        {
            SceneBuilderHelper.SetSiblingIndex(transform, audioLibrary == null ? null : audioLibrary.transform, 0);
            SceneBuilderHelper.SetSiblingIndex(transform, imageBackgroundManager == null ? null : imageBackgroundManager.transform, 1);
            SceneBuilderHelper.SetSiblingIndex(transform, backImage == null ? null : backImage.transform, 2);
            SceneBuilderHelper.SetSiblingIndex(transform, actorManager == null ? null : actorManager.transform, 3);
            SceneBuilderHelper.SetSiblingIndex(transform, frontImage == null ? null : frontImage.transform, 4);
            SceneBuilderHelper.SetSiblingIndex(transform, imageTitleManager == null ? null : imageTitleManager.transform, 5);
        }
        private T EnsureComponentChild<T>(T currentComponent, string objectName) where T : Component
        {
            if (currentComponent != null)
            {
                if (currentComponent.transform.parent != transform) currentComponent.transform.SetParent(transform, false);
                return currentComponent;
            }
            GameObject childObject = CreateChildObject(objectName);
            return childObject.GetComponent<T>() ?? childObject.AddComponent<T>();
        }
        private SingleImageManager EnsureSingleImageManager(SingleImageManager currentManager, string objectName)
        {
            SingleImageManager manager = EnsureComponentChild<SingleImageManager>(currentManager, objectName);
            Image imageComponent = manager.GetComponent<Image>();
            if (imageComponent == null) imageComponent = manager.gameObject.AddComponent<Image>();
            manager.backgroundImage = imageComponent;
            if (manager.imageLibrary == null) manager.imageLibrary = new List<ImageLibraryEntry>();
            return manager;
        }
        private GameObject EnsureChildObject(GameObject currentObject, string objectName)
        {
            if (currentObject != null)
            {
                if (currentObject.transform.parent != transform) currentObject.transform.SetParent(transform, false);
                return currentObject;
            }
            return CreateChildObject(objectName);
        }
        private GameObject CreateChildObject(string objectName)
        {
            return SceneBuilderHelper.CreateChildObject(transform, objectName);
        }
        #endregion

        #region Resource Loading
        private void LoadResourceManager(ResourceManager resourceManager)
        {
            if (resourceManager == null) return;
            LoadAudioResources(resourceManager.AudioBackgrounds);
            LoadSceneBackgroundResources(resourceManager.SceneBackgrounds);
            LoadActorResources(resourceManager.Actors);
        }
        private void LoadAudioResources(List<AudioBackground> audioResources)
        {
            if (audioLibrary == null) return;
            List<SoundLibraryEntry> entries = new List<SoundLibraryEntry>();
            List<AudioBackground> resources = audioResources == null ? new List<AudioBackground>() : audioResources.Where(x => x != null).ToList();
            for (int i = 0; i < resources.Count; i++)
            {
                AudioBackground resource = resources[i];
                UnityEngine.Object soundObject = ResolveResourceObject(resource.GUID, resource.Path);
                entries.Add(new SoundLibraryEntry { Id = resource.Id ?? "", SoundObject = soundObject, AudioType = resource.AudioType ?? AudioChannelType.BackgroundMusic.ToString() });
            }
            audioLibrary.SetEntries(entries);
        }
        private void LoadSceneBackgroundResources(List<SceneBackground> sceneBackgrounds)
        {
            List<ImageLibraryEntry> backgroundEntries = new List<ImageLibraryEntry>();
            List<ImageLibraryEntry> titleEntries = new List<ImageLibraryEntry>();
            SceneBuilderHelper.ClearChildren(backImage == null ? null : backImage.transform);
            SceneBuilderHelper.ClearChildren(frontImage == null ? null : frontImage.transform);
            List<SceneBackground> resources = sceneBackgrounds == null ? new List<SceneBackground>() : sceneBackgrounds.Where(x => x != null).ToList();
            for (int i = 0; i < resources.Count; i++)
            {
                SceneBackground resource = resources[i];
                Sprite spriteObject = ResolveResourceSprite(resource.GUID, resource.Path);
                switch (ConversationNodeUtility.ParseImageSceneType(resource.ImageType))
                {
                    case ImageSceneType.Background:
                        backgroundEntries.Add(new ImageLibraryEntry { Id = resource.Id ?? "", SpriteObject = spriteObject });
                        break;
                    case ImageSceneType.ImageTitle:
                        titleEntries.Add(new ImageLibraryEntry { Id = resource.Id ?? "", SpriteObject = spriteObject });
                        break;
                    case ImageSceneType.Back:
                        CreateImageLayerObject(backImage, resource, spriteObject);
                        break;
                    case ImageSceneType.Front:
                        CreateImageLayerObject(frontImage, resource, spriteObject);
                        break;
                }
            }
            if (imageBackgroundManager != null) imageBackgroundManager.imageLibrary = backgroundEntries;
            if (imageTitleManager != null) imageTitleManager.imageLibrary = titleEntries;
        }
        private void CreateImageLayerObject(GameObject parentObject, SceneBackground resource, Sprite spriteObject)
        {
            if (parentObject == null || resource == null) return;
            string objectName = string.IsNullOrWhiteSpace(resource.Id) ? "scene_image" : resource.Id;
            GameObject imageObject = CreateChildObject(parentObject.transform, objectName);
            Image imageComponent = imageObject.GetComponent<Image>();
            if (imageComponent == null) imageComponent = imageObject.AddComponent<Image>();
            imageComponent.sprite = spriteObject;
            imageObject.SetActive(false);
        }
        private void LoadActorResources(List<Actor> actors)
        {
            if (actorManager == null) return;
            SceneBuilderHelper.ClearChildren(actorManager.transform);
            List<ActorData> actorDataCollection = new List<ActorData>();
            List<Actor> resources = actors == null ? new List<Actor>() : actors.Where(x => x != null).ToList();
            for (int i = 0; i < resources.Count; i++)
            {
                Actor actorResource = resources[i];
                GameObject actorObject = CreateActorResourceObject(actorResource);
                if (actorObject == null) continue;
                if (actorObject.transform.parent != actorManager.transform) actorObject.transform.SetParent(actorManager.transform, false);
                actorObject.transform.SetSiblingIndex(i);
                actorObject.SetActive(false);
                SceneBuilderHelper.PlaceActorForPreview(actorObject, i, resources.Count);
                ActorData actorDataComponent = actorObject.GetComponent<ActorData>();
                if (actorDataComponent == null) actorDataComponent = actorObject.AddComponent<ActorData>();
                if (actorDataComponent != null)
                {
                    if (string.IsNullOrWhiteSpace(actorDataComponent.Id)) actorDataComponent.Id = actorResource.Id ?? "";
                    if (string.IsNullOrWhiteSpace(actorDataComponent.Name)) actorDataComponent.Name = actorResource.Name ?? "";
                    if (actorDataComponent.lstAlternateName == null || actorDataComponent.lstAlternateName.Count == 0) actorDataComponent.lstAlternateName = actorResource.lstAlternateName == null ? new List<AlternateText>() : actorResource.lstAlternateName.Where(x => x != null).Select(x => new AlternateText { language = x.language, Text = x.Text }).ToList();
                    if (actorDataComponent.IconObject == null) actorDataComponent.IconObject = ResolveResourceSprite(actorResource.IconPathGUID, actorResource.IconPath);
                    actorDataCollection.Add(actorDataComponent);
                }
            }
            actorManager.actorData = actorDataCollection.ToArray();
        }
        #endregion

        #region Actor Resource Build
        private GameObject CreateActorResourceObject(Actor actorResource)
        {
            if (actorResource == null) return null;
            string extension = SceneBuilderHelper.ResolveResourceExtension(actorResource.GUID, actorResource.Path);
            switch (extension)
            {
                case ".prefab":
                    return CreateActorFromPrefab(actorResource);
                case ".actor":
                    return CreateActorFromActorFile(actorResource);
                case ".png":
                case ".jpg":
                case ".jpeg":
                case ".bmp":
                case ".tga":
                case ".psd":
                    return CreateActorFromImage(actorResource);
                default:
                    UnityEngine.Object genericObject = ResolveResourceObject(actorResource.GUID, actorResource.Path);
                    if (genericObject is GameObject) return CreateActorFromPrefab(actorResource);
                    if (genericObject is Sprite || genericObject is Texture2D) return CreateActorFromImage(actorResource);
                    return CreateActorFromActorData(actorResource);
            }
        }
        private GameObject CreateActorFromPrefab(Actor actorResource)
        {
            UnityEngine.Object prefabObject = ResolveResourceObject(actorResource.GUID, actorResource.Path);
            GameObject prefab = prefabObject as GameObject;
            if (prefab == null) return null;
            GameObject instance = Instantiate(prefab, actorManager.transform);
            instance.name = string.IsNullOrWhiteSpace(actorResource.Id) ? prefab.name : actorResource.Id;
            instance.SetActive(false);
            return instance;
        }
        private GameObject CreateActorFromActorFile(Actor actorResource)
        {
            Actor actorData = LoadActorFromTextAsset(actorResource);
            if (actorData == null) actorData = actorResource;
            return CreateActorFromActorData(actorData);
        }
        private GameObject CreateActorFromActorData(Actor actorData)
        {
            Canvas targetCanvas = GetComponentInParent<Canvas>();
            GameObject actorObject = ActorSceneBuilder.BuildActorRoot(actorData, true, targetCanvas, "ActorCanvas", actorData == null ? "Actor" : actorData.Id, actorData == null ? Vector2.zero : actorData.Size, 1f, Vector3.zero, Vector2.zero, 0f, ResolveResourceSprite, CreatePrefabFromResource, ResolveResourceObject);
            if (actorObject == null) return null;
            actorObject.SetActive(false);
            return actorObject;
        }
        private GameObject CreateActorFromImage(Actor actorResource)
        {
            Sprite actorSprite = ResolveResourceSprite(actorResource.GUID, actorResource.Path);
            if (actorSprite == null) return null;
            string objectName = string.IsNullOrWhiteSpace(actorResource.Id) ? "actor_image" : actorResource.Id;
            GameObject actorObject = CreateChildObject(actorManager.transform, objectName);
            Image imageComponent = actorObject.GetComponent<Image>();
            if (imageComponent == null) imageComponent = actorObject.AddComponent<Image>();
            imageComponent.sprite = actorSprite;
            actorObject.SetActive(false);
            return actorObject;
        }
        private Actor LoadActorFromTextAsset(Actor actorResource)
        {
            UnityEngine.Object actorObject = ResolveResourceObject(actorResource.GUID, actorResource.Path);
            TextAsset actorTextAsset = actorObject as TextAsset;
            if (actorTextAsset == null || string.IsNullOrWhiteSpace(actorTextAsset.text)) return null;
            return JsonUtility.FromJson<Actor>(actorTextAsset.text);
        }
        private GameObject CreatePrefabFromResource(string guid, string path, Transform parent, string objectName)
        {
            if (!string.Equals(SceneBuilderHelper.ResolveResourceExtension(guid, path), ".prefab", StringComparison.OrdinalIgnoreCase)) return null;
            UnityEngine.Object prefabObject = ResolveResourceObject(guid, path);
            GameObject prefab = prefabObject as GameObject;
            if (prefab == null) return null;
            GameObject instance = Instantiate(prefab, parent);
            instance.name = objectName;
            return instance;
        }
        #endregion

        #region Resource Resolution
        private Sprite ResolveResourceSprite(string guid, string path)
        {
#if UNITY_EDITOR
            Sprite editorSprite = ResolveEditorSprite(guid, path);
            if (editorSprite != null) return editorSprite;
#endif
            UnityEngine.Object resourceObject = ResolveResourceObject(guid, path);
            switch (resourceObject)
            {
                case Sprite spriteObject:
                    return spriteObject;
                case Texture2D textureObject:
                    return Sprite.Create(textureObject, new Rect(0f, 0f, textureObject.width, textureObject.height), new Vector2(0.5f, 0.5f), 100f);
                case GameObject gameObject:
                    SpriteRenderer spriteRenderer = gameObject.GetComponent<SpriteRenderer>();
                    if (spriteRenderer != null && spriteRenderer.sprite != null) return spriteRenderer.sprite;
                    Image imageComponent = gameObject.GetComponent<Image>();
                    if (imageComponent != null && imageComponent.sprite != null) return imageComponent.sprite;
                    return null;
                default:
                    return null;
            }
        }
#if UNITY_EDITOR
        private Sprite ResolveEditorSprite(string guid, string path)
        {
            string resolvedPath = SceneBuilderHelper.ResolveAssetPath(guid, path);
            if (string.IsNullOrWhiteSpace(resolvedPath)) return null;
            Sprite spriteAsset = AssetDatabase.LoadAssetAtPath<Sprite>(resolvedPath);
            if (spriteAsset != null) return spriteAsset;
            Sprite[] spriteAssets = AssetDatabase.LoadAllAssetRepresentationsAtPath(resolvedPath).OfType<Sprite>().ToArray();
            if (spriteAssets.Length > 0) return spriteAssets[0];
            Texture2D textureAsset = AssetDatabase.LoadAssetAtPath<Texture2D>(resolvedPath);
            if (textureAsset == null) return null;
            return Sprite.Create(textureAsset, new Rect(0f, 0f, textureAsset.width, textureAsset.height), new Vector2(0.5f, 0.5f), 100f);
        }
#endif
        private UnityEngine.Object ResolveResourceObject(string guid, string path)
        {
            string resolvedPath = SceneBuilderHelper.ResolveAssetPath(guid, path);
#if UNITY_EDITOR
            if (!string.IsNullOrWhiteSpace(resolvedPath))
            {
                UnityEngine.Object editorAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(resolvedPath);
                if (editorAsset != null) return editorAsset;
            }
#endif
            string resourcesPath = SceneBuilderHelper.ToResourcesPath(resolvedPath);
            if (!string.IsNullOrWhiteSpace(resourcesPath))
            {
                UnityEngine.Object resourceAsset = Resources.Load(resourcesPath);
                if (resourceAsset != null) return resourceAsset;
            }
            string fallbackPath = SceneBuilderHelper.ToResourcesPath(path);
            if (!string.IsNullOrWhiteSpace(fallbackPath)) return Resources.Load(fallbackPath);
            return null;
        }
        private GameObject CreateChildObject(Transform parent, string objectName) => SceneBuilderHelper.CreateChildObject(parent, objectName);
        #endregion

        #region Conversation Graph Load
        public void LoadConversation(ConversationManager conversationManager)
        {
            if (conversationManager == null || conversationManager.Nodes == null) return;
            lstNodes = conversationManager.Nodes;
            ConversationNode CurrentNode = null;
            var StartNode = (from x in lstNodes where ConversationNodeUtility.ParseConversationNodeType(x.NodeType) == ConversationNodeType.Start select x).ToList();
            if (StartNode.Count == 0) return;
            CurrentNode = StartNode.First();
            foreach (var obj in lstNodes)
            {
                if (obj.NextNodeId != 0)
                {
                    obj.NextNode = SearchNode(obj.NextNodeId);
                }
                if (obj.conditionalBranch != null)
                {
                    obj.conditionalBranch.NextNodeTrue = SearchNode(obj.conditionalBranch.NextNodeIdTrue);
                    obj.conditionalBranch.NextNodeFalse = SearchNode(obj.conditionalBranch.NextNodeIdFalse);
                }
                if (obj.Options != null)
                {
                    foreach (var objOptions in obj.Options)
                    {
                        objOptions.NextNode = SearchNode(objOptions.NextNodeId);
                    }
                }
            }
            ProcessNode(CurrentNode);
            //bool Finalizado = false;
            //while (!Finalizado)
            //{
            //}
        }
        public ConversationNode SearchNode(int Id)
        {
            var lst = (from x in lstNodes where x.Id == Id select x).ToList();
            if (lst.Count > 0)
            {
                return lst.First();
            }
            return null;
        }
        #endregion

        #region Node Runtime Flow
        public void ProcessNode(ConversationNode CursorNode)
        {
            TypingOptions = false;
            pnlNext.SetActive(false);
            if (CursorNode == null) return;
            this.CursorNode = CursorNode;
            ExecuteNodeFunctions(CursorNode);
            if (actorManager != null) actorManager.UpdateTalkingActor(CursorNode.SpeakerActorId);
            switch (ConversationNodeUtility.ParseConversationNodeType(CursorNode.NodeType))
            {
                case ConversationNodeType.Start: ProcessNode(CursorNode.NextNode); break;
                case ConversationNodeType.Dialogue: ProcessNodeText(CursorNode); break;
                case ConversationNodeType.Conditional: ProcessConditionalBranch(CursorNode.conditionalBranch); break;
                case ConversationNodeType.Function: ProcessNode(CursorNode.NextNode); break;
                case ConversationNodeType.End: Finalizado = true; break;
                case ConversationNodeType.Option: break;
                case ConversationNodeType.Observation: break;
            }
        }
        private void ExecuteNodeFunctions(ConversationNode conversationNode)
        {
            if (conversationNode == null || conversationFunctions == null || conversationNode.Functions == null) return;
            List<ConversationFunction> functions = conversationNode.Functions.Where(x => x != null).OrderBy(x => x.Timestamp).ToList();
            for (int i = 0; i < functions.Count; i++)
            {
                conversationFunctions.ExecuteFunction(functions[i]);
            }
        }
        public void ProcessConditionalBranch(ConditionalBranch conditionalBranch)
        {
            if (conditionalBranch == null) return;
            if (ConversationEngine.GameHelper.ComparativeHelper.ProcessConditions(conditionalBranch))
            {
                ProcessNode(conditionalBranch.NextNodeTrue);
            }
            else
            {
                ProcessNode(conditionalBranch.NextNodeFalse);
            }
        }
        public void ProcessNodeText(ConversationNode conversationNode)
        {
            txtTile.text = getTitle(CursorNode, gameManager.getDefaultLanguage());
            textContainer.StartTyping(getText(CursorNode, gameManager.getDefaultLanguage()));
        }
        public string getText(ConversationNode conversationNode, string language)
        {
            if (String.IsNullOrEmpty(language)) return conversationNode.Text;
            var lst = (from x in conversationNode.lstAlternateText where x.language == language select x).ToList();
            return lst.Count() > 0 ? lst.First().Text : conversationNode.Text;
        }
        public string getTitle(ConversationNode conversationNode, string language)
        {
            if (String.IsNullOrEmpty(language)) return conversationNode.Title;
            var lst = (from x in conversationNode.lstAlternateTitle where x.language == language select x).ToList();
            return lst.Count() > 0 ? lst.First().Text : conversationNode.Title;
        }
        #endregion

        #region Option Runtime UI
        public void LoadOptions(List<ConversationOption> lstOptions)
        {
            ClearOptions();
            if (lstOptions == null) return;
            foreach (var obj in lstOptions)
            {
                GameObject optionObject = Instantiate(btnOption, optionContainer);
                optionObject.SetActive(true);
                TMP_Text textComponent = optionObject.GetComponentInChildren<TMP_Text>(true);
                if (textComponent == null) continue;
                textComponent.text = obj.Text;
                Button buttonComponent = optionObject.GetComponent<Button>();
                if (buttonComponent != null)
                {
                    buttonComponent.onClick.AddListener(() => ClearAndProcessOption(obj.NextNode));
                }
            }
        }
        public void ClearOptions()
        {
            for (int i = optionContainer.childCount - 1; i >= 0; i--)
            {
                Transform child = optionContainer.GetChild(i);
                if (child.gameObject == btnOption)
                {
                    child.gameObject.SetActive(false);
                    continue;
                }
                Destroy(child.gameObject);
            }
        }
        public void ClearAndProcessOption(ConversationNode conversationNode)
        {
            ClearOptions();
            ProcessNode(conversationNode);
        }
        public Button GetCurrentSelectedOption()
        {
            if (EventSystem.current == null) return null;
            if (optionContainer == null) return null;
            GameObject selectedObject = EventSystem.current.currentSelectedGameObject;
            if (selectedObject == null) return null;
            Button selectedButton = selectedObject.GetComponent<Button>();
            if (selectedButton == null) selectedButton = selectedObject.GetComponentInParent<Button>();
            if (selectedButton == null) return null;
            if (!selectedButton.transform.IsChildOf(optionContainer)) return null;
            return selectedButton;
        }
        #endregion

        #region Function Runtime API
        public bool SetBackgroundImage(string backgroundId)
        {
            if (imageBackgroundManager == null) return false;
            imageBackgroundManager.setImageById(backgroundId);
            return true;
        }
        public bool SetTitleImage(string titleId)
        {
            if (imageTitleManager == null) return false;
            imageTitleManager.setImageById(titleId);
            return true;
        }
        public bool ClearBackgroundImage()
        {
            if (imageBackgroundManager == null) return false;
            imageBackgroundManager.setImageBySprite(null);
            return true;
        }
        public bool PlayAudioById(string audioId)
        {
            if (audioLibrary == null || gameManager == null) return false;
            SoundLibraryEntry audioEntry = audioLibrary.GetEntryById(audioId);
            if (audioEntry == null) return false;
            AudioClip audioClip = audioEntry.SoundObject as AudioClip;
            if (audioClip == null) return false;
            AudioChannelType channelType = ConversationNodeUtility.ParseAudioChannelType(audioEntry.AudioType);
            gameManager.PlayConversationAudio(audioClip, channelType);
            return true;
        }
        public bool StopAudioById(string audioId)
        {
            if (audioLibrary == null || gameManager == null) return false;
            SoundLibraryEntry audioEntry = audioLibrary.GetEntryById(audioId);
            if (audioEntry == null) return false;
            AudioChannelType channelType = ConversationNodeUtility.ParseAudioChannelType(audioEntry.AudioType);
            gameManager.StopConversationAudio(channelType);
            return true;
        }
        public bool SetActorBodyPartResource(string actorId, string bodyPartId, string resourceId)
        {
            if (actorManager == null) return false;
            ActorData actorData = actorManager.FindActorById(actorId);
            if (actorData == null) return false;
            ActorBuiltActor builtActor = actorData.GetComponent<ActorBuiltActor>();
            if (builtActor == null) return false;
            if (int.TryParse(bodyPartId, out int bodyPartNumericId)) return builtActor.SetBodyPartResource(bodyPartNumericId, resourceId);
            return builtActor.SetBodyPartResource(bodyPartId, resourceId);
        }
        public bool SetActorBodyPartVisible(string actorId, string bodyPartId, bool visible)
        {
            if (actorManager == null) return false;
            ActorData actorData = actorManager.FindActorById(actorId);
            if (actorData == null) return false;
            ActorBuiltActor builtActor = actorData.GetComponent<ActorBuiltActor>();
            if (builtActor == null) return false;
            if (int.TryParse(bodyPartId, out int bodyPartNumericId)) return builtActor.SetBodyPartVisible(bodyPartNumericId, visible);
            return builtActor.SetBodyPartVisible(bodyPartId, visible);
        }
        public bool SetActorMouthMovement(string actorId, bool enabled)
        {
            if (actorManager == null) return false;
            actorManager.SetActorMouthMovement(actorId, enabled);
            return true;
        }
        public bool ShowActor(string actorId)
        {
            if (actorManager == null) return false;
            actorManager.ShowActorById(actorId);
            return true;
        }
        public bool ShowActor(string actorId, string appearDirection)
        {
            if (actorManager == null) return false;
            actorManager.ShowActorById(actorId, appearDirection, actorManager.DefaultTransitionDuration);
            return true;
        }
        public bool HideActor(string actorId)
        {
            if (actorManager == null) return false;
            actorManager.HideActorById(actorId);
            return true;
        }
        #endregion
    }
}