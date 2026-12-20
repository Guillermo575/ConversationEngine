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
        #endregion

        #region Unity Methods
        private void Start()
        {
            gameManager = GameManager.GetSingleton();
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

        #region General Methods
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
            SetSiblingIndex(audioLibrary == null ? null : audioLibrary.transform, 0);
            SetSiblingIndex(imageBackgroundManager == null ? null : imageBackgroundManager.transform, 1);
            SetSiblingIndex(backImage == null ? null : backImage.transform, 2);
            SetSiblingIndex(actorManager == null ? null : actorManager.transform, 3);
            SetSiblingIndex(frontImage == null ? null : frontImage.transform, 4);
            SetSiblingIndex(imageTitleManager == null ? null : imageTitleManager.transform, 5);
        }
        private void SetSiblingIndex(Transform target, int index)
        {
            if (target == null) return;
            if (target.parent != transform) target.SetParent(transform, false);
            target.SetSiblingIndex(index);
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
            GameObject childObject = new GameObject(objectName);
            childObject.transform.SetParent(transform, false);
            if (transform is RectTransform && childObject.GetComponent<RectTransform>() == null) childObject.AddComponent<RectTransform>();
            return childObject;
        }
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
                entries.Add(new SoundLibraryEntry { Id = resource.Id ?? "", SoundObject = soundObject });
            }
            audioLibrary.SetEntries(entries);
        }
        private void LoadSceneBackgroundResources(List<SceneBackground> sceneBackgrounds)
        {
            List<ImageLibraryEntry> backgroundEntries = new List<ImageLibraryEntry>();
            List<ImageLibraryEntry> titleEntries = new List<ImageLibraryEntry>();
            ClearChildren(backImage == null ? null : backImage.transform);
            ClearChildren(frontImage == null ? null : frontImage.transform);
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
            ClearChildren(actorManager.transform);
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
                PlaceActorForPreview(actorObject, i, resources.Count);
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
        private GameObject CreateActorResourceObject(Actor actorResource)
        {
            if (actorResource == null) return null;
            string extension = ResolveResourceExtension(actorResource.GUID, actorResource.Path);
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
            if (!string.Equals(ResolveResourceExtension(guid, path), ".prefab", StringComparison.OrdinalIgnoreCase)) return null;
            UnityEngine.Object prefabObject = ResolveResourceObject(guid, path);
            GameObject prefab = prefabObject as GameObject;
            if (prefab == null) return null;
            GameObject instance = Instantiate(prefab, parent);
            instance.name = objectName;
            return instance;
        }
        private string ResolveResourceExtension(string guid, string path)
        {
            string resolvedPath = ResolveAssetPath(guid, path);
            if (string.IsNullOrWhiteSpace(resolvedPath)) return "";
            return Path.GetExtension(resolvedPath).ToLowerInvariant();
        }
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
            string resolvedPath = ResolveAssetPath(guid, path);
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
            string resolvedPath = ResolveAssetPath(guid, path);
#if UNITY_EDITOR
            if (!string.IsNullOrWhiteSpace(resolvedPath))
            {
                UnityEngine.Object editorAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(resolvedPath);
                if (editorAsset != null) return editorAsset;
            }
#endif
            string resourcesPath = ToResourcesPath(resolvedPath);
            if (!string.IsNullOrWhiteSpace(resourcesPath))
            {
                UnityEngine.Object resourceAsset = Resources.Load(resourcesPath);
                if (resourceAsset != null) return resourceAsset;
            }
            string fallbackPath = ToResourcesPath(path);
            if (!string.IsNullOrWhiteSpace(fallbackPath)) return Resources.Load(fallbackPath);
            return null;
        }
        private string ResolveAssetPath(string guid, string path)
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
        private string NormalizePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return "";
            return path.Replace('\\', '/').Trim();
        }
        private string ToResourcesPath(string fullPath)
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
        private GameObject CreateChildObject(Transform parent, string objectName)
        {
            if (parent == null) return null;
            GameObject childObject = new GameObject(objectName);
            childObject.transform.SetParent(parent, false);
            if (parent is RectTransform && childObject.GetComponent<RectTransform>() == null) childObject.AddComponent<RectTransform>();
            return childObject;
        }
        private void ClearChildren(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (child == null) continue;
                Destroy(child.gameObject);
            }
        }
        private void PlaceActorForPreview(GameObject actorObject, int index, int totalCount)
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

        #region Conversation Processing Methods
        public void ProcessNode(ConversationNode CursorNode)
        {
            TypingOptions = false;
            pnlNext.SetActive(false);
            if (CursorNode == null) return;
            this.CursorNode = CursorNode;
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

        #region Options Processing Methods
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
    }
}