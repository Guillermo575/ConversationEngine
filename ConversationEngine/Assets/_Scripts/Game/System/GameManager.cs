using Codice.Client.BaseCommands;
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using ConversationEngine.ConversationScheme;
public class GameManager : MonoBehaviour
{
    #region Variables
    [SerializeField] private InputActionAsset MainInput;
    [SerializeField] private bool useDefaultLanguage = false;
    [SerializeField] private ConversationEngine.ConversationScheme.Language defaultLanguage;
    [SerializeField] private AudioMixer MainAudioMixer;
    [SerializeField] private AudioMixerGroup BackgroundMusicGroup;
    [SerializeField] private AudioMixerGroup SoundEffectGroup;
    [SerializeField] private AudioMixerGroup VoiceGroup;
    [SerializeField] private AudioSource BackgroundMusicSource;
    [SerializeField] private AudioSource SoundEffectSource;
    [SerializeField] private AudioSource VoiceSource;
    #endregion

    #region Singleton
    private static GameManager SingletonGameManager;
    private GameManager() { }
    private void CreateSingleton()
    {
        if (SingletonGameManager == null)
        {
            SingletonGameManager = this;
        }
        else
        {
            Debug.LogError("Ya existe una instancia de esta clase");
        }
    }
    public static GameManager GetSingleton()
    {
        return SingletonGameManager;
    }
    #endregion

    #region Start & Update
    void Awake()
    {
        CreateSingleton();
        EnsureAudioSources();
        EnableMainInputMap("UI", "Submit");
        EnableMainInputMap("UI", "Pause");
    }
    void Start()
    {
    }
    void Update()
    {
    }
    #endregion

    #region Get
    public InputActionAsset GetMainInput() { return MainInput; }
    public InputActionMap GetMainInputMap(string name = "UI")
    {
        return MainInput.FindActionMap(name);
    }
    public bool EnableMainInputMap(string map, string actionName)
    {
        InputActionMap inputMap = GetMainInputMap();
        if (inputMap == null) return false;
        InputAction submitAction = inputMap.FindAction(actionName);
        if (submitAction == null) return false;
        submitAction.Enable();
        return true;
    }
    public bool IsTriggered(string actionName)
    {
        InputActionMap inputMap = GetMainInputMap();
        if (inputMap == null) return false;
        InputAction submitAction = inputMap.FindAction(actionName);
        if (submitAction == null) return false;
        return submitAction.WasPerformedThisFrame();
    }
    public bool getUseDefaultLanguage() { return useDefaultLanguage; }
    public string getDefaultLanguage() { return useDefaultLanguage ? defaultLanguage.ToString() : string.Empty; }
    public void PlayConversationAudio(AudioClip audioClip, AudioChannelType audioType)
    {
        if (audioClip == null) return;
        AudioSource targetSource = GetSourceByType(audioType);
        if (targetSource == null) return;
        switch (audioType)
        {
            case AudioChannelType.BackgroundMusic:
                targetSource.clip = audioClip;
                targetSource.loop = true;
                targetSource.Play();
                return;
            case AudioChannelType.SoundEffect:
                targetSource.PlayOneShot(audioClip);
                return;
            case AudioChannelType.Voice:
                targetSource.clip = audioClip;
                targetSource.loop = false;
                targetSource.Play();
                return;
        }
    }
    public void StopConversationAudio(AudioChannelType audioType)
    {
        AudioSource targetSource = GetSourceByType(audioType);
        if (targetSource == null || !targetSource.isPlaying) return;
        targetSource.Stop();
    }
    private void EnsureAudioSources()
    {
        if (BackgroundMusicSource == null) BackgroundMusicSource = CreateAudioSource("audio_background", BackgroundMusicGroup, true);
        if (SoundEffectSource == null) SoundEffectSource = CreateAudioSource("audio_sfx", SoundEffectGroup, false);
        if (VoiceSource == null) VoiceSource = CreateAudioSource("audio_voice", VoiceGroup, false);
    }
    private AudioSource CreateAudioSource(string objectName, AudioMixerGroup outputGroup, bool loop)
    {
        Transform audioChild = transform.Find(objectName);
        GameObject targetObject = audioChild == null ? new GameObject(objectName) : audioChild.gameObject;
        if (targetObject.transform.parent != transform) targetObject.transform.SetParent(transform, false);
        AudioSource source = targetObject.GetComponent<AudioSource>();
        if (source == null) source = targetObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.outputAudioMixerGroup = outputGroup;
        return source;
    }
    private AudioSource GetSourceByType(AudioChannelType audioType)
    {
        switch (audioType)
        {
            case AudioChannelType.SoundEffect:
                return SoundEffectSource;
            case AudioChannelType.Voice:
                return VoiceSource;
            default:
                return BackgroundMusicSource;
        }
    }
    #endregion
}
#if UNITY_EDITOR
[CustomEditor(typeof(GameManager))]
public class VisibilityControllerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        SerializedProperty MainInputProp = serializedObject.FindProperty("MainInput");
        SerializedProperty useDefaultLanguageProp = serializedObject.FindProperty("useDefaultLanguage");
        SerializedProperty defaultLanguageProp = serializedObject.FindProperty("defaultLanguage");
        SerializedProperty mainAudioMixerProp = serializedObject.FindProperty("MainAudioMixer");
        SerializedProperty backgroundMusicGroupProp = serializedObject.FindProperty("BackgroundMusicGroup");
        SerializedProperty soundEffectGroupProp = serializedObject.FindProperty("SoundEffectGroup");
        SerializedProperty voiceGroupProp = serializedObject.FindProperty("VoiceGroup");
        SerializedProperty backgroundMusicSourceProp = serializedObject.FindProperty("BackgroundMusicSource");
        SerializedProperty soundEffectSourceProp = serializedObject.FindProperty("SoundEffectSource");
        SerializedProperty voiceSourceProp = serializedObject.FindProperty("VoiceSource");
        EditorGUILayout.PropertyField(MainInputProp);
        EditorGUILayout.PropertyField(mainAudioMixerProp);
        EditorGUILayout.PropertyField(backgroundMusicGroupProp);
        EditorGUILayout.PropertyField(soundEffectGroupProp);
        EditorGUILayout.PropertyField(voiceGroupProp);
        EditorGUILayout.PropertyField(backgroundMusicSourceProp);
        EditorGUILayout.PropertyField(soundEffectSourceProp);
        EditorGUILayout.PropertyField(voiceSourceProp);
        EditorGUILayout.PropertyField(useDefaultLanguageProp);
        if (useDefaultLanguageProp.boolValue)
        {
            EditorGUILayout.PropertyField(defaultLanguageProp);
        }
        serializedObject.ApplyModifiedProperties();
    }
}
#endif